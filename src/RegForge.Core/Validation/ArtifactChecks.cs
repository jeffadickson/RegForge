using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>Read each representation as a consumer, without invoking the corresponding emitter.</summary>
internal static partial class ArtifactChecks
{
    internal static string Compare(RegisterBlock b, IReadOnlyList<GeneratedFile> files, EmitTargets targets)
    {
        var paths = files.ToDictionary(f => f.RelativePath, f => f.Content);
        var checkedKinds = new List<string>();
        var verified = new HashSet<string>(StringComparer.Ordinal);
        void Check(EmitTargets flag, string path, Action<string> inspect)
        {
            if (!targets.HasFlag(flag) && !paths.ContainsKey(path)) return;
            Require(paths.ContainsKey(path), $"Missing {path}.");
            inspect(paths[path]);
            verified.Add(path);
            checkedKinds.Add(flag.ToString());
        }
        string name = b.Name;
        if (targets.HasFlag(EmitTargets.Verilog))
        {
            Require(paths.ContainsKey($"rtl/{name}_regblock.sv"), "Missing register RTL.");
            if (b.HasAnyShadow || b.HasAnyParity || b.HasAnySecded || b.HasAnyTmr)
                Require(paths.ContainsKey($"rtl/{name}_hardening_prims.sv"), "Missing hardening RTL.");
            if (b.HasAnyCdc || b.CdcBridge)
                Require(paths.ContainsKey($"rtl/{name}_cdc_prims.sv"), "Missing CDC RTL.");
        }
        Check(EmitTargets.RegMapJson, $"config/{name}.regmap.json", text => Json(b, text));
        Check(EmitTargets.CHeader, $"sw/c/{name}_regs.h", text => Header(b, text, false));
        Check(EmitTargets.Cpp, $"sw/cpp/{name}_regs.hpp", text => Header(b, text, true));
        Check(EmitTargets.Markdown, $"docs/{name}_datasheet.md", text =>
        {
            foreach (var r in b.Registers)
            {
                Has(text, $"| `0x{r.Offset:X}` | [`{r.Name}`]", r.Name);
                string section = Section(text, $"### `{r.Name}`", "\n### `");
                Has(section, $"`0x{r.Offset:X}` | **Reset:** `0x{r.ResetValue:X}`", r.Name);
                foreach (var f in r.Fields)
                {
                    string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                    Has(section, $"| `{bits}` | `{f.Name}` | `{Upper(f.Access)}` | `{Upper(f.HwAccess)}` | `0x{f.ResetValue:X}` |", f.Name);
                }
            }
        });
        Check(EmitTargets.Html, $"docs/{name}_datasheet.html", text =>
        {
            Manual(b, text, "html");
            foreach (var r in b.Registers)
                Has(text, $"href=\"#reg-{r.Name}\"><span>{r.Name}</span><span class=\"nav-off\">0x{r.Offset:X}</span>", r.Name);
        });
        Check(EmitTargets.Csv, $"docs/{name}_registers.csv", text =>
        {
            foreach (var r in b.Registers)
            foreach (var f in r.Fields)
                Has(text, $"0x{r.Offset:X},\"{r.Name}\",0x{r.ResetValue:X},{r.Hardening},{r.Scrub},{r.WriteMask},\"{r.LockName}\",\"{r.ClockDomain ?? "bus_clk"}\",{r.CdcKind},\"{f.Name}\",{f.Msb},{f.Lsb},{f.Width},{Upper(f.Access)},{Upper(f.HwAccess)},0x{f.ResetValue:X},", f.Name);
        });
        Check(EmitTargets.Vhdl, $"rtl/vhdl/{name}_regblock.vhd", text =>
        {
            ForeignBus(b, text, "vhdl");
            foreach (var r in b.Registers)
                Has(text, $"to_unsigned({r.Offset}, {b.AddrWidth})", r.Name);
        });
        Families(b, paths, targets, checkedKinds, verified);
        SequenceFiles(b, paths, targets, checkedKinds, verified);
        foreach (string path in paths.Keys)
            Require(verified.Contains(path), $"No semantic audit for {path}.");
        return $"Semantic comparisons across {verified.Count} outputs: {string.Join(", ", checkedKinds.Distinct())}.";
    }

    private static void Has(string text, string expected, string id) =>
        Require(text.Contains(expected, StringComparison.Ordinal), $"Representation mismatch for {id}: expected {expected}.");

    private static string Section(string text, string start, string boundary)
    {
        int index = text.IndexOf(start, StringComparison.Ordinal);
        Require(index >= 0, $"Missing {start}.");
        int end = text.IndexOf(boundary, index + start.Length, StringComparison.Ordinal);
        return text[index..(end < 0 ? text.Length : end)];
    }

    private static string Upper(object value) => value.ToString()!.ToUpperInvariant();
    private static string Lower(object value) => value.ToString()!.ToLowerInvariant();

