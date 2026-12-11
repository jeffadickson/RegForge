using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators;

/// <summary>
/// Applies configurable per-file-type comment headers and footers (@banner / CLI overrides)
/// using the exact native comment syntax of each target artifact (.sv, .hpp, .h, .cs, .py,
/// .vfc, .cameo, .xdc, .sdc, .sby, .html, .md, .adoc, .rst, .tex, .xml, .svg).
/// </summary>
public static class FileBannerFormatter
{
    public static string Wrap(RegisterBlock block, string relativePath, string category, string content)
    {
        var b = block.Banner;
        if (!b.HasAnyContent) return content;

        string ext = Path.GetExtension(relativePath).ToLowerInvariant();
        if (ext == ".json" || ext == ".csv")
            return content; // JSON carries structured _banner metadata; CSV stays RFC 4180 clean

        var (hdrOverride, ftrOverride) = ResolveTargetOverrides(b, ext, category);
        var headerLines = BuildBannerLines(b, block, relativePath, hdrOverride, isHeader: true);
        var footerLines = BuildBannerLines(b, block, relativePath, ftrOverride, isHeader: false);

        if (headerLines.Count == 0 && footerLines.Count == 0)
            return content;

        return ext switch
        {
            ".sv" or ".v" or ".hpp" or ".h" or ".cs" or ".vfc" or ".cameo" or ".rs" or ".scala" =>
                WrapLineComment(content, "//", headerLines, footerLines),
            ".vhd" or ".vhdl" or ".hs" =>
                WrapLineComment(content, "--", headerLines, footerLines),
            ".py" or ".xdc" or ".sdc" or ".ldc" or ".sby" or ".toml" or ".yaml" or ".yml" =>
                WrapLineComment(content, "#", headerLines, footerLines),
            ".tex" =>
                WrapLineComment(content, "%", headerLines, footerLines),
            ".rst" =>
                WrapLineComment(content, "..", headerLines, footerLines),
            ".adoc" =>
                WrapLineComment(content, "//", headerLines, footerLines),
            ".md" or ".html" =>
                WrapHtmlComment(content, headerLines, footerLines, preserveDoctype: ext == ".html"),
            ".xml" or ".svg" =>
                WrapXmlComment(content, headerLines, footerLines),
            _ => content
        };
    }

    private static (string? Header, string? Footer) ResolveTargetOverrides(BannerConfig b, string ext, string category)
    {
        string key = ext switch
        {
            ".sv" or ".v" => category == "testbench" ? "tb" : category == "formal" ? "formal" : "rtl",
            ".hpp" => "cpp",
            ".h" => "c",
            ".py" => "py",
            ".cs" => "cs",
            ".vfc" or ".cameo" or ".sby" => "formal",
            ".xdc" or ".sdc" or ".ldc" => "constraints",
            ".html" or ".md" or ".adoc" or ".rst" or ".tex" or ".xml" or ".svg" => "docs",
            _ => category
        };

        b.TargetHeaders.TryGetValue(key, out string? h);
        b.TargetFooters.TryGetValue(key, out string? f);
        // Also allow exact extension override (e.g. "html", "sv", "hpp")
        string bareExt = ext.TrimStart('.');
        if (b.TargetHeaders.TryGetValue(bareExt, out string? eh)) h = eh;
        if (b.TargetFooters.TryGetValue(bareExt, out string? ef)) f = ef;
        return (h, f);
    }

