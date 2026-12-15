namespace RegForge.Core.Model;

public enum BusProtocol
{
    Direct,
    Axi4Lite,
    Axi4Full,
    Apb4,
    Risc,
    Wishbone,
    TileLinkUl
}

public enum RegisterKind
{
    Standard,
    FifoTx,
    FifoRx,
    FifoBi,
    MemWindow,
    Counter
}

public enum Endianness
{
    Little,
    Big
}

public enum BitOrder
{
    Lsb0,
    Msb0
}

public enum ResetStyle
{
    AsyncLow,
    SyncLow,
    AsyncHigh,
    SyncHigh
}

public enum VendorTarget
{
    Generic,
    Xilinx,
    Actel,
    Rtg4,
    Rtax,
    Lattice,
    Gowin
}

public enum FieldAccess
{
    Rw,
    Ro,
    Wo,
    W1c,
    W1s,
    W0c,
    W0s,
    W1t,
    Rc,
    Rs,
    Wrc,
    Wrs,
    W1p,
    Wo1,
    RoConst
}

public enum HwAccess
{
    Read,
    Write,
    ReadWrite,
    Set,
    Clear,
    None
}

public enum HardeningKind
{
    None,
    ParityEven,
    ParityOdd,
    SecdedHsiao,
    SecdedHamming,
    Tmr,
    Shadow
}

public enum BitPackingMode
{
    None,
    PackedViews,
    Bitfields
}

public enum WriteMaskMode
{
    ByteStrobe,
    UpperHalf
}

public enum ScrubMode
{
    None,
    Auto,
    Periodic
}

public enum LockMode
{
    Sticky,
    AutoRelockAfterWrite,
    LockUntilReset
}

public enum CdcKind
{
    None,
    SyncFf,
    TogglePulse,
    Gray,
    McpHandshake,
    Mailbox
}

public enum DiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public readonly record struct SourceSpan(string File, int Line, int Column);

public sealed record Diagnostic(
    DiagnosticSeverity Severity,
    string Code,
    string Message,
    SourceSpan? Span = null)
{
    public override string ToString()
    {
        var loc = Span is { } s ? $"{s.File}:{s.Line}:{s.Column}: " : "";
        return $"{loc}{Severity.ToString().ToLowerInvariant()} [{Code}]: {Message}";
    }
}

public sealed class ClockDomainDef
{
    public string Name { get; set; } = "";
    public string ResetName { get; set; } = "";
    public double FreqMhz { get; set; } = 100.0;
    public string Description { get; set; } = "";
    public SourceSpan? Span { get; set; }
}

public sealed class EnumEntry
{
    public string Name { get; set; } = "";
    public ulong Value { get; set; }
    public string Description { get; set; } = "";
}

public sealed class EnumDef
{
    public string Name { get; set; } = "";
    public int Width { get; set; }
    public string Description { get; set; } = "";
    public List<EnumEntry> Entries { get; } = [];
    public SourceSpan? Span { get; set; }
}

