using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RegForge.Core.Diagnostics;

namespace RegForge.Core.Packing;

/// <summary>A named non-bus clock with its actual reset and frequency in MHz.</summary>
public sealed record PackingClock(string Name, string Reset, double Mhz);

/// <summary>A contiguous exclusion in physical LSB-zero coordinates. Omit Word to reserve every word.</summary>
public sealed record ReservedBits(int Lsb, int Width)
{
    /// <summary>Optional physical region-relative word. Repeated exclusions are combined by union.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Word { get; init; }
}

/// <summary>Hard groups share a word by default. Preferred groups may split, while
/// ordered and contiguous constraints refer to physical low-to-high bit positions.</summary>
public sealed record PackingGroup(bool Together = true, bool Contiguous = false, bool Exclusive = false,
    bool PreferTogether = false, bool Ordered = false);

/// <summary>Alignment is the required LSB multiple. Group names are local to one region.</summary>
public sealed record PackingField(string Name, int Width, string Access, int Alignment = 1,
    ulong Reset = 0, string? Clock = null, string? Group = null, bool Shadow = false,
    int? Bit = null, int? Word = null)
{
    /// <summary>Optional group rules. Omission preserves the original atomic group and v1 lock digest.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PackingGroup? Rules { get; init; }

    internal bool Soft => Rules?.PreferTogether == true;
    internal string? Atomic => Rules is { Together: false } ? null : Group;
    internal (string Access, string? Clock, bool Shadow) Policy => (Access, Clock, Shadow);
}

/// <summary>Input to the opt-in regforge.pack operation. Source layouts are never edited.</summary>
public sealed record PackingRequest(string Name, PackingField[] Fields, int DataWidth = 32,
    ReservedBits[]? Reserved = null, PackingClock[]? Clocks = null)
{
    /// <summary>Surviving fields to score before occupied-word and soft-split counts.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PriorField[]? Previous { get; init; }

    /// <summary>Require the previous field positions. Native preservation also checks the whole block ABI.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Preserve { get; init; }

    // Native callers narrow the existing 32-bit external register-address convention.
    internal int? RegionEnd { get; init; }
    internal int LastWord => RegionEnd ?? (int)Math.Min((ulong)int.MaxValue, uint.MaxValue / (ulong)(DataWidth / 8));
}

/// <summary>Only validated layouts carry source. Error describes invalid, infeasible or unresolved inputs.</summary>
public sealed record PackingResult(int RegisterCount, string? Source, string? Error)
{
    /// <summary>True for a validated minimum. Greedy layouts never claim optimality.</summary>
    public bool IsOptimal { get; init; }

    /// <summary>Proposal audit, including the digest of the exact source.</summary>
    public Validation.AuditReport? Audit { get; init; }

    /// <summary>Number of native placements attempted across all search bounds.</summary>
    public long Probes { get; init; }

    /// <summary>True only after model validation and compiler design checks.</summary>
    public bool Success => Source is not null && Error is null;
}

