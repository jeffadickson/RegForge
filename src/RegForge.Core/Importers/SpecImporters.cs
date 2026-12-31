using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using RegForge.Core.Translators;

namespace RegForge.Core.Importers;

/// <summary>
/// Multi-format importers (JSON, YAML, SystemRDL 2.0 subset) into the canonical RegForge RegisterBlock IR.
/// </summary>
public static partial class SpecImporters
{
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) LoadAuto(
        string filePath,
        Dictionary<string, ulong>? paramOverrides = null, Packing.PackingSession? packing = null)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        string? profile = ext switch
        {
            ".csv" or ".xlsx" or ".svd" or ".ipxact" => ext[1..],
            ".xml" when filePath.EndsWith("ipxact.xml", StringComparison.OrdinalIgnoreCase) => "ipxact",
            ".json" when filePath.EndsWith(".exchange.json", StringComparison.OrdinalIgnoreCase) => "exchange",
            _ => null
        };
        if (profile != null) return Translators.TranslationRegistry.ImportFile(profile, filePath);
        string src = File.ReadAllText(filePath);
        return ext switch
        {
            ".rfg" or ".cameo" => Dsl.CameoRegParser.Parse(src, filePath, paramOverrides, packing: packing),
            ".json" => ParseJson(src, filePath),
            ".yaml" or ".yml" => ParseYaml(src, filePath),
            ".rdl" => ParseSystemRdl(src, filePath),
            ".toml" => Translators.UtilityTranslators.ParseHdlRegistersToml(src, Path.GetFileNameWithoutExtension(filePath), filePath),
            ".hjson" => Translators.UtilityTranslators.ParseOpenTitanHjson(src, filePath),
            ".sv" or ".v" or ".vhd" or ".vhdl" => ParseHdlAnnotations(src, filePath),
            _ => Dsl.CameoRegParser.Parse(src, filePath, paramOverrides, packing: packing)
        };
    }

    /// <summary>
    /// Inline HDL comment annotation importer (Axion-HDL superset) supporting both SystemVerilog/Verilog
    /// (<c>// @regforge ...</c>) and VHDL (<c>-- @regforge ...</c>) source files!
    /// </summary>
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseHdlAnnotations(string src, string file = "<hdl>")
        => ReadHdlSignals(src, file);

    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseJson(string json, string file = "<json>") =>
        ParseJson(json, file, null);

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseJson(string json, string file, ExchangeMap? map)
    {
        var diags = new List<Diagnostic>();
        var block = map?.Block ?? new RegisterBlock();
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var root = doc.RootElement;
            var positions = new JsonLocations(file, json);
            var locations = positions["registers"];
            if (root.TryGetProperty("name", out var n)) block.Name = n.GetString() ?? "regblock";
            if (root.TryGetProperty("version", out var v)) block.Version = v.GetString() ?? "1.0.0";
            if (root.TryGetProperty("description", out var d)) block.Description = d.GetString() ?? "";
            if (root.TryGetProperty("addr_width", out var aw)) block.AddrWidth = aw.GetInt32();
            if (root.TryGetProperty("data_width", out var dw)) block.DataWidth = dw.GetInt32();
            if (root.TryGetProperty("endian", out var en))
            {
                block.Endian = ParseEndian(en.GetString());
                block.BusEndian = block.Endian;
            }
            if (root.TryGetProperty("bus_endian", out var ben)) block.BusEndian = ParseEndian(ben.GetString());
            if (root.TryGetProperty("bit_order", out var bo)) block.BitOrder = ParseBitOrder(bo.GetString());
            if (root.TryGetProperty("auto_health", out var ah)) block.AutoHealth = ah.GetBoolean();
            if (root.TryGetProperty("vendor", out var vn)) block.Vendor = ParseVendor(vn.GetString());

            if (root.TryGetProperty("buses", out var buses) && buses.ValueKind == JsonValueKind.Array)
            {
                block.Buses.Clear();
                foreach (var b in buses.EnumerateArray())
                    block.Buses.Add(ParseBus(b.GetString()));
            }

            if (root.TryGetProperty("uart_debug", out var ud) && ud.ValueKind == JsonValueKind.Object)
            {
                block.UartDebug.Enabled = !ud.TryGetProperty("enabled", out var uen) || uen.GetBoolean();
                if (ud.TryGetProperty("clk_hz", out var ch)) block.UartDebug.ClockHz = ch.GetUInt64();
                if (ud.TryGetProperty("baud", out var bd)) block.UartDebug.BaudRate = bd.GetInt32();
                if (ud.TryGetProperty("timeout_ms", out var tm)) block.UartDebug.TimeoutMs = tm.GetInt32();
            }

            if (root.TryGetProperty("clock_domains", out var cds) && cds.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in cds.EnumerateArray())
                {
                    block.ClockDomains.Add(new ClockDomainDef
                    {
                        Name = c.GetProperty("name").GetString() ?? "",
                        ResetName = c.TryGetProperty("reset", out var rs) ? rs.GetString() ?? "" : "",
                        FreqMhz = c.TryGetProperty("freq_mhz", out var fm) ? fm.GetDouble() : 100.0
                    });
                }
            }

            if (root.TryGetProperty("locks", out var locks) && locks.ValueKind == JsonValueKind.Array)
            {
                foreach (var l in locks.EnumerateArray())
                {
                    var ld = new LockDef
                    {
                        Name = l.GetProperty("name").GetString() ?? "LOCK",
                        Offset = ParseUlong(l.GetProperty("offset")),
                        Mode = l.TryGetProperty("mode", out var lm) ? ParseLockMode(lm.GetString()) : LockMode.Sticky,
                        TimeoutCycles = l.TryGetProperty("timeout_cycles", out var tc) ? tc.GetUInt64() : 0UL,
                        SeqTimeoutCycles = l.TryGetProperty("seq_timeout_cycles", out var stc) ? stc.GetUInt64() : 0UL,
                        KeyWidth = l.TryGetProperty("key_width", out var kw) ? kw.GetInt32() : 0
                    };
                    if (l.TryGetProperty("keys", out var ks) && ks.ValueKind == JsonValueKind.Array)
                        foreach (var k in ks.EnumerateArray()) ld.Keys.Add(ParseUlong(k));
                    block.Locks.Add(ld);
                }
            }

            if (root.TryGetProperty("registers", out var regs) && regs.ValueKind == JsonValueKind.Array)
            {
                ulong autoOff = 0;
                foreach (var r in regs.EnumerateArray())
                {
                    // The authoring dialect uses domain. Generated manifests use
                    // clock_domain and spell the implicit bus domain as bus_clk.
                    string? domain = r.TryGetProperty("domain", out var authorDomain) ? authorDomain.GetString() : null;
                    if (r.TryGetProperty("clock_domain", out var generatedDomain))
                    {
                        string? clock = generatedDomain.GetString();
                        if (domain != null && domain != clock)
                            throw new InvalidDataException("Conflicting domain and clock_domain on JSON register.");
                        domain = clock == "bus_clk" ? null : clock;
                    }
                    var reg = new RegisterDef
                    {
                        Name = r.GetProperty("name").GetString() ?? "REG", Span = locations?[block.Registers.Count]?.At("name"),
                        Offset = r.TryGetProperty("offset", out var off) ? ParseUlong(off) : autoOff,
                        Width = r.TryGetProperty("width", out var rw) ? rw.GetInt32() : block.DataWidth,
                        Description = r.TryGetProperty("description", out var rd) ? rd.GetString() ?? "" : "",
                        Hardening = r.TryGetProperty("hardening", out var rh) ? ParseHardening(rh.GetString(), strict: true) : HardeningKind.None,
                        Scrub = r.TryGetProperty("scrub", out var rsc) && rsc.GetBoolean(),
                        ScrubMode = r.TryGetProperty("scrub_mode", out var sm) ? sm.GetString()?.ToLowerInvariant() switch
                        {
                            "none" => ScrubMode.None,
                            "auto" => ScrubMode.Auto,
                            "periodic" => ScrubMode.Periodic,
                            _ => throw new InvalidDataException($"Unknown scrub_mode {sm}.")
                        } : ScrubMode.None,
                        ScrubPeriod = r.TryGetProperty("scrub_period", out var period) ? period.GetInt32() : 0,
                        WriteMask = r.TryGetProperty("write_mask", out var wm) ? wm.GetString()?.ToLowerInvariant() switch
                        {
                            "bytestrobe" or "byte_strobe" => WriteMaskMode.ByteStrobe,
                            "upperhalf" or "upper_half" => WriteMaskMode.UpperHalf,
                            _ => throw new InvalidDataException($"Unknown write_mask {wm}.")
                        } : WriteMaskMode.ByteStrobe,
                        LockName = r.TryGetProperty("lock", out var rlk) ? rlk.GetString() : null,
                        ClockDomain = domain,
                        CdcKind = r.TryGetProperty("cdc", out var rcdc) ? ParseCdc(rcdc.GetString(), strict: true) : CdcKind.None,
                        CdcStages = r.TryGetProperty("cdc_stages", out var rcs) ? rcs.GetInt32() : 2
                    };
                    if (r.TryGetProperty("fields", out var flds) && flds.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var f in flds.EnumerateArray())
                        {
                            string fieldName = f.GetProperty("name").GetString() ?? "FIELD";
                            int lsb = f.GetProperty("lsb").GetInt32();
                            int msb = f.TryGetProperty("width", out var fw)
                                ? checked(lsb + (fw.GetInt32() - 1))
                                : f.GetProperty("msb").GetInt32();
                            if (f.TryGetProperty("msb", out var explicitMsb) && explicitMsb.GetInt32() != msb)
                                throw new InvalidDataException($"Conflicting width and msb on {reg.Name}.{fieldName}.");
                            if (msb < lsb)
                                throw new InvalidDataException($"Invalid field width on {reg.Name}.{fieldName}.");

                            // Compare decoded semantics, not spelling or JSON token type.
                            // In particular, "r" and "read", or "0xA" and 10, agree.
                            T Alias<T>(string authored, string emitted, Func<JsonElement, T> parse, T fallback)
                            {
                                bool supplied = f.TryGetProperty(authored, out var first);
                                T value = supplied ? parse(first) : fallback;
                                if (!f.TryGetProperty(emitted, out var second)) return value;
                                T other = parse(second);
                                if (supplied && !EqualityComparer<T>.Default.Equals(value, other))
                                    throw new InvalidDataException($"Conflicting {authored} and {emitted} on {reg.Name}.{fieldName}.");
                                return other;
                            }
                            var fd = new FieldDef
                            {
                                Name = fieldName, Span = locations?[block.Registers.Count]?["fields"]?[reg.Fields.Count]?.At("name"),
                                Lsb = lsb,
                                Msb = msb,
                                // JSON coordinates are physical. Only the displayed range changes.
                                DeclaredHigh = block.BitOrder == BitOrder.Msb0 ? reg.Width - 1 - msb : msb,
                                DeclaredLow = block.BitOrder == BitOrder.Msb0 ? reg.Width - 1 - lsb : lsb,
                                Access = f.TryGetProperty("access", out var fa) ? ParseAccess(fa.GetString()) ?? throw new InvalidDataException($"Unknown access {fa}.") : FieldAccess.Rw,
                                HwAccess = Alias("hw", "hw_access", static value => ParseHw(value.GetString()) ??
                                    throw new InvalidDataException($"Unknown hardware access {value}."), HwAccess.Read),
                                ResetValue = Alias("reset", "reset_value", static value => value.ValueKind == JsonValueKind.Number
                                    ? value.GetUInt64() : ParseNum(value.GetString() ?? "", strict: true), 0UL),
                                Description = f.TryGetProperty("description", out var fdesc) ? fdesc.GetString() ?? "" : ""
                            };
                            reg.Fields.Add(fd);
                        }
                    }
                    block.Registers.Add(reg);
                    autoOff = reg.Offset + (ulong)block.ByteWidth;
                }
            }
            if (map != null) LegacyOrigins.Json(map, root, positions);
        }
        catch (Exception ex)
        {
            diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF200", $"JSON import failed: {ex.Message}", new SourceSpan(file, 1, 1)));
        }
        return (block, diags);
    }

    /// <summary>
    /// Zero-dependency YAML register map importer (compatible with Corsair / Axion-HDL / RegForge YAML layouts).
    /// </summary>
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseYaml(string yaml, string file = "<yaml>") =>
        ParseYaml(yaml, file, null);

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseYaml(string yaml, string file, ExchangeMap? map)
    {
        var diags = new List<Diagnostic>();
        var block = map?.Block ?? new RegisterBlock();
        block.AutoHealth = false;
        var lines = yaml.ReplaceLineEndings("\n").Split('\n');
        // A YAML sequence can start with an offset or access before its name.
        // Retain references until all sibling names have been parsed.
        var pending = new List<(RegisterDef? Reg, FieldDef? Field, string Key, string Value, SourceSpan At, string? Property, bool Uart)>();

        RegisterDef? curReg = null;
        FieldDef? curField = null;
        string section = "";
        ulong autoOff = 0;
        bool busSpecified = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string raw = lines[i];
            int hashIdx = raw.IndexOf('#');
            if (hashIdx >= 0) raw = raw[..hashIdx];
            if (string.IsNullOrWhiteSpace(raw)) continue;

            int indent = 0;
            while (indent < raw.Length && raw[indent] == ' ') indent++;
            string trim = raw.Trim();

            int column = raw.Length - raw.TrimStart().Length + 1;
            if (trim.StartsWith("- ")) column += trim.Length - trim[2..].TrimStart().Length;
            var at = new SourceSpan(file, i + 1, column);
            void Track(string key, string value, string? property, RegisterDef? r = null, FieldDef? f = null, bool uart = false)
            {
                if (map == null) return;
                if (property is "scrub" or "auto_health" or "enabled" or "enable" && !bool.TryParse(Unquote(value), out _))
                    diags.Add(new(DiagnosticSeverity.Error, "RF200", $"Invalid Boolean {key}: {value}.", at));
                pending.Add((r, f, key, value, at, property, uart));
            }

            if (indent == 0 && !trim.StartsWith('-'))
            {
                var (k, v) = SplitKv(trim);
                Track(k, v, k.ToLowerInvariant() switch
                {
                    "name" or "module" or "version" or "description" or "addr_width" or "data_width" or "endian" or
                    "bus_endian" or "bit_order" or "auto_health" => k.ToLowerInvariant(),
                    "registers" or "regmap" or "uart_debug" when v.Length == 0 => k.ToLowerInvariant(),
                    _ => null
                });
                switch (k.ToLowerInvariant())
                {
                    case "name" or "module": block.Name = Unquote(v); break;
                    case "version": block.Version = Unquote(v); break;
                    case "description": block.Description = Unquote(v); break;
                    case "addr_width": block.AddrWidth = (int)ParseNum(v); break;
                    case "data_width": block.DataWidth = (int)ParseNum(v); break;
                    case "endian" or "bus_endian" or "bit_order":
                        try
                        {
                            if (k.Equals("bit_order", StringComparison.OrdinalIgnoreCase))
                                block.BitOrder = ParseBitOrder(Unquote(v));
                            else if (k.Equals("bus_endian", StringComparison.OrdinalIgnoreCase))
                            {
                                block.BusEndian = ParseEndian(Unquote(v));
                                busSpecified = true;
                            }
                            else
                            {
                                block.Endian = ParseEndian(Unquote(v));
                                if (!busSpecified) block.BusEndian = block.Endian;
                            }
                        }
                        catch (InvalidDataException ex)
                        {
                            diags.Add(new(DiagnosticSeverity.Error, "RF200", ex.Message, new SourceSpan(file, i + 1, 1)));
                        }
                        break;
                    case "auto_health": block.AutoHealth = Unquote(v).Equals("true", StringComparison.OrdinalIgnoreCase); break;
                    case "registers" or "regmap": section = "registers"; break;
                    case "uart_debug": section = "uart_debug"; block.UartDebug.Enabled = true; break;
                }
                continue;
            }

            if (section == "uart_debug" && indent > 0)
            {
                var (k, v) = SplitKv(trim);
                Track(k, v, k.ToLowerInvariant() is "enabled" or "enable" or "clk_hz" or "baud" ? k.ToLowerInvariant() : null, uart: true);
                switch (k.ToLowerInvariant())
                {
                    case "enabled" or "enable": block.UartDebug.Enabled = Unquote(v).Equals("true", StringComparison.OrdinalIgnoreCase); break;
                    case "clk_hz": block.UartDebug.ClockHz = ParseNum(v); break;
                    case "baud": block.UartDebug.BaudRate = (int)ParseNum(v); break;
                }
                continue;
            }

            if (section == "registers")
            {
                void RegisterKey(string key, string value) => Track(key, value, key.ToLowerInvariant() switch
                {
                    "name" or "width" or "hardening" or "scrub" or "lock" or "cdc" or "cdc_stages" => key.ToLowerInvariant(),
                    "address" or "offset" or "addr" => "offset",
                    "description" or "desc" => "description",
                    "domain" => "clock",
                    _ => null
                }, curReg);
                void FieldKey(string key, string value) => Track(key, value, key.ToLowerInvariant() switch
                {
                    "name" => "name",
                    "bits" or "lsb" or "msb" or "width" => "mask",
                    "description" or "desc" => "description",
                    "access" or "sw" => "sw",
                    "hw" or "hardware" => "hw",
                    "reset" or "resval" => "reset",
                    _ => null
                }, curReg, curField);
                if (trim.StartsWith("- ") && indent <= 2)
                {
                    curReg = new RegisterDef { Offset = autoOff, Width = block.DataWidth, Span = new(file, i + 1, indent + 1) };
                    block.Registers.Add(curReg);
                    curField = null;
                    var (k, v) = SplitKv(trim[2..].Trim());
                    RegisterKey(k, v);
                    ApplyYamlRegKv(curReg, k, v, diags, at);
                    autoOff = curReg.Offset + (ulong)block.ByteWidth;
                }
                else if (trim.StartsWith("- ") && indent > 2 && curReg is not null)
                {
                    curField = new FieldDef { Span = new(file, i + 1, indent + 1) };
                    curReg.Fields.Add(curField);
                    var (k, v) = SplitKv(trim[2..].Trim());
                    FieldKey(k, v);
                    ApplyYamlFieldKv(curField, k, v, diags, at);
                }
                else if (curField is not null && indent >= 6)
                {
                    var (k, v) = SplitKv(trim);
                    FieldKey(k, v);
                    ApplyYamlFieldKv(curField, k, v, diags, at);
                }
                else if (curReg is not null)
                {
                    var (k, v) = SplitKv(trim);
                    if ((k.Equals("fields", StringComparison.OrdinalIgnoreCase) || k.Equals("bitfields", StringComparison.OrdinalIgnoreCase)) && v.Length == 0)
                        continue;
                    RegisterKey(k, v);
                    ApplyYamlRegKv(curReg, k, v, diags, at);
                    autoOff = Math.Max(autoOff, curReg.Offset + (ulong)block.ByteWidth);
                }
            }
        }

        if (map != null)
            foreach (var item in pending)
            {
                string path = item.Reg?.Name ?? block.Name;
                if (item.Field != null) path += "." + item.Field.Name;
                if (item.Uart) path += ".uart_debug";
                LegacyOrigins.Record(map, path, item.Key, item.Value, item.At, item.Property);
            }

        // Normalize default single-field registers if YAML omitted fields
        foreach (var r in block.Registers)
        {
            if (r.Fields.Count == 0)
            {
                r.Fields.Add(new FieldDef
                {
                    Name = r.Name,
                    Lsb = 0,
                    Msb = r.Width - 1,
                    DeclaredHigh = r.Width - 1,
                    DeclaredLow = 0,
                    Access = FieldAccess.Rw,
                    HwAccess = HwAccess.Read,
                    Description = r.Description
                });
            }
            // YAML lsb and msb denote physical positions regardless of key order.
            if (block.BitOrder == BitOrder.Msb0)
                foreach (var field in r.Fields)
                {
                    field.DeclaredHigh = r.Width - 1 - field.Msb;
                    field.DeclaredLow = r.Width - 1 - field.Lsb;
                }
        }

        return (block, diags);
    }

    /// <summary>
    /// SystemRDL 2.0 subset importer supporting addrmap, reg, field, sw/hw/onread/onwrite/reset/paritycheck/
    /// bigendian/littleendian/msb0/lsb0, plus RegForge UDPs (rf_hardening, rf_lock, rf_domain, rf_cdc).
    /// </summary>
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseSystemRdl(string rdl, string file = "<rdl>")
    {
        return ReadRdl(rdl, file, null);
    }

    private static (RegisterBlock Block, List<Diagnostic> Diagnostics) ReadRdl(string rdl, string file, ExchangeMap? ledger)
    {
        var map = ledger?.Block ?? new RegisterBlock { AutoHealth = false };
        var current = new SourceSpan(file, 1, 1);
        try
        {
            // Translate masked offsets back to one-based UTF-16 coordinates. Keep a
            // breakpoint per replacement, so empty literals can grow as well as shrink.
            List<int> lines = [0], ends = [0], shifts = [0];
            foreach (var newline in Regex.EnumerateMatches(rdl, @"\r\n?|\n"))
                lines.Add(newline.Index + newline.Length);
            static int Floor(List<int> offsets, int value)
            {
                int index = offsets.BinarySearch(value);
                return index >= 0 ? index : ~index - 1;
            }
            SourceSpan At(int index)
            {
                int offset = index + shifts[Floor(ends, index)];
                int line = Floor(lines, offset);
                return new(file, line + 1, offset - lines[line] + 1);
            }

            // Preserve quoted text separately. A description can contain a URL, braces,
            // semicolons, or examples of properties without changing the register model.
            var strings = new List<string>();
            string clean = Regex.Replace(rdl, @"""(?:\\.|[^""\\])*""|//[^\r\n]*|/\*[\s\S]*?\*/", m =>
            {
                string replacement = " ";
                if (m.Value[0] == '"')
                {
                    strings.Add(m.Value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\"));
                    replacement = $"\"{strings.Count - 1}\"";
                }
                ends.Add(m.Index - shifts[^1] + replacement.Length);
                shifts.Add(shifts[^1] + m.Length - replacement.Length);
                return replacement;
            });
            bool hardeningDeclared = false, busOrderDeclared = false, busesDeclared = false, busesAssigned = false;
            var definitions = new Dictionary<string, (string Body, int Start, SourceSpan Span)>(StringComparer.Ordinal);
            foreach (var (declaration, start) in RdlStatements(clean))
            {
                current = At(start);
                // Recognize only the UDPs emitted by this profile. A changed
                // type or scope must still fail the restricted grammar.
                if (!busesDeclared && definitions.Count == 0 && Regex.IsMatch(declaration,
                    @"^property\s+rf_buses\s*\{\s*type\s*=\s*string\s*;\s*component\s*=\s*addrmap\s*;\s*\}\s*;$"))
                {
                    busesDeclared = true;
                    continue;
                }
                if (!busOrderDeclared && definitions.Count == 0 && Regex.IsMatch(declaration,
                    @"^property\s+rf_bus_big\s*\{\s*type\s*=\s*boolean\s*;\s*component\s*=\s*addrmap\s*;\s*\}\s*;$"))
                {
                    busOrderDeclared = true;
                    continue;
                }
                if (!hardeningDeclared && definitions.Count == 0 && Regex.IsMatch(declaration,
                    @"^property\s+rf_hardening\s*\{\s*type\s*=\s*string\s*;\s*component\s*=\s*reg\s*;\s*\}\s*;$"))
                {
                    hardeningDeclared = true;
                    continue;
                }
                var decl = Regex.Match(declaration, @"^addrmap\s+(\w+)\s*\{([\s\S]*)\}\s*;$");
                if (!decl.Success || !definitions.TryAdd(decl.Groups[1].Value,
                    (decl.Groups[2].Value, start + decl.Groups[2].Index, current)))
                    throw new InvalidDataException("Expected distinct named addrmap declarations.");
                map.Name = decl.Groups[1].Value;
                map.Span = current;
            }
            if (definitions.Count == 0)
                return (map, [new(DiagnosticSeverity.Error, "RF210", "No addrmap found.", new(file, 1, 1))]);

            // The last definition is the root. Resolve every named instance or reject the
            // entire source. A leaf owns local offsets, including its implicit cursor.
            var active = new HashSet<string>();
            var used = new HashSet<string>();
            int expansions = 0;
            void Expand(string type, string prefix, ulong origin)
            {
                if (!definitions.TryGetValue(type, out var definition))
                    throw new InvalidDataException($"Unknown addrmap type {type}.");
                if (!active.Add(type) || active.Count > 64 || ++expansions > 65536)
                    throw new InvalidDataException($"Cyclic or oversized hierarchy at {type}.");
                used.Add(type);
                current = definition.Span;
                var local = new StringBuilder();
                bool hasRegisters = false, hasChildren = false;
                bool? busBig = null;
                bool endianSet = false, numberingSet = false;
                foreach (var (item, index) in RdlStatements(definition.Body))
                {
                    current = At(definition.Start + index);
                    if (Regex.IsMatch(item, @"^rf_buses\b"))
                    {
                        var buses = Regex.Match(item, @"^rf_buses\s*=\s*""(\d+)""\s*;$");
                        if (!busesDeclared || busesAssigned || prefix.Length != 0 || !buses.Success)
                            throw new InvalidDataException("rf_buses requires a declared string UDP assigned once at the root.");
                        ReadBusNames(map, strings[int.Parse(buses.Groups[1].Value, CultureInfo.InvariantCulture)].Split(','));
                        busesAssigned = true;
                        if (ledger != null) ledger.PropertyLocations[(map.Name, "buses")] = current;
                        continue;
                    }
                    var busOrder = Regex.Match(item, @"^rf_bus_big\s*=\s*(true|false)\s*;$");
                    if (busOrder.Success)
                    {
                        if (!busOrderDeclared || prefix.Length != 0 || busBig.HasValue)
                            throw new InvalidDataException("rf_bus_big requires a declared boolean UDP assigned once at the root.");
                        busBig = bool.Parse(busOrder.Groups[1].Value);
                        if (ledger != null) ledger.PropertyLocations[(map.Name, "bus_endian")] = current;
                        continue;
                    }
                    var child = Regex.Match(item, @"^(\w+)\s+(\w+)\s*@\s*(0x[\da-fA-F_]+|\d+)\s*;$");
                    if (child.Success)
                    {
                        hasChildren = true;
                        Expand(child.Groups[1].Value, prefix + child.Groups[2].Value + "_",
                            checked(origin + ParseNum(child.Groups[3].Value)));
                    }
                    else
                    {
                        bool registers = Regex.IsMatch(item, @"^(?:reg|regfile|enum)\b");
                        if (Regex.IsMatch(item, @"^regfile\b"))
                            CheckRdlRegfile(item, definition.Start + index, prefix, 1, At, ledger, strings, ref current);
                        if (!registers && !Regex.IsMatch(item, @"^(?:bigendian|littleendian|msb0|lsb0)\s*;$|^(?:name|desc)\s*=\s*""\d+""\s*;$"))
                        {
                            if (Regex.IsMatch(item, @"^(rf_bus_big|bigendian|littleendian|msb0|lsb0)\b"))
                                throw new InvalidDataException($"Invalid byte or bit ordering in {type}.");
                            OmittedRdlScalar(item, prefix.Length == 0 ? type : prefix[..^1], current, ledger, strings);
                            continue;
                        }
                        hasRegisters |= registers;
                        if (!registers)
                        {
                            if (Regex.IsMatch(item, @"^(bigendian|littleendian)\b"))
                            {
                                if (endianSet) throw new InvalidDataException($"Repeated endianness in {type}.");
                                endianSet = true;
                                if (ledger != null && prefix.Length == 0)
                                {
                                    ledger.PropertyLocations[(map.Name, "endian")] = current;
                                    ledger.PropertyLocations.TryAdd((map.Name, "bus_endian"), current);
                                }
                            }
                            if (Regex.IsMatch(item, @"^(msb0|lsb0)\b"))
                            {
                                if (numberingSet) throw new InvalidDataException($"Repeated bit ordering in {type}.");
                                numberingSet = true;
                                if (ledger != null && prefix.Length == 0)
                                    ledger.PropertyLocations[(map.Name, "bit_order")] = current;
                            }
                            local.AppendLine(item);
                        }
                    }
                }
                current = definition.Span;
                if (hasChildren && hasRegisters)
                    throw new InvalidDataException($"Mixed registers and addrmap instances in {type} require separate leaves.");
                // Only groups strip child instances. Preserve the entire masked leaf
                // to retain the original spacing between successive declarations.
                var leaf = ParseRdlLeaf(hasChildren ? local.ToString() : definition.Body, strings,
                    index => At(definition.Start + index), prefix, ledger, ref current);
                current = definition.Span;
                if (prefix.Length == 0)
                {
                    map.Endian = leaf.Endian;
                    map.BusEndian = busBig switch { true => Endianness.Big, false => Endianness.Little, null => leaf.BusEndian };
                    map.BitOrder = leaf.BitOrder;
                }
                if (!hasChildren)
                {
                    if (leaf.Registers.Count == 0) throw new InvalidDataException($"No supported registers in {type}.");
                    if (map.Registers.Count != 0 && map.DataWidth != leaf.DataWidth)
                        throw new InvalidDataException("Native SystemRDL requires a uniform regwidth across leaves.");
                    map.DataWidth = leaf.DataWidth;
                    if (prefix.Length != 0 && (leaf.Enums.Count != 0 || leaf.BitOrder != BitOrder.Lsb0 || leaf.Endian != Endianness.Little))
                        throw new InvalidDataException($"Hierarchy requires little-endian LSB0 leaves without local enums at {type}.");
                    map.Enums.AddRange(leaf.Enums);
                    foreach (var reg in leaf.Registers)
                    {
                        current = reg.Span ?? definition.Span;
                        reg.Name = prefix + reg.Name;
                        if (reg.AliasOf != null) reg.AliasOf = prefix + reg.AliasOf;
                        reg.Offset = checked(origin + reg.Offset);
                        map.Registers.Add(reg);
                    }
                }
                else if (leaf.Endian != Endianness.Little || leaf.BitOrder != BitOrder.Lsb0)
                    throw new InvalidDataException($"Only little-endian LSB0 groups are supported at {type}.");
                active.Remove(type);
            }
            Expand(map.Name, "", 0);
            current = map.Span ?? current;
            if (used.Count != definitions.Count)
                throw new InvalidDataException($"Unreachable addrmap definition. The last map ({map.Name}) must instantiate every other map.");
            if (map.Registers.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != map.Registers.Count)
                throw new InvalidDataException("Duplicate register names after hierarchy expansion.");
            return (map, []);
        }
        catch (Exception ex) when (ex is InvalidDataException or OverflowException or FormatException)
        {
            return (new RegisterBlock { AutoHealth = false },
                [new(DiagnosticSeverity.Error, "RF211", ex.Message, current)]);
        }
    }

    // Quoted literals and comments are already masked before balancing declarations.
    private static IEnumerable<(string Text, int Index)> RdlStatements(string source)
    {
        int start = 0, depth = 0;
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            if (source[i] == '}' && --depth < 0) throw new InvalidDataException("Unmatched closing brace.");
            if (source[i] == ';' && depth == 0)
            {
                while (char.IsWhiteSpace(source[start])) start++;
                yield return (source[start..(i + 1)], start);
                start = i + 1;
            }
        }
        if (depth != 0 || !source.AsSpan(start).Trim().IsEmpty)
            throw new InvalidDataException("Unterminated SystemRDL declaration.");
    }

    private static RegisterBlock ParseRdlLeaf(string body, List<string> strings, Func<int, SourceSpan> at,
        string prefix, ExchangeMap? ledger, ref SourceSpan current)
    {
        var block = new RegisterBlock { AutoHealth = false };
        string? ExtractRdlStringProp(string source, string prop)
        {
            var m = Regex.Match(source, $@"\b{prop}\s*=\s*""(\d+)""\s*;");
            return m.Success ? strings[int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)] : null;
        }

        // Address ordering belongs only to the map. A scalar with a similar
        // spelling nested in a field must not reconfigure every physical bit.
        foreach (var (item, index) in RdlStatements(body))
        {
            if (Regex.IsMatch(item, @"^bigendian\s*;$")) block.Endian = block.BusEndian = Endianness.Big;
            if (Regex.IsMatch(item, @"^msb0\s*;$")) block.BitOrder = BitOrder.Msb0;
            if (!Regex.IsMatch(item, @"^enum\b")) continue;
            current = at(index);
            var em = Regex.Match(item, @"^enum\s+(\w+)\s*\{([\s\S]*)\}\s*;$");
            if (!em.Success) throw new InvalidDataException("Unsupported SystemRDL enumeration.");
            var ed = new EnumDef { Name = em.Groups[1].Value, Width = 1, Span = current };
            if (ledger != null) ledger.PropertyLocations.TryAdd((ledger.Block.Name, "enums"), current);
            foreach (var (entry, position) in RdlStatements(em.Groups[2].Value))
            {
                int start = index + em.Groups[2].Index + position;
                current = at(start);
                var ent = Regex.Match(entry, @"^(\w+)\s*=\s*(0x[0-9A-Fa-f_]+|\d+)\s*(?:\{([^{}]*)\})?\s*;$");
                if (!ent.Success) throw new InvalidDataException($"Unsupported enumeration entry in {ed.Name}.");
                foreach (var (prop, offset) in RdlStatements(ent.Groups[3].Value))
                {
                    if (Regex.IsMatch(prop, @"^desc\s*=\s*""\d+""\s*;$")) continue;
                    current = at(start + ent.Groups[3].Index + offset);
                    OmittedRdlScalar(prop, ed.Name + "." + ent.Groups[1].Value, current, ledger, strings);
                }
                ulong ev = ParseNum(ent.Groups[2].Value);
                ed.Entries.Add(new EnumEntry { Name = ent.Groups[1].Value, Value = ev, Description = ExtractRdlStringProp(ent.Groups[3].Value, "desc") ?? "" });
                ed.Width = Math.Max(ed.Width, Math.Max(1, (int)Math.Ceiling(Math.Log2(ev + 2))));
            }
            block.Enums.Add(ed);
        }

        // Regfile flattening rewrites names and addresses after each closing brace.
        // Register order and field offsets relative to each reg keyword stay intact.
        var starts = Regex.Matches(body, @"\breg\b");
        // Flatten regfile blocks using balanced braces so nested reg/field braces never truncate
        while (true)
        {
            var rfStart = Regex.Match(body, @"\bregfile\s*\{");
            if (!rfStart.Success) break;
            int openIdx = rfStart.Index + rfStart.Length - 1;
            int depth = 0, closeIdx = -1;
            for (int ci = openIdx; ci < body.Length; ci++)
            {
                if (body[ci] == '{') depth++;
                else if (body[ci] == '}') { depth--; if (depth == 0) { closeIdx = ci; break; } }
            }
            if (closeIdx < 0) break;
            var tailM = Regex.Match(body[(closeIdx + 1)..], @"^\s*(\w+)\s*(?:@\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;");
            if (!tailM.Success) break;
            string rfBody = body[(openIdx + 1)..closeIdx];
            string rfName = tailM.Groups[1].Value;
            ulong rfBase = tailM.Groups[2].Success ? ParseNum(tailM.Groups[2].Value) : 0;
            string flattened = Regex.Replace(rfBody, @"(\breg\s*(?:\w+\s*)?\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}\s*)(\w+)(\s*(?:\[\s*\d+\s*\])?\s*)(?:@\s*(0x[0-9A-Fa-f_]+|\d+))?", rm =>
            {
                ulong subOff = rm.Groups[4].Success ? ParseNum(rm.Groups[4].Value) : 0;
                return $"{rm.Groups[1].Value}{rfName}_{rm.Groups[2].Value}{rm.Groups[3].Value} @ 0x{rfBase + subOff:X}";
            });
            body = body[..rfStart.Index] + flattened + body[(closeIdx + 1 + tailM.Length)..];
        }

        ulong autoOff = 0;
        // Match reg { ... } [alias TARGET] NAME [[COUNT]] [@ OFFSET] [+= STRIDE];
        var regMatches = Regex.Matches(body, @"\breg\s*(?:\w+\s*)?\{([^{}]*(?:\{[^{}]*\}[^{}]*)*)\}\s*(?:alias\s+(\w+)\s+)?(\w+)\s*(?:\[\s*(\d+)\s*\])?\s*(?:@\s*(0x[0-9A-Fa-f_]+|\d+))?\s*(?:\+=\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;");
        if (regMatches.Count != starts.Count || regMatches.Count != Regex.Count(body, @"\breg\b"))
            throw new InvalidDataException("Unsupported register declaration or instance. Use inline registers with explicit fields.");
        int ordinal = 0;
        foreach (Match rm in regMatches)
        {
            int start = starts[ordinal++].Index;
            var registerSpan = at(start);
            current = registerSpan;
            string rBody = rm.Groups[1].Value;
            int bodyStart = start + rm.Groups[1].Index - rm.Index;
            string? aliasTarget = rm.Groups[2].Success ? rm.Groups[2].Value : null;
            string rName = rm.Groups[3].Value;
            int arrCount = rm.Groups[4].Success ? int.Parse(rm.Groups[4].Value, CultureInfo.InvariantCulture) : 1;
            ulong rOff = rm.Groups[5].Success ? ParseNum(rm.Groups[5].Value) : autoOff;

            if (arrCount < 1 || arrCount > 65536 - block.Registers.Count)
                throw new InvalidDataException($"Invalid or oversized register array {rName}.");
            for (int ai = 0; ai < arrCount; ai++)
            {
                current = registerSpan;
                string instName = arrCount > 1 ? $"{rName}_{ai}" : rName;
                string path = prefix + instName;
                var attributes = RdlProperties(rBody, strings, path, false, i => at(bodyStart + i), ledger, ref current);
                // Only the register's own width determines implicit byte strides and MSB0 coordinates.
                ulong width = ParseNum(attributes.GetValueOrDefault("regwidth", "32"));
                if (width is not (8 or 16 or 32 or 64))
                    throw new InvalidDataException("SystemRDL regwidth must be 8, 16, 32 or 64 bits in this profile.");
                if (block.Registers.Count != 0 && block.DataWidth != (int)width)
                    throw new InvalidDataException("Native SystemRDL requires a uniform regwidth.");
                block.DataWidth = (int)width;
                ulong rStride = rm.Groups[6].Success ? ParseNum(rm.Groups[6].Value) : block.AddrStride;
                ulong instOff = checked(rOff + (ulong)ai * rStride);
                var reg = new RegisterDef
                {
                    Name = instName,
                    Span = registerSpan,
                    Offset = instOff,
                    Width = block.DataWidth,
                    AliasOf = aliasTarget,
                    Kind = attributes.GetValueOrDefault("counter") == "true" ? RegisterKind.Counter : RegisterKind.Standard,
                    Description = attributes.GetValueOrDefault("desc") ?? attributes.GetValueOrDefault("name") ?? ""
                };

                if (attributes.GetValueOrDefault("paritycheck") == "true") reg.Hardening = HardeningKind.ParityEven;
                var hardUdp = attributes.GetValueOrDefault("rf_hardening");
                if (hardUdp is not null)
                {
                    if (attributes.ContainsKey("paritycheck"))
                        throw new InvalidDataException($"Conflicting hardening declarations in {path}.");
                    reg.Hardening = ParseHardening(hardUdp);
                    if (reg.Hardening == HardeningKind.None && !hardUdp.Equals("none", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"Unknown rf_hardening value for {rName}.");
                }
                var domUdp = attributes.GetValueOrDefault("rf_domain");
                if (domUdp is not null) { reg.ClockDomain = domUdp; reg.CdcKind = CdcKind.McpHandshake; }
                var cdcUdp = attributes.GetValueOrDefault("rf_cdc");
                if (cdcUdp is not null) reg.CdcKind = ParseCdc(cdcUdp, strict: true);

                var fieldMatches = Regex.Matches(rBody, @"\bfield\s*\{([^{}]*)\}\s*(\w+)\s*\[\s*(\d+)(?:\s*:\s*(\d+))?\s*\](?:\s*=\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;");
                if (fieldMatches.Count == 0 || fieldMatches.Count != Regex.Count(rBody, @"\bfield\b"))
                    throw new InvalidDataException($"Unsupported field declaration in {rName}.");
                foreach (Match fm in fieldMatches)
                {
                    current = at(bodyStart + fm.Index);
                    string fBody = fm.Groups[1].Value;
                    string fName = fm.Groups[2].Value;
                    int a = int.Parse(fm.Groups[3].Value, CultureInfo.InvariantCulture);
                    int b = fm.Groups[4].Success ? int.Parse(fm.Groups[4].Value, CultureInfo.InvariantCulture) : a;

                    int msb = Math.Max(a, b);
                    int lsb = Math.Min(a, b);
                    if (block.BitOrder == BitOrder.Msb0)
                    {
                        int first = Math.Min(a, b);
                        int last = Math.Max(a, b);
                        msb = reg.Width - 1 - first;
                        lsb = reg.Width - 1 - last;
                    }

                    ulong resetVal = fm.Groups[5].Success ? ParseNum(fm.Groups[5].Value) : 0;
                    string fieldPath = path + "." + fName;
                    int fieldStart = bodyStart + fm.Groups[1].Index;
                    var props = RdlProperties(fBody, strings, fieldPath, true, i => at(fieldStart + i), ledger, ref current);
                    if (props.TryGetValue("reset", out var reset))
                    {
                        if (fm.Groups[5].Success) throw new InvalidDataException($"Repeated reset in {fieldPath}.");
                        resetVal = ParseNum(reset);
                    }
                    else if (ledger != null && fm.Groups[5].Success)
                        ledger.PropertyLocations[(fieldPath, "reset")] = at(bodyStart + fm.Groups[5].Index);
                    if (ledger != null) ledger.PropertyLocations[(fieldPath, "mask")] = at(bodyStart + fm.Groups[3].Index);
                    var (acc, hw) = RdlAccess(props, fieldPath);

                    reg.Fields.Add(new FieldDef
                    {
                        Name = fName,
                        Span = current,
                        Msb = msb,
                        Lsb = lsb,
                        DeclaredHigh = block.BitOrder == BitOrder.Msb0 ? Math.Min(a, b) : Math.Max(a, b),
                        DeclaredLow = block.BitOrder == BitOrder.Msb0 ? Math.Max(a, b) : Math.Min(a, b),
                        Access = acc,
                        HwAccess = hw,
                        ResetValue = resetVal,
                        EnumType = props.GetValueOrDefault("encode"),
                        Description = props.GetValueOrDefault("desc") ?? props.GetValueOrDefault("name") ?? ""
                    });
                }

                block.Registers.Add(reg);
                autoOff = instOff + rStride;
            }
        }

        return block;
    }

    // Side effects modify access rights. Accept only combinations that can be represented
    // exactly in the model, including the distinction between RC and writable WRC.
    internal static (FieldAccess, HwAccess) RdlAccess(IReadOnlyDictionary<string, string> props, string field)
    {
        string sw = props.GetValueOrDefault("sw", "rw");
        string read = props.GetValueOrDefault("onread", "");
        string write = props.GetValueOrDefault("onwrite", "");
        string pulse = props.GetValueOrDefault("singlepulse", "false");
        FieldAccess access = (sw, read, write, pulse) switch
        {
            ("rw", "", "", "false") => FieldAccess.Rw,
            ("r", "", "", "false") => FieldAccess.Ro,
            ("w", "", "", "false") => FieldAccess.Wo,
            ("rw1", "", "", "false") => FieldAccess.Wo1,
            ("w", "", "", "true") => FieldAccess.W1p,
            ("rw", "", "woclr", "false") => FieldAccess.W1c,
            ("rw", "", "woset", "false") => FieldAccess.W1s,
            ("rw", "", "wzc", "false") => FieldAccess.W0c,
            ("rw", "", "wzs", "false") => FieldAccess.W0s,
            ("rw", "", "wot", "false") => FieldAccess.W1t,
            ("r", "rclr", "", "false") => FieldAccess.Rc,
            ("r", "rset", "", "false") => FieldAccess.Rs,
            ("rw", "rclr", "", "false") => FieldAccess.Wrc,
            ("rw", "rset", "", "false") => FieldAccess.Wrs,
            _ => throw new InvalidDataException($"Unsupported access at {field} (sw={sw}, onread={read}, onwrite={write}, singlepulse={pulse}).")
        };
        string hw = props.GetValueOrDefault("hw", access == FieldAccess.Ro ? "w" : "r");
        HwAccess hardware = (hw, props.GetValueOrDefault("hwset", "false"), props.GetValueOrDefault("hwclr", "false")) switch
        {
            ("r", "false", "false") => HwAccess.Read,
            ("w", "false", "false") => HwAccess.Write,
            ("rw", "false", "false") => HwAccess.ReadWrite,
            ("na", "false", "false") => HwAccess.None,
            ("r", "true", "false") => HwAccess.Set,
            ("r", "false", "true") => HwAccess.Clear,
            _ => throw new InvalidDataException($"Unsupported hardware access at {field} (hw={hw}).")
        };
        return (access == FieldAccess.Ro && hardware == HwAccess.None ? FieldAccess.RoConst : access, hardware);
    }

    private static void ApplyYamlRegKv(RegisterDef reg, string k, string v, List<Diagnostic> diagnostics, SourceSpan span)
    {
        // An explicit protection or crossing setting is a hardware contract.
        // An unknown value must never silently select the None default.
        try
        {
            if (k.Equals("hardening", StringComparison.OrdinalIgnoreCase))
                reg.Hardening = ParseHardening(Unquote(v), strict: true);
            if (k.Equals("cdc", StringComparison.OrdinalIgnoreCase))
                reg.CdcKind = ParseCdc(Unquote(v), strict: true);
        }
        catch (InvalidDataException ex)
        {
            diagnostics.Add(new(DiagnosticSeverity.Error, "RF200", ex.Message, span));
        }
        switch (k.ToLowerInvariant())
        {
            case "name": reg.Name = Unquote(v); break;
            case "offset" or "address" or "addr": reg.Offset = ParseNum(v); break;
            case "width": reg.Width = (int)ParseNum(v); break;
            case "description" or "desc": reg.Description = Unquote(v); break;
            case "scrub": reg.Scrub = Unquote(v).Equals("true", StringComparison.OrdinalIgnoreCase); break;
            case "lock": reg.LockName = Unquote(v); break;
            case "domain": reg.ClockDomain = Unquote(v); if (reg.CdcKind == CdcKind.None) reg.CdcKind = CdcKind.McpHandshake; break;
            case "cdc_stages": reg.CdcStages = (int)ParseNum(v); break;
        }
    }

    private static void ApplyYamlFieldKv(FieldDef f, string k, string v, List<Diagnostic> diags, SourceSpan span)
    {
        switch (k.ToLowerInvariant())
        {
            case "name": f.Name = Unquote(v); break;
            case "lsb": f.Lsb = (int)ParseNum(v); f.DeclaredLow = f.Lsb; if (f.Msb < f.Lsb) { f.Msb = f.Lsb; f.DeclaredHigh = f.Msb; } break;
            case "msb": f.Msb = (int)ParseNum(v); f.DeclaredHigh = f.Msb; break;
            case "width": f.Msb = f.Lsb + (int)ParseNum(v) - 1; f.DeclaredHigh = f.Msb; break;
            case "bits":
                var parts = Unquote(v).Split(':');
                if (parts.Length == 2) { f.Msb = (int)ParseNum(parts[0]); f.Lsb = (int)ParseNum(parts[1]); }
                else { f.Msb = f.Lsb = (int)ParseNum(parts[0]); }
                f.DeclaredHigh = f.Msb; f.DeclaredLow = f.Lsb;
                break;
            case "access" or "sw":
                if (ParseAccess(Unquote(v)) is FieldAccess access) f.Access = access;
                else diags.Add(new(DiagnosticSeverity.Error, "RF212", $"Unknown software access {v}.", span));
                break;
            case "hw" or "hardware":
                if (ParseHw(Unquote(v)) is HwAccess hardware) f.HwAccess = hardware;
                else diags.Add(new(DiagnosticSeverity.Error, "RF212", $"Unknown hardware access {v}.", span));
                break;
            case "reset" or "resval": f.ResetValue = ParseNum(v); break;
            case "description" or "desc": f.Description = Unquote(v); break;
        }
    }

    private static (string Key, string Value) SplitKv(string line)
    {
        int idx = line.IndexOf(':');
        return idx < 0 ? (line.Trim(), "") : (line[..idx].Trim(), line[(idx + 1)..].Trim());
    }

    private static string Unquote(string s)
    {
        s = s.Trim();
        if (s.Length >= 2 && ((s[0] == '"' && s[^1] == '"') || (s[0] == '\'' && s[^1] == '\'')))
            return s[1..^1];
        return s;
    }

    private static ulong ParseNum(string s) => ParseNum(s, strict: false);

    private static ulong ParseNum(string s, bool strict)
    {
        s = Unquote(s).Replace("_", "");
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        if (s.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return Convert.ToUInt64(s[2..], 2);
        if (ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)) return v;
        if (strict) throw new InvalidDataException($"Invalid numeric reset '{s}'.");
        return 0UL;
    }

    private static ulong ParseUlong(JsonElement el) =>
        el.ValueKind == JsonValueKind.Number ? el.GetUInt64() : ParseNum(el.GetString() ?? "0");

    private static Endianness ParseEndian(string? s) => s?.ToLowerInvariant() switch
    {
        "big" or "be" or "big_endian" => Endianness.Big,
        "little" or "le" or "little_endian" => Endianness.Little,
        _ => throw new InvalidDataException($"Unknown byte order '{s}'.")
    };

    private static BitOrder ParseBitOrder(string? s) => s?.ToLowerInvariant() switch
    {
        "msb0" or "msb" => BitOrder.Msb0,
        "lsb0" or "lsb" => BitOrder.Lsb0,
        _ => throw new InvalidDataException($"Unknown bit order '{s}'.")
    };

    private static VendorTarget ParseVendor(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "xilinx" or "amd" => VendorTarget.Xilinx,
        "actel" or "microchip" => VendorTarget.Actel,
        "rtg4" => VendorTarget.Rtg4,
        "rtax" => VendorTarget.Rtax,
        "lattice" => VendorTarget.Lattice,
        "gowin" => VendorTarget.Gowin,
        _ => VendorTarget.Generic
    };

    private static BusProtocol ParseBus(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "axi4_lite" or "axi4-lite" or "axi" => BusProtocol.Axi4Lite,
        "apb4" or "apb" => BusProtocol.Apb4,
        _ => BusProtocol.Direct
    };

    private static LockMode ParseLockMode(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "auto_relock" or "auto_relock_after_write" or "autorelockafterwrite" => LockMode.AutoRelockAfterWrite,
        "lock_until_reset" or "lockuntilreset" or "regwen" => LockMode.LockUntilReset,
        "sticky" => LockMode.Sticky,
        _ => throw new InvalidDataException($"Unknown lock mode '{s}'.")
    };

    // JSON and YAML request strict handling of explicit protection settings.
    private static HardeningKind ParseHardening(string? s, bool strict = false) => (s ?? "").ToLowerInvariant() switch
    {
        "parity" or "parity_even" or "parityeven" => HardeningKind.ParityEven,
        "parity_odd" or "parityodd" => HardeningKind.ParityOdd,
        "secded" or "secded_hsiao" or "secdedhsiao" or "hsiao" => HardeningKind.SecdedHsiao,
        "secded_hamming" or "secdedhamming" or "hamming" => HardeningKind.SecdedHamming,
        "tmr" => HardeningKind.Tmr,
        "shadow" or "shadowed" => HardeningKind.Shadow,
        "none" => HardeningKind.None,
        _ when strict => throw new InvalidDataException($"Unknown hardening '{s}'."),
        _ => HardeningKind.None
    };

    private static CdcKind ParseCdc(string? s, bool strict = false) => (s ?? "").ToLowerInvariant() switch
    {
        "sync_ff" or "syncff" or "2ff" => CdcKind.SyncFf,
        "toggle" or "toggle_pulse" or "togglepulse" => CdcKind.TogglePulse,
        "gray" => CdcKind.Gray,
        "mcp" or "mcp_handshake" or "mcphandshake" => CdcKind.McpHandshake,
        "mailbox" or "bus_mailbox" => CdcKind.Mailbox,
        "none" => CdcKind.None,
        _ when strict => throw new InvalidDataException($"Unknown CDC '{s}'."),
        _ => CdcKind.None
    };

    private static FieldAccess? ParseAccess(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "rw" or "r_w" => FieldAccess.Rw,
        "ro" or "r" => FieldAccess.Ro,
        "wo" or "w" => FieldAccess.Wo,
        "w1c" or "rw1c" => FieldAccess.W1c,
        "w1s" or "rw1s" => FieldAccess.W1s,
        "w0c" or "rw0c" => FieldAccess.W0c,
        "w0s" or "rw0s" => FieldAccess.W0s,
        "w1t" or "rw1t" => FieldAccess.W1t,
        "rc" or "rclr" => FieldAccess.Rc,
        "rs" or "rset" => FieldAccess.Rs,
        "wrc" => FieldAccess.Wrc,
        "wrs" => FieldAccess.Wrs,
        "w1p" => FieldAccess.W1p,
        "wo1" => FieldAccess.Wo1,
        "ro_const" or "roconst" or "const" => FieldAccess.RoConst,
        _ => null
    };

    private static HwAccess? ParseHw(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "r" or "ro" or "o" or "read" => HwAccess.Read,
        "w" or "wo" or "i" or "write" => HwAccess.Write,
        "rw" or "io" or "readwrite" => HwAccess.ReadWrite,
        "set" => HwAccess.Set,
        "clear" or "clr" => HwAccess.Clear,
        "none" or "n" => HwAccess.None,
        _ => null
    };
}
