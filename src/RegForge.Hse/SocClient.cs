using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RegForge.Hse;

/// <summary>Named reserved range, measured in physical bytes.</summary>
public sealed record SocReservation(string Path, ulong Address, ulong Size);

/// <summary>One endpoint per physical leaf. RFGP offsets remain local to this endpoint.</summary>
public sealed record SocEndpoint(string Path, int Slot, ulong BaseAddress, RegMapManifest Manifest);

/// <summary>Completed counts complete logical batch operations. Uncertain warns of possible partial device effects.</summary>
public sealed record SocError(string Code, string Message, string Path, int Completed, bool Uncertain, Exception Cause);

/// <summary>The value is usable only on success. Cancellation follows .NET task semantics.</summary>
public sealed record SocResult<T>(T Value, SocError? Error)
{
    /// <summary>True when the operation completed without a validation, protocol or transport error.</summary>
    public bool Success => Error == null;
}

/// <summary>One operation in an ordered batch. A null value reads the field or register.</summary>
public sealed record SocTransfer(string Path, ulong? Value = null);

/// <summary>Owns the transports in a generated system and serializes complete sequences on this client.</summary>
public sealed class SocClient : IDisposable
{
    private sealed record Index(int Version, string Name, Route[] Routes, SocReservation[]? Reservations);
    private sealed record Route(int Slot, string Path, ulong BaseAddress, uint SchemaHash, string Sha256, Port[] Ports);
    private sealed record Port(string Name, string Kind, int Depth, string? Alias, bool Restricted, string? Commit, string? Snapshot);
    private sealed record Target(RegForgeClient Client, RegisterManifest Register, Port Port, ulong Stride, FieldManifest? Field);
    private sealed record Step(string Path, Func<ulong> Transfer);
    private readonly Dictionary<string, Target> _paths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Target[]> _groups = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<RegForgeClient> _clients = [];
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;
    private SocClient() { }

    /// <summary>Named byte reservations from the generated layout, in planner order.</summary>
    public IReadOnlyList<SocReservation> Reservations { get; private set; } = [];

    /// <summary>Endpoint slots in fabric order. Treat manifests as read-only.</summary>
    public IReadOnlyList<SocEndpoint> Endpoints { get; private set; } = [];

    /// <summary>Inspect a register or field without I/O. Stride is measured in bytes. Unknown paths throw KeyNotFoundException.</summary>
    public (string Kind, int Depth, string? Alias, bool Restricted, string? Commit, string? Snapshot, ulong Stride) Describe(string path)
    {
        var t = _paths[path];
        var p = t.Port;
        return (p.Kind, p.Depth, p.Alias, p.Restricted, p.Commit, p.Snapshot, t.Stride);
    }

