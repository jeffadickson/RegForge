using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using RegForge.Core.Model;
using RegForge.Core.Diagnostics;

namespace RegForge.Core.Packing;

/// <summary>One compilation's placements and optional reviewed ABI lock. Never shared between runs.</summary>
public sealed class PackingSession
{
    private sealed record Position(string Name, int Word, int Bit, int Width);
    private sealed record Evidence(string Access, string? Clock, bool Shadow, int LowerBound, int Minimum);
    private sealed record Region(string Name, ulong Offset, string RequestHash, int Registers,
        double Utilization, Position[] Fields, Evidence[] Policies)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PriorField[]? Previous { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Preserve { get; init; }
    }
    private sealed record Report(int Version, string AbiHash, Region[] Regions);
    private sealed record Envelope(Report Layout, string Sha256);
    private static readonly JsonSerializerOptions Pretty = new(RegisterPacker.Options) { WriteIndented = true };
    private readonly List<Region> _regions = [];
    private readonly List<PackingRequest> _inputs = [];

    internal string Audit(RegisterBlock block) => _inputs.Count == 0 ? "No packed regions" :
        string.Join("; ", _inputs.Select((request, i) => PackingAudit.Check(request, block, request.Name,
            _regions[i].Offset, _regions[i].Registers, _mode != PackingMode.Fast)));
    private readonly Report? _locked;
    private readonly PackingMode _mode;
    private readonly PackingRevision? _revision;
    private string? _abi;

