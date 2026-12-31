using System.Globalization;
using System.Text;
using RegForge.Core.Importers;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>
/// Bidirectional translators between RegForge Cameo-Reg (.rfg) and the Top 3 open-source
/// FPGA/ASIC register creation utilities:
///   1. PeakRDL / SystemRDL 2.0 (.rdl)
///   2. hdl-registers (.toml)
///   3. OpenTitan reggen (.hjson)
/// </summary>
public static class UtilityTranslators
{
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) Import(string format, string source, string fileName = "<input>") =>
        format.ToLowerInvariant() switch
        {
            "rdl" or "systemrdl" or "peakrdl" => SpecImporters.ParseSystemRdl(source, fileName),
            "toml" or "hdl-registers" or "hdl_registers" => ParseHdlRegistersToml(source, Path.GetFileNameWithoutExtension(fileName), fileName),
            "hjson" or "opentitan" or "reggen" => ParseOpenTitanHjson(source, fileName),
            "rfg" or "cameo" => Dsl.CameoRegParser.Parse(source, fileName),
            "yaml" or "yml" => SpecImporters.ParseYaml(source, fileName),
            "json" => SpecImporters.ParseJson(source, fileName),
            _ => throw new ArgumentException($"Unsupported source format '{format}'. Supported: peakrdl (rdl), hdl-registers (toml), opentitan (hjson), cameo (rfg), yaml, json.")
        };

    public static string Export(string format, RegisterBlock block) =>
        format.ToLowerInvariant() switch
        {
            "rfg" or "cameo" => EmitCameoReg(block),
            "rdl" or "systemrdl" or "peakrdl" => EmitSystemRdl(block),
            "toml" or "hdl-registers" or "hdl_registers" => EmitHdlRegistersToml(block),
            "hjson" or "opentitan" or "reggen" => EmitOpenTitanHjson(block),
            _ => throw new ArgumentException($"Unsupported target format '{format}'. Supported: cameo (rfg), peakrdl (rdl), hdl-registers (toml), opentitan (hjson).")
        };

    // =========================================================================
    // 1. hdl-registers (.toml) Importer
    // =========================================================================
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseHdlRegistersToml(
        string toml, string defaultName = "hdl_regs_block", string file = "<toml>") =>
        ParseHdlRegistersToml(toml, defaultName, file, null);

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseHdlRegistersToml(
        string toml, string defaultName, string file, ExchangeMap? map)
    {
        var diags = new List<Diagnostic>();
        var block = map?.Block ?? new RegisterBlock();
        block.Name = SanitizeIdent(defaultName);
        block.DataWidth = 32;
        block.AddrWidth = 12;
        block.AutoHealth = false;
        var defaults = new Dictionary<FieldDef, (string Value, SourceSpan Span)>();

        // A per-import cache keeps concurrent module loads independent.
        var regModes = new Dictionary<RegisterDef, FieldAccess>();
        FieldAccess InferAccessFromReg(RegisterDef r) => regModes.GetValueOrDefault(r, FieldAccess.Rw);
        var regsByName = new Dictionary<string, RegisterDef>(StringComparer.OrdinalIgnoreCase);
        var regOrder = new List<RegisterDef>();
        var fieldCursor = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        string curRegName = "";
        string curFieldName = "";
        bool inElement = false;
        FieldDef? curField = null;
        EnumDef? curEnum = null;
        ulong nextOffset = 0;

        int lineNumber = 0;
        foreach (string rawLine in toml.ReplaceLineEndings("\n").Split('\n'))
        {
            var span = new SourceSpan(file, ++lineNumber, rawLine.Length - rawLine.TrimStart().Length + 1);
            string line = StripTomlComment(rawLine).Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                string sec = line[1..^1].Trim();
                var parts = sec.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                inElement = false;
                curField = null;
                curEnum = null;

                if (parts.Length == 1)
                {
                    curRegName = parts[0];
                    curFieldName = "";
                    if (!regsByName.TryGetValue(curRegName, out var r))
                    {
                        r = new RegisterDef { Name = curRegName.ToUpperInvariant(), Offset = nextOffset, Width = 32, Span = span };
                        regsByName[curRegName] = r;
                        regOrder.Add(r);
                        fieldCursor[curRegName] = 0;
                        nextOffset += 4;
                    }
                }
                else if (parts.Length == 2)
                {
                    curRegName = parts[0];
                    curFieldName = parts[1];
                    if (!regsByName.TryGetValue(curRegName, out var r))
                    {
                        r = new RegisterDef { Name = curRegName.ToUpperInvariant(), Offset = nextOffset, Width = 32, Span = span };
                        regsByName[curRegName] = r;
                        regOrder.Add(r);
                        fieldCursor[curRegName] = 0;
                        nextOffset += 4;
                    }
                    int lsb = fieldCursor[curRegName];
                    curField = new FieldDef
                    {
                        Name = curFieldName.ToUpperInvariant(), Span = span,
                        Lsb = lsb,
                        Msb = lsb,
                        DeclaredLow = lsb,
                        DeclaredHigh = lsb,
                        Access = InferAccessFromReg(r),
                        HwAccess = InferHwFromAccess(InferAccessFromReg(r))
                    };
                    r.Fields.Add(curField);
                    fieldCursor[curRegName] = lsb + 1;
                }
                else if (parts.Length == 3 && parts[2].Equals("element", StringComparison.OrdinalIgnoreCase))
                {
                    curRegName = parts[0];
                    curFieldName = parts[1];
                    inElement = true;
                    if (!regsByName.TryGetValue(curRegName, out var r))
                        throw new InvalidDataException($"Missing TOML register for [{sec}] at {span}.");
                    curField = r.Fields.LastOrDefault(f => f.Name.Equals(curFieldName, StringComparison.OrdinalIgnoreCase));
                    if (curField is not null)
                    {
                        string eName = $"{ToPascal(r.Name)}{ToPascal(curField.Name)}Enum";
                        curEnum = block.FindEnum(eName);
                        if (curEnum is null)
                        {
                            curEnum = new EnumDef { Name = eName, Width = curField.Width, Span = span };
                            block.Enums.Add(curEnum);
                        }
                        curField.EnumType = eName;
                        if (map != null) map.PropertyLocations[(r.Name + "." + curField.Name, "enum")] = span;
                    }
                    else throw new InvalidDataException($"Missing TOML field for [{sec}] at {span}.");
                }
                else throw new InvalidDataException($"Unsupported TOML section [{sec}] at {span}.");
                continue;
            }

            int eq = line.IndexOf('=');
            if (eq < 1) throw new InvalidDataException($"Expected TOML key and value at {span}.");
            string key = line[..eq].Trim();
            string val = line[(eq + 1)..].Trim();

            if (inElement && curEnum is not null && curField is not null)
            {
                ulong idx = (ulong)curEnum.Entries.Count;
                curEnum.Entries.Add(new EnumEntry { Name = key.ToUpperInvariant(), Value = idx, Description = Unquote(val) });
                int needed = Math.Max(1, (int)Math.Ceiling(Math.Log2(curEnum.Entries.Count)));
                curEnum.Width = needed;
                int delta = needed - curField.Width;
                if (delta > 0)
                {
                    curField.Msb += delta;
                    curField.DeclaredHigh = curField.Msb;
                    fieldCursor[curRegName] += delta;
                }
                continue;
            }

            if (curField is not null && regsByName.TryGetValue(curRegName, out var ownerReg))
            {
                if (map != null)
                    LegacyOrigins.Record(map, ownerReg.Name + "." + curField.Name, key, val, span, key.ToLowerInvariant() switch
                    {
                        "type" when Unquote(val) is "bit" or "bit_vector" or "enumeration" => "type",
                        "width" => "mask",
                        "default_value" => "reset",
                        "description" => "description",
                        _ => null
                    });
                switch (key.ToLowerInvariant())
                {
                    case "type":
                        break;
                    case "width":
                        int w = (int)ParseNum(val);
                        int diff = w - curField.Width;
                        curField.Msb = curField.Lsb + w - 1;
                        curField.DeclaredHigh = curField.Msb;
                        fieldCursor[curRegName] += diff;
                        break;
                    case "default_value":
                        string dv = Unquote(val);
                        if (dv.Length > 0 && dv.All(c => c is '0' or '1' or '_'))
                            curField.ResetValue = Convert.ToUInt64(dv.Replace("_", ""), 2);
                        else
                            defaults[curField] = (dv, span);
                        break;
                    case "description":
                        curField.Description = Unquote(val);
                        break;
                }
            }
            else if (!string.IsNullOrEmpty(curRegName) && regsByName.TryGetValue(curRegName, out var reg))
            {
                if (map != null)
                    LegacyOrigins.Record(map, reg.Name, key, val, span,
                        key.ToLowerInvariant() is "mode" or "description" ? key.ToLowerInvariant() : null);
                switch (key.ToLowerInvariant())
                {
                    case "mode":
                        FieldAccess? mode = Unquote(val).ToLowerInvariant() switch
                        {
                            "r" => FieldAccess.Ro,
                            "w" => FieldAccess.Wo,
                            "wpulse" => FieldAccess.W1p,
                            "r_w" => FieldAccess.Rw,
                            _ => null
                        };
                        if (mode is not FieldAccess acc)
                        {
                            diags.Add(new(DiagnosticSeverity.Error, "RF212", $"Unsupported hdl-registers mode {val} on {curRegName}.", span));
                            return (new RegisterBlock(), diags);
                        }
                        reg.Description = string.IsNullOrEmpty(reg.Description) ? $"Mode: {Unquote(val)}" : reg.Description;
                        foreach (var f in reg.Fields) { f.Access = acc; f.HwAccess = InferHwFromAccess(acc); }
                        regModes[reg] = acc;
                        break;
                    case "description":
                        reg.Description = Unquote(val);
                        break;
                }
            }
            else if (map != null) LegacyOrigins.Record(map, block.Name, key, val, span, null);
        }

        // Named defaults precede the element table in hdl-registers. Never
        // silently reinterpret an unresolved spelling as a numeric zero.
        foreach (var (field, (value, span)) in defaults)
        {
            if (field.EnumType != null && block.FindEnum(field.EnumType)?.Entries.FirstOrDefault(
                entry => entry.Name.Equals(value, StringComparison.OrdinalIgnoreCase)) is { } entry)
                field.ResetValue = entry.Value;
            else if (ulong.TryParse(value.Replace("_", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                field.ResetValue = number;
            else if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) || value.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
                field.ResetValue = ParseNum(value);
            else diags.Add(new(DiagnosticSeverity.Error, "TR102", $"Unknown TOML default {value}.", span));
        }

        // Fill default 32-bit field for fieldless hdl-registers entries
        foreach (var r in regOrder)
        {
            if (r.Fields.Count == 0)
            {
                var acc = InferAccessFromReg(r);
                r.Fields.Add(new FieldDef
                {
                    Name = "VALUE",
                    Lsb = 0,
                    Msb = 31,
                    DeclaredLow = 0,
                    DeclaredHigh = 31,
                    Access = acc,
                    HwAccess = InferHwFromAccess(acc),
                    Description = r.Description
                });
            }
            if (map != null && map.PropertyLocations.TryGetValue((r.Name, "mode"), out var mode))
                foreach (var field in r.Fields)
                {
                    string path = r.Name + "." + field.Name;
                    map.PropertyLocations[(path, "sw")] = mode;
                    map.PropertyLocations[(path, "hw")] = mode;
                }
            block.Registers.Add(r);
        }
        return (block, diags);
    }
    private static HwAccess InferHwFromAccess(FieldAccess a) => a switch
    {
        FieldAccess.Ro => HwAccess.Write,
        FieldAccess.W1p => HwAccess.Read,
        FieldAccess.W1c or FieldAccess.W0c => HwAccess.Set,
        _ => HwAccess.Read
    };

    // =========================================================================
    // 2. OpenTitan reggen (.hjson) Importer
    // =========================================================================
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseOpenTitanHjson(string hjson, string file = "<hjson>") =>
        ParseOpenTitanHjson(hjson, file, null);

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseOpenTitanHjson(string hjson, string file, ExchangeMap? map)
    {
        var block = map?.Block ?? new RegisterBlock();
        block.AutoHealth = false;
        SourceSpan at = new(file, 1, 1);
        try
        {
            // Resolve members within their owning object. A nested extension can
            // contain name, fields or access keys without becoming a declaration.
            var root = new HjsonOrigins.Cursor(hjson, file, lightweight: true).Read();
            void Track(HjsonOrigins.Node node, string path, Func<string, string?> classify)
            {
                if (map == null) return;
                foreach (var (key, child) in node.Members)
                {
                    string? property = classify(key);
                    LegacyOrigins.Record(map, path, key, property == null ? hjson[child.Raw].Trim() : "",
                        child.Key!.Value, property);
                }
            }

            string? Scalar(HjsonOrigins.Node node, string key)
            {
                if (node.Get(key) is not { } value) return null;
                at = value.Key!.Value;
                return value.Scalar ?? throw new FormatException($"Expected scalar {key}.");
            }

            block.Name = SanitizeIdent(Scalar(root, "name") ?? "opentitan_ip");
            block.Span = root.Get("name")?.Key ?? root.Get("registers")?.Key;
            if (Scalar(root, "regwidth") is { } width) block.DataWidth = int.Parse(width, CultureInfo.InvariantCulture);
            Track(root, block.Name, key => key switch
            {
                "name" or "registers" => key,
                "regwidth" => "data_width",
                _ => null
            });
            if (root.Get("registers") is not { } registers || registers.Items.Count == 0)
                return (block, [new(DiagnosticSeverity.Error, "TR100", "Missing or empty OpenTitan registers array.", root.Get("registers")?.Key ?? at)]);
            // More elaborate addressing requires regtool. Skipping a reserved
            // slot would give every subsequent register the wrong byte address.
            var gates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in registers.Items)
            {
                foreach (string key in new[] { "multireg", "window", "reserved", "skipto", "resval" })
                    if (item.Get(key) is { } unsupported)
                        return (block, [new(DiagnosticSeverity.Error, "TR102", $"Use opentitan-full for {key}.", unsupported.Key)]);
                if (Scalar(item, "regwen") is { Length: > 0 } enabled) gates.Add(enabled);
            }

            ulong offset = 0;
            foreach (var item in registers.Items)
            {
                string name = Scalar(item, "name") ?? throw new FormatException("Missing register name.");
                var declaration = at;
                var word = new RegisterDef
                {
                    Name = name, Span = declaration, Width = block.DataWidth, Offset = offset,
                    Description = Scalar(item, "desc") ?? "",
                    IsExternal = bool.Parse(Scalar(item, "hwext") ?? "false"),
                    Hardening = bool.Parse(Scalar(item, "shadowed") ?? "false") ? HardeningKind.Shadow : HardeningKind.None,
                    LockName = Scalar(item, "regwen")
                };
                offset += (ulong)block.ByteWidth;
                Track(item, name, key => key switch
                {
                    "name" or "fields" => key,
                    "hwext" => "external",
                    "shadowed" => "hardening",
                    "regwen" => "lock",
                    "swaccess" => "sw",
                    "hwaccess" => "hw",
                    "desc" => "description",
                    _ => null
                });
                foreach (var child in item.Get("fields")?.Items ?? [])
                {
                    string label = Scalar(child, "name") ?? (word.Fields.Count == 0 ? name : $"FIELD_{word.Fields.Count}");
                    string path = name + "." + label;
                    string[] range = (Scalar(child, "bits") ?? "0").Split(':');
                    if (range.Length > 2) throw new FormatException($"Invalid bits on {path}.");
                    int msb = int.Parse(range[0], CultureInfo.InvariantCulture);
                    int lsb = int.Parse(range[^1], CultureInfo.InvariantCulture);
                    string sw = Scalar(child, "swaccess") ?? Scalar(item, "swaccess") ?? "rw";
                    string hw = Scalar(child, "hwaccess") ?? Scalar(item, "hwaccess") ?? "hro";
                    SourceSpan? Origin(string key) => (child.Get(key) ?? item.Get(key))?.Key;
                    Track(child, path, key => key switch
                    {
                        "name" => key,
                        "bits" => "mask",
                        "swaccess" => "sw",
                        "hwaccess" => "hw",
                        "resval" => "reset",
                        "desc" => "description",
                        _ => null
                    });
                    if (map != null)
                    {
                        if (Origin("swaccess") is { } software) map.PropertyLocations[(path, "sw")] = software;
                        if (Origin("hwaccess") is { } hardware) map.PropertyLocations[(path, "hw")] = hardware;
                    }
                    if (MapOpenTitanSw(sw) is not FieldAccess access || MapOpenTitanHw(hw) is not HwAccess hwAccess)
                        return (block, [new(DiagnosticSeverity.Error, "RF212", $"Unsupported OpenTitan access on {path} (sw={sw}, hw={hw}).",
                            Origin(MapOpenTitanSw(sw) == null ? "swaccess" : "hwaccess") ?? declaration)]);
                    string? reset = Scalar(child, "resval");
                    ulong? value = reset == "x" || reset == null && word.IsExternal ? null : TranslationRegistry.Number(reset ?? "0");
                    word.Fields.Add(new FieldDef
                    {
                        Name = label, Span = child.Get("name")?.Key ?? child.Get("bits")?.Key ?? declaration,
                        Msb = msb, Lsb = lsb, DeclaredHigh = msb, DeclaredLow = lsb,
                        Access = access, HwAccess = hwAccess, ResetOrUnknown = value,
                        Description = Scalar(child, "desc") ?? ""
                    });
                }

                if (!gates.Contains(name)) block.Registers.Add(word);
                else
                {
                    if (map != null)
                    {
                        // This profile reduces the REGWEN register to a lock. A
                        // general-purpose register must not silently disappear.
                        if (word.Fields.Count != 1 || word.Fields[0] is not { Lsb: 0, Msb: 0, Access: FieldAccess.W0c, ResetOrUnknown: 1 })
                            map.Losses.Add(new(name, "fields", hjson[item.Get("fields")?.Raw ?? (0..0)], "lock_until_reset")
                            { Location = item.Get("fields")?.Key ?? declaration });
                    }
                    block.Locks.Add(new LockDef
                    {
                        Name = name, Span = declaration, Offset = word.Offset, Mode = LockMode.LockUntilReset,
                        Description = string.IsNullOrEmpty(word.Description) ? $"OpenTitan REGWEN write-once lock ({name})" : word.Description
                    });
                }
            }
            return (block, []);
        }
        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException or System.Text.Json.JsonException)
        {
            return (block, [new(DiagnosticSeverity.Error, "TR102",
                $"Invalid lightweight OpenTitan input. Use opentitan-full for expressions. {e.Message}", at)]);
        }
    }

    // =========================================================================
    // 3. Canonical Cameo-Reg (.rfg) Emitter
    // =========================================================================
    public static string EmitCameoReg(RegisterBlock block)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(block.Description))
            sb.AppendLine($"/// {block.Description}");
        sb.AppendLine("@regblock(");
        sb.AppendLine($"    name        = \"{block.Name}\",");
        sb.AppendLine($"    version     = \"{block.Version}\",");
        sb.AppendLine($"    addr_width  = {block.AddrWidth},");
        sb.AppendLine($"    data_width  = {block.DataWidth},");
        sb.AppendLine($"    bus         = \"{string.Join(", ", block.Buses.Select(b => b switch { BusProtocol.Axi4Lite => "axi4_lite", BusProtocol.Apb4 => "apb4", _ => "direct" }))}\",");
        sb.AppendLine($"    endian      = \"{block.Endian.ToString().ToLowerInvariant()}\",");
        sb.AppendLine($"    bus_endian  = \"{block.BusEndian.ToString().ToLowerInvariant()}\",");
        sb.AppendLine($"    bit_order   = \"{block.BitOrder.ToString().ToLowerInvariant()}\",");
        sb.AppendLine($"    auto_health = {(block.AutoHealth ? "true" : "false")}");
        sb.AppendLine(")");
        sb.AppendLine($"block {block.Name} {{");

        foreach (var cd in block.ClockDomains)
            sb.AppendLine($"    @clock_domain(name = \"{cd.Name}\", reset = \"{cd.ResetName}\", freq_mhz = {cd.FreqMhz.ToString(CultureInfo.InvariantCulture)})");

        foreach (var ed in block.Enums)
        {
            sb.AppendLine($"    enum {ed.Name} : u{Math.Max(1, ed.Width)} {{");
            foreach (var en in ed.Entries)
                sb.AppendLine($"        {en.Name} = {en.Value}{(string.IsNullOrWhiteSpace(en.Description) ? "" : $" /// {en.Description}")}");
            sb.AppendLine("    }");
        }

        foreach (var lk in block.Locks)
        {
            string modeStr = lk.Mode switch
            {
                LockMode.AutoRelockAfterWrite => "auto_relock_after_write",
                LockMode.LockUntilReset => "lock_until_reset",
                _ => "sticky"
            };
            var parts = new List<string> { $"name = \"{lk.Name}\"", $"offset = 0x{lk.Offset:X}", $"mode = \"{modeStr}\"" };
            if (lk.Keys.Count > 0)
            {
                string keyAttr = lk.KeyWidth == 8 ? "key_bytes" : "keys";
                parts.Add($"{keyAttr} = [{string.Join(", ", lk.Keys.Select(k => $"0x{k:X}"))}]");
            }
            if (lk.SeqTimeoutCycles > 0) parts.Add($"seq_timeout_cycles = {lk.SeqTimeoutCycles}");
            if (lk.TimeoutCycles > 0) parts.Add($"unlock_timeout_cycles = {lk.TimeoutCycles}");
            if (!string.IsNullOrWhiteSpace(lk.Description)) sb.AppendLine($"    /// {lk.Description}");
            sb.AppendLine($"    @lock({string.Join(", ", parts)})");
        }

        foreach (var r in block.Registers)
        {
            if (r.IsAutoGenerated || r.IsLockRegister) continue;
            var attrs = new List<string> { $"offset = 0x{r.Offset:X}" };
            if (r.Hardening != HardeningKind.None)
            {
                string hs = r.Hardening switch
                {
                    HardeningKind.ParityEven => "parity_even",
                    HardeningKind.ParityOdd => "parity_odd",
                    HardeningKind.SecdedHsiao or HardeningKind.SecdedHamming => "secded",
                    HardeningKind.Tmr => "tmr",
                    HardeningKind.Shadow => "shadow",
                    _ => "none"
                };
                attrs.Add($"hardening = \"{hs}\"");
            }
            if (r.Scrub) attrs.Add("scrub = true");
            if (r.WriteMask == WriteMaskMode.UpperHalf) attrs.Add("write_mask = \"upper_half\"");
            if (!string.IsNullOrEmpty(r.LockName)) attrs.Add($"lock = \"{r.LockName}\"");
            if (!string.IsNullOrEmpty(r.ClockDomain)) { attrs.Add($"domain = \"{r.ClockDomain}\""); attrs.Add($"cdc = \"{r.CdcKind.ToString().ToLowerInvariant()}\""); }
            if (r.IsIrqRegister) attrs.Add("irq = true");
            if (r.IsExternal) attrs.Add("external = true");

            if (!string.IsNullOrWhiteSpace(r.Description)) sb.AppendLine($"    /// {r.Description}");
            sb.AppendLine($"    @reg({string.Join(", ", attrs)})");
            sb.AppendLine($"    reg {r.Name} {{");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                if (!string.IsNullOrWhiteSpace(f.Description)) sb.AppendLine($"        /// {f.Description}");
                int left = block.BitOrder == BitOrder.Msb0 ? r.Width - 1 - f.Msb : f.Msb;
                int right = block.BitOrder == BitOrder.Msb0 ? r.Width - 1 - f.Lsb : f.Lsb;
                string bits = f.Width == 1 ? $"[{left}]" : $"[{left}:{right}]";
                string hwStr = f.HwAccess switch { HwAccess.Write => "w", HwAccess.ReadWrite => "rw", HwAccess.Set => "set", HwAccess.Clear => "clear", HwAccess.None => "none", HwAccess.Read => "r", _ => throw AccessLoss("Cameo", r, f, hardware: true) };
                string enumPart = !string.IsNullOrEmpty(f.EnumType) ? $", enum = {f.EnumType}" : "";
                string access = f.Access == FieldAccess.RoConst ? "ro_const" : f.Access.ToString().ToLowerInvariant();
                sb.AppendLine($"        field {f.Name} {bits} : {access} = 0x{f.ResetValue:X}, hw = {hwStr}{enumPart}");
            }
            sb.AppendLine("    }");
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    // =========================================================================
    // Reverse Exporters: SystemRDL 2.0, hdl-registers TOML, OpenTitan Hjson
    // =========================================================================
    public static string EmitSystemRdl(RegisterBlock block)
    {
        // SystemRDL defines regwidth as a power of two. Rounding a 24-bit
        // register up to 32 would change its physical mask and MSB0 numbering.
        if (block.DataWidth is not (8 or 16 or 32 or 64))
            throw new InvalidDataException($"SystemRDL regwidth must be 8, 16, 32 or 64 bits in this profile, got {block.DataWidth}.");
        var sb = new StringBuilder();
        // The native endian keywords describe the register map. A distinct
        // bus convention requires a declared user-defined property (UDP).
        if (block.BusEndian != block.Endian)
            sb.AppendLine("property rf_bus_big { type = boolean; component = addrmap; };");
        bool emitBuses = !block.Buses.SequenceEqual([BusProtocol.Direct, BusProtocol.Axi4Lite]);
        if (emitBuses) sb.AppendLine("property rf_buses { type = string; component = addrmap; };");
        // SystemRDL paritycheck is a field property. Preserve register scope
        // and polarity with the declared extension understood by the native reader.
        if (block.Registers.Any(r => r.Hardening != HardeningKind.None))
            sb.AppendLine("property rf_hardening { type = string; component = reg; };");
        sb.AppendLine($"addrmap {block.Name} {{");
        if (emitBuses) sb.AppendLine($"    rf_buses = \"{string.Join(",", block.Buses)}\";");
        sb.AppendLine(block.Endian == Endianness.Big ? "    bigendian;" : "    littleendian;");
        if (block.BusEndian != block.Endian)
            sb.AppendLine(block.BusEndian == Endianness.Big ? "    rf_bus_big = true;" : "    rf_bus_big = false;");
        sb.AppendLine(block.BitOrder == BitOrder.Msb0 ? "    msb0;" : "    lsb0;");
        foreach (var r in block.Registers)
        {
            if (r.IsAutoGenerated && !r.IsLockRegister) continue;
            if (r.Width != block.DataWidth)
                throw new InvalidDataException($"SystemRDL export requires a uniform regwidth, found {r.Width} on {r.Name}.");
            sb.AppendLine("    reg {");
            if (r.Width != 32) sb.AppendLine($"        regwidth = {r.Width};");
            if (!string.IsNullOrWhiteSpace(r.Description)) sb.AppendLine($"        desc = \"{EscStr(r.Description)}\";");
            if (r.Hardening != HardeningKind.None)
            {
                string value = r.Hardening switch
                {
                    HardeningKind.ParityEven => "parity_even",
                    HardeningKind.ParityOdd => "parity_odd",
                    HardeningKind.SecdedHsiao => "secded_hsiao",
                    HardeningKind.SecdedHamming => "secded_hamming",
                    HardeningKind.Tmr => "tmr",
                    HardeningKind.Shadow => "shadow",
                    _ => throw new InvalidDataException($"Unsupported register protection on {r.Name}.")
                };
                sb.AppendLine($"        rf_hardening = \"{value}\";");
            }
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                // SystemRDL 2.0 Table E1 separates permissions from read and write effects.
                // RegForge Wo1 is readable and accepts one software write after reset.
                string access = f.Access switch
                {
                    FieldAccess.Rw => "sw = rw;",
                    FieldAccess.Ro or FieldAccess.RoConst => "sw = r;",
                    FieldAccess.Wo => "sw = w;",
                    FieldAccess.Wo1 => "sw = rw1;",
                    FieldAccess.W1c => "sw = rw; onwrite = woclr;",
                    FieldAccess.W1s => "sw = rw; onwrite = woset;",
                    FieldAccess.W0c => "sw = rw; onwrite = wzc;",
                    FieldAccess.W0s => "sw = rw; onwrite = wzs;",
                    FieldAccess.W1t => "sw = rw; onwrite = wot;",
                    FieldAccess.Rc => "sw = r; onread = rclr;",
                    FieldAccess.Rs => "sw = r; onread = rset;",
                    FieldAccess.Wrc => "sw = rw; onread = rclr;",
                    FieldAccess.Wrs => "sw = rw; onread = rset;",
                    FieldAccess.W1p when f.Width == 1 && f.ResetValue == 0 => "sw = w; singlepulse = true;",
                    _ => throw AccessLoss("SystemRDL", r, f)
                };
                string hardware = f.HwAccess switch
                {
                    _ when f.Access == FieldAccess.RoConst => "hw = na;",
                    HwAccess.Read => "hw = r;",
                    HwAccess.Write => "hw = w;",
                    HwAccess.ReadWrite => "hw = rw;",
                    HwAccess.None when f.Access != FieldAccess.Ro => "hw = na;",
                    HwAccess.Set => "hw = r; hwset;",
                    HwAccess.Clear => "hw = r; hwclr;",
                    _ => throw AccessLoss("SystemRDL", r, f, hardware: true)
                };
                sb.AppendLine("        field {");
                sb.AppendLine($"            {access} {hardware}");
                if (!string.IsNullOrWhiteSpace(f.Description)) sb.AppendLine($"            desc = \"{EscStr(f.Description)}\";");
                int left = block.BitOrder == BitOrder.Msb0 ? r.Width - 1 - f.Msb : f.Msb;
                int right = block.BitOrder == BitOrder.Msb0 ? r.Width - 1 - f.Lsb : f.Lsb;
                sb.AppendLine($"        }} {f.Name}[{left}:{right}] = 0x{f.ResetValue:X};");
            }
            sb.AppendLine($"    }} {r.Name} @ 0x{r.Offset:X};");
        }
        sb.AppendLine("};");
        return sb.ToString();
    }

    public static string EmitHdlRegistersToml(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Exported from RegForge block '{block.Name}' for hdl-registers");
        foreach (var r in block.Registers)
        {
            if (r.IsAutoGenerated) continue;
            // TOML grants one mode to the whole register. A mixed register cannot be
            // represented by choosing its most permissive field.
            string mode = "r_w";
            foreach (var f in r.Fields)
            {
                if (f.Access != r.Fields[0].Access)
                    throw AccessLoss("hdl-registers", r, f);
                mode = f.Access switch
                {
                    FieldAccess.Ro => "r",
                    FieldAccess.Wo => "w",
                    FieldAccess.Rw => "r_w",
                    FieldAccess.W1p => "wpulse",
                    _ => throw AccessLoss("hdl-registers", r, f)
                };
                // Only compare inferred hardware after the software mode is encodable.
                if (f.HwAccess != InferHwFromAccess(f.Access))
                    throw AccessLoss("hdl-registers", r, f, hardware: true);
            }
            sb.AppendLine($"[{r.Name.ToLowerInvariant()}]");
            sb.AppendLine($"mode = \"{mode}\"");
            if (!string.IsNullOrWhiteSpace(r.Description)) sb.AppendLine($"description = \"{EscStr(r.Description)}\"");
            sb.AppendLine();
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                sb.AppendLine($"[{r.Name.ToLowerInvariant()}.{f.Name.ToLowerInvariant()}]");
                sb.AppendLine($"type = \"{(f.Width == 1 ? "bit" : "bit_vector")}\"");
                if (f.Width > 1) sb.AppendLine($"width = {f.Width}");
                sb.AppendLine($"default_value = \"{Convert.ToString((long)f.ResetValue, 2).PadLeft(f.Width, '0')}\"");
                if (!string.IsNullOrWhiteSpace(f.Description)) sb.AppendLine($"description = \"{EscStr(f.Description)}\"");
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }

    public static string EmitOpenTitanHjson(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  name: \"{block.Name}\",");
        sb.AppendLine($"  regwidth: \"{block.DataWidth}\",");
        sb.AppendLine("  registers: [");
        foreach (var r in block.Registers)
        {
            if (r.IsAutoGenerated && !r.IsLockRegister) continue;
            sb.AppendLine("    {");
            sb.AppendLine($"      name: \"{r.Name}\",");
            sb.AppendLine($"      desc: \"{EscStr(r.Description)}\",");
            if (r.IsExternal) sb.AppendLine("      hwext: true,");
            if (r.Hardening == HardeningKind.Shadow) sb.AppendLine("      shadowed: \"true\",");
            if (!string.IsNullOrEmpty(r.LockName)) sb.AppendLine($"      regwen: \"{r.LockName}\",");
            sb.AppendLine("      fields: [");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string bits = f.Width == 1 ? $"{f.Lsb}" : $"{f.Msb}:{f.Lsb}";
                string sw = f.Access switch
                {
                    FieldAccess.Ro => "ro",
                    FieldAccess.Wo => "wo",
                    FieldAccess.Rw => "rw",
                    FieldAccess.W1c => "rw1c",
                    FieldAccess.W1s => "rw1s",
                    FieldAccess.W0c => "rw0c",
                    FieldAccess.Rc => "rc",
                    _ => throw AccessLoss("OpenTitan", r, f)
                };
                string hw = f.HwAccess switch
                {
                    HwAccess.Read => "hro",
                    HwAccess.Write => "hwo",
                    HwAccess.ReadWrite => "hrw",
                    HwAccess.None => "none",
                    _ => throw AccessLoss("OpenTitan", r, f, hardware: true)
                };
                sb.AppendLine($"        {{ bits: \"{bits}\", name: \"{f.Name}\", swaccess: \"{sw}\", hwaccess: \"{hw}\", resval: \"{(f.ResetOrUnknown is ulong reset ? $"0x{reset:X}" : "x")}\", desc: \"{EscStr(f.Description)}\" }},");
            }
            sb.AppendLine("      ]");
            sb.AppendLine("    },");
        }
        sb.AppendLine("  ]");
        sb.AppendLine("}");
        return sb.ToString();
    }

    // Helpers
    internal static FieldAccess? MapOpenTitanSw(string s) => s.ToLowerInvariant() switch
    {
        "ro" => FieldAccess.Ro,
        "wo" => FieldAccess.Wo,
        "rw" => FieldAccess.Rw,
        "rw1c" => FieldAccess.W1c,
        "rw1s" => FieldAccess.W1s,
        "rw0c" => FieldAccess.W0c,
        "rc" => FieldAccess.Rc,
        _ => null
    };

    // Legacy callers expect InvalidDataException. Preserve it and attach a structured loss
    // for the registry so a wrapper does not have to parse prose to recover the source.
    internal static InvalidDataException AccessLoss(string target, RegisterDef r, FieldDef f, bool hardware = false)
    {
        var error = new InvalidDataException($"RF212 {target} cannot preserve {r.Name}.{f.Name} (sw={f.Access}, hw={f.HwAccess}) with the supported access modes.");
        // Keep the public RF212 ledger stable while identifying the rejected operand.
        error.Data[nameof(AccessLoss)] = hardware ? "hw" : "sw";
        error.Data[typeof(TranslationLoss)] = new TranslationLoss($"{r.Name}.{f.Name}", "access",
            $"sw={f.Access}, hw={f.HwAccess}", "unrepresentable") { Location = f.Span ?? r.Span };
        return error;
    }

    internal static HwAccess? MapOpenTitanHw(string s) => s.ToLowerInvariant() switch
    {
        "hro" => HwAccess.Read,
        "hwo" => HwAccess.Write,
        "hrw" => HwAccess.ReadWrite,
        "none" => HwAccess.None,
        _ => null
    };

    private static string StripTomlComment(string s)
    {
        bool inStr = false;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '"' && (i == 0 || s[i - 1] != '\\')) inStr = !inStr;
            else if (s[i] == '#' && !inStr) return s[..i];
        }
        return s;
    }

    private static string Unquote(string s)
    {
        s = s.Trim();
        if (s.Length >= 2 && ((s[0] == '"' && s[^1] == '"') || (s[0] == '\'' && s[^1] == '\'')))
            return s[1..^1];
        return s;
    }

    private static ulong ParseNum(string s)
    {
        s = Unquote(s).Replace("_", "");
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        if (s.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return Convert.ToUInt64(s[2..], 2);
        return ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0UL;
    }

    private static string SanitizeIdent(string raw)
    {
        var sb = new StringBuilder();
        foreach (char c in raw) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
        if (sb.Length == 0 || char.IsDigit(sb[0])) sb.Insert(0, '_');
        return sb.ToString();
    }

    private static string ToPascal(string raw)
    {
        var sb = new StringBuilder();
        bool cap = true;
        foreach (char c in raw)
        {
            if (c is '_' or '-') { cap = true; continue; }
            sb.Append(cap ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
            cap = false;
        }
        return sb.ToString();
    }

    private static string EscStr(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
}