    private static List<string> BuildBannerLines(
        BannerConfig b, RegisterBlock block, string relativePath, string? targetSpecific, bool isHeader)
    {
        var lines = new List<string>();
        if (isHeader)
        {
            if (!string.IsNullOrWhiteSpace(b.Classification)) lines.Add(b.Classification);
            if (!string.IsNullOrWhiteSpace(b.Copyright)) lines.Add(b.Copyright);
            if (!string.IsNullOrWhiteSpace(b.License)) lines.Add(b.License);
            if (!string.IsNullOrWhiteSpace(b.Author)) lines.Add($"Author: {b.Author}");
            if (!string.IsNullOrWhiteSpace(b.Header))
                lines.AddRange(b.Header.Replace("\r\n", "\n").Split('\n'));
            if (!string.IsNullOrWhiteSpace(targetSpecific))
                lines.AddRange(targetSpecific.Replace("\r\n", "\n").Split('\n'));
            if (lines.Count > 0)
                lines.Add($"File: {relativePath} | Block: {block.Name} v{block.Version} | Schema: 0x{block.SchemaHash:X8}");
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(targetSpecific))
                lines.AddRange(targetSpecific.Replace("\r\n", "\n").Split('\n'));
            if (!string.IsNullOrWhiteSpace(b.Footer))
                lines.AddRange(b.Footer.Replace("\r\n", "\n").Split('\n'));
            if (!string.IsNullOrWhiteSpace(b.Classification) && lines.Count > 0)
                lines.Add(b.Classification);
        }
        return lines;
    }

    private static string WrapLineComment(string content, string prefix, List<string> hdr, List<string> ftr)
    {
        var sb = new StringBuilder(content.Length + 512);
        if (hdr.Count > 0)
        {
            sb.AppendLine($"{prefix} -----------------------------------------------------------------------------");
            foreach (var l in hdr) sb.AppendLine($"{prefix} {l}");
            sb.AppendLine($"{prefix} -----------------------------------------------------------------------------");
        }
        sb.Append(content);
        if (!content.EndsWith('\n')) sb.AppendLine();
        if (ftr.Count > 0)
        {
            sb.AppendLine($"{prefix} -----------------------------------------------------------------------------");
            foreach (var l in ftr) sb.AppendLine($"{prefix} {l}");
            sb.AppendLine($"{prefix} -----------------------------------------------------------------------------");
        }
        return sb.ToString();
    }

    private static string WrapHtmlComment(string content, List<string> hdr, List<string> ftr, bool preserveDoctype)
    {
        var sb = new StringBuilder(content.Length + 512);
        string body = content;
        if (preserveDoctype && content.StartsWith("<!DOCTYPE html>", StringComparison.OrdinalIgnoreCase))
        {
            int nl = content.IndexOf('\n');
            if (nl >= 0)
            {
                sb.AppendLine(content[..nl].TrimEnd('\r'));
                body = content[(nl + 1)..];
            }
        }
        if (hdr.Count > 0)
        {
            sb.AppendLine("<!--");
            foreach (var l in hdr) sb.AppendLine($"  {l.Replace("--", "- -")}");
            sb.AppendLine("-->");
        }
        sb.Append(body);
        if (!body.EndsWith('\n')) sb.AppendLine();
        if (ftr.Count > 0)
        {
            sb.AppendLine("<!--");
            foreach (var l in ftr) sb.AppendLine($"  {l.Replace("--", "- -")}");
            sb.AppendLine("-->");
        }
        return sb.ToString();
    }

    private static string WrapXmlComment(string content, List<string> hdr, List<string> ftr)
    {
        var sb = new StringBuilder(content.Length + 512);
        string body = content;
        if (content.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
        {
            int nl = content.IndexOf('\n');
            if (nl >= 0)
            {
                sb.AppendLine(content[..nl].TrimEnd('\r'));
                body = content[(nl + 1)..];
            }
        }
        if (hdr.Count > 0)
        {
            sb.AppendLine("<!--");
            foreach (var l in hdr) sb.AppendLine($"  {l.Replace("--", "- -")}");
            sb.AppendLine("-->");
        }
        sb.Append(body);
        if (!body.EndsWith('\n')) sb.AppendLine();
        if (ftr.Count > 0)
        {
            sb.AppendLine("<!--");
            foreach (var l in ftr) sb.AppendLine($"  {l.Replace("--", "- -")}");
            sb.AppendLine("-->");
        }
        return sb.ToString();
    }
}