public sealed class BannerConfig
{
    public string? Copyright { get; set; }
    public string? License { get; set; }
    public string? Author { get; set; }
    public string? Classification { get; set; }
    public string? Header { get; set; }
    public string? Footer { get; set; }
    /// <summary>Per-target or per-extension header overrides (keys: rtl, tb, formal, cpp, c, py, cs, constraints, docs, sv, hpp, html, etc.).</summary>
    public Dictionary<string, string> TargetHeaders { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Per-target or per-extension footer overrides.</summary>
    public Dictionary<string, string> TargetFooters { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool HasAnyContent =>
        !string.IsNullOrWhiteSpace(Copyright) ||
        !string.IsNullOrWhiteSpace(License) ||
        !string.IsNullOrWhiteSpace(Author) ||
        !string.IsNullOrWhiteSpace(Classification) ||
        !string.IsNullOrWhiteSpace(Header) ||
        !string.IsNullOrWhiteSpace(Footer) ||
        TargetHeaders.Count > 0 ||
        TargetFooters.Count > 0;
}

public sealed class LockDef
{
    public string Name { get; set; } = "";
    public ulong Offset { get; set; }
    public ulong? RegNum { get; set; }
    public bool HasExplicitOffset { get; set; }
    public List<ulong> Keys { get; } = [];
    /// <summary>Key comparison width in bits (8 for byte-sequence locks like 3-byte WDT unlock, or 0/DataWidth for full word).</summary>
    public int KeyWidth { get; set; }
    public LockMode Mode { get; set; } = LockMode.Sticky;
    /// <summary>Max cycles allowed to complete the unlock key sequence once step 1 begins (0 = unlimited).</summary>
    public ulong SeqTimeoutCycles { get; set; }
    /// <summary>Max cycles the lock stays unlocked before auto-relocking if unused (0 = unlimited).</summary>
    public ulong TimeoutCycles { get; set; }
    public string Description { get; set; } = "";
    public SourceSpan? Span { get; set; }
}

public sealed class FieldDef
{
    public string Name { get; set; } = "";
    /// <summary>Physical LSB bit index in Verilog (always 0-based LSB0 after normalization).</summary>
    public int Lsb { get; set; }
    /// <summary>Physical MSB bit index in Verilog (always >= Lsb).</summary>
    public int Msb { get; set; }
    /// <summary>Declared bit indices as written by the author (in block BitOrder).</summary>
    public int DeclaredHigh { get; set; }
    public int DeclaredLow { get; set; }
    public int Width => Msb - Lsb + 1;
    public ulong Mask => Width >= 64 ? ulong.MaxValue : ((1UL << Width) - 1UL) << Lsb;
    public ulong RawMask => Width >= 64 ? ulong.MaxValue : (1UL << Width) - 1UL;
    public FieldAccess Access { get; set; } = FieldAccess.Rw;
    public HwAccess HwAccess { get; set; } = HwAccess.Read;
    /// <summary>Field-local reset, or null for an unknown interchange reset.
    /// Native fields default to zero. Assign ResetValue to resolve an unknown.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ulong? ResetOrUnknown { get; internal set; } = 0;

    /// <summary>Numeric reset. Inspect ResetOrUnknown before consuming imported data.</summary>
    /// <exception cref="InvalidOperationException">No numeric reset was supplied.</exception>
    public ulong ResetValue
    {
        get => ResetOrUnknown ?? throw new InvalidOperationException($"Unknown reset on field {Name}.");
        set => ResetOrUnknown = value;
    }
    /// <summary>Optional unsigned hexadecimal reset on a logical field before word expansion.</summary>
    public string? WideResetHex { get; set; }
    public string? EnumType { get; set; }
    public string Description { get; set; } = "";
    public string? Units { get; set; }
    public double? Scale { get; set; }
    public double? PhysOffset { get; set; }
    public double? PhysMin { get; set; }
    public double? PhysMax { get; set; }
    public bool IsSigned { get; set; }
    /// <summary>Optional piecewise-linear calibration curve [(raw, phys), ...] sorted by raw value for non-linear sensors (NTC/RTD/RF detectors).</summary>
    public List<(ulong Raw, double Phys)> CalibrationLut { get; } = [];
    public ulong? MinValue { get; set; }
    public ulong? MaxValue { get; set; }
    public string? Format { get; set; }
    public bool SwStrobe { get; set; }
    public bool SwPrecedence { get; set; } = true;
    public SourceSpan? Span { get; set; }

    // Shared canonical representation for ABI comparison and CRC input. Round-trip
    // formatting prevents locale-dependent hashes and loss of small calibration changes.
    internal string CalibrationDescription()
    {
        string points = string.Join(",", CalibrationLut.OrderBy(p => p.Raw)
            .Select(p => FormattableString.Invariant($"{p.Raw}:{p.Phys:R}")));
        return FormattableString.Invariant($"scale={Scale:R} offset={PhysOffset ?? 0:R} units='{Units}' signed={IsSigned} min={PhysMin:R} max={PhysMax:R} raw={MinValue}..{MaxValue} lut=[{points}]");
    }

    public bool HasPhysicalConversion => Scale.HasValue || (PhysMin.HasValue && PhysMax.HasValue) || CalibrationLut.Count >= 2;

    public string UnitSuffix
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Units)) return "phys";
            var sb = new System.Text.StringBuilder();
            foreach (char c in Units.Trim())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (c is '/' or '-' or ' ') { if (sb.Length > 0 && sb[^1] != '_') sb.Append('_'); }
            }
            string s = sb.ToString().Trim('_');
            if (s.Length == 0 || char.IsDigit(s[0])) return "phys";
            return s;
        }
    }

    public bool IsSwWritable => Access is not (FieldAccess.Ro or FieldAccess.Rc or FieldAccess.Rs or FieldAccess.RoConst);
    public bool IsSwReadable => Access is not (FieldAccess.Wo or FieldAccess.W1p);
    public bool NeedsStorage => Access is not FieldAccess.RoConst && !(Access == FieldAccess.Ro && HwAccess == HwAccess.Write);
}

/// <summary>Physical word predicate evaluated before accepting a register operation.</summary>
public sealed record AccessCondition(string Source, ulong Offset, ulong Mask, ulong Expected, bool Invert);

/// <summary>Bound selector and regular bank. Offsets and stride are byte addresses.</summary>
public sealed record IndexedAccess(string Source, ulong Offset, ulong Mask, int Shift,
    ulong Start, ulong Stride, int Count);

