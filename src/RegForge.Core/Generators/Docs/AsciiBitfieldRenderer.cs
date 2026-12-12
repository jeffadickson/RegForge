using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Docs;

/// <summary>
/// Renders compact, publication-clean ASCII bitfield layout diagrams for embedding
/// directly inside generated C++20, C99, Rust, SystemVerilog, and VHDL-2008 comments!
/// </summary>
public static class AsciiBitfieldRenderer
{
    public static string Render(RegisterDef reg, string prefix = "// ")
    {
        if (reg.Fields.Count == 0) return "";

        // Build contiguous segments from MSB (Width-1) down to LSB (0), including reserved gaps
        var segs = new List<(int Hi, int Lo, string Name, string Info)>();
        var ordered = reg.Fields.OrderByDescending(f => f.Msb).ToList();
        int cursor = reg.Width - 1;
        foreach (var f in ordered)
        {
            if (f.Msb < cursor)
                segs.Add((cursor, f.Msb + 1, "rsvd", "--"));
            string acc = f.Access.ToString().ToUpperInvariant();
            string info = f.PhysMin is { } pm && f.PhysMax is { } px
                ? $"{acc} {pm:G4}..{px:G4}{f.Units ?? ""}"
                : !string.IsNullOrEmpty(f.Units) ? $"{acc} ({f.Units})" : acc;
            segs.Add((f.Msb, f.Lsb, f.Name, info));
            cursor = f.Lsb - 1;
        }
        if (cursor >= 0)
            segs.Add((cursor, 0, "rsvd", "--"));

        // Wrap into rows of at most 6 segments so comments stay <= ~100 columns wide
        var sb = new StringBuilder();
        const int maxColsPerRow = 6;
        for (int start = 0; start < segs.Count; start += maxColsPerRow)
        {
            var row = segs.Skip(start).Take(maxColsPerRow).ToList();
            var widths = row.Select(s =>
            {
                string bitHdr = s.Hi == s.Lo ? $"[{s.Hi}]" : $"[{s.Hi}:{s.Lo}]";
                return Math.Max(6, Math.Max(bitHdr.Length, Math.Max(s.Name.Length, s.Info.Length)) + 2);
            }).ToList();

            string border = "+" + string.Join("+", widths.Select(w => new string('-', w))) + "+";
            string bitRow = "|" + string.Join("|", row.Select((s, idx) => Center(s.Hi == s.Lo ? $"[{s.Hi}]" : $"[{s.Hi}:{s.Lo}]", widths[idx]))) + "|";
            string namRow = "|" + string.Join("|", row.Select((s, idx) => Center(s.Name, widths[idx]))) + "|";
            string infRow = "|" + string.Join("|", row.Select((s, idx) => Center(s.Info, widths[idx]))) + "|";

            sb.AppendLine($"{prefix}{border}");
            sb.AppendLine($"{prefix}{bitRow}");
            sb.AppendLine($"{prefix}{border}");
            sb.AppendLine($"{prefix}{namRow}");
            sb.AppendLine($"{prefix}{infRow}");
            sb.AppendLine($"{prefix}{border}");
        }
        return sb.ToString();
    }

    private static string Center(string text, int width)
    {
        if (text.Length >= width) return text[..width];
        int pad = width - text.Length;
        int left = pad / 2;
        return new string(' ', left) + text + new string(' ', pad - left);
    }
}
