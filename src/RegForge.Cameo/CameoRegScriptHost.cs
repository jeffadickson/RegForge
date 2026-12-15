using System.Globalization;
using System.Text;
using Cameo;
using Cameo.Runtime;
using Cameo.Runtime.Interop;
using Cameo.Runtime.Vm;
using RegForge.Core;
using RegForge.Core.Model;

namespace RegForge.Cameo;

/// <summary>
/// Options controlling hermetic Cameo 1.0 script evaluation for RegForge register generation.
/// </summary>
public sealed record CameoRegScriptOptions(
    long MaxSteps = 2_000_000,
    int MaxScriptBytes = 2 * 1024 * 1024,
    bool TypeCheck = true,
    string FileName = "design.cameo",
    IReadOnlyDictionary<string, ulong>? ParamOverrides = null, Core.Packing.PackingSession? Packing = null);

/// <summary>
/// Resolves physical quantities passed from Cameo 1.0 scripts using SharpUnits' ISO 80000
/// <c>in_unit</c> dimensional conversion (failing closed on dimensional mismatches such as
/// passing <c>50MHz</c> where a time in <c>s</c> is required!).
/// </summary>
internal static class CameoUnitResolver
{
    public static double Resolve(LuaState state, Value raw, string expectedSiUnit, string label)
    {
        if (raw.TryToDouble(out double num))
        {
            if (!double.IsFinite(num))
                throw new ArgumentException($"{label}: numeric value must be finite.");
            return num;
        }

        if (raw.Kind == ValueKind.Userdata && raw.O is IUserdata ud &&
            string.Equals(ud.TypeName, "SharpUnits.Quantity", StringComparison.Ordinal))
        {
            Value inUnitFn = state.Index(raw, Value.FromText("in_unit"), null);
            if (inUnitFn.IsNil)
                throw new ArgumentException($"{label}: SharpUnits.Quantity missing in_unit method.");

            Value[] converted;
            try
            {
                converted = state.Call(inUnitFn, [raw, Value.FromText(expectedSiUnit)]);
            }
            catch (LuaException ex)
            {
                throw new ArgumentException($"Dimensional mismatch on {label}: expected '{expectedSiUnit}' ({ex.Message}).");
            }

            if (converted.Length == 0)
                throw new ArgumentException($"{label}: SharpUnits in_unit returned no value.");

            Value scalar = state.Index(converted[0], Value.FromText("value"), null);
            if (scalar.TryToDouble(out double d) && double.IsFinite(d))
                return d;
            throw new ArgumentException($"{label}: converted SharpUnits.Quantity value is not finite.");
        }

        throw new ArgumentException($"{label}: expected number or SharpUnits.Quantity convertible to '{expectedSiUnit}'.");
    }

    public static double ResolveOptional(LuaState state, Value raw, string expectedSiUnit, string label, double defaultValue) =>
        raw.IsNil ? defaultValue : Resolve(state, raw, expectedSiUnit, label);
}