    private static string Hash<T>(T value) => Convert.ToHexString(
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, RegisterPacker.Options)));

    /// <summary>Read an optional v1 report. The checksum detects accidental edits, not hostile replacement.</summary>
    public PackingSession(string? frozen = null) : this(frozen, PackingMode.Optimal) { }

    /// <summary>Select the same algorithm for all regions in one compilation.</summary>
    public PackingSession(PackingMode mode) : this(null, mode) { }

    /// <summary>Optimize against a previously elaborated map, enforcing its existing ABI
    /// when preserve is true, otherwise minimizing relocations of surviving fields first.</summary>
    public PackingSession(RegisterBlock previous, bool preserve, PackingMode mode) : this(null, mode)
    {
        ArgumentNullException.ThrowIfNull(previous);
        if (mode == PackingMode.Fast) throw new ArgumentException("Previous positions require exact search.");
        _revision = new(previous, preserve);
    }

    /// <summary>Locked replay cannot be combined with greedy placement or cross-checking.</summary>
    public PackingSession(string? frozen, PackingMode mode)
    {
        if (!Enum.IsDefined(mode) || (frozen != null && mode != PackingMode.Optimal))
            throw new ArgumentException("Locked replay cannot request a new search.");
        _mode = mode;
        if (frozen is null) return;
        var file = JsonSerializer.Deserialize<Envelope>(frozen, RegisterPacker.Options);
        if (file?.Layout is not { Version: 1 } layout || Hash(layout) != file.Sha256 ||
            layout.Regions.Any(r => r is null || r.Fields.Any(f => f is null)))
            throw new ArgumentException("Invalid packing lock version or checksum.");
        _locked = layout;
    }

    /// <summary>Export a reusable lock only after successful elaboration and design checks.</summary>
    public string Export()
    {
        if (_mode == PackingMode.Fast) throw new InvalidOperationException("Greedy results cannot certify a minimum.");
        if (_abi is null || _regions.Count == 0) throw new InvalidOperationException("No verified pack regions.");
        var report = new Report(1, _abi, _regions.ToArray());
        return JsonSerializer.Serialize(new Envelope(report, Hash(report)), Pretty);
    }

    internal void Finish(RegisterBlock block, List<Diagnostic> diagnostics)
    {
        if (_revision != null && !diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error) &&
            _revision.Check(block) is string conflict)
            diagnostics.Add(new(DiagnosticSeverity.Error, "RF_PACK", conflict));
        if (_locked is null && _regions.Count == 0) return;
        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error)) return;
        var abi = Hash(new { block.Name, block.DataWidth, block.AddrStride, block.SchemaHash,
            Registers = block.Registers.Select(r => new { r.Name, r.Offset, r.Width, r.ClockDomain,
                r.Hardening, r.CdcKind, Fields = r.Fields.Select(f =>
                    new { f.Name, f.Lsb, f.Msb, f.ResetValue, f.Access, f.HwAccess }) }) });
        if (_locked != null && (_locked.Regions.Length != _regions.Count || _locked.AbiHash != abi))
            diagnostics.Add(new(DiagnosticSeverity.Error, "RF_PACK", "Register ABI differs from the packing lock."));
        else _abi = abi;
    }

    // Use the actual native fields, including enum references, documentation and physical metadata.
    internal void Place(RegisterBlock block, string name, List<PackingField> fields, List<ReservedBits> reserved,
        Dictionary<string, FieldDef> originals, ulong start, ref ulong cursor)
    {
        using var stage = RegForgeLog.Stage("pack");
        if (_regions.Any(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Duplicate pack region {name}.");
        var request = new PackingRequest(name, fields.ToArray(), block.DataWidth, reserved.ToArray(),
            block.ClockDomains.Select(c => new PackingClock(c.Name, c.ResetName, c.FreqMhz)).ToArray());
        if (block.AddrWidth is < 1 or > 32 || block.AddrStride == 0 || start >= (1UL << block.AddrWidth))
            throw new ArgumentException("Invalid packing region extent.");
        int last = (int)Math.Min((ulong)int.MaxValue, ((1UL << block.AddrWidth) - start - 1) / block.AddrStride);
        request = request with { RegionEnd = last };
        var lockedRegion = _locked?.Regions.ElementAtOrDefault(_regions.Count);
        var previous = _revision?.Prior(request, start, block.AddrStride) ?? lockedRegion?.Previous;
        bool preserve = previous != null && (_revision?.Preserve ?? lockedRegion?.Preserve ?? false);
        request = request with { Previous = previous, Preserve = preserve };
        int capacity = RegisterPacker.Validate(request);
        string key = Hash(new { request, start, block.AddrStride, block.BitOrder });
        LayoutSolver.Layout plan;
        if (_locked != null)
        {
            var region = _locked.Regions.ElementAtOrDefault(_regions.Count);
            if (region?.RequestHash != key || region.Fields.Length != fields.Count)
                throw new ArgumentException($"Packing lock differs at {name}.");
            var pins = fields.Select((f, i) =>
            {
                var pos = region.Fields[i];
                if (f.Name != pos.Name || f.Width != pos.Width || (f.Bit ?? pos.Bit) != pos.Bit ||
                    (f.Word ?? pos.Word) != pos.Word) throw new ArgumentException($"Changed pin for {f.Name}.");
                return f with { Word = pos.Word, Bit = pos.Bit };
            }).ToArray();
            RegisterPacker.Validate(request with { Fields = pins });
            var items = pins.Select(f => new LayoutSolver.Item(f, f.Word!.Value, f.Bit!.Value)).ToList();
            foreach (var group in items.Where(x => x.Field.Atomic != null).GroupBy(x => x.Field.Group))
                if (group.Any(x => x.Word != group.First().Word)) throw new ArgumentException("Split atomic group.");
            foreach (var word in items.GroupBy(x => x.Word))
            {
                ulong mask = reserved.Where(r => r.Word == null || r.Word == word.Key).Aggregate(0UL, (m, r) => m | LayoutSolver.Mask(r.Lsb, r.Width));
                foreach (var item in word)
                {
                    ulong bits = LayoutSolver.Mask(item.Bit, item.Field.Width);
                    if ((mask & bits) != 0) throw new ArgumentException("Overlapping locked bits.");
                    mask |= bits;
                }
            }
            plan = new(items.Select(x => x.Word).Distinct().Count(), items);
        }
        else
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            plan = NativeSolver.Solve(request, capacity, _mode, timeout.Token);
        }

        var byName = plan.Items.ToDictionary(x => x.Field.Name);
        var regionReport = new Region(name, start, key, plan.Count,
            fields.Sum(f => (double)f.Width) / (plan.Count * (double)block.DataWidth),
            fields.Select(f => new Position(f.Name, byName[f.Name].Word, byName[f.Name].Bit, f.Width)).ToArray(),
            fields.GroupBy(f => f.Policy).Select(g => new Evidence(g.Key.Access, g.Key.Clock, g.Key.Shadow,
                LayoutSolver.LowerBound(g.ToArray(), capacity), g.Select(f => byName[f.Name].Word).Distinct().Count())).ToArray())
            { Previous = previous, Preserve = preserve };
        if (_locked != null && Hash(regionReport) != Hash(_locked.Regions[_regions.Count]))
            throw new ArgumentException("Inconsistent lock evidence.");
        var regs = new List<RegisterDef>();
        foreach (var row in plan.Items.GroupBy(x => x.Word).OrderBy(g => g.Key))
        {
            var first = row.First().Field;
            var reg = new RegisterDef { Name = $"{name}_{row.Key}", Width = block.DataWidth,
                Offset = checked(start + (ulong)row.Key * block.AddrStride), ClockDomain = first.Clock,
                CdcKind = first.Clock == null ? CdcKind.None : CdcKind.McpHandshake,
                Hardening = first.Shadow ? HardeningKind.Shadow : HardeningKind.None };
            foreach (var (field, _, bit) in row.OrderBy(x => x.Bit))
            {
                var f = originals[field.Name];
                f.Lsb = bit;
                f.Msb = bit + field.Width - 1;
                f.DeclaredHigh = block.BitOrder == BitOrder.Msb0 ? block.DataWidth - 1 - f.Msb : f.Msb;
                f.DeclaredLow = block.BitOrder == BitOrder.Msb0 ? block.DataWidth - 1 - f.Lsb : f.Lsb;
                reg.Fields.Add(f);
            }
            regs.Add(reg);
        }
        cursor = Math.Max(cursor, checked(regs[^1].Offset + block.AddrStride));
        block.Registers.AddRange(regs);
        _inputs.Add(request);
        _regions.Add(regionReport);
        RegForgeLog.Info("pack", $"{(_locked == null ? _mode.ToString() : "Replayed lock")}", ("region", name), ("registers", plan.Count), ("probes", plan.Probes));
    }
}

