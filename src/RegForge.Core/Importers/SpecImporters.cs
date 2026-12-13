using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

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
        string src = File.ReadAllText(filePath);
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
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
    {
        var diags = new List<Diagnostic>();
        var block = new RegisterBlock { Name = Path.GetFileNameWithoutExtension(file), AutoHealth = false };
        ulong autoOff = 0;
        var lines = src.Replace("\r\n", "\n").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            var blkM = Regex.Match(line, @"(?://|--)\s*@regforge_block\b(.*)$", RegexOptions.IgnoreCase);
            if (blkM.Success)
            {
                string rest = blkM.Groups[1].Value;
                var nm = Regex.Match(rest, @"\bname\s*=\s*""?(\w+)""?", RegexOptions.IgnoreCase);
                if (nm.Success) block.Name = nm.Groups[1].Value;
                var dwm = Regex.Match(rest, @"\bdata_width\s*=\s*(\d+)", RegexOptions.IgnoreCase);
                if (dwm.Success) block.DataWidth = int.Parse(dwm.Groups[1].Value, CultureInfo.InvariantCulture);
                continue;
            }

            var regM = Regex.Match(line, @"(?://|--)\s*@regforge\s+(\w+)(.*)$", RegexOptions.IgnoreCase);
            if (!regM.Success) continue;

            // Extract signal name from VHDL (`signal foo : ...`) or SV (`logic [31:0] foo;`)
            string declPart = line[..regM.Index];
            var svSig = Regex.Match(declPart, @"(?:logic|reg|wire)\s*(?:\[\s*(\d+)\s*:\s*(\d+)\s*\])?\s*(\w+)\s*;");
            var vhdSig = Regex.Match(declPart, @"\bsignal\s+(\w+)\s*:\s*std_logic(?:_vector\s*\(\s*(\d+)\s+downto\s+(\d+)\s*\))?", RegexOptions.IgnoreCase);
            string sigName;
            int msb = block.DataWidth - 1, lsb = 0;
            if (svSig.Success)
            {
                sigName = svSig.Groups[3].Value;
                if (svSig.Groups[1].Success) { msb = int.Parse(svSig.Groups[1].Value, CultureInfo.InvariantCulture); lsb = int.Parse(svSig.Groups[2].Value, CultureInfo.InvariantCulture); }
                else { msb = 0; lsb = 0; }
            }
            else if (vhdSig.Success)
            {
                sigName = vhdSig.Groups[1].Value;
                if (vhdSig.Groups[2].Success) { msb = int.Parse(vhdSig.Groups[2].Value, CultureInfo.InvariantCulture); lsb = int.Parse(vhdSig.Groups[3].Value, CultureInfo.InvariantCulture); }
                else { msb = 0; lsb = 0; }
            }
            else continue;

            var acc = ParseAccess(regM.Groups[1].Value);
            string opts = regM.Groups[2].Value;
            ulong off = Regex.Match(opts, @"\boffset\s*=\s*(0x[0-9A-Fa-f_]+|\d+)", RegexOptions.IgnoreCase) is { Success: true } om
                ? ParseNum(om.Groups[1].Value) : autoOff;
            string desc = Regex.Match(opts, @"\bdesc\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase) is { Success: true } dm
                ? dm.Groups[1].Value : $"Inline-annotated register {sigName}";
            var hard = Regex.Match(opts, @"\bhardening\s*=\s*""?(\w+)""?", RegexOptions.IgnoreCase) is { Success: true } hm
                ? ParseHardening(hm.Groups[1].Value) : HardeningKind.None;

            var reg = new RegisterDef { Name = sigName.ToUpperInvariant(), Offset = off, Width = block.DataWidth, Hardening = hard, Scrub = hard is HardeningKind.Tmr or HardeningKind.SecdedHsiao, Description = desc };
            reg.Fields.Add(new FieldDef
            {
                Name = sigName.ToUpperInvariant(),
                Lsb = lsb,
                Msb = msb,
                DeclaredLow = lsb,
                DeclaredHigh = msb,
                Access = acc,
                HwAccess = acc == FieldAccess.Ro ? HwAccess.Write : HwAccess.Read,
                Description = desc
            });
            block.Registers.Add(reg);
            autoOff = off + block.AddrStride;
        }
        return (block, diags);
    }

    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseJson(string json, string file = "<json>")
    {
        var diags = new List<Diagnostic>();
        var block = new RegisterBlock();
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var root = doc.RootElement;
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
            if (root.TryGetProperty("bit_order", out var bo)) block.BitOrder = bo.GetString()?.Equals("msb0", StringComparison.OrdinalIgnoreCase) == true ? BitOrder.Msb0 : BitOrder.Lsb0;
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
                    var reg = new RegisterDef
                    {
                        Name = r.GetProperty("name").GetString() ?? "REG",
                        Offset = r.TryGetProperty("offset", out var off) ? ParseUlong(off) : autoOff,
                        Width = r.TryGetProperty("width", out var rw) ? rw.GetInt32() : block.DataWidth,
                        Description = r.TryGetProperty("description", out var rd) ? rd.GetString() ?? "" : "",
                        Hardening = r.TryGetProperty("hardening", out var rh) ? ParseHardening(rh.GetString()) : HardeningKind.None,
                        Scrub = r.TryGetProperty("scrub", out var rsc) && rsc.GetBoolean(),
                        LockName = r.TryGetProperty("lock", out var rlk) ? rlk.GetString() : null,
                        ClockDomain = r.TryGetProperty("domain", out var rdm) ? rdm.GetString() : null,
                        CdcKind = r.TryGetProperty("cdc", out var rcdc) ? ParseCdc(rcdc.GetString()) : CdcKind.None,
                        CdcStages = r.TryGetProperty("cdc_stages", out var rcs) ? rcs.GetInt32() : 2
                    };
                    if (r.TryGetProperty("fields", out var flds) && flds.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var f in flds.EnumerateArray())
                        {
                            int lsb = f.GetProperty("lsb").GetInt32();
                            int width = f.TryGetProperty("width", out var fw) ? fw.GetInt32() : (f.GetProperty("msb").GetInt32() - lsb + 1);
                            int msb = lsb + width - 1;
                            var fd = new FieldDef
                            {
                                Name = f.GetProperty("name").GetString() ?? "FIELD",
                                Lsb = lsb,
                                Msb = msb,
                                DeclaredHigh = msb,
                                DeclaredLow = lsb,
                                Access = f.TryGetProperty("access", out var fa) ? ParseAccess(fa.GetString()) : FieldAccess.Rw,
                                HwAccess = f.TryGetProperty("hw", out var fhw) ? ParseHw(fhw.GetString()) : HwAccess.Read,
                                ResetValue = f.TryGetProperty("reset", out var fr) ? ParseUlong(fr) : 0UL,
                                Description = f.TryGetProperty("description", out var fdesc) ? fdesc.GetString() ?? "" : ""
                            };
                            reg.Fields.Add(fd);
                        }
                    }
                    block.Registers.Add(reg);
                    autoOff = reg.Offset + (ulong)block.ByteWidth;
                }
            }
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
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseYaml(string yaml, string file = "<yaml>")
    {
        var diags = new List<Diagnostic>();
        var block = new RegisterBlock { AutoHealth = false };
        var lines = yaml.Replace("\r\n", "\n").Split('\n');

        RegisterDef? curReg = null;
        FieldDef? curField = null;
        string section = "";
        ulong autoOff = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string raw = lines[i];
            int hashIdx = raw.IndexOf('#');
            if (hashIdx >= 0) raw = raw[..hashIdx];
            if (string.IsNullOrWhiteSpace(raw)) continue;

            int indent = 0;
            while (indent < raw.Length && raw[indent] == ' ') indent++;
            string trim = raw.Trim();

            if (indent == 0 && !trim.StartsWith('-'))
            {
                var (k, v) = SplitKv(trim);
                switch (k.ToLowerInvariant())
                {
                    case "name" or "module": block.Name = Unquote(v); break;
                    case "version": block.Version = Unquote(v); break;
                    case "description": block.Description = Unquote(v); break;
                    case "addr_width": block.AddrWidth = (int)ParseNum(v); break;
                    case "data_width": block.DataWidth = (int)ParseNum(v); break;
                    case "endian": block.Endian = ParseEndian(Unquote(v)); block.BusEndian = block.Endian; break;
                    case "bus_endian": block.BusEndian = ParseEndian(Unquote(v)); break;
                    case "auto_health": block.AutoHealth = Unquote(v).Equals("true", StringComparison.OrdinalIgnoreCase); break;
                    case "registers" or "regmap": section = "registers"; break;
                    case "uart_debug": section = "uart_debug"; block.UartDebug.Enabled = true; break;
                }
                continue;
            }

            if (section == "uart_debug" && indent > 0)
            {
                var (k, v) = SplitKv(trim);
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
                if (trim.StartsWith("- ") && indent <= 2)
                {
                    curReg = new RegisterDef { Offset = autoOff, Width = block.DataWidth };
                    block.Registers.Add(curReg);
                    curField = null;
                    var (k, v) = SplitKv(trim[2..].Trim());
                    ApplyYamlRegKv(curReg, k, v);
                    autoOff = curReg.Offset + (ulong)block.ByteWidth;
                }
                else if (trim.StartsWith("- ") && indent > 2 && curReg is not null)
                {
                    curField = new FieldDef();
                    curReg.Fields.Add(curField);
                    var (k, v) = SplitKv(trim[2..].Trim());
                    ApplyYamlFieldKv(curField, k, v);
                }
                else if (curField is not null && indent >= 6)
                {
                    var (k, v) = SplitKv(trim);
                    ApplyYamlFieldKv(curField, k, v);
                }
                else if (curReg is not null)
                {
                    var (k, v) = SplitKv(trim);
                    if (k.Equals("fields", StringComparison.OrdinalIgnoreCase) || k.Equals("bitfields", StringComparison.OrdinalIgnoreCase))
                        continue;
                    ApplyYamlRegKv(curReg, k, v);
                    autoOff = Math.Max(autoOff, curReg.Offset + (ulong)block.ByteWidth);
                }
            }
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
        }

        return (block, diags);
    }

    /// <summary>
    /// SystemRDL 2.0 subset importer supporting addrmap, reg, field, sw/hw/onread/onwrite/reset/paritycheck/
    /// bigendian/littleendian/msb0/lsb0, plus RegForge UDPs (rf_hardening, rf_lock, rf_domain, rf_cdc).
    /// </summary>
    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseSystemRdl(string rdl, string file = "<rdl>")
    {
        var diags = new List<Diagnostic>();
        var block = new RegisterBlock { AutoHealth = false };

        // Strip comments
        string clean = Regex.Replace(rdl, @"//[^\n]*", "");
        clean = Regex.Replace(clean, @"/\*[\s\S]*?\*/", "");

        var addrmapMatch = Regex.Match(clean, @"\baddrmap\s+(\w+)\s*\{([\s\S]*)\}\s*;?");
        if (!addrmapMatch.Success)
        {
            diags.Add(new Diagnostic(DiagnosticSeverity.Error, "RF210", "No 'addrmap <name> { ... };' found in SystemRDL input.", new SourceSpan(file, 1, 1)));
            return (block, diags);
        }

        block.Name = addrmapMatch.Groups[1].Value;
        string body = addrmapMatch.Groups[2].Value;

        if (Regex.IsMatch(body, @"\bbigendian\s*;")) { block.Endian = Endianness.Big; block.BusEndian = Endianness.Big; }
        if (Regex.IsMatch(body, @"\blittleendian\s*;")) { block.Endian = Endianness.Little; block.BusEndian = Endianness.Little; }
        if (Regex.IsMatch(body, @"\bmsb0\s*;")) block.BitOrder = BitOrder.Msb0;
        if (Regex.IsMatch(body, @"\blsb0\s*;")) block.BitOrder = BitOrder.Lsb0;

        // Parse SystemRDL enum definitions
        foreach (Match em in Regex.Matches(body, @"\benum\s+(\w+)\s*\{([^{}]*)\}\s*;"))
        {
            var ed = new EnumDef { Name = em.Groups[1].Value, Width = 1 };
            foreach (Match ent in Regex.Matches(em.Groups[2].Value, @"(\w+)\s*=\s*(0x[0-9A-Fa-f_]+|\d+)\s*(?:\{([^{}]*)\})?\s*;"))
            {
                ulong ev = ParseNum(ent.Groups[2].Value);
                ed.Entries.Add(new EnumEntry { Name = ent.Groups[1].Value, Value = ev, Description = ExtractRdlStringProp(ent.Groups[3].Value, "desc") ?? "" });
                ed.Width = Math.Max(ed.Width, Math.Max(1, (int)Math.Ceiling(Math.Log2(ev + 2))));
            }
            block.Enums.Add(ed);
        }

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
        foreach (Match rm in regMatches)
        {
            string rBody = rm.Groups[1].Value;
            string? aliasTarget = rm.Groups[2].Success ? rm.Groups[2].Value : null;
            string rName = rm.Groups[3].Value;
            int arrCount = rm.Groups[4].Success ? int.Parse(rm.Groups[4].Value, CultureInfo.InvariantCulture) : 1;
            ulong rOff = rm.Groups[5].Success ? ParseNum(rm.Groups[5].Value) : autoOff;
            ulong rStride = rm.Groups[6].Success ? ParseNum(rm.Groups[6].Value) : block.AddrStride;

            for (int ai = 0; ai < arrCount; ai++)
            {
                string instName = arrCount > 1 ? $"{rName}_{ai}" : rName;
                ulong instOff = rOff + (ulong)ai * rStride;
                var reg = new RegisterDef
                {
                    Name = instName,
                    Offset = instOff,
                    Width = block.DataWidth,
                    AliasOf = aliasTarget,
                    Kind = Regex.IsMatch(rBody, @"\bcounter\s*(?:=\s*true)?\s*;") ? RegisterKind.Counter : RegisterKind.Standard,
                    Description = ExtractRdlStringProp(rBody, "desc") ?? ExtractRdlStringProp(rBody, "name") ?? ""
                };

                if (Regex.IsMatch(rBody, @"\bparitycheck\s*(?:=\s*true)?\s*;"))
                    reg.Hardening = HardeningKind.ParityEven;
                var hardUdp = ExtractRdlStringProp(rBody, "rf_hardening");
                if (hardUdp is not null) reg.Hardening = ParseHardening(hardUdp);
                var domUdp = ExtractRdlStringProp(rBody, "rf_domain");
                if (domUdp is not null) { reg.ClockDomain = domUdp; reg.CdcKind = CdcKind.McpHandshake; }
                var cdcUdp = ExtractRdlStringProp(rBody, "rf_cdc");
                if (cdcUdp is not null) reg.CdcKind = ParseCdc(cdcUdp);

                var fieldMatches = Regex.Matches(rBody, @"\bfield\s*\{([^{}]*)\}\s*(\w+)\s*\[\s*(\d+)(?:\s*:\s*(\d+))?\s*\](?:\s*=\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;");
                foreach (Match fm in fieldMatches)
                {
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
                    var resetProp = Regex.Match(fBody, @"\breset\s*=\s*(0x[0-9A-Fa-f_]+|\d+)\s*;");
                    if (resetProp.Success) resetVal = ParseNum(resetProp.Groups[1].Value);

                    var acc = ParseRdlAccess(fBody);
                    var hw = ParseRdlHwAccess(fBody, acc);
                    var encM = Regex.Match(fBody, @"\bencode\s*=\s*(\w+)\s*;");

                    reg.Fields.Add(new FieldDef
                    {
                        Name = fName,
                        Msb = msb,
                        Lsb = lsb,
                        DeclaredHigh = Math.Max(a, b),
                        DeclaredLow = Math.Min(a, b),
                        Access = acc,
                        HwAccess = hw,
                        ResetValue = resetVal,
                        EnumType = encM.Success ? encM.Groups[1].Value : null,
                        Description = ExtractRdlStringProp(fBody, "desc") ?? ExtractRdlStringProp(fBody, "name") ?? ""
                    });
                }

                block.Registers.Add(reg);
                autoOff = instOff + rStride;
            }
        }

        return (block, diags);
    }

    private static string? ExtractRdlStringProp(string body, string prop)
    {
        var m = Regex.Match(body, $@"\b{prop}\s*=\s*""([^""]*)""\s*;");
        return m.Success ? m.Groups[1].Value : null;
    }

    private static FieldAccess ParseRdlAccess(string fBody)
    {
        if (Regex.IsMatch(fBody, @"\bonwrite\s*=\s*woclr\s*;") || Regex.IsMatch(fBody, @"\bwoclr\s*(?:=\s*true)?\s*;")) return FieldAccess.W1c;
        if (Regex.IsMatch(fBody, @"\bonwrite\s*=\s*woset\s*;") || Regex.IsMatch(fBody, @"\bwoset\s*(?:=\s*true)?\s*;")) return FieldAccess.W1s;
        if (Regex.IsMatch(fBody, @"\bonwrite\s*=\s*wzc\s*;")) return FieldAccess.W0c;
        if (Regex.IsMatch(fBody, @"\bonwrite\s*=\s*wzs\s*;")) return FieldAccess.W0s;
        if (Regex.IsMatch(fBody, @"\bonwrite\s*=\s*wot\s*;")) return FieldAccess.W1t;
        if (Regex.IsMatch(fBody, @"\bonread\s*=\s*rclr\s*;") || Regex.IsMatch(fBody, @"\brclr\s*(?:=\s*true)?\s*;")) return FieldAccess.Rc;
        if (Regex.IsMatch(fBody, @"\bonread\s*=\s*rset\s*;") || Regex.IsMatch(fBody, @"\brset\s*(?:=\s*true)?\s*;")) return FieldAccess.Rs;
        if (Regex.IsMatch(fBody, @"\bsinglepulse\s*(?:=\s*true)?\s*;")) return FieldAccess.W1p;
        var swm = Regex.Match(fBody, @"\bsw\s*=\s*(\w+)\s*;");
        if (swm.Success)
        {
            return swm.Groups[1].Value.ToLowerInvariant() switch
            {
                "r" => FieldAccess.Ro,
                "w" => FieldAccess.Wo,
                "rw1" => FieldAccess.Wo1,
                _ => FieldAccess.Rw
            };
        }
        return FieldAccess.Rw;
    }

    private static HwAccess ParseRdlHwAccess(string fBody, FieldAccess sw)
    {
        var hwm = Regex.Match(fBody, @"\bhw\s*=\s*(\w+)\s*;");
        if (hwm.Success)
        {
            return hwm.Groups[1].Value.ToLowerInvariant() switch
            {
                "r" => HwAccess.Read,
                "w" => HwAccess.Write,
                "rw" => HwAccess.ReadWrite,
                "na" => HwAccess.None,
                _ => HwAccess.Read
            };
        }
        return sw == FieldAccess.Ro ? HwAccess.Write : HwAccess.Read;
    }

    private static void ApplyYamlRegKv(RegisterDef reg, string k, string v)
    {
        switch (k.ToLowerInvariant())
        {
            case "name": reg.Name = Unquote(v); break;
            case "offset" or "address" or "addr": reg.Offset = ParseNum(v); break;
            case "width": reg.Width = (int)ParseNum(v); break;
            case "description" or "desc": reg.Description = Unquote(v); break;
            case "hardening": reg.Hardening = ParseHardening(Unquote(v)); break;
            case "scrub": reg.Scrub = Unquote(v).Equals("true", StringComparison.OrdinalIgnoreCase); break;
            case "lock": reg.LockName = Unquote(v); break;
            case "domain": reg.ClockDomain = Unquote(v); if (reg.CdcKind == CdcKind.None) reg.CdcKind = CdcKind.McpHandshake; break;
            case "cdc": reg.CdcKind = ParseCdc(Unquote(v)); break;
            case "cdc_stages": reg.CdcStages = (int)ParseNum(v); break;
        }
    }

    private static void ApplyYamlFieldKv(FieldDef f, string k, string v)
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
            case "access" or "sw": f.Access = ParseAccess(Unquote(v)); break;
            case "hw" or "hardware": f.HwAccess = ParseHw(Unquote(v)); break;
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

    private static ulong ParseNum(string s)
    {
        s = Unquote(s).Replace("_", "");
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        if (s.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return Convert.ToUInt64(s[2..], 2);
        return ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0UL;
    }

    private static ulong ParseUlong(JsonElement el) =>
        el.ValueKind == JsonValueKind.Number ? el.GetUInt64() : ParseNum(el.GetString() ?? "0");

    private static Endianness ParseEndian(string? s) =>
        s?.Equals("big", StringComparison.OrdinalIgnoreCase) == true ? Endianness.Big : Endianness.Little;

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
        "auto_relock" or "auto_relock_after_write" => LockMode.AutoRelockAfterWrite,
        "lock_until_reset" or "regwen" => LockMode.LockUntilReset,
        _ => LockMode.Sticky
    };

    private static HardeningKind ParseHardening(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "parity" or "parity_even" => HardeningKind.ParityEven,
        "parity_odd" => HardeningKind.ParityOdd,
        "secded" or "secded_hsiao" or "hsiao" => HardeningKind.SecdedHsiao,
        "secded_hamming" or "hamming" => HardeningKind.SecdedHamming,
        "tmr" => HardeningKind.Tmr,
        "shadow" or "shadowed" => HardeningKind.Shadow,
        _ => HardeningKind.None
    };

    private static CdcKind ParseCdc(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "sync_ff" or "2ff" => CdcKind.SyncFf,
        "toggle" or "toggle_pulse" => CdcKind.TogglePulse,
        "gray" => CdcKind.Gray,
        "mcp" or "mcp_handshake" => CdcKind.McpHandshake,
        "mailbox" or "bus_mailbox" => CdcKind.Mailbox,
        _ => CdcKind.None
    };

    private static FieldAccess ParseAccess(string? s) => (s ?? "").ToLowerInvariant() switch
    {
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
        "ro_const" or "const" => FieldAccess.RoConst,
        _ => FieldAccess.Rw
    };

    private static HwAccess ParseHw(string? s) => (s ?? "").ToLowerInvariant() switch
    {
        "w" or "wo" or "i" => HwAccess.Write,
        "rw" or "io" => HwAccess.ReadWrite,
        "set" => HwAccess.Set,
        "clear" or "clr" => HwAccess.Clear,
        "none" or "n" => HwAccess.None,
        _ => HwAccess.Read
    };
}