    private static void Header(RegisterBlock block, string text, bool cpp)
    {
        string suffix = block.DataWidth > 32 ? "ULL" : "U";
        var macros = new Dictionary<string, string>();
        if (!cpp)
            foreach (var line in text.Split('\n'))
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 3 && parts[0] == "#define" && !parts[1].Contains('('))
                    Require(macros.TryAdd(parts[1], parts[2]), $"Duplicate C definition {parts[1]}.");
            }
        void Value(string section, string symbol, string cppName, string value)
        {
            if (cpp)
                Require(Regex.IsMatch(section, $@"\b{cppName}\s*=\s*{value};"), $"C++ mismatch for {symbol}.");
            else Require(macros.GetValueOrDefault(symbol) == value, $"C mismatch for {symbol}.");
        }
        foreach (var r in block.Registers)
        {
            string prefix = $"{Upper(block.Name)}_{Upper(r.Name)}";
            string body = cpp ? Section(text, $"namespace reg_{Lower(r.Name)} {{", "\nnamespace reg_") : "";
            Value(body, prefix + "_OFFSET", "kOffset", $"0x{r.Offset:X}U");
            Value(body, prefix + "_RESET", "kResetValue", $"0x{r.ResetValue:X}{suffix}");
            foreach (var f in r.Fields)
            {
                string id = prefix + "_" + Upper(f.Name);
                string member = cpp ? Section(body, $"struct {f.Name} {{", "\n    struct ") : "";
                Value(member, id + "_LSB", "kLsb", $"{f.Lsb}U");
                Value(member, id + "_MASK", "kMask", $"0x{Bits(f):X}{suffix}");
                if (cpp) Value(member, id, "kReset", $"0x{f.ResetValue:X}{suffix}");
                else Value(member, id + "_WIDTH", "", $"{f.Width}U");
            }
        }
    }

    private static void Json(RegisterBlock b, string text)
    {
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var root = doc.RootElement;
        var registers = root.GetProperty("registers").EnumerateArray().ToDictionary(r => r.GetProperty("name").GetString()!);
        Require(root.GetProperty("name").GetString() == b.Name && root.GetProperty("schema_hash_u32").GetUInt32() == b.SchemaHash &&
            root.GetProperty("data_width").GetInt32() == b.DataWidth && root.GetProperty("addr_stride").GetUInt64() == b.AddrStride &&
            registers.Count == b.Registers.Count, "Manifest identity or register count mismatch.");
        // A copied schema hash cannot certify the word order or the lane count
        // that the host actually uses when packing a transaction.
        Require(root.GetProperty("addr_width").GetInt32() == b.AddrWidth &&
            root.GetProperty("byte_width").GetInt32() == b.ByteWidth &&
            root.GetProperty("endian").GetString() == Lower(b.Endian) &&
            root.GetProperty("bus_endian").GetString() == Lower(b.BusEndian) &&
            root.GetProperty("bit_order").GetString() == Lower(b.BitOrder), "Manifest bus geometry mismatch.");
        foreach (var r in b.Registers)
        {
            var reg = registers[r.Name];
            void CheckPolicy(string key, AccessCondition? expected)
            {
                bool present = reg.TryGetProperty(key, out var policy);
                Require(expected == null ? !present : present && policy.Deserialize<AccessCondition>(JsonSerializerOptions.Web) == expected,
                    $"Incorrect {key} predicate for {r.Name}.");
            }
            CheckPolicy("read_when", r.ReadCondition);
            bool indexed = reg.TryGetProperty("indirect", out var route);
            Require(r.Indirect == null ? !indexed : indexed && route.Deserialize<IndexedAccess>(JsonSerializerOptions.Web) == r.Indirect,
                $"Incorrect bank mapping for {r.Name}.");
            CheckPolicy("write_when", r.WriteCondition);
            var fields = reg.GetProperty("fields").EnumerateArray().ToDictionary(f => f.GetProperty("name").GetString()!);
            Require(fields.Count == r.Fields.Count && reg.GetProperty("offset").GetUInt64() == r.Offset &&
                reg.GetProperty("width").GetInt32() == r.Width &&
                reg.GetProperty("reset_value").GetUInt64() == r.ResetValue &&
                reg.GetProperty("lock").GetString() == r.LockName &&
                (reg.TryGetProperty("alias_of", out var storage) ? storage.GetString() : null) == r.AliasOf &&
                reg.GetProperty("clock_domain").GetString() == (r.ClockDomain ?? "bus_clk") &&
                reg.GetProperty("cdc").GetString() == Lower(r.CdcKind) &&
                reg.GetProperty("cdc_stages").GetInt32() == r.CdcStages &&
                reg.GetProperty("hardening").GetString() == Lower(r.Hardening) &&
                reg.GetProperty("scrub").GetBoolean() == r.Scrub &&
                reg.GetProperty("scrub_mode").GetString() == Lower(r.ScrubMode) &&
                reg.GetProperty("scrub_period").GetInt32() == r.ScrubPeriod &&
                reg.GetProperty("write_mask").GetString() == Lower(r.WriteMask), $"Manifest mismatch for {r.Name}.");
            foreach (var f in r.Fields)
            {
                var x = fields[f.Name];
                Require(x.GetProperty("lsb").GetInt32() == f.Lsb && x.GetProperty("msb").GetInt32() == f.Msb &&
                    x.GetProperty("width").GetInt32() == f.Width && x.GetProperty("mask").GetUInt64() == Bits(f) &&
                    x.GetProperty("reset_value").GetUInt64() == f.ResetValue && x.GetProperty("access").GetString() == Lower(f.Access) &&
                    x.GetProperty("hw_access").GetString() == Lower(f.HwAccess), $"Manifest mismatch for {r.Name}.{f.Name}.");
            }
        }
    }
}