public sealed class RegisterDef
{
    public string Name { get; set; } = "";
    public ulong Offset { get; set; }
    public ulong? RegNum { get; set; }
    public int Width { get; set; } = 32;
    public string Description { get; set; } = "";
    public HardeningKind Hardening { get; set; } = HardeningKind.None;
    public bool Scrub { get; set; }
    public ScrubMode ScrubMode { get; set; } = ScrubMode.None;
    public int ScrubPeriod { get; set; }
    public WriteMaskMode WriteMask { get; set; } = WriteMaskMode.ByteStrobe;
    public string? LockName { get; set; }
    /// <summary>Optional local field expression controlling software reads.</summary>
    public string? ReadWhen { get; set; }
    /// <summary>Optional local field expression controlling software writes.</summary>
    public string? WriteWhen { get; set; }
    /// <summary>Read condition bound during elaboration.</summary>
    public AccessCondition? ReadCondition { get; internal set; }
    /// <summary>Write condition bound during elaboration.</summary>
    public AccessCondition? WriteCondition { get; internal set; }
    /// <summary>Bank exposed through this additional data address.</summary>
    public string? IndexedBank { get; set; }
    /// <summary>Local REGISTER.FIELD selector for an indexed address.</summary>
    public string? IndexBy { get; set; }
    /// <summary>Verified selector and member layout, set during elaboration.</summary>
    public IndexedAccess? Indirect { get; internal set; }
    public string? ClockDomain { get; set; }
    public CdcKind CdcKind { get; set; } = CdcKind.None;
    public int CdcStages { get; set; } = 2;
    public string? MailboxGroup { get; set; }
    public bool MailboxCommit { get; set; }
    public bool IsAutoGenerated { get; set; }
    public bool IsLockRegister { get; set; }
    public bool IsExternal { get; set; }
    public bool IsIrqRegister { get; set; }
    public RegisterKind Kind { get; set; } = RegisterKind.Standard;
    /// <summary>Number of word locations for a burst-accessible MemWindow register (1 for scalar registers).</summary>
    public int MemDepth { get; set; } = 1;
    /// <summary>For Counter registers: true = saturate at max/0, false = wrap modulo 2^W.</summary>
    public bool Saturate { get; set; }
    /// <summary>Optional alias target register name (shares storage without duplicating flip-flops).</summary>
    public string? AliasOf { get; set; }
    /// <summary>Logical wide-register group name when auto-split from a >data_width register (e.g. 128-bit AES key).</summary>
    public string? WideGroup { get; set; }
    public int WideWordIndex { get; set; }
    public int WideTotalBits { get; set; }
    /// <summary>Ordered write transaction. Active storage only changes on the final beat.</summary>
    public string? CommitGroup { get; set; }
    /// <summary>Ordered read transaction. Capture all live members on the first beat.</summary>
    public string? SnapshotGroup { get; set; }
    public string? BankName { get; set; }
    public int? BankIndex { get; set; }
    public List<FieldDef> Fields { get; } = [];
    public SourceSpan? Span { get; set; }

    /// <summary>Physical mask of fields with unspecified reset values. Excludes padding.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ulong UnknownResetMask => Fields.Where(f => !f.ResetOrUnknown.HasValue)
        .Aggregate(0UL, (mask, f) => mask | f.Mask);

    /// <summary>Combined physical reset. Throws when a field has an unknown reset.</summary>
    public ulong ResetValue
    {
        get
        {
            ulong acc = 0;
            foreach (var f in Fields)
            {
                acc |= (f.ResetValue & f.RawMask) << f.Lsb;
            }
            return acc;
        }
    }

    public bool HasSwWritableFields => Fields.Any(f => f.IsSwWritable);
    public bool HasSwReadableFields => Fields.Any(f => f.IsSwReadable);
    public bool HasStorageFields => Fields.Any(f => f.NeedsStorage);
    public bool UsesCdc => !string.IsNullOrEmpty(ClockDomain) && CdcKind != CdcKind.None;
}

public sealed class InvariantDef
{
    public string Name { get; set; } = "";
    public string Expression { get; set; } = "";
    public string Description { get; set; } = "";
    public SourceSpan? Span { get; set; }
}

public sealed class RegisterGroupDef
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<RegisterDef> Registers { get; } = [];
    public SourceSpan? Span { get; set; }
}

public sealed class UartDebugConfig
{
    public bool Enabled { get; set; }
    public ulong ClockHz { get; set; } = 50_000_000;
    public int BaudRate { get; set; } = 115_200;
    public int TimeoutMs { get; set; } = 25;
    public int ClksPerBit => Math.Max(4, (int)(ClockHz / (ulong)Math.Max(1, BaudRate)));
    public int TimeoutCycles => Math.Max(64, (int)Math.Min(int.MaxValue, (ClockHz / 1000UL) * (ulong)Math.Max(1, TimeoutMs)));
}

