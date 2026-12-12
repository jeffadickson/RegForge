using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Software;

/// <summary>Native backends share the same saturation and ties-away-from-zero policy.</summary>
internal static class PhysicalCode
{
    // Use floating literals even for integer-valued doubles beyond the signed literal range.
    internal static string Literal(double value)
    {
        string text = value.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
        return text.Contains('.') || text.Contains('E') ? text : text + ".0";
    }

    // C99 and constexpr C++20 cannot depend on a hosted math library. Saturate before
    // casting and round only the fractional part so 2^52 + 1 remains unchanged.
    internal static void EmitC(StringBuilder sb, FieldDef field, string word, string variable, string indent, bool signed)
    {
        ulong sign = 1UL << (field.Width - 1);
        ulong hi = signed ? sign - 1 : field.RawMask;
        string Cast(string type, string expression) => word == "Word"
            ? $"static_cast<{type}>({expression})" : $"({type})({expression})";
        void Line(string text) => sb.AppendLine(indent + text);
        string lo = signed ? Literal(-(double)sign) : "0.0";
        Line($"if (!({variable} > {lo})) return {Cast(word, signed ? $"0x{sign:X}ULL" : "0U")};");
        Line($"if ({variable} >= {Literal(hi)}) return {Cast(word, $"0x{hi:X}ULL")};");
        string integer = signed ? "int64_t" : "uint64_t";
        Line($"const {integer} whole = {Cast(integer, variable)};");
        Line($"const double fraction = {variable} - {Cast("double", "whole")};");
        string adjustment = signed ? "(fraction >= 0.5 ? 1 : (fraction <= -0.5 ? -1 : 0))" : "(fraction >= 0.5 ? 1ULL : 0ULL)";
        string bits = Cast("uint64_t", $"whole + {adjustment}");
        Line($"return {Cast(word, $"{bits} & 0x{field.RawMask:X}ULL")};");
    }

    internal static void EmitRust(StringBuilder sb, FieldDef field, string word, bool signed)
    {
        ulong sign = 1UL << (field.Width - 1);
        ulong hi = signed ? sign - 1 : field.RawMask;
        string lo = signed ? Literal(-(double)sign) : "0.0";
        string integer = signed ? "i64" : "u64";
        sb.AppendLine($"        if sc <= {lo} {{ return 0x{(signed ? sign : 0):X}; }}");
        sb.AppendLine($"        if sc >= {Literal(hi)} {{ return 0x{hi:X}; }}");
        sb.AppendLine($"        let whole = sc as {integer};");
        sb.AppendLine("        let fraction = sc - whole as f64;");
        string negative = signed ? "else if fraction <= -0.5 { -1 } " : "";
        sb.AppendLine($"        let q = whole + if fraction >= 0.5 {{ 1 }} {negative}else {{ 0 }};");
        sb.AppendLine($"        ((q as u64) & 0x{field.RawMask:X}u64) as {word}");
    }

    // The same raw-sorted DRC-validated table drives the freestanding C and Rust APIs.
    // Return knot codes directly to retain all 64 bits even when binary64 cannot.
    internal static void EmitLut(StringBuilder sb, FieldDef field, string word, string name, bool rust)
    {
        var points = field.CalibrationLut;
        string suffix = rust ? field.UnitSuffix.ToLowerInvariant() : field.UnitSuffix;
        string codes = string.Join(", ", points.Select(p => $"0x{p.Raw:X}" + (rust ? "u64" : "ULL")));
        string values = string.Join(", ", points.Select(p => Literal(p.Phys)));
        if (rust)
        {
            string prefix = name.ToUpperInvariant();
            sb.AppendLine($"    const {prefix}_RAW: [u64; {points.Count}] = [{codes}];");
            sb.AppendLine($"    const {prefix}_PHYS: [f64; {points.Count}] = [{values}];");
            sb.AppendLine($"    pub fn {name}_to_{suffix}(raw: {word}) -> f64 {{");
            sb.AppendLine($"        let (x, y) = (&{prefix}_RAW, &{prefix}_PHYS);");
            sb.AppendLine($"        let r = raw as u64 & 0x{field.RawMask:X}u64;");
            sb.AppendLine("""
                    if r <= x[0] { return y[0]; }
                    for i in 1..x.len() {
                        if r == x[i] { return y[i]; }
                        if r < x[i] {
                            let t = (r - x[i-1]) as f64 / (x[i] - x[i-1]) as f64;
                            return y[i-1] + t * (y[i] - y[i-1]);
                        }
                    }
                    y[y.len()-1]
                }
            """);
            sb.AppendLine($"    pub fn {name}_from_{suffix}(v: f64) -> {word} {{");
            sb.AppendLine($"        let (x, y) = (&{prefix}_RAW, &{prefix}_PHYS);");
            sb.AppendLine($$"""
                    let inc = y[1] > y[0];
                    if v == y[0] || (v < y[0]) == inc { return x[0] as {{word}}; }
                    for i in 1..x.len() {
                        if v == y[i] { return x[i] as {{word}}; }
                        if (v < y[i]) == inc {
                            let t = (v - y[i-1]) / (y[i] - y[i-1]);
                            let sc = x[i-1] as f64 + t * (x[i] - x[i-1]) as f64;
                            let whole = sc as u64;
                            return whole.saturating_add(u64::from(sc - whole as f64 >= 0.5)).min(x[i]) as {{word}};
                        }
                    }
                    x[x.len()-1] as {{word}}
                }
            """);
            return;
        }

        sb.AppendLine($"static const uint64_t {name}_raw[] = {{ {codes} }};");
        sb.AppendLine($"static const double {name}_phys[] = {{ {values} }};");
        sb.AppendLine($$"""
            static inline double {{name}}_to_{{suffix}}({{word}} raw) {
                const uint64_t *x = {{name}}_raw;
                const double *y = {{name}}_phys;
                uint64_t r = (uint64_t)raw & 0x{{field.RawMask:X}}ULL;
                if (r <= x[0]) return y[0];
                for (unsigned i = 1; i < {{points.Count}}U; ++i) {
                    if (r == x[i]) return y[i];
                    if (r < x[i]) {
                        double t = (double)(r - x[i-1]) / (double)(x[i] - x[i-1]);
                        return y[i-1] + t * (y[i] - y[i-1]);
                    }
                }
                return y[{{points.Count - 1}}];
            }
            static inline {{word}} {{name}}_from_{{suffix}}(double v) {
                const uint64_t *x = {{name}}_raw;
                const double *y = {{name}}_phys;
                const int inc = y[1] > y[0];
                if (v == y[0] || (v < y[0]) == inc) return ({{word}})x[0];
                for (unsigned i = 1; i < {{points.Count}}U; ++i) {
                    if (v == y[i]) return ({{word}})x[i];
                    if ((v < y[i]) == inc) {
                        double t = (v - y[i-1]) / (y[i] - y[i-1]);
                        double sc = (double)x[i-1] + t * (double)(x[i] - x[i-1]);
                        if (sc >= (double)x[i]) return ({{word}})x[i];
            """);
        EmitC(sb, field, word, "sc", "            ", false);
        sb.AppendLine($"        }}\n    }}\n    return ({word})x[{points.Count - 1}];\n}}");
    }
}
