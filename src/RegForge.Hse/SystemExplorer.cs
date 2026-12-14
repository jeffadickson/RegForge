using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegForge.Hse;

/// <summary>Use the stable command IDs explorer.map, watch, sample, history, capture, compare and restore.</summary>
public enum ExplorerOperation { Map, Watch, Sample, History, Capture, Compare, Restore }

/// <summary>Configuration and Against contain complete JSON documents, never paths or UI requests.</summary>
public sealed record ExplorerArguments(string? Path = null, bool? Enabled = null, string? Configuration = null,
    string? Against = null, string? Receipt = null, ulong? Raw = null);

/// <summary>Field coordinates use the physical LSB0 numbering in the HSE manifest.</summary>
public sealed record ExplorerField(string Name, int High, int Low, string Access, string? Units, string Description);

/// <summary>Byte coordinates of a leaf. Mapping is separate from authorization to poll or restore.</summary>
public sealed record ExplorerWord(string Path, string Endpoint, string Kind, ulong Address, ulong Offset,
    int Width, int Depth, ulong Stride, ulong Reset, bool CanWatch, ulong RestoreMask, IReadOnlyList<ExplorerField> Fields, string? Group = null);

/// <summary>One bounded history entry. Failed reads carry an error and no raw value.</summary>
public sealed record ExplorerSample(long Cycle, DateTimeOffset Utc, string Path, ulong? Raw,
    double? Physical, string? Units, string? Error);

/// <summary>One proposed change to an ordinary RW register. Mask excludes all unmanaged bits.</summary>
public sealed record ExplorerChange(string Path, ulong Before, ulong After, ulong Mask);

/// <summary>Completed counts confirmed logical operations. Uncertain means an operation may have reached hardware.</summary>
public sealed record ExplorerFailure(string Code, string Message, string Path = "", int Completed = 0, bool Uncertain = false);

/// <summary>Non-interactive result shared by desktop and automation hosts.</summary>
public sealed record ExplorerReply(ExplorerFailure? Error = null, IReadOnlyList<ExplorerWord>? Map = null,
    IReadOnlyList<string>? Watches = null, IReadOnlyList<ExplorerSample>? Samples = null, string? Configuration = null,
    IReadOnlyList<ExplorerChange>? Changes = null, string? Receipt = null, int Completed = 0)
{
    /// <summary>False for malformed requests, completed transport faults and stale previews.</summary>
    public bool Success => Error == null;
}