/// <summary>One native packing region shared by Cameo-Reg and the script builder.</summary>
public sealed class NativePack(string name, ulong start)
{
    private readonly List<PackingField> _fields = [];
    private readonly Dictionary<string, FieldDef> _originals = [];
    private readonly List<ReservedBits> _reserved = [];

    private readonly Dictionary<string, PackingGroup> _groups = [];

    /// <summary>Declare a group's rules before any of its fields.</summary>
    public bool DefineGroup(string id, PackingGroup rules) =>
        !string.IsNullOrWhiteSpace(id) && !_fields.Any(f => f.Group == id) && _groups.TryAdd(id, rules);

    /// <summary>Reserve an inclusive physical bit range in every occupied word.</summary>
    public void Reserve(int high, int low) => _reserved.Add(new(low, checked(high - low + 1)));

    /// <summary>Reserve an inclusive physical range in a single region-relative word.</summary>
    public void ReserveWord(int word, int high, int low) =>
        _reserved.Add(new(low, checked(high - low + 1)) { Word = word });

    /// <summary>Retain native metadata while sending only constraints to the solver.</summary>
    public void Add(FieldDef field, int alignment, int? bit, int? word, string? group, string? clock, bool shadow)
    {
        _fields.Add(new(field.Name, field.Width, field.Access.ToString().ToLowerInvariant(), alignment,
            field.ResetValue, clock, group, shadow, bit, word)
        {
            Rules = group != null && _groups.TryGetValue(group, out var rules) && rules != new PackingGroup()
                ? rules : null
        });
        _originals[field.Name] = field;
    }

    /// <summary>Publish complete regions only. The caller's cursor advances past the highest occupied word.</summary>
    public void Complete(RegisterBlock block, List<Diagnostic> diagnostics, ref ulong cursor)
    {
        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error)) return;
        foreach (string id in _groups.Keys)
            if (!_fields.Any(f => f.Group == id))
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, "RF_PACK", $"Empty packing group {id}."));
                return;
            }
        try { block.Packing.Place(block, name, _fields, _reserved, _originals, start, ref cursor); }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException or OverflowException
            or Win32Exception or OperationCanceledException)
        {
            diagnostics.Add(new(DiagnosticSeverity.Error, "RF_PACK", $"{name}: {e.Message}"));
        }
    }
}