/// <summary>Native register planning with optional Z3 cross-checking and a bounded search lifetime.</summary>
public static class RegisterPacker
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false
    };

    /// <summary>Read a strict JSON request. Unknown settings and duplicate properties are errors.</summary>
    public static PackingResult Pack(string json) => Pack(json, PackingMode.Optimal);

    /// <summary>Read an external inventory and run the selected algorithm.</summary>
    public static PackingResult Pack(string json, PackingMode mode)
    {
        try
        {
            return Pack(JsonSerializer.Deserialize<PackingRequest>(json, Options)
                ?? throw new ArgumentException("A packing request is required."), mode);
        }
        catch (Exception e) when (e is JsonException or ArgumentException)
        {
            return new(0, null, e.Message);
        }
    }

    /// <summary>Plan a new block. A timeout, solver failure or invalid layout never returns partial source.</summary>
    public static PackingResult Pack(PackingRequest request) => Pack(request, PackingMode.Optimal);

    /// <summary>Plan a new block with the selected algorithm and validate the emitted source.</summary>
    public static PackingResult Pack(PackingRequest request, PackingMode mode)
    {
        using var stage = RegForgeLog.Stage("pack");
        try
        {
            ArgumentNullException.ThrowIfNull(request);
            var p = request with
            {
                Fields = request.Fields?.ToArray() ?? [],
                Previous = request.Previous?.ToArray(),
                Clocks = request.Clocks?.ToArray() ?? [],
                Reserved = request.Reserved?.ToArray() ?? []
            };
            int capacity = Validate(p);
            if (p.Clocks.Any(c => c.Mhz > int.MaxValue || c.Mhz != Math.Truncate(c.Mhz)))
                throw new ArgumentException("External clocks require positive integer mhz.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var solution = NativeSolver.Solve(p, capacity, mode, timeout.Token);
            string source = Render(p, solution);
            var compiled = RegForgePipeline.RunFromSource(source, targets: EmitTargets.None);
            if (compiled.HasErrors)
                throw new InvalidDataException(string.Join("\n", compiled.Diagnostics.Select(d => $"{d.Code}: {d.Message}")));
            var regs = compiled.Block.Registers;
            if (regs.Count != solution.Count || regs.Sum(r => r.Fields.Count) != p.Fields.Length)
                throw new InvalidDataException("Compiled layout size differs from the proposal.");
            foreach (var (field, word, bit) in solution.Items)
            {
                var reg = regs.Single(r => r.Offset == (ulong)word * compiled.Block.AddrStride);
                var f = reg.Fields.SingleOrDefault(x => x.Name == field.Name);
                if (f is null || f.Lsb != bit || f.Width != field.Width || f.ResetValue != field.Reset ||
                    reg.ClockDomain != field.Clock || !f.Access.ToString().Equals(field.Access, StringComparison.OrdinalIgnoreCase) ||
                    (reg.Hardening == Model.HardeningKind.Shadow) != field.Shadow)
                    throw new InvalidDataException($"Compiler did not preserve {field.Name}.");
            }
            RegForgeLog.Info("pack", $"{mode} layout validated", ("registers", solution.Count), ("fields", p.Fields.Length));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string evidence = PackingAudit.Check(p, compiled.Block, "PACKED", 0, solution.Count, mode != PackingMode.Fast);
            var checks = compiled.Audit!.Checks.Where(c => c.Rule != "AUD102").ToList();
            checks.Add(new("AUD102", true, evidence, clock.Elapsed.TotalMilliseconds));
            var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(source)));
            var audit = new Validation.AuditReport(p.Name, checks.AsReadOnly(),
                new Dictionary<string, string> { ["proposal.rfg"] = digest }.AsReadOnly(), compiled.Audit.Diagnostics);
            return new(solution.Count, source, null) { IsOptimal = mode != PackingMode.Fast, Probes = solution.Probes, Audit = audit };
        }
        catch (OperationCanceledException)
        {
            return new(0, null, "Packing timed out. No minimum established.");
        }
        catch (Win32Exception e)
        {
            return new(0, null, $"Cannot start Z3. Check PATH. {e.Message}");
        }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException)
        {
            return new(0, null, e.Message);
        }
    }

    internal static int Validate(PackingRequest p)
    {
        static bool Id(string? s) => s is not null && Regex.IsMatch(s, @"\A[A-Za-z_][A-Za-z0-9_]*\z");
        if (!Id(p.Name) || p.DataWidth is not (8 or 16 or 32 or 64) || p.Fields.Length == 0)
            throw new ArgumentException("Provide a block identifier, 8/16/32/64 dataWidth and nonempty fields.");
        var reserved = new bool[p.DataWidth];
        foreach (var r in p.Reserved!)
        {
            if (r is null || r.Word < 0 || r.Word > p.LastWord || r.Lsb < 0 || r.Width < 1 || r.Width > p.DataWidth - r.Lsb)
                throw new ArgumentException("Invalid reserved range.");
            if (r.Word == null) Array.Fill(reserved, true, r.Lsb, r.Width);
        }
        int capacity = reserved.Count(b => !b);
        var pins = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bus_clk", "clk", "rst_n" };
        foreach (var c in p.Clocks!)
            if (c is null || !Id(c.Name) || !Id(c.Reset) || !pins.Add(c.Name) || !pins.Add(c.Reset) || !double.IsFinite(c.Mhz) || c.Mhz <= 0)
                throw new ArgumentException("Clocks require distinct pin names and a positive integer mhz.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in p.Fields)
        {
            if (f is null || !Id(f.Name) || !names.Add(f.Name))
                throw new ArgumentException("Fields must have unique identifiers.");
            if (f.Width < 1 || f.Width > capacity || f.Alignment < 1 || f.Alignment > p.DataWidth ||
                (f.Width < 64 && (f.Reset >> f.Width) != 0))
                throw new ArgumentException($"Invalid width, alignment or reset for {f.Name}.");
            if (f.Word < 0 || f.Word > p.LastWord || f.Bit < 0 || f.Bit > p.DataWidth - f.Width || f.Bit % f.Alignment > 0)
                throw new ArgumentException($"Invalid pin for {f.Name}.");
            if (f.Access is not ("ro" or "rw" or "wo" or "w1c" or "w1p") ||
                (f.Clock != null && (!p.Clocks!.Any(c => c.Name == f.Clock) || f.Access is not ("rw" or "ro"))) ||
                (f.Group == null ? f.Rules != null : !Id(f.Group)) || (f.Shadow && (f.Access != "rw" || f.Clock != null)))
                throw new ArgumentException($"Unsupported access, clock, group or shadow policy for {f.Name}.");
        }
        foreach (var g in p.Fields.Where(f => f.Group != null).GroupBy(f => f.Group))
        {
            var rule = g.First().Rules ?? new PackingGroup();
            if (g.Any(f => (f.Rules ?? new PackingGroup()) != rule) ||
                (rule.PreferTogether && rule.Together) ||
                (!rule.Together && (rule.Contiguous || rule.Ordered || rule.Exclusive)))
                throw new ArgumentException($"Inconsistent grouping options for {g.Key}.");
            if (rule.Together && (g.Sum(f => (long)f.Width) > capacity || g.Any(f => f.Policy != g.First().Policy)))
                throw new ArgumentException($"Group {g.Key} exceeds capacity or mixes incompatible policies.");
        }
        foreach (var g in p.Fields.Where(f => f.Word.HasValue).GroupBy(f => f.Word))
            if (g.Any(f => f.Policy != g.First().Policy))
                throw new ArgumentException($"Word {g.Key} mixes incompatible policies.");
        if (p.Preserve && p.Previous is not { Length: > 0 })
            throw new ArgumentException("Preservation requires a nonempty baseline.");
        var priorNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in p.Previous ?? [])
        {
            if (entry == null || !priorNames.Add(entry.Name) ||
                !p.Fields.Any(f => f.Name == entry.Name) || entry.Word < 0 || entry.Word > p.LastWord ||
                entry.Bit < 0 || entry.Width < 1 || entry.Width > p.DataWidth - entry.Bit)
                throw new ArgumentException("Invalid or duplicate prior position.");
        }
        foreach (var word in (p.Previous ?? []).Where(x => x.Word != null).GroupBy(x => x.Word))
        {
            ulong mask = 0;
            foreach (var entry in word)
            {
                ulong next = LayoutSolver.Mask(entry.Bit, entry.Width);
                if ((mask & next) != 0) throw new ArgumentException("Overlapping prior positions.");
                mask |= next;
            }
        }
        return capacity;
    }

    private static string Render(PackingRequest p, LayoutSolver.Layout layout)
    {
        var s = new StringBuilder();
        s.AppendLine($"@regblock(name = \"{p.Name}\", data_width = {p.DataWidth}, addr_width = 32, auto_health = false)");
        s.AppendLine($"block {p.Name} {{");
        foreach (var c in p.Clocks!)
            s.AppendLine($"    @clock_domain(name = \"{c.Name}\", reset = \"{c.Reset}\", freq_mhz = {(int)c.Mhz}.0)");
        foreach (var row in layout.Items.GroupBy(x => x.Word).OrderBy(g => g.Key))
        {
            var policy = row.First().Field;
            string clock = policy.Clock == null ? "" : $", domain = \"{policy.Clock}\", cdc = \"mcp_handshake\"";
            string protection = policy.Shadow ? ", hardening = \"shadow\"" : "";
            s.AppendLine($"    @reg(offset = {row.Key * (p.DataWidth / 8L)}{clock}{protection})");
            s.AppendLine($"    reg PACKED_{row.Key} {{");
            foreach (var (f, _, b) in row.OrderBy(x => x.Bit))
            {
                string hw = f.Access switch { "ro" => ", hw = w", "w1c" => ", hw = set", _ => "" };
                s.AppendLine($"        field {f.Name} [{b + f.Width - 1}:{b}] : {f.Access} = 0x{f.Reset:X}{hw}");
            }
            s.AppendLine("    }");
        }
        return s.AppendLine("}").ToString();
    }
}
