using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using RegForge.Core.Translators;

namespace RegForge.Core.Importers;

public static partial class SpecImporters
{
    // Skip strings and multiline comments before recognizing the first real line comment.
    private static string AnnotatedLine(string text, ref bool blockComment)
    {
        bool quoted = false;
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i], next = i + 1 < text.Length ? text[i + 1] : '\0';
            if (blockComment)
            {
                if (c == '*' && next == '/') { blockComment = false; i++; sb.Append(' ', i + 1 - sb.Length); }
                continue;
            }
            if (quoted)
            {
                if (c == '\\') i++;
                else if (c == '"') { quoted = false; sb.Append(' ', i + 1 - sb.Length); }
                continue;
            }
            if (c == '"') { quoted = true; sb.Append(' '); continue; }
            if (c == '/' && next == '*') { blockComment = true; i++; continue; }
            if (c == '/' && next == '/' || c == '-' && next == '-')
            {
                if (text.AsSpan(i + 2).TrimStart().StartsWith("@regforge", StringComparison.OrdinalIgnoreCase))
                    return sb.Append(text[i..]).ToString();
                break;
            }
            sb.Append(c);
        }
        return "";
    }

    // Match against the masked line without changing its UTF-16 offsets.
    private static Dictionary<string, string> HdlOptions(Group options, SourceSpan line,
        Dictionary<string, SourceSpan> tokens, List<Diagnostic> diagnostics, params string[] allowed)
    {
        string text = options.Value;
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int cursor = 0;
        foreach (Match m in Regex.Matches(text, @"\G[\s,]*(\w+)\s*=\s*(""[^""]*""|[\w]+)"))
        {
            string key = m.Groups[1].Value;
            tokens[key] = line with { Column = options.Index + m.Groups[1].Index + 1 };
            if (!allowed.Contains(key, StringComparer.OrdinalIgnoreCase) || !result.TryAdd(key, Unquote(m.Groups[2].Value)))
                diagnostics.Add(new(DiagnosticSeverity.Error, "RF212", $"Unknown or duplicate HDL annotation option {key}.", tokens[key]));
            cursor = m.Index + m.Length;
        }
        if (!string.IsNullOrWhiteSpace(text[cursor..])) throw new InvalidDataException("Malformed HDL annotation options.");
        return result;
    }

    private static (RegisterBlock Block, List<Diagnostic> Diagnostics) ReadHdlSignals(string source, string file, ExchangeMap? ledger = null)
    {
        string name = file == "<hdl>" ? "registers" : Path.GetFileNameWithoutExtension(file);
        var b = ledger?.Block ?? new RegisterBlock { AutoHealth = false };
        b.Name = name;
        var diagnostics = new List<Diagnostic>();
        bool comment = false, header = false;
        ulong cursor = 0;
        int index = 0;
        foreach (var raw in source.ReplaceLineEndings("\n").Split('\n'))
        {
            index++;
            string line = AnnotatedLine(raw, ref comment);
            if (line.Length == 0) continue;
            var span = new SourceSpan(file, index, line.Length - line.TrimStart().Length + 1);
            b.Span ??= span;
            var tokens = new Dictionary<string, SourceSpan>(StringComparer.OrdinalIgnoreCase);
            try
            {
                int prior = diagnostics.Count;
                var h = Regex.Match(line, @"(?:--|//)\s*@regforge_block\b(.*)$", RegexOptions.IgnoreCase);
                if (h.Success)
                {
                    if (header || b.Registers.Count != 0) throw new InvalidDataException("Place one block header before any signals.");
                    header = true;
                    var attributes = HdlOptions(h.Groups[1], span, tokens, diagnostics, "name", "data_width");
                    if (diagnostics.Count != prior) continue;
                    b.Name = attributes.GetValueOrDefault("name", b.Name);
                    b.DataWidth = TranslationRegistry.Integer(attributes.GetValueOrDefault("data_width", "32"));
                    if (ledger != null && tokens.TryGetValue("data_width", out var width))
                        ledger.PropertyLocations[(b.Name, "data_width")] = width;
                    if (b.DataWidth is < 4 or > 64) throw new InvalidDataException("Invalid HDL annotation bus width.");
                    continue;
                }
                var tag = Regex.Match(line, @"(?:--|//)\s*@regforge\s+(\w+)(.*)$", RegexOptions.IgnoreCase);
                if (!tag.Success) throw new InvalidDataException("Expected an access mode after @regforge.");
                var opts = HdlOptions(tag.Groups[2], span, tokens, diagnostics, "offset", "desc", "hardening", "reset", "hw");
                if (diagnostics.Count != prior) continue;
                string declaration = line[..tag.Index];
                var signal = Regex.Match(declaration, @"^\s*(?:logic|reg|wire)\s*(?:\[\s*(?<high>\d+)\s*:\s*(?<low>\d+)\s*\])?\s*(?<id>\w+)\s*;\s*$");
                if (!signal.Success)
                    signal = Regex.Match(declaration, @"^\s*signal\s+(?<id>\w+)\s*:\s*std_logic(?:_vector\s*\(\s*(?<high>\d+)\s+downto\s+(?<low>\d+)\s*\))?\s*;\s*$", RegexOptions.IgnoreCase);
                if (!signal.Success) throw new InvalidDataException("Expected a single annotated scalar or constant-range HDL declaration.");
                string id = signal.Groups["id"].Value.ToUpperInvariant();
                if (b.Registers.Any(r => r.Name == id)) throw new InvalidDataException($"Duplicate HDL signal {id}.");
                int high = signal.Groups["high"].Success ? TranslationRegistry.Integer(signal.Groups["high"].Value) : 0;
                int low = signal.Groups["low"].Success ? TranslationRegistry.Integer(signal.Groups["low"].Value) : 0;
                if (low > high || high >= b.DataWidth) throw new InvalidDataException($"Invalid range on {id}.");
                var access = ParseAccess(tag.Groups[1].Value) ?? throw new InvalidDataException($"Unknown access on {id}.");
                var hw = opts.TryGetValue("hw", out string? value)
                    ? ParseHw(value) ?? throw new InvalidDataException($"Unknown hardware access on {id}.")
                    : TranslationRegistry.DefaultHardware(access);
                var hardening = ParseHardening(opts.GetValueOrDefault("hardening"));
                if (hardening == HardeningKind.None && !opts.GetValueOrDefault("hardening", "none").Equals("none", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Unknown hardening on {id}.");
                var register = new RegisterDef
                {
                    Name = id, Width = b.DataWidth, Offset = opts.TryGetValue("offset", out var s) ? TranslationRegistry.Number(s) : cursor,
                    Description = opts.GetValueOrDefault("desc", $"Inline-annotated register {id}"), Span = span,
                    Hardening = hardening, Scrub = hardening is HardeningKind.Tmr or HardeningKind.SecdedHsiao
                };
                register.Fields.Add(new FieldDef
                {
                    Name = id, Lsb = low, Msb = high, DeclaredLow = low, DeclaredHigh = high, Span = span,
                    ResetValue = TranslationRegistry.Number(opts.GetValueOrDefault("reset", "0")),
                    Access = access, HwAccess = hw, Description = register.Description
                });
                if (ledger != null)
                {
                    void Record(string path, string property, string key)
                    {
                        if (tokens.TryGetValue(key, out var token))
                            ledger.PropertyLocations[(path, property)] = token;
                    }
                    string field = id + "." + id;
                    ledger.PropertyLocations[(field, "sw")] = new(file, index, tag.Groups[1].Index + 1);
                    if (signal.Groups["high"].Success)
                        ledger.PropertyLocations[(field, "mask")] = new(file, index, signal.Groups["high"].Index + 1);
                    if (ledger.PropertyLocations.TryGetValue((b.Name, "data_width"), out var wordWidth))
                        ledger.PropertyLocations[(id, "width")] = wordWidth;
                    Record(field, "hw", "hw");
                    Record(field, "reset", "reset");
                    Record(id, "offset", "offset");
                    Record(id, "hardening", "hardening");
                    Record(id, "scrub", "hardening");
                }
                cursor = checked(register.Offset + b.AddrStride);
                b.Registers.Add(register);
            }
            catch (Exception e) when (e is InvalidDataException or OverflowException or FormatException)
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, "RF212", e.Message, span));
            }
        }
        if (b.Registers.Count == 0 && diagnostics.Count == 0)
            diagnostics.Add(new(DiagnosticSeverity.Error, "RF212", "No annotated HDL signals."));
        return (b, diagnostics);
    }
}