/// <summary>
/// Hermetic Cameo 1.0 scripting host for RegForge.
/// Executes statically type-checked Cameo 1.0 scripts with <c>Cameo.Units</c> (<c>SharpUnits</c>),
/// <c>FilePolicy.DenyAll</c>, deterministic step budgets, and a typed <c>rf.*</c> host builder
/// emitting canonical <see cref="RegisterBlock"/> IR directly into the RegForge pipeline.
/// </summary>
public static class CameoRegScriptHost
{
    /// <summary>
    /// Heuristically detects whether a file or source payload is a Cameo 1.0 script
    /// (calling <c>rf.block(...)</c> / using Cameo 1.0 syntax) rather than declarative <c>.rfg</c>.
    /// </summary>
    public static bool IsCameoScript(string filePath, string source)
    {
        if (source.Contains("rf.block(", StringComparison.Ordinal))
            return true;
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext != ".cameo") return false;
        string trimmed = source.TrimStart();
        return !trimmed.StartsWith("@regblock", StringComparison.Ordinal) &&
               !trimmed.StartsWith("block ", StringComparison.Ordinal);
    }

    /// <summary>
    /// Evaluates a Cameo 1.0 register script hermetically and returns the constructed
    /// <see cref="RegisterBlock"/> IR and any compile/runtime/unit diagnostics.
    /// </summary>
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics, string Stdout) Evaluate(
        string scriptSource,
        CameoRegScriptOptions? options = null)
    {
        var opts = options ?? new CameoRegScriptOptions();
        var diags = new List<Diagnostic>();
        var emptyBlock = new RegisterBlock { Name = Path.GetFileNameWithoutExtension(opts.FileName) };

        if (string.IsNullOrWhiteSpace(scriptSource))
        {
            diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_EMPTY", "Cameo register script is empty."));
            return (emptyBlock, diags, "");
        }
        if (Encoding.UTF8.GetByteCount(scriptSource) > opts.MaxScriptBytes)
        {
            diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_SIZE", $"Cameo script exceeds {opts.MaxScriptBytes} bytes."));
            return (emptyBlock, diags, "");
        }
        if (opts.MaxSteps <= 0)
        {
            diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_STEPS", "MaxSteps must be strictly positive."));
            return (emptyBlock, diags, "");
        }

        using var stdoutWriter = new StringWriter(CultureInfo.InvariantCulture);
        using var engine = CameoEngine.CreateHermetic(maxSteps: opts.MaxSteps, typeCheck: opts.TypeCheck);
        engine.State.Stdout = stdoutWriter;

        var builder = new RegForgeScriptBuilder(engine.State, diags, opts.ParamOverrides);
        if (opts.Packing != null) builder.Block.Packing = opts.Packing;
        engine.Expose("rf", builder);

        if (opts.ParamOverrides is not null)
        {
            foreach (var (k, v) in opts.ParamOverrides.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                engine.DefineValue(k, (long)v);
        }

        var run = engine.TryRunString(scriptSource, opts.FileName);
        string stdout = stdoutWriter.ToString();

        switch (run.Value)
        {
            case RunCompleted:
                break;
            case CompileFailed cf:
                foreach (var d in cf.Diagnostics)
                    diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_COMPILE", d.ToString()));
                return (builder.Block, diags, stdout);
            case RuntimeFailed rf:
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_RUNTIME", rf.Message));
                return (builder.Block, diags, stdout);
            case RunAborted ra:
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_ABORT", $"Cameo script aborted: {ra.Reason}."));
                return (builder.Block, diags, stdout);
            case RunExited re when re.Code != 0:
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_EXIT", $"Cameo script exited with code {re.Code}."));
                return (builder.Block, diags, stdout);
        }

        builder.FinalizeBlock();
        return (builder.Block, diags, stdout);
    }

    /// <summary>
    /// End-to-end helper: loads a Cameo 1.0 script (or any format supported by RegForge),
    /// evaluates it hermetically into <see cref="RegisterBlock"/>, and runs the full RegForge pipeline.
    /// </summary>
    public static PipelineResult RunFromFile(
        string inputPath,
        EmitTargets targets = EmitTargets.All,
        BitPackingMode? bitPackingOverride = null,
        Action<BannerConfig>? configureBanner = null,
        Dictionary<string, ulong>? paramOverrides = null,
        long maxSteps = 2_000_000, Core.Packing.PackingSession? packing = null)
    {
        // Spreadsheet containers are binary. Dispatch before the script detector reads text.
        if (Path.GetExtension(inputPath).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return RegForgePipeline.RunFromFile(inputPath, targets, bitPackingOverride, configureBanner, paramOverrides, packing);
        string src = File.ReadAllText(inputPath);
        if (!IsCameoScript(inputPath, src))
            return RegForgePipeline.RunFromFile(inputPath, targets, bitPackingOverride, configureBanner, paramOverrides, packing);

        var (block, diags, _) = Evaluate(src, new CameoRegScriptOptions(
            MaxSteps: maxSteps,
            FileName: inputPath,
            ParamOverrides: paramOverrides, Packing: packing));
        if (bitPackingOverride is { } bp) block.BitPacking = bp;
        configureBanner?.Invoke(block.Banner);
        return RegForgePipeline.ElaborateAndGenerate(block, diags, targets);
    }
}

/// <summary>
/// Typed .NET host builder exposed to Cameo 1.0 scripts as the global <c>rf</c> object.
/// Only <see cref="ExposeAttribute"/> methods are callable from scripts and registered
/// automatically with Cameo's static type checker.
/// </summary>
public sealed partial class RegForgeScriptBuilder
{
    private readonly LuaState _state;
    private readonly List<Diagnostic> _diags;
    private readonly IReadOnlyDictionary<string, ulong>? _paramOverrides;
    private ulong _autoOffset;
    private RegisterDef? _activeReg;
    private int _nextAutoBit;
    private EnumDef? _activeEnum;
    private string? _activeMailboxName;
    private string _activeMailboxDomain = "";
    private int _activeMailboxStages = 2;
    private readonly List<RegisterDef> _activeMailboxMembers = [];
    private RegisterGroupDef? _activeGroup;
    private ulong _groupAutoOffset;

    public RegisterBlock Block { get; } = new();

    // Read the same live frame as Cameo's [CallerSpan] interop injection.
    // The VM supplies a one-based line only. Column 1 anchors the whole line.
    private RegForge.Core.Model.SourceSpan? CallerOrigin() =>
        _state.GetCallerLocation(1) is { Line: > 0 } site && !string.IsNullOrWhiteSpace(site.File)
            ? new RegForge.Core.Model.SourceSpan(site.File, site.Line, 1)
            : null;

    internal RegForgeScriptBuilder(
        LuaState state,
        List<Diagnostic> diags,
        IReadOnlyDictionary<string, ulong>? paramOverrides)
    {
        _state = state;
        _diags = diags;
        _paramOverrides = paramOverrides;
    }

    /// <summary>Read an integer parameter with optional CLI -P override support.</summary>
    [Expose("param")]
    public long Param(string name, long defaultValue)
    {
        if (_paramOverrides is not null && _paramOverrides.TryGetValue(name, out ulong ov))
        {
            Block.Params[name] = ov;
            return (long)ov;
        }
        ulong def = defaultValue < 0 ? 0UL : (ulong)defaultValue;
        Block.Params[name] = def;
        return defaultValue;
    }

    /// <summary>Read a boolean parameter with optional CLI -P override support.</summary>
    [Expose("param_bool")]
    public bool ParamBool(string name, bool defaultValue)
    {
        if (_paramOverrides is not null && _paramOverrides.TryGetValue(name, out ulong ov))
        {
            Block.Params[name] = ov;
            return ov != 0;
        }
        Block.Params[name] = defaultValue ? 1UL : 0UL;
        return defaultValue;
    }

    /// <summary>Configure the top-level register block. <c>clk</c> accepts SharpUnits Hz/MHz/GHz or raw Hz.</summary>
    [Expose("block")]
    public void ConfigureBlock(
        string name,
        string version = "1.0.0",
        int addrWidth = 12,
        int dataWidth = 32,
        Value clk = default,
        string buses = "direct, axi4_lite",
        string endian = "little",
        string bitOrder = "lsb0",
        string bitPacking = "packed_views",
        string vendor = "GENERIC",
        string reset = "async_low",
        bool autoHealth = true,
        string desc = "")
    {
        Block.Name = name.Trim();
        Block.Span = CallerOrigin();
        Block.Version = version;
        Block.AddrWidth = addrWidth;
        Block.DataWidth = dataWidth;
        Block.AutoHealth = autoHealth;
        Block.Description = desc;

        double hz = CameoUnitResolver.ResolveOptional(_state, clk, "Hz", "rf.block clk", 50_000_000.0);
        Block.BusClockHz = (ulong)Math.Max(1.0, Math.Round(hz));

        Block.Buses.Clear();
        foreach (var part in buses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            Block.Buses.Add(ParseBus(part));
        if (Block.Buses.Count == 0) Block.Buses.Add(BusProtocol.Direct);

        Block.Endian = endian.Equals("big", StringComparison.OrdinalIgnoreCase) ? Endianness.Big : Endianness.Little;
        Block.BusEndian = Block.Endian;
        Block.BitOrder = bitOrder.Equals("msb0", StringComparison.OrdinalIgnoreCase) ? BitOrder.Msb0 : BitOrder.Lsb0;
        Block.BitPacking = bitPacking.ToLowerInvariant() switch
        {
            "none" => BitPackingMode.None,
            "bitfields" => BitPackingMode.Bitfields,
            _ => BitPackingMode.PackedViews
        };
        Block.Vendor = vendor.ToUpperInvariant() switch
        {
            "XILINX" or "AMD" => VendorTarget.Xilinx,
            "ACTEL" or "MICROCHIP" => VendorTarget.Actel,
            "RTG4" => VendorTarget.Rtg4,
            "RTAX" => VendorTarget.Rtax,
            "LATTICE" => VendorTarget.Lattice,
            "GOWIN" => VendorTarget.Gowin,
            _ => VendorTarget.Generic
        };
        Block.Reset = reset.ToLowerInvariant() switch
        {
            "sync_low" => ResetStyle.SyncLow,
            "async_high" => ResetStyle.AsyncHigh,
            "sync_high" => ResetStyle.SyncHigh,
            _ => ResetStyle.AsyncLow
        };
    }

    [Expose("banner")]
    public void Banner(
        string copyright = "",
        string license = "",
        string author = "",
        string classification = "",
        string header = "",
        string footer = "")
    {
        if (!string.IsNullOrEmpty(copyright)) Block.Banner.Copyright = copyright;
        if (!string.IsNullOrEmpty(license)) Block.Banner.License = license;
        if (!string.IsNullOrEmpty(author)) Block.Banner.Author = author;
        if (!string.IsNullOrEmpty(classification)) Block.Banner.Classification = classification;
        if (!string.IsNullOrEmpty(header)) Block.Banner.Header = header;
        if (!string.IsNullOrEmpty(footer)) Block.Banner.Footer = footer;
    }

    [Expose("uart_debug")]
    public void UartDebug(Value clk = default, int baud = 115_200, Value timeout = default)
    {
        Block.UartDebug.Enabled = true;
        double hz = CameoUnitResolver.ResolveOptional(_state, clk, "Hz", "rf.uart_debug clk", Block.BusClockHz);
        double timeoutSec = CameoUnitResolver.ResolveOptional(_state, timeout, "s", "rf.uart_debug timeout", 0.025);
        Block.UartDebug.ClockHz = (ulong)Math.Max(1.0, Math.Round(hz));
        Block.UartDebug.BaudRate = baud;
        Block.UartDebug.TimeoutMs = Math.Max(1, (int)Math.Round(timeoutSec * 1000.0));
    }

    [Expose("spi_slave")]
    public void SpiSlave(bool enable = true) => Block.SpiSlaveEnabled = enable;

    [Expose("ext_chip")]
    public void ExtChip(bool enable = true, int clkDiv = 4)
    {
        Block.ExtChipAdapterEnabled = enable;
        Block.ExtChipClkDiv = Math.Max(1, clkDiv);
    }

    [Expose("cdc_bridge")]
    public void CdcBridge(bool enable = true, int stages = 2, int timeoutW = 10)
    {
        Block.CdcBridge = enable;
        Block.CdcBridgeStages = Math.Max(2, stages);
        Block.CdcBridgeTimeoutW = Math.Max(4, timeoutW);
    }

    /// <summary>Declare an independent clock domain. <c>freq</c> accepts SharpUnits Hz/MHz/GHz.</summary>
    [Expose("clock_domain")]
    public void ClockDomain(string name, Value freq, string resetName = "", string desc = "")
    {
        double hz = CameoUnitResolver.Resolve(_state, freq, "Hz", $"rf.clock_domain '{name}' freq");
        Block.ClockDomains.Add(new ClockDomainDef
        {
            Name = name,
            ResetName = string.IsNullOrEmpty(resetName) ? $"{name}_rst_n" : resetName,
            FreqMhz = hz / 1_000_000.0,
            Description = desc
        });
    }

    [Expose("enum_def")]
    public void BeginEnum(string name, int width, string desc = "")
    {
        _activeEnum = new EnumDef { Name = name, Width = width, Description = desc };
        Block.Enums.Add(_activeEnum);
    }

    [Expose("enum_entry")]
    public void EnumEntry(string name, long value, string desc = "")
    {
        if (_activeEnum is null)
        {
            _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_ENUM", "rf.enum_entry() called outside rf.enum_def()..rf.end_enum()."));
            return;
        }
        _activeEnum.Entries.Add(new EnumEntry { Name = name, Value = (ulong)Math.Max(0, value), Description = desc });
    }

    [Expose("end_enum")]
    public void EndEnum() => _activeEnum = null;

    /// <summary>
    /// Declare a timed sequence safety lock using ASCII key bytes (e.g. <c>"ARM"</c>) and
    /// ISO 80000 <c>SharpUnits</c> time timeouts (e.g. <c>10ms</c>, <c>60s</c>).
    /// </summary>
    [Expose("lock")]
    public void AddLock(
        string name,
        long offset = -1,
        string keyAscii = "",
        string mode = "auto_relock_after_write",
        Value seqTimeout = default,
        Value unlockTimeout = default,
        string desc = "")
    {
        if (_pack != null) PackError("Close rf.pack before adding registers.");
        ulong resolvedOff = offset >= 0 ? (ulong)offset : _autoOffset;
        double seqSec = CameoUnitResolver.ResolveOptional(_state, seqTimeout, "s", $"rf.lock '{name}' seq_timeout", 0.0);
        double unlSec = CameoUnitResolver.ResolveOptional(_state, unlockTimeout, "s", $"rf.lock '{name}' unlock_timeout", 0.0);

        var lk = new LockDef
        {
            Name = name,
            Span = CallerOrigin(),
            Offset = resolvedOff,
            KeyWidth = !string.IsNullOrEmpty(keyAscii) ? 8 : 0,
            SeqTimeoutCycles = seqSec > 0 ? (ulong)Math.Max(1.0, Math.Round(Block.BusClockHz * seqSec)) : 0,
            TimeoutCycles = unlSec > 0 ? (ulong)Math.Max(1.0, Math.Round(Block.BusClockHz * unlSec)) : 0,
            Mode = ParseLockMode(mode),
            Description = string.IsNullOrEmpty(desc) ? $"Lock controller {name}" : desc
        };
        foreach (char ch in keyAscii) lk.Keys.Add((byte)ch);
        Block.Locks.Add(lk);
        _autoOffset = Math.Max(_autoOffset, resolvedOff + Block.AddrStride);
    }

    [Expose("group")]
    public void BeginGroup(string name, string desc = "")
    {
        if (_activeReg is not null) EndReg();
        _activeGroup = new RegisterGroupDef { Name = name, Description = desc };
        _groupAutoOffset = 0;
        Block.Groups[name] = _activeGroup;
    }

    [Expose("end_group")]
    public void EndGroup()
    {
        if (_activeReg is not null) EndReg();
        _activeGroup = null;
    }

    /// <summary>
    /// Instantiate a reusable register group as a strided register array
    /// (<c>{prefix}{i}_{reg}</c> when count &gt; 1, or <c>{prefix}_{reg}</c> when count == 1).
    /// </summary>
    [Expose("instantiate")]
    public void InstantiateGroup(string groupName, string prefix, int count = 1, long baseOffset = -1, long stride = 0)
    {
        if (_activeReg is not null) EndReg();
        if (!Block.Groups.TryGetValue(groupName, out var grp))
        {
            _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_GROUP", $"Unknown register group '{groupName}' in rf.instantiate()."));
            return;
        }
        ulong resolvedBase = baseOffset >= 0 ? (ulong)baseOffset : _autoOffset;
        ulong naturalSize = grp.Registers.Count == 0
            ? Block.AddrStride
            : grp.Registers.Max(r => r.Offset + Block.AddrStride);
        ulong resolvedStride = stride > 0 ? (ulong)stride : naturalSize;
        int n = Math.Max(1, count);
        bool isArray = n > 1;
        for (int i = 0; i < n; i++)
        {
            ulong instBase = resolvedBase + (ulong)i * resolvedStride;
            foreach (var tmpl in grp.Registers)
            {
                string instName = isArray ? $"{prefix}{i}_{tmpl.Name}" : $"{prefix}_{tmpl.Name}";
                var clone = new RegisterDef
                {
                    Name = instName,
                    Span = tmpl.Span,
                    Offset = instBase + tmpl.Offset,
                    Width = tmpl.Width,
                    Description = isArray ? $"{tmpl.Description} ({prefix}[{i}])".Trim() : $"{tmpl.Description} ({prefix})".Trim(),
                    Hardening = tmpl.Hardening,
                    Scrub = tmpl.Scrub,
                    ScrubMode = tmpl.ScrubMode,
                    ScrubPeriod = tmpl.ScrubPeriod,
                    WriteMask = tmpl.WriteMask,
                    LockName = tmpl.LockName,
                    ClockDomain = tmpl.ClockDomain,
                    CdcKind = tmpl.CdcKind,
                    CdcStages = tmpl.CdcStages,
                    Kind = tmpl.Kind,
                    Saturate = tmpl.Saturate,
                    MemDepth = tmpl.MemDepth,
                    IsIrqRegister = tmpl.IsIrqRegister,
                    IsExternal = tmpl.IsExternal,
                    IndexedBank = tmpl.IndexedBank,
                    IndexBy = tmpl.IndexBy,
                    ReadWhen = tmpl.ReadWhen,
                    WriteWhen = tmpl.WriteWhen,
                    BankName = prefix,
                    BankIndex = isArray ? i : null
                };
                foreach (var f in tmpl.Fields)
                {
                    clone.Fields.Add(new FieldDef
                    {
                        Name = f.Name, Lsb = f.Lsb, Msb = f.Msb, DeclaredLow = f.DeclaredLow, DeclaredHigh = f.DeclaredHigh,
                        Access = f.Access, HwAccess = f.HwAccess, ResetValue = f.ResetValue, EnumType = f.EnumType,
                        Description = f.Description, Units = f.Units, Scale = f.Scale, PhysOffset = f.PhysOffset,
                        PhysMin = f.PhysMin, PhysMax = f.PhysMax, IsSigned = f.IsSigned,
                        MinValue = f.MinValue, MaxValue = f.MaxValue, Format = f.Format,
                        SwStrobe = f.SwStrobe, SwPrecedence = f.SwPrecedence
                    });
                }
                Block.Registers.Add(clone);
                _autoOffset = Math.Max(_autoOffset, clone.Offset + Block.AddrStride);
            }
        }
    }

    [Expose("mailbox")]
    public void BeginMailbox(string name, string domain, int cdcStages = 2)
    {
        _activeMailboxName = name;
        _activeMailboxDomain = domain;
        _activeMailboxStages = cdcStages;
        _activeMailboxMembers.Clear();
    }

    [Expose("end_mailbox")]
    public void EndMailbox()
    {
        if (_activeMailboxMembers.Count > 0 && !_activeMailboxMembers.Any(r => r.MailboxCommit))
            _activeMailboxMembers[^1].MailboxCommit = true;
        _activeMailboxName = null;
        _activeMailboxMembers.Clear();
    }

    [Expose("reg")]
    public void BeginReg(
        string name,
        long offset = -1,
        int width = 0,
        string hardening = "none",
        string scrubMode = "none",
        int scrubPeriod = 0,
        string writeMask = "byte_strobe",
        string lockName = "",
        string domain = "",
        string cdc = "none",
        int cdcStages = 2,
        string kind = "standard",
        bool saturate = false,
        string aliasOf = "",
        bool irq = false,
        bool external = false,
        bool mailboxCommit = false,
        string desc = "")
    {
        if (_activeReg is not null) EndReg();

        if (_pack != null) PackError("Close rf.pack before adding registers.");
        ulong resolvedOff = offset >= 0 ? (ulong)offset : (_activeGroup is not null ? _groupAutoOffset : _autoOffset);
        if (width is < 0 or > WideRegisters.MaximumBits)
            _diags.Add(new(DiagnosticSeverity.Error, "RF_WIDE", "Register width out of range."));
        int regW = width > 0 ? width : Block.DataWidth;
        var scMode = ParseScrubMode(scrubMode);
        if (scrubPeriod > 0 && scMode == ScrubMode.None) scMode = ScrubMode.Periodic;

        var r = new RegisterDef
        {
            Name = name,
            Span = CallerOrigin(),
            Offset = resolvedOff,
            Width = regW,
            Hardening = ParseHardening(hardening),
            ScrubMode = scMode,
            Scrub = scMode != ScrubMode.None,
            ScrubPeriod = scrubPeriod,
            WriteMask = writeMask.Equals("upper_half", StringComparison.OrdinalIgnoreCase) ? WriteMaskMode.UpperHalf : WriteMaskMode.ByteStrobe,
            LockName = string.IsNullOrEmpty(lockName) ? null : lockName,
            ClockDomain = !string.IsNullOrEmpty(domain) ? domain : (_activeMailboxName is not null ? _activeMailboxDomain : null),
            CdcKind = _activeMailboxName is not null ? CdcKind.Mailbox : ParseCdc(cdc),
            CdcStages = _activeMailboxName is not null ? _activeMailboxStages : cdcStages,
            MailboxGroup = _activeMailboxName,
            MailboxCommit = mailboxCommit,
            Kind = ParseKind(kind),
            Saturate = saturate,
            AliasOf = string.IsNullOrEmpty(aliasOf) ? null : aliasOf,
            IsIrqRegister = irq,
            IsExternal = external,
            Description = desc
        };
        if (!string.IsNullOrEmpty(r.ClockDomain) && r.CdcKind == CdcKind.None)
            r.CdcKind = CdcKind.McpHandshake;

        _activeReg = r;
        _nextAutoBit = 0;
    }

    /// <summary>Bind the open register to the selected member of an instantiated bank.</summary>
    [Expose("indexed")]
    public void Indexed(string bank, string selector)
    {
        var register = _activeReg ?? throw new InvalidOperationException("Open a register before rf.indexed.");
        if (register.IndexedBank != null) throw new InvalidDataException("Duplicate indexed bank binding.");
        register.IndexedBank = bank;
        register.IndexBy = selector;
    }

    /// <summary>Set local field predicates on the open register. Empty arguments allow that direction.</summary>
    [Expose("guard")]
    public void Guard(string readWhen, string writeWhen)
    {
        var register = _activeReg ?? throw new InvalidOperationException("Open a register before rf.guard.");
        if (register.ReadWhen != null || register.WriteWhen != null || readWhen.Length + writeWhen.Length == 0)
            throw new InvalidDataException("Expected a single nonempty access policy.");
        register.ReadWhen = string.IsNullOrEmpty(readWhen) ? null : readWhen;
        register.WriteWhen = string.IsNullOrEmpty(writeWhen) ? null : writeWhen;
    }

    [Expose("field")]
    public void AddField(
        string name,
        int msb = -1,
        int lsb = -1,
        string access = "rw",
        long reset = 0,
        string hw = "",
        string enumType = "",
        long minVal = -1,
        long maxVal = -1,
        double scale = 0.0,
        string units = "",
        string format = "",
        bool strobe = false,
        string desc = "")
    {
        if (_activeReg is null)
        {
            _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_FIELD", $"rf.field('{name}') called outside rf.reg()..rf.end_reg()."));
            return;
        }
        int fLsb, fMsb;
        if (msb < 0)
        {
            fLsb = _nextAutoBit;
            fMsb = _nextAutoBit;
        }
        else if (lsb < 0)
        {
            fLsb = fMsb = msb;
        }
        else
        {
            fMsb = Math.Max(msb, lsb);
            fLsb = Math.Min(msb, lsb);
        }

        var acc = ParseFieldAccess(access);
        var hwAcc = string.IsNullOrEmpty(hw)
            ? acc switch { FieldAccess.Ro => HwAccess.Write, FieldAccess.RoConst => HwAccess.None, FieldAccess.W1c or FieldAccess.W0c => HwAccess.Set, _ => HwAccess.Read }
            : ParseHwAccess(hw);

        var fld = new FieldDef
        {
            Name = name,
            Msb = fMsb,
            Lsb = fLsb,
            DeclaredHigh = fMsb,
            DeclaredLow = fLsb,
            Access = acc,
            HwAccess = hwAcc,
            ResetValue = (ulong)Math.Max(0, reset),
            EnumType = string.IsNullOrEmpty(enumType) ? null : enumType,
            MinValue = minVal >= 0 && maxVal >= 0 ? (ulong)minVal : null,
            MaxValue = minVal >= 0 && maxVal >= 0 ? (ulong)maxVal : null,
            Scale = scale != 0.0 ? scale : null,
            Units = string.IsNullOrEmpty(units) ? null : units,
            Format = string.IsNullOrEmpty(format) ? null : format,
            SwStrobe = strobe,
            Description = desc
        };
        _activeReg.Fields.Add(fld);
        _nextAutoBit = Math.Max(_nextAutoBit, fMsb + 1);
    }

    /// <summary>
    /// Declare a physical-unit-calibrated field (e.g., unipolar/bipolar DAC or ADC) where
    /// <c>physMin</c>/<c>physMax</c> accept native <c>SharpUnits</c> quantities (e.g., <c>0.0V</c>, <c>3.3V</c>)
    /// or raw doubles, generating clamped unit-suffixed APIs (<c>write_*_V</c> / <c>read_*_V</c>) across C++20, C99, Python &amp; C#!
    /// </summary>
    [Expose("field_phys")]
    public void AddPhysicalField(
        string name,
        int msb,
        int lsb,
        string access,
        long reset,
        Value physMin,
        Value physMax,
        string units,
        bool isSigned = false,
        string hw = "",
        string desc = "")
    {
        if (_activeReg is null)
        {
            _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_FIELD", $"rf.field_phys('{name}') called outside rf.reg()..rf.end_reg()."));
            return;
        }
        double pMin = CameoUnitResolver.Resolve(_state, physMin, units, $"rf.field_phys '{name}' phys_min");
        double pMax = CameoUnitResolver.Resolve(_state, physMax, units, $"rf.field_phys '{name}' phys_max");
        int fMsb = Math.Max(msb, lsb);
        int fLsb = Math.Min(msb, lsb);
        var acc = ParseFieldAccess(access);
        var hwAcc = string.IsNullOrEmpty(hw)
            ? acc switch { FieldAccess.Ro => HwAccess.Write, FieldAccess.RoConst => HwAccess.None, _ => HwAccess.Read }
            : ParseHwAccess(hw);
        _activeReg.Fields.Add(new FieldDef
        {
            Name = name,
            Msb = fMsb,
            Lsb = fLsb,
            DeclaredHigh = fMsb,
            DeclaredLow = fLsb,
            Access = acc,
            HwAccess = hwAcc,
            ResetValue = (ulong)Math.Max(0, reset),
            PhysMin = pMin,
            PhysMax = pMax,
            IsSigned = isSigned,
            Units = units,
            Description = desc
        });
        _nextAutoBit = Math.Max(_nextAutoBit, fMsb + 1);
    }

    /// <summary>
    /// Declare a non-linear sensor/actuator field with a piecewise-linear calibration LUT
    /// (<c>pointsCsv</c> formatted as <c>"0:-40.0, 1024:0.0, 2048:25.0, 4095:125.0"</c>).
    /// </summary>
    [Expose("field_lut")]
    public void AddLutField(
        string name,
        int msb,
        int lsb,
        string access,
        long reset,
        string pointsCsv,
        string units,
        string hw = "",
        string desc = "")
    {
        if (_activeReg is null)
        {
            _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF_CAMEO_FIELD", $"rf.field_lut('{name}') called outside rf.reg()..rf.end_reg()."));
            return;
        }
        int fMsb = Math.Max(msb, lsb);
        int fLsb = Math.Min(msb, lsb);
        var acc = ParseFieldAccess(access);
        var hwAcc = string.IsNullOrEmpty(hw)
            ? acc switch { FieldAccess.Ro => HwAccess.Write, FieldAccess.RoConst => HwAccess.None, _ => HwAccess.Read }
            : ParseHwAccess(hw);
        var fld = new FieldDef
        {
            Name = name,
            Msb = fMsb,
            Lsb = fLsb,
            DeclaredHigh = fMsb,
            DeclaredLow = fLsb,
            Access = acc,
            HwAccess = hwAcc,
            ResetValue = (ulong)Math.Max(0, reset),
            Units = units,
            Description = desc
        };
        foreach (var pair in pointsCsv.Split(',', StringSplitOptions.TrimEntries))
        {
            var kv = pair.Split(':', StringSplitOptions.TrimEntries);
            if (kv.Length == 2 &&
                ulong.TryParse(kv[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong rPt) &&
                double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double pPt))
            {
                fld.CalibrationLut.Add((rPt, pPt));
            }
            else
            {
                _diags.Add(new Diagnostic(DiagnosticSeverity.Error, "DRC068",
                    $"Field '{name}' has an invalid calibration point '{pair}'. Expected raw:physical."));
            }
        }
        _activeReg.Fields.Add(fld);
        _nextAutoBit = Math.Max(_nextAutoBit, fMsb + 1);
    }

    /// <summary>Stage the active register until the final write of this group.</summary>
    [Expose("commit_group")]
    public void CommitGroup(string name)
    {
        if (_activeReg == null || _activeReg.CommitGroup != null || _activeGroup != null)
            throw new InvalidDataException("Call commit_group once inside a top-level register.");
        _activeReg.CommitGroup = name;
    }

    /// <summary>Sample the active register on the first read of this group.</summary>
    [Expose("snapshot_group")]
    public void SnapshotGroup(string name)
    {
        if (_activeReg == null || _activeReg.SnapshotGroup != null || _activeGroup != null)
            throw new InvalidDataException("Call snapshot_group once inside a top-level register.");
        _activeReg.SnapshotGroup = name;
    }

    /// <summary>Set the preceding wide field's unsigned hexadecimal reset without passing through a host integer.</summary>
    [Expose("wide_reset")]
    public void WideReset(string value)
    {
        if (_activeReg == null || _activeReg.Width <= Block.DataWidth || _activeReg.Fields.Count == 0 ||
            _activeReg.Fields[^1].WideResetHex != null || _activeReg.Fields[^1].ResetValue != 0)
            throw new InvalidDataException("Call wide_reset once after a wide field with the default reset.");
        _activeReg.Fields[^1].WideResetHex = value;
    }

    [Expose("end_reg")]
    public void EndReg()
    {
        if (_activeReg is null) return;
        var r = _activeReg;
        _activeReg = null;

        if (r.Width > Block.DataWidth)
        {
            if (_activeGroup != null || _activeMailboxName != null)
                _diags.Add(new(DiagnosticSeverity.Error, "RF_WIDE", "Use wide words directly in a block."));
            else foreach (var part in WideRegisters.Split(Block, r, _diags))
            {
                Block.Registers.Add(part);
                _autoOffset = Math.Max(_autoOffset, part.Offset + Block.AddrStride);
            }
            return;
        }

        if (_activeGroup is not null)
        {
            _activeGroup.Registers.Add(r);
            _groupAutoOffset = Math.Max(_groupAutoOffset, r.Offset + Block.AddrStride);
            return;
        }

        Block.Registers.Add(r);
        if (_activeMailboxName is not null) _activeMailboxMembers.Add(r);
        _autoOffset = Math.Max(_autoOffset, r.Offset + Block.AddrStride);
    }

    [Expose("mem_window")]
    public void MemWindow(string name, long offset = -1, int depth = 16, string desc = "")
    {
        if (_activeReg is not null) EndReg();
        ulong mOff = offset >= 0 ? (ulong)offset : _autoOffset;
        var mw = new RegisterDef
        {
            Name = name,
            Span = CallerOrigin(),
            Offset = mOff,
            Width = Block.DataWidth,
            Kind = RegisterKind.MemWindow,
            MemDepth = Math.Max(1, depth),
            Description = string.IsNullOrEmpty(desc) ? $"Burst-accessible {depth}-word memory window" : desc
        };
        mw.Fields.Add(new FieldDef
        {
            Name = "DATA",
            Lsb = 0,
            Msb = Block.DataWidth - 1,
            DeclaredLow = 0,
            DeclaredHigh = Block.DataWidth - 1,
            Access = FieldAccess.Rw,
            HwAccess = HwAccess.ReadWrite
        });
        Block.Registers.Add(mw);
        _autoOffset = Math.Max(_autoOffset, mOff + (ulong)mw.MemDepth * Block.AddrStride);
    }

    [Expose("align")]
    public long Align(long alignment)
    {
        if (alignment > 0)
        {
            ulong a = (ulong)alignment;
            if (_autoOffset % a != 0) _autoOffset = ((_autoOffset + a - 1) / a) * a;
        }
        return (long)_autoOffset;
    }

    [Expose("reserve")]
    public long Reserve(long bytes)
    {
        if (bytes > 0) _autoOffset += (ulong)bytes;
        return (long)_autoOffset;
    }

    [Expose("current_offset")]
    public long CurrentOffset() => (long)_autoOffset;

    [Expose("invariant")]
    public void AddInvariant(string name, string expression, string desc = "")
    {
        Block.Invariants.Add(new InvariantDef
        {
            Name = name,
            Expression = expression,
            Description = string.IsNullOrEmpty(desc) ? name : desc
        });
    }

    internal void FinalizeBlock()
    {
        if (_pack != null) PackError("Missing rf.end_pack().");
        if (_activeReg is not null) EndReg();
        if (_activeMailboxName is not null) EndMailbox();
    }

    private static BusProtocol ParseBus(string s) => s.ToLowerInvariant() switch
    {
        "direct" => BusProtocol.Direct,
        "axi4_lite" or "axi" => BusProtocol.Axi4Lite,
        "axi4_full" or "axi4" => BusProtocol.Axi4Full,
        "apb4" or "apb" => BusProtocol.Apb4,
        "risc" or "obi" => BusProtocol.Risc,
        "wishbone" or "wb" => BusProtocol.Wishbone,
        "tlul" or "tilelink" => BusProtocol.TileLinkUl,
        _ => BusProtocol.Direct
    };

    private static HardeningKind ParseHardening(string s) => s.ToLowerInvariant() switch
    {
        "parity" or "parity_even" => HardeningKind.ParityEven,
        "parity_odd" => HardeningKind.ParityOdd,
        "secded" or "ecc" or "hsiao" => HardeningKind.SecdedHsiao,
        "tmr" => HardeningKind.Tmr,
        "shadow" or "shadowed" => HardeningKind.Shadow,
        _ => HardeningKind.None
    };

    private static ScrubMode ParseScrubMode(string s) => s.ToLowerInvariant() switch
    {
        "auto" or "immediate" => ScrubMode.Auto,
        "periodic" => ScrubMode.Periodic,
        _ => ScrubMode.None
    };

    private static LockMode ParseLockMode(string s) => s.ToLowerInvariant() switch
    {
        "sticky" => LockMode.Sticky,
        "lock_until_reset" or "regwen" => LockMode.LockUntilReset,
        _ => LockMode.AutoRelockAfterWrite
    };

    private static CdcKind ParseCdc(string s) => s.ToLowerInvariant() switch
    {
        "sync_ff" => CdcKind.SyncFf,
        "toggle_pulse" => CdcKind.TogglePulse,
        "gray" => CdcKind.Gray,
        "mcp_handshake" or "mcp" => CdcKind.McpHandshake,
        "mailbox" => CdcKind.Mailbox,
        _ => CdcKind.None
    };

    private static RegisterKind ParseKind(string s) => s.ToLowerInvariant() switch
    {
        "fifo_tx" => RegisterKind.FifoTx,
        "fifo_rx" => RegisterKind.FifoRx,
        "fifo_bi" or "fifo" => RegisterKind.FifoBi,
        "mem_window" or "mem" => RegisterKind.MemWindow,
        "counter" or "cnt" => RegisterKind.Counter,
        _ => RegisterKind.Standard
    };

    private static FieldAccess ParseFieldAccess(string s) => s.ToLowerInvariant() switch
    {
        "ro" => FieldAccess.Ro,
        "wo" => FieldAccess.Wo,
        "w1c" => FieldAccess.W1c,
        "w1s" => FieldAccess.W1s,
        "w0c" => FieldAccess.W0c,
        "w0s" => FieldAccess.W0s,
        "w1t" => FieldAccess.W1t,
        "rc" => FieldAccess.Rc,
        "rs" => FieldAccess.Rs,
        "wrc" => FieldAccess.Wrc,
        "wrs" => FieldAccess.Wrs,
        "w1p" => FieldAccess.W1p,
        "wo1" => FieldAccess.Wo1,
        "ro_const" => FieldAccess.RoConst,
        _ => FieldAccess.Rw
    };

    private static HwAccess ParseHwAccess(string s) => s.ToLowerInvariant() switch
    {
        "w" or "write" => HwAccess.Write,
        "rw" => HwAccess.ReadWrite,
        "set" => HwAccess.Set,
        "clear" or "clr" => HwAccess.Clear,
        "none" => HwAccess.None,
        _ => HwAccess.Read
    };
}