    /// <summary>Load a generated index beside modules/, validate digests, then ping a fresh owned transport per route.</summary>
    public static SocClient Open(string path, Func<SocEndpoint, IRfgpTransport> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var index = JsonSerializer.Deserialize<Index>(File.ReadAllText(path), JsonSerializerOptions.Web);
        if (index is not { Version: 1, Routes.Length: > 0 } || string.IsNullOrEmpty(index.Name))
            throw new InvalidDataException("Unsupported or empty hierarchy.");
        var result = new SocClient { Reservations = Array.AsReadOnly(index.Reservations ?? []) };
        var endpoints = new List<SocEndpoint>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var strides = new List<ulong>();
        foreach (var route in index.Routes)
        {
            if (route.Slot != endpoints.Count || !seen.Add(route.Path) ||
                !System.Text.RegularExpressions.Regex.IsMatch(route.Path, @"\A[A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z][A-Za-z0-9_]*)*\z"))
                throw new InvalidDataException("Invalid hierarchy path or slot.");
            var local = Path.Combine(folder, "modules", route.Path.Replace(".", "__") + ".regmap.json");
            string text = File.ReadAllText(local);
            if (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))) != route.Sha256)
                throw new InvalidDataException($"Changed map for {route.Path}.");
            var manifest = RegMapManifest.LoadFromJson(text);
            using var json = JsonDocument.Parse(text);
            var stride = json.RootElement.GetProperty("addr_stride").GetUInt64();
            if (manifest.SchemaHash != route.SchemaHash || manifest.Schema != "regforge.regmap.v1" ||
                manifest.DataWidth is < 1 or > 64 || manifest.ByteWidth != (manifest.DataWidth + 7) / 8 ||
                stride < (ulong)manifest.ByteWidth || manifest.Registers.Count != route.Ports.Length)
                throw new InvalidDataException($"Invalid map for {route.Path}.");
            endpoints.Add(new(route.Path, route.Slot, route.BaseAddress, manifest));
            strides.Add(stride);
        }
        try
        {
            foreach (var endpoint in endpoints)
            {
                var client = new RegForgeClient(endpoint.Manifest, factory(endpoint) ??
                    throw new InvalidOperationException($"No transport for {endpoint.Path}."));
                result._clients.Add(client);
                var ping = client.Ping();
                if (!ping.SchemaMatchesManifest || ping.DataBytes != endpoint.Manifest.ByteWidth ||
                    ping.ProtoVersion != RfgpProtocol.ProtoVer || ((ping.Flags & 1) != 0) != endpoint.Manifest.IsBigEndian)
                    throw new InvalidDataException($"Device does not match {endpoint.Path}.");
                var route = index.Routes[endpoint.Slot];
                var words = new List<Target>();
                foreach (var port in route.Ports)
                {
                    var reg = client.Manifest.GetRegister(port.Name);
                    string name = endpoint.Path + "." + reg.Name;
                    var target = new Target(client, reg, port, strides[endpoint.Slot], null);
                    words.Add(target);
                    result._paths.Add(name, target);
                    foreach (var field in reg.Fields) result._paths.Add(name + "." + field.Name, target with { Field = field });
                }
                foreach (var group in words.Where(x => x.Port.Snapshot != null || x.Port.Commit != null)
                    .GroupBy(x => x.Port.Snapshot ?? x.Port.Commit!, StringComparer.OrdinalIgnoreCase))
                    result._groups.Add(endpoint.Path + "." + group.Key, group.OrderBy(x => x.Register.Offset).ToArray());
            }
            result.Endpoints = endpoints.AsReadOnly();
            return result;
        }
        catch { result.Dispose(); throw; }
    }

    /// <summary>Read a field or complete readable register at a dotted path relative to the system root.</summary>
    public Task<SocResult<ulong>> ReadAsync(string path, CancellationToken cancellationToken = default) =>
        Single(path, () => Prepare(path, null), cancellationToken);

    /// <summary>Write a checked value including any required key sequence and shadow duplicate.</summary>
    public Task<SocResult<ulong>> WriteAsync(string path, ulong value, CancellationToken cancellationToken = default) =>
        Single(path, () => Prepare(path, value), cancellationToken);

    /// <summary>Validate units before touching the device, then apply the local manifest's LUT or linear conversion.</summary>
    public Task<SocResult<double>> ReadPhysicalAsync(string path, string? unit = null, CancellationToken cancellationToken = default) =>
        Run(path, progress =>
        {
            var field = Physical(path, unit);
            _ = field.RawToPhysical(0, unit);
            return field.RawToPhysical(progress.Execute(Prepare(path, null)), unit);
        }, cancellationToken);

    /// <summary>Convert and saturate a physical field value. Returns the actual requested raw code.</summary>
    public Task<SocResult<ulong>> WritePhysicalAsync(string path, double value, string? unit = null, CancellationToken cancellationToken = default) =>
        Single(path, () => Prepare(path, Physical(path, unit).PhysicalToRaw(value, unit)), cancellationToken);

    private FieldManifest Physical(string path, string? unit)
    {
        var field = _paths[path].Field ?? throw new ArgumentException("Expected a field.");
        if (unit != null && string.IsNullOrEmpty(field.Units)) throw new ArgumentException("Field has no units.");
        return field;
    }

    // One sequence is indivisible with respect to other calls on this session, even on cancellation.
    private Step Prepare(string path, ulong? value)
    {
        var t = _paths[path];
        var (client, reg, port, _, field) = t;
        if (port.Restricted || port.Kind is not ("Standard" or "Counter") || reg.IsLockRegister ||
            port.Commit != null || port.Snapshot != null)
            throw new ArgumentException("Requires a dedicated operation.");
        if (value is not ulong data)
        {
            if (field?.Access is "wo" or "wo1" or "w1p" ||
                field == null && reg.Fields.All(f => f.Access is "wo" or "wo1" or "w1p"))
                throw new ArgumentException("Write-only path.");
            return new(path, () =>
            {
                var raw = client.ReadRaw(reg.Offset);
                return field?.Extract(raw) ?? raw;
            });
        }
        if (port.Kind != "Standard" || field?.Access is "ro" or "roconst" or "rc" or "rs")
            throw new ArgumentException("Read-only path.");
        bool direct = reg.Fields.All(f => f.Access is "w1c" or "w1s" or "w1p" or "w1t" or "ro" or "roconst");
        if (!direct && reg.Fields.Any(f => f.Access is not ("ro" or "roconst" or "rw")))
            throw new ArgumentException("Mixed-effect or unsupported update.");
        ulong mask = field?.Mask ?? WritableMask(reg);
        if (mask == 0 || (field == null ? (data & ~mask) != 0 : data > field.RawMask))
            throw new ArgumentException("Value outside writable bits.");
        if (!string.IsNullOrEmpty(reg.Lock) && client.Manifest.GetLock(reg.Lock).Mode == "lockuntilreset")
            throw new ArgumentException("Reset-only lock cannot be automatically unlocked.");
        bool shadow = reg.Hardening == "shadow";
        if ((direct && reg.UsesUpperHalfWriteMask) || (shadow && (reg.UsesUpperHalfWriteMask || !string.IsNullOrEmpty(reg.Lock))))
            throw new ArgumentException("Unsupported mask or lock combination.");
        ulong bits = data << (field?.Lsb ?? 0);
        return new(path, () =>
        {
            if (direct || field == null && !reg.UsesUpperHalfWriteMask)
                client.WriteRegister(reg.Name, bits, autoUnlock: true);
            else client.WriteRegisterMasked(reg.Name, mask, bits, autoUnlock: true);
            return data;
        });
    }

    private static ulong WritableMask(RegisterManifest reg) =>
        reg.Fields.Where(f => f.Access is "rw" or "w1c" or "w1s" or "w1t" or "w1p").Aggregate(0UL, (m, f) => m | f.Mask);


    /// <summary>Read a zero-based memory word. The generated address stride can exceed the bus byte width.</summary>
    public Task<SocResult<ulong>> ReadMemoryAsync(string path, int index, CancellationToken cancellationToken = default) =>
        Single(path, () => PortStep(path, index, null), cancellationToken);

    /// <summary>Write one complete memory word.</summary>
    public Task<SocResult<ulong>> WriteMemoryAsync(string path, int index, ulong value, CancellationToken cancellationToken = default) =>
        Single(path, () => PortStep(path, index, value), cancellationToken);

    /// <summary>Pop one word. An empty-device fault is returned to the caller without replay.</summary>
    public Task<SocResult<ulong>> PopAsync(string path, CancellationToken cancellationToken = default) =>
        Single(path, () => PortStep(path, null, null), cancellationToken);

    /// <summary>Push one word. A full-device fault is returned to the caller without replay.</summary>
    public Task<SocResult<ulong>> PushAsync(string path, ulong value, CancellationToken cancellationToken = default) =>
        Single(path, () => PortStep(path, null, value), cancellationToken);

    private Step PortStep(string path, int? index, ulong? value)
    {
        var (client, reg, port, stride, field) = _paths[path];
        bool valid = index.HasValue ? port.Kind == "MemWindow" && index >= 0 && index < port.Depth :
            port.Kind == "FifoBi" || (value == null ? port.Kind == "FifoRx" : port.Kind == "FifoTx");
        if (!valid || field != null || !string.IsNullOrEmpty(reg.Lock) || reg.Hardening == "shadow" ||
            reg.UsesUpperHalfWriteMask || port.Commit != null || port.Snapshot != null)
            throw new ArgumentException("Invalid port, direction or word index.");
        if (value is ulong data && (data >> (client.Manifest.DataWidth - 1)) > 1)
            throw new ArgumentOutOfRangeException(nameof(value));
        var address = checked((uint)(reg.Offset + stride * (ulong)(index ?? 0)));
        return new(path, () =>
        {
            if (value == null) return client.ReadRaw(address);
            client.WriteRaw(address, value.Value);
            return value.Value;
        });
    }

    /// <summary>Capture an explicitly declared hardware snapshot. Results are in ascending address order.</summary>
    public Task<SocResult<ulong[]>> SnapshotAsync(string path, CancellationToken cancellationToken = default) =>
        Run(path, progress =>
        {
            var words = _groups[path];
            if (words.Length < 2 || words.Any(t => t.Port.Snapshot == null || t.Port.Restricted))
                throw new ArgumentException("Not a snapshot sequence.");
            return progress.Execute(path, () => words.Select(t => t.Client.ReadRaw(t.Register.Offset)).ToArray());
        }, cancellationToken);

    /// <summary>Write an entire commit group in address order. Only the final transfer commits in hardware.</summary>
    public Task<SocResult<ulong[]>> CommitAsync(string path, IReadOnlyList<ulong> values, CancellationToken cancellationToken = default)
    {
        var copy = values.ToArray();
        return Run(path, progress =>
        {
            var words = _groups[path];
            if (words.Length < 2 || words.Length != copy.Length || words.Any(t => t.Port.Commit == null || t.Port.Restricted))
                throw new ArgumentException("Expected a complete commit sequence.");
            for (int i = 0; i < words.Length; i++)
                if ((copy[i] & ~WritableMask(words[i].Register)) != 0) throw new ArgumentOutOfRangeException(nameof(values));
            return progress.Execute(path, () =>
            {
                for (int i = 0; i < words.Length; i++)
                    words[i].Client.WriteRegister(words[i].Register.Name, copy[i], autoUnlock: true);
                return copy;
            });
        }, cancellationToken);
    }

    /// <summary>Validate all operations before the first transfer. Stop after the first failure, with no rollback.</summary>
    public Task<SocResult<ulong[]>> BatchAsync(IReadOnlyList<SocTransfer> operations, CancellationToken cancellationToken = default)
    {
        var requests = operations.ToArray();
        return Run("batch", progress =>
        {
            var steps = new List<Step>(requests.Length);
            foreach (var request in requests)
            {
                progress.Path = request.Path;
                steps.Add(Prepare(request.Path, request.Value));
            }
            var output = new ulong[steps.Count];
            for (int i = 0; i < steps.Count; i++)
            {
                output[i] = progress.Execute(steps[i]);
            }
            return output;
        }, cancellationToken);
    }

    private sealed class Progress(string path, CancellationToken token)
    {
        internal string Path = path;
        internal int Completed;
        internal bool InFlight;
        internal ulong Execute(Step step) => Execute(step.Path, step.Transfer);
        internal T Execute<T>(string name, Func<T> transfer)
        {
            Path = name;
            token.ThrowIfCancellationRequested();
            InFlight = true;
            T value = transfer();
            InFlight = false;
            Completed++;
            return value;
        }
    }

    private Task<SocResult<ulong>> Single(string path, Func<Step> prepare, CancellationToken token) =>
        Run(path, progress => progress.Execute(prepare()), token);

    private async Task<SocResult<T>> Run<T>(string path, Func<Progress, T> work, CancellationToken token)
    {
        await _gate.WaitAsync(token).ConfigureAwait(false);
        var state = new Progress(path, token);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            // The current transport contract is synchronous. Always observe a started sequence
            // before releasing the gate, even if the caller cancels during an exchange.
            return new(await Task.Run(() => work(state), token).ConfigureAwait(false), null);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested && state.Completed == 0 && !state.InFlight)
        {
            throw;
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException or InvalidOperationException or
            InvalidDataException or IOException or TimeoutException or OperationCanceledException or OverflowException or
            System.Net.Sockets.SocketException or UnauthorizedAccessException)
        {
            string code = ex switch
            {
                OperationCanceledException => "cancelled",
                TimeoutException => "timeout",
                ObjectDisposedException => "closed",
                InvalidDataException => "protocol",
                _ when !state.InFlight => "invalid",
                InvalidOperationException => "device",
                _ => "transport"
            };
            return new(default!, new(code, ex.Message, state.Path, state.Completed, state.InFlight, ex));
        }
        finally { _gate.Release(); }
    }

    /// <summary>Wait for an active sequence to finish and close the owned clients.</summary>
    public void Dispose()
    {
        _gate.Wait();
        try
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var client in _clients) client.Dispose();
        }
        finally { _gate.Release(); }
    }
}
