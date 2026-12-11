using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Validation;

/// <summary>
/// Enforces aerospace/MISRA-C++:2023 Static-Allocation-Only discipline on generated C++20 headers
/// and embedded flight-software source files. Strips comments and string literals before scanning
/// for forbidden dynamic-memory headers, operators, and allocator calls.
/// </summary>
public static partial class CppStaticAllocChecker
{
    private static readonly string[] ForbiddenHeaders =
    [
        "new", "memory", "vector", "string", "map", "unordered_map",
        "set", "unordered_set", "list", "deque", "forward_list",
        "sstream", "iostream", "fstream", "functional", "thread", "future"
    ];

    private static readonly string[] ForbiddenTokens =
    [
        "new", "delete", "malloc", "calloc", "realloc", "free",
        "aligned_alloc", "strdup", "strndup", "make_unique", "make_shared",
        "allocate_shared", "alloca"
    ];

    public static List<Diagnostic> Verify(string cppSource, string fileName = "<cpp>")
    {
        var diags = new List<Diagnostic>();

        // 1. Check #include directives for dynamic-allocating STL headers
        var lines = cppSource.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var inc = IncludeRegex().Match(lines[i]);
            if (inc.Success)
            {
                string hdr = inc.Groups[1].Value.Trim();
                if (ForbiddenHeaders.Contains(hdr, StringComparer.Ordinal))
                {
                    diags.Add(new Diagnostic(
                        DiagnosticSeverity.Error,
                        "RF_CPP_HEAP_HDR",
                        $"Dynamic-allocation STL header <{hdr}> is forbidden in static-allocation-only C++.",
                        new SourceSpan(fileName, i + 1, 1)));
                }
            }
        }

        // 2. Strip comments, preprocessor poison directives, and string/char literals, then scan tokens
        string stripped = StripCommentsLiteralsAndPragmas(cppSource);
        var strippedLines = stripped.Split('\n');
        for (int i = 0; i < strippedLines.Length; i++)
        {
            foreach (Match m in IdentRegex().Matches(strippedLines[i]))
            {
                string tok = m.Value;
                if (tok == "delete" && IsDeletedFunctionSyntax(strippedLines[i], m.Index))
                    continue; // C++11 `= delete;` disables copy/move — NOT a heap deallocation!
                if (ForbiddenTokens.Contains(tok, StringComparer.Ordinal))
                {
                    diags.Add(new Diagnostic(
                        DiagnosticSeverity.Error,
                        "RF_CPP_HEAP_OP",
                        $"Dynamic allocation construct '{tok}' is forbidden in static-allocation-only C++.",
                        new SourceSpan(fileName, i + 1, m.Index + 1)));
                }
            }
        }

        return diags;
    }

    private static bool IsDeletedFunctionSyntax(string line, int tokenIndex)
    {
        // Match `= delete` (with optional whitespace before `delete`)
        int j = tokenIndex - 1;
        while (j >= 0 && (line[j] == ' ' || line[j] == '\t')) j--;
        return j >= 0 && line[j] == '=';
    }

    private static string StripCommentsLiteralsAndPragmas(string src)
    {
        var sb = new StringBuilder(src.Length);
        int i = 0, n = src.Length;
        bool lineStart = true;

        while (i < n)
        {
            char c = src[i];

            // Skip #pragma GCC poison lines (used by the static-alloc poison guard itself!)
            if (lineStart)
            {
                int ws = i;
                while (ws < n && (src[ws] == ' ' || src[ws] == '\t')) ws++;
                if (ws < n && src[ws] == '#')
                {
                    int end = src.IndexOf('\n', ws);
                    if (end < 0) end = n;
                    string directive = src[ws..end];
                    if (directive.Contains("poison", StringComparison.Ordinal))
                    {
                        sb.Append(' ', end - i);
                        i = end;
                        lineStart = false;
                        continue;
                    }
                }
            }

            if (c == '/' && i + 1 < n && src[i + 1] == '/')
            {
                while (i < n && src[i] != '\n') { sb.Append(' '); i++; }
                continue;
            }
            if (c == '/' && i + 1 < n && src[i + 1] == '*')
            {
                sb.Append("  ");
                i += 2;
                while (i < n)
                {
                    if (src[i] == '*' && i + 1 < n && src[i + 1] == '/')
                    {
                        sb.Append("  ");
                        i += 2;
                        break;
                    }
                    sb.Append(src[i] == '\n' ? '\n' : ' ');
                    i++;
                }
                continue;
            }
            if (c is '"' or '\'')
            {
                char q = c;
                sb.Append(' ');
                i++;
                while (i < n)
                {
                    if (src[i] == '\\' && i + 1 < n) { sb.Append("  "); i += 2; continue; }
                    if (src[i] == q) { sb.Append(' '); i++; break; }
                    sb.Append(src[i] == '\n' ? '\n' : ' ');
                    i++;
                }
                continue;
            }

            sb.Append(c);
            lineStart = (c == '\n');
            i++;
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"^\s*#\s*include\s*[<""]([^>"">]+)[>""]")]
    private static partial Regex IncludeRegex();

    [GeneratedRegex(@"\b[A-Za-z_][A-Za-z0-9_]*\b")]
    private static partial Regex IdentRegex();
}