/// <summary>
/// Owns one connected hierarchical client. Serialize commands, read each watched word once per sample,
/// and preflight the entire saved image before writing. Device operations cannot be undone automatically.
/// </summary>
public sealed class SystemExplorer : IAsyncDisposable
{
    private sealed record Target(ExplorerWord Word, FieldManifest? Field);
    private sealed record Setting(string Path, string Value);
    private sealed record Image(int Version, string Identity, Setting[] Entries);
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false
    };
    private readonly SocClient _client;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, Target> _targets = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ExplorerWord> _words = [];
    private readonly ExplorerWord[] _settings;
    private readonly SortedSet<string> _watches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<ExplorerSample> _history = new();
    private readonly int _historyLimit;
    private readonly string _identity;
    private readonly string _nonce = Guid.NewGuid().ToString("N");
    private long _cycle;
    private bool _closed;

    /// <summary>Physical reserved regions from the layout, without device access.</summary>
    public IReadOnlyList<SocReservation> Reservations => _client.Reservations;

    /// <summary>Take ownership on successful construction. Views are ordered by physical byte address.</summary>
    public SystemExplorer(SocClient client, int historyLimit = 1024)
    {
        if (historyLimit is < 1 or > 100000) throw new ArgumentOutOfRangeException(nameof(historyLimit));
        _client = client;
        _historyLimit = historyLimit;
        foreach (var endpoint in client.Endpoints)
        foreach (var r in endpoint.Manifest.Registers)
        {
            string path = endpoint.Path + "." + r.Name;
            var port = client.Describe(path);
            bool ordinary = !port.Restricted && port.Alias == null && port.Commit == null && port.Snapshot == null &&
                !r.IsLockRegister && string.IsNullOrEmpty(r.MailboxGroup) && r.Fields.Count != 0;
            // Even a harmless field read can clear another field in the same register.
            bool read = ordinary && (port.Kind is "Standard" or "Counter") &&
                r.Fields.All(f => f.Access is "rw" or "ro" or "roconst" or "w1c" or "w1s" or "w1t" or "w0c" or "w0s");
            bool restore = read && port.Kind == "Standard" && !r.AutoGenerated && string.IsNullOrEmpty(r.Lock)
                && !r.UsesUpperHalfWriteMask && r.Cdc == "none" && r.Fields.All(f =>
                    f.Access == "rw" && (f.HwAccess is "read" or "none"));
            ulong occupied = 0;
            if (r.Width is < 1 or > 64) throw new InvalidDataException($"Unsupported width at {path}.");
            foreach (var f in r.Fields)
            {
                if (f.Lsb < 0 || f.Msb < f.Lsb || f.Msb >= r.Width || f.Width != f.Msb - f.Lsb + 1 ||
                    f.Mask != (f.RawMask << f.Lsb) || (occupied & f.Mask) != 0)
                    throw new InvalidDataException($"Inconsistent bit layout at {path}.{f.Name}.");
                occupied |= f.Mask;
            }
            var fields = r.Fields.OrderByDescending(f => f.Msb).Select(f =>
                new ExplorerField(f.Name, f.Msb, f.Lsb, f.Access, f.Units, f.Description)).ToList();
            var word = new ExplorerWord(path, endpoint.Path, port.Kind, checked(endpoint.BaseAddress + r.Offset),
                r.Offset, r.Width, port.Depth, port.Stride, r.ResetValue, read, restore ? occupied : 0, fields.AsReadOnly(),
                port.Commit != null ? "Commit " + port.Commit : port.Snapshot != null ? "Snapshot " + port.Snapshot :
                port.Alias != null ? "Alias of " + port.Alias : null);
            _words.Add(word);
            _targets.Add(path, new(word, null));
            foreach (var field in r.Fields) _targets.Add(path + "." + field.Name, new(word, field));
        }
        _words.Sort((a, b) => a.Address.CompareTo(b.Address));
        // Treat occupied memory apertures as a single interval including any internal padding.
        UInt128 end = 0;
        foreach (var span in _words.Select(w => (w.Path, w.Address,
                Size: (UInt128)w.Stride * (ulong)Math.Max(0, w.Depth - 1) + (uint)((w.Width + 7) / 8)))
            .Concat(Reservations.Select(r => (r.Path, r.Address, Size: (UInt128)r.Size))).OrderBy(s => s.Address))
        {
            if (span.Size == 0 || span.Address < end || (end = span.Address + span.Size) > (UInt128)ulong.MaxValue + 1)
                throw new InvalidDataException($"Overlapping or invalid mapped region at {span.Path}.");
        }
        _settings = _words.Where(w => w.RestoreMask != 0).ToArray();
        _identity = Hash(JsonSerializer.Serialize(new
        {
            endpoints = client.Endpoints.Select(e => new { e.Path, e.BaseAddress, e.Manifest.SchemaHash }),
            words = _words
        }));
    }

    /// <summary>Ping every leaf off the UI thread. Supplying a map requires an explicit TCP endpoint for every leaf.</summary>
    public static async Task<SystemExplorer> OpenAsync(string indexPath, IReadOnlyDictionary<string, string>? tcp = null,
        CancellationToken token = default)
    {
        IRfgpTransport Connect(SocEndpoint endpoint)
        {
            token.ThrowIfCancellationRequested();
            if (tcp == null) return new InMemorySimTransport(endpoint.Manifest);
            if (!tcp.TryGetValue(endpoint.Path, out var host) ||
                !Uri.TryCreate("tcp://" + host, UriKind.Absolute, out var uri) || uri.Port is < 1 or > 65535 ||
                uri.UserInfo != "" || uri.AbsolutePath is not ("" or "/") || uri.Query != "" || uri.Fragment != "")
                throw new InvalidDataException($"Expected host:port for {endpoint.Path}.");
            return new TcpRfgpTransport(uri.DnsSafeHost, uri.Port);
        }
        return await Task.Run(() =>
        {
            var client = SocClient.Open(indexPath, Connect);
            try
            {
                token.ThrowIfCancellationRequested();
                if (tcp != null && tcp.Count != client.Endpoints.Count) throw new InvalidDataException("Unexpected endpoint in TCP map.");
                return new SystemExplorer(client);
            }
            catch { client.Dispose(); throw; }
        }, token).ConfigureAwait(false);
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    private static ExplorerReply Fail(string code, string message, string path = "", int done = 0, bool uncertain = false) =>
        new(new(code, message, path, done, uncertain), Completed: done);

    /// <summary>Run a typed command without opening dialogs. Cancellation before a write propagates to the caller.</summary>
    public async Task<ExplorerReply> ExecuteAsync(ExplorerOperation command, ExplorerArguments? arguments = null,
        CancellationToken token = default)
    {
        var a = arguments ?? new();
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (_closed) return Fail("closed", "Explorer closed.");
            switch (command)
            {
                case ExplorerOperation.Map when a == new ExplorerArguments(a.Path):
                    return new(Map: _words.Where(w => a.Path == null || w.Path.Contains(a.Path, StringComparison.OrdinalIgnoreCase) ||
                        w.Fields.Any(f => (w.Path + "." + f.Name).Contains(a.Path!, StringComparison.OrdinalIgnoreCase))).ToArray());
                case ExplorerOperation.Watch when a == new ExplorerArguments(a.Path, a.Enabled):
                    if (a.Path == null && a.Enabled == null) return new(Watches: _watches.ToArray());
                    if (a.Path == null || a.Enabled == null || !_targets.TryGetValue(a.Path, out var t) || !t.Word.CanWatch)
                        return Fail("watch", "Choose a readable word or field without read side effects.", a.Path ?? "");
                    string canonical = t.Field == null ? t.Word.Path : t.Word.Path + "." + t.Field.Name;
                    if (a.Enabled.Value && _watches.Count == _historyLimit && !_watches.Contains(canonical))
                        return Fail("limit", "Each watch needs at least one slot in the history buffer.", canonical);
                    if (a.Enabled.Value) _watches.Add(canonical); else _watches.Remove(canonical);
                    return new(Watches: _watches.ToArray());
                case ExplorerOperation.Sample when a == new ExplorerArguments():
                    return await SampleAsync(token).ConfigureAwait(false);
                case ExplorerOperation.History when a == new ExplorerArguments(a.Path):
                    return new(Samples: _history.Where(s => a.Path == null || s.Path.Equals(a.Path, StringComparison.OrdinalIgnoreCase)).ToArray());
                case ExplorerOperation.Compare when a.Raw != null && a.Path != null && a == new ExplorerArguments(a.Path, Raw: a.Raw):
                case ExplorerOperation.Capture when a == new ExplorerArguments():
                case ExplorerOperation.Compare when a.Configuration != null && a == new ExplorerArguments(Configuration: a.Configuration, Against: a.Against):
                case ExplorerOperation.Restore when a.Configuration != null && a.Receipt != null &&
                    a == new ExplorerArguments(Configuration: a.Configuration, Receipt: a.Receipt):
                    return await ConfigureAsync(command, a, token).ConfigureAwait(false);
                default:
                    return Fail("arguments", $"Invalid arguments for {command}.");
            }
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or FormatException or OverflowException)
        {
            return Fail("image", e.Message);
        }
        finally { _gate.Release(); }
    }

    private async Task<ExplorerReply> SampleAsync(CancellationToken token)
    {
        var samples = new List<ExplorerSample>();
        long cycle = ++_cycle;
        ExplorerFailure? error = null;
        foreach (var group in _watches.GroupBy(p => _targets[p].Word.Path))
        {
            var read = await _client.ReadAsync(group.Key, token).ConfigureAwait(false);
            var utc = DateTimeOffset.UtcNow;
            foreach (string path in group)
            {
                var f = _targets[path].Field;
                ulong? raw = read.Success ? f?.Extract(read.Value) ?? read.Value : null;
                double? physical = null;
                string? message = read.Error?.Message;
                if (raw is { } value && f != null && (f.Scale != null || f.Lut is { Count: >= 2 }))
                {
                    try
                    {
                        double converted = f.RawToPhysical(value);
                        if (double.IsFinite(converted)) physical = converted;
                        else message = "Non-finite conversion.";
                    }
                    catch (InvalidOperationException e) { message = e.Message; }
                }
                if (message != null) error ??= new(read.Error?.Code ?? "conversion", message, path);
                samples.Add(new(cycle, utc, path, raw, physical, f?.Units, message));
            }
        }
        foreach (var sample in samples)
        {
            if (_history.Count == _historyLimit) _history.Dequeue();
            _history.Enqueue(sample);
        }
        return new(error, Watches: _watches.ToArray(), Samples: samples.ToArray());
    }

    private ulong[] Decode(string text)
    {
        var config = JsonSerializer.Deserialize<Image>(text, Json);
        if (config is not { Version: 1, Entries: not null } || config.Identity != _identity || config.Entries.Length != _settings.Length)
            throw new InvalidDataException("Configuration schema, routes or register count do not match the connected system.");
        var raw = new ulong[_settings.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            var item = config.Entries[i];
            if (item == null || item.Path != _settings[i].Path || item.Value is not { Length: 18 } ||
                !item.Value.StartsWith("0x", StringComparison.Ordinal) ||
                !ulong.TryParse(item.Value.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out raw[i]) ||
                (raw[i] & ~_settings[i].RestoreMask) != 0)
                throw new InvalidDataException($"Invalid register, order or value at {_settings[i].Path}.");
        }
        return raw;
    }

    private string Encode(ulong[] values) => JsonSerializer.Serialize(new Image(1, _identity,
        _settings.Select((word, i) => new Setting(word.Path, $"0x{values[i] & word.RestoreMask:X16}")).ToArray()), Json);

    private ExplorerChange[] Diff(ulong[] now, ulong[] desired) => _settings
        .Select((word, i) => new ExplorerChange(word.Path, now[i] & word.RestoreMask, desired[i], word.RestoreMask))
        .Where(c => c.Before != c.After).ToArray();

    private async Task<ExplorerReply> ConfigureAsync(ExplorerOperation command, ExplorerArguments args, CancellationToken token)
    {
        if (_settings.Length == 0) return Fail("empty", "No plain, restorable RW registers.");
        Target? edit = null;
        if (args.Path != null && (!_targets.TryGetValue(args.Path, out edit) || edit.Field == null ||
            edit.Word.RestoreMask == 0 || args.Raw > edit.Field.RawMask))
            return Fail("edit", "Choose a restorable field and a fitting raw code.", args.Path);
        var desired = args.Configuration == null ? null : Decode(args.Configuration);
        if (args.Against != null) return new(Changes: Diff(Decode(args.Against), desired!));
        var reads = _settings.Select(w => new SocTransfer(w.Path)).ToArray();
        var live = await _client.BatchAsync(reads, token).ConfigureAwait(false);
        if (live.Error is { } e) return Fail(e.Code, e.Message, e.Path);
        string current = Encode(live.Value);
        if (command == ExplorerOperation.Capture) return new(Configuration: current);
        if (edit?.Field is { } field)
        {
            desired = Decode(current);
            int row = Array.IndexOf(_settings, edit.Word);
            desired[row] = (desired[row] & ~field.Mask) | (args.Raw!.Value << field.Lsb);
        }
        var changes = Diff(live.Value, desired!);
        // Bind a preview to this session, the current hardware values and the target.
        string receipt = Hash(_nonce + current + Encode(desired!));
        if (command == ExplorerOperation.Compare) return new(Changes: changes, Receipt: receipt, Configuration: Encode(desired!));
        if (args.Receipt != receipt) return Fail("stale", "Preview again. The device, session or requested image changed.");
        if (changes.Length == 0) return new(Changes: []);
        var writes = changes.Select(c => new SocTransfer(c.Path, c.After)).ToArray();
        var result = await _client.BatchAsync(writes, token).ConfigureAwait(false);
        if (result.Error is { } failure)
            return Fail(failure.Code, failure.Message, failure.Path, failure.Completed, failure.Uncertain);
        try
        {
            var verify = await _client.BatchAsync(reads, token).ConfigureAwait(false);
            if (verify.Error is { } fault) return Fail("readback", fault.Message, fault.Path, writes.Length, true);
            var remaining = Diff(verify.Value, desired!);
            return remaining.Length == 0
                ? new(Changes: changes, Completed: writes.Length)
                : new(new("readback", "Values differ after restore.", remaining[0].Path, writes.Length, true),
                    Changes: remaining, Completed: writes.Length);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return Fail("cancelled", "Writes completed. Verification cancelled.", done: writes.Length, uncertain: true);
        }
    }

    /// <summary>Drain the current operation before closing transports. Repeated closes are safe.</summary>
    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_closed) return;
            _closed = true;
            _client.Dispose();
        }
        finally { _gate.Release(); }
    }
}