public sealed class RegisterBlock
{
    // RTL emitters and their audit read the same finalized leaf data. Only the HDL prefix
    // changes. Keep all shared children immutable and preserve the canonical ABI fingerprint.
    internal RegisterBlock RtlView(string prefix)
    {
        var view = (RegisterBlock)MemberwiseClone();
        view.Name = prefix;
        return view;
    }

    /// <summary>Native packing evidence for this compilation.</summary>
    public Packing.PackingSession Packing { get; set; } = new();
    public string Name { get; set; } = "regblock";
    public string Version { get; set; } = "1.0.0";
    public string Description { get; set; } = "";
    public int AddrWidth { get; set; } = 12;
    public int DataWidth { get; set; } = 32;
    /// <summary>Number of byte lanes / write-strobe bits required to hold DataWidth (ceil(DataWidth / 8)).</summary>
    public int ByteWidth => Math.Max(1, (DataWidth + 7) / 8);
    /// <summary>Address byte stride between consecutive register numbers (defaults to power-of-2 aligned >= ByteWidth, or explicit override).</summary>
    public ulong AddrStride => ExplicitAddrStride ?? NextPow2((ulong)ByteWidth);
    public ulong? ExplicitAddrStride { get; set; }
    public BannerConfig Banner { get; } = new();
    public List<BusProtocol> Buses { get; } = [BusProtocol.Direct, BusProtocol.Axi4Lite];
    public Endianness Endian { get; set; } = Endianness.Little;
    public Endianness BusEndian { get; set; } = Endianness.Little;
    public BitOrder BitOrder { get; set; } = BitOrder.Lsb0;
    public VendorTarget Vendor { get; set; } = VendorTarget.Generic;
    public ResetStyle Reset { get; set; } = ResetStyle.AsyncLow;
    public BitPackingMode BitPacking { get; set; } = BitPackingMode.PackedViews;
    public int DefaultScrubPeriod { get; set; }
    public ulong BusClockHz { get; set; } = 50_000_000;
    public bool CdcBridge { get; set; }
    public int CdcBridgeStages { get; set; } = 2;
    public int CdcBridgeTimeoutW { get; set; } = 10;
    public bool SpiSlaveEnabled { get; set; }
    public bool ExtChipAdapterEnabled { get; set; }
    public int ExtChipClkDiv { get; set; } = 4;
    public bool AutoHealth { get; set; } = true;
    public ulong? HealthBaseOffset { get; set; }
    public UartDebugConfig UartDebug { get; set; } = new();
    public Dictionary<string, ulong> Constants { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ulong> Params { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, RegisterGroupDef> Groups { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Imports { get; } = [];
    // Keep transitive source provenance out of the user ABI and software model hashes.
    internal List<(string Owner, string Dependency)> ImportEdges { get; } = [];
    public List<InvariantDef> Invariants { get; } = [];
    public List<ClockDomainDef> ClockDomains { get; } = [];
    public List<EnumDef> Enums { get; } = [];
    public List<LockDef> Locks { get; } = [];
    public List<RegisterDef> Registers { get; } = [];
    public uint SchemaHash { get; set; }
    public SourceSpan? Span { get; set; }

    public bool NeedsByteSwap => Endian != BusEndian && ByteWidth > 1;
    public bool HasAnyParity => Registers.Any(r => r.Hardening is HardeningKind.ParityEven or HardeningKind.ParityOdd);
    public bool HasAnySecded => Registers.Any(r => r.Hardening is HardeningKind.SecdedHsiao or HardeningKind.SecdedHamming);
    public bool HasAnyTmr => Registers.Any(r => r.Hardening == HardeningKind.Tmr);
    public bool HasAnyShadow => Registers.Any(r => r.Hardening == HardeningKind.Shadow);
    public bool HasAnyLocks => Locks.Count > 0;
    public bool HasAnyCdc => Registers.Any(r => r.UsesCdc);
    public bool HasAnyExternal => Registers.Any(r => r.IsExternal);
    public bool HasAnyIrq => Registers.Any(r => r.IsIrqRegister);
    public bool HasAnyScrubbable => HasAnySecded || HasAnyTmr;

    public EnumDef? FindEnum(string name) =>
        Enums.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public LockDef? FindLock(string name) =>
        Locks.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public ClockDomainDef? FindDomain(string name) =>
        ClockDomains.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static ulong NextPow2(ulong v)
    {
        if (v <= 1) return 1;
        v--;
        v |= v >> 1;
        v |= v >> 2;
        v |= v >> 4;
        v |= v >> 8;
        v |= v >> 16;
        return v + 1;
    }
}
