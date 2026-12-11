namespace RegForge.Core.Model;

public enum BusProtocol
{
    Direct,
    Axi4Lite,
    Apb4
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

public sealed class LockDef
{
    public string Name { get; set; } = "";
    public ulong Offset { get; set; }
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
    public ulong ResetValue { get; set; }
    public string? EnumType { get; set; }
    public string Description { get; set; } = "";
    public string? Units { get; set; }
    public double? Scale { get; set; }
    public bool SwStrobe { get; set; }
    public bool SwPrecedence { get; set; } = true;
    public SourceSpan? Span { get; set; }

    public bool IsSwWritable => Access is not (FieldAccess.Ro or FieldAccess.Rc or FieldAccess.Rs or FieldAccess.RoConst);
    public bool IsSwReadable => Access is not (FieldAccess.Wo or FieldAccess.W1p);
    public bool NeedsStorage => Access is not FieldAccess.RoConst && !(Access == FieldAccess.Ro && HwAccess == HwAccess.Write);
}

public sealed class RegisterDef
{
    public string Name { get; set; } = "";
    public ulong Offset { get; set; }
    public int Width { get; set; } = 32;
    public string Description { get; set; } = "";
    public HardeningKind Hardening { get; set; } = HardeningKind.None;
    public bool Scrub { get; set; }
    public ScrubMode ScrubMode { get; set; } = ScrubMode.None;
    public int ScrubPeriod { get; set; }
    public WriteMaskMode WriteMask { get; set; } = WriteMaskMode.ByteStrobe;
    public string? LockName { get; set; }
    public string? ClockDomain { get; set; }
    public CdcKind CdcKind { get; set; } = CdcKind.None;
    public int CdcStages { get; set; } = 2;
    public string? MailboxGroup { get; set; }
    public bool MailboxCommit { get; set; }
    public bool IsAutoGenerated { get; set; }
    public bool IsLockRegister { get; set; }
    public bool IsExternal { get; set; }
    public bool IsIrqRegister { get; set; }
    public string? BankName { get; set; }
    public int? BankIndex { get; set; }
    public List<FieldDef> Fields { get; } = [];
    public SourceSpan? Span { get; set; }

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
    public string Name { get; set; } = "regblock";
    public string Version { get; set; } = "1.0.0";
    public string Description { get; set; } = "";
    public int AddrWidth { get; set; } = 12;
    public int DataWidth { get; set; } = 32;
    public int ByteWidth => DataWidth / 8;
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
    public bool AutoHealth { get; set; } = true;
    public ulong? HealthBaseOffset { get; set; }
    public UartDebugConfig UartDebug { get; set; } = new();
    public Dictionary<string, ulong> Constants { get; } = new(StringComparer.OrdinalIgnoreCase);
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
}
