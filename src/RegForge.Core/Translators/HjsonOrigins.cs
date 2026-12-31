using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>
/// Source coordinates for regtool -j. Upstream owns validation and values. This
/// optional index retains only member keys, declaration names and nesting from
/// the actual input. Generated array ordinals are never source ordinals.
/// </summary>
internal sealed class HjsonOrigins
{
    private readonly Node _root;
    private readonly Dictionary<(string Kind, string Name), Node> _declarations = [];
    private readonly Dictionary<string, Node> _interrupts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Node> _alerts = new(StringComparer.OrdinalIgnoreCase);

    private HjsonOrigins(Node root, string? top)
    {
        _root = root;
        var registers = root.Get("registers");
        if (registers?.Members.Count > 0)
            registers = top != null ? registers.Get(top) :
                registers.Members.Count == 1 ? registers.Members.Values.Single() : null;
        foreach (var item in registers?.Items ?? [])
        {
            var definition = item.Get("multireg") ?? item.Get("window") ?? item;
            string kind = item.Get("multireg") != null ? "multireg" : item.Get("window") != null ? "window" : "register";
            if (definition.Name is { } name && !_declarations.TryAdd((kind, name), definition))
                throw new FormatException();
        }
        AddSources(root.Get("interrupt_list"), _interrupts);
        AddSources(root.Get("alert_list"), _alerts);

        static void AddSources(Node? array, Dictionary<string, Node> names)
        {
            foreach (var item in array?.Items ?? [])
                if (item.Name is { } name && !names.TryAdd(name, item)) throw new FormatException();
        }
    }

    internal static HjsonOrigins? TryIndex(string text, TranslationOptions options)
    {
        try { return new HjsonOrigins(new Cursor(text, options.SourceName).Read(), options.Top); }
        // A construct outside this coordinate index must never reject a design
        // accepted by regtool or make a partial index look authoritative.
        catch (Exception ex) when (ex is FormatException or JsonException) { return null; }
    }

    internal void TrackBlock(ExchangeMap map)
    {
        map.Block.Span = _root.Get("name")?.Key ?? map.Block.Span;
        _root.Track(map, map.Block.Name);
        if (_root.Get("regwidth")?.Key is { } width)
            map.PropertyLocations[(map.Block.Name, "data_width")] = width;
    }

    internal void TrackWindow(ExchangeMap map, string path, string? name)
    {
        if (name != null && _declarations.TryGetValue(("window", name), out var node) && node.Key is { } token)
            map.PropertyLocations[(path, "window")] = token;
    }

    internal void TrackRegister(ExchangeMap map, RegisterDef word, string template, bool multiple)
    {
        // regtool may prepend INTR_* and ALERT_TEST. Bind these to the
        // originating lists and named fields only if no explicit word exists.
        if (!_declarations.TryGetValue((multiple ? "multireg" : "register", template), out var node))
        {
            string? list = template switch
            {
                "INTR_STATE" or "INTR_ENABLE" or "INTR_TEST" => "interrupt_list",
                "ALERT_TEST" => "alert_list",
                _ => null
            };
            if (multiple || list == null) return;
            var sources = list == "alert_list" ? _alerts : _interrupts;
            if (sources.Count == 0) return;
            word.Span = _root.Get(list)?.Key;
            foreach (var field in word.Fields)
                if (sources.TryGetValue(field.Name, out var source))
                {
                    field.Span = source.Get("name")?.Key;
                    source.Track(map, word.Name + "." + field.Name);
                }
            return;
        }

        word.Span = node.Get("name")?.Key;
        node.Track(map, word.Name);
        if (node.Get("shadowed")?.Key is { } shadow)
            map.PropertyLocations[(word.Name, "hardening")] = shadow;
        if (node.Get("hwext")?.Key is { } external)
            map.PropertyLocations[(word.Name, "external")] = external;
        if (multiple && node.Get("regwen")?.Key is { } gate)
            map.PropertyLocations[(word.Name, "regwen_template")] = gate;

        var fields = node.Get("fields")?.Items;
        if (fields == null) return;
        foreach (var field in word.Fields)
        {
            // Indexed names have exactly one suffix appended by ReadOpenTitan.
            string label = multiple ? field.Name[..field.Name.LastIndexOf('_')] : field.Name;
            var item = fields.FirstOrDefault(f => f.Name == label);
            if (item == null && fields.Count == 1 && fields[0].Name == null) item = fields[0];
            if (item == null) continue;
            string path = word.Name + "." + field.Name;
            field.Span = item.Get("name")?.Key ?? item.Get("bits")?.Key;
            item.Track(map, path);
            if ((item.Get("swaccess") ?? node.Get("swaccess"))?.Key is { } access)
                map.PropertyLocations[(path, "sw")] = map.PropertyLocations[(path, "access")] = access;
            if ((item.Get("hwaccess") ?? node.Get("hwaccess"))?.Key is { } hardware)
                map.PropertyLocations[(path, "hw")] = hardware;
            if ((item.Get("resval") ?? node.Get("resval"))?.Key is { } reset)
                map.PropertyLocations[(path, "reset")] = reset;
            if (item.Get("bits")?.Key is { } bits)
                map.PropertyLocations[(path, "mask")] = bits;
        }
    }

    internal sealed class Node(SourceSpan? key)
    {
        internal SourceSpan? Key => key;
        internal string? Name;
        // The lightweight reader consumes this same syntax tree. Raw ranges
        // preserve object-valued extension payloads without copying subtrees.
        internal string? Scalar;
        internal Range Raw;
        internal readonly List<Node> Items = [];
        internal readonly Dictionary<string, Node> Members = new(StringComparer.Ordinal);
        internal Node? Get(string name) => Members.GetValueOrDefault(name);
        internal void Track(ExchangeMap map, string path)
        {
            foreach (var (name, child) in Members)
                if (child.Key is { } token)
                {
                    map.PropertyLocations[(path, name)] = token;
                    if (map.MetadataLocations.ContainsKey((path, name)))
                        map.MetadataLocations[(path, name)] = token;
                }
        }
    }

    // One-based UTF-16 coordinates. CRLF counts as a single break.
    internal sealed class Cursor(string text, string source, bool lightweight = false)
    {
        private int _offset, _line = 1, _start;
        private char Current => _offset < text.Length ? text[_offset] : '\0';
        private bool Starts(string s) => text.AsSpan(_offset).StartsWith(s, StringComparison.Ordinal);

        private void Advance()
        {
            if (Current == '\0') throw new FormatException();
            char c = text[_offset++];
            if (c is not ('\r' or '\n')) return;
            if (c == '\r' && Current == '\n') _offset++;
            _line++;
            _start = _offset;
        }

        private void Skip()
        {
            while (true)
            {
                if (char.IsWhiteSpace(Current) || Current is ',' or '\uFEFF') Advance();
                else if (Current == '#' || Starts("//"))
                    while (Current is not ('\0' or '\r' or '\n')) Advance();
                else if (Starts("/*"))
                {
                    _offset += 2;
                    while (!Starts("*/")) Advance();
                    _offset += 2;
                }
                else return;
            }
        }

        internal Node Read()
        {
            Skip();
            var root = new Node(null);
            Object(root, 0, Current == '{');
            Skip();
            if (_offset != text.Length) throw new FormatException();
            return root;
        }

        private void Object(Node parent, int depth, bool braced)
        {
            if (braced) Advance();
            Skip();
            while (Current != (braced ? '}' : '\0'))
            {
                var child = new Node(new SourceSpan(source, _line, _offset - _start + 1));
                string key = Token(true);
                Skip();
                if (Current != ':' || !parent.Members.TryAdd(key, child)) throw new FormatException();
                Advance();
                Skip();
                int start = _offset;
                string? value = Value(child, depth + 1);
                if (lightweight)
                {
                    child.Scalar = value;
                    child.Raw = start.._offset;
                }
                if (key == "name") parent.Name = value;
                Skip();
            }
            if (braced) Advance();
        }

        private string? Value(Node node, int depth)
        {
            if (depth > 64) throw new FormatException();
            Skip();
            if (Current == '{') Object(node, depth, true);
            else if (Current == '[')
            {
                Advance();
                Skip();
                while (Current != ']')
                {
                    var item = new Node(null);
                    node.Items.Add(item);
                    Value(item, depth + 1);
                    Skip();
                }
                Advance();
            }
            else return Token(false);
            return null;
        }

        private string Token(bool key)
        {
            int begin = _offset;
            if (Starts("'''"))
            {
                _offset += 3;
                while (!Starts("'''")) Advance();
                _offset += 3;
                return lightweight ? text[(begin + 3)..(_offset - 3)] : "";
            }
            if (Current is '"' or '\'')
            {
                char quote = Current;
                Advance();
                while (Current != quote)
                {
                    if (Current == '\\') Advance();
                    Advance();
                }
                Advance();
                return quote == '"' ? JsonSerializer.Deserialize<string>(text[begin.._offset])!
                    : text[(begin + 1)..(_offset - 1)];
            }
            // Punctuation inside an unquoted Hjson string is literal. Only
            // numbers, booleans and null can end early at commas or comments.
            while (Current is not ('\0' or '\r' or '\n'))
            {
                if (key && (Current == ':' || char.IsWhiteSpace(Current))) break;
                if (!key && (Current is ',' or '}' or ']' or '#' || Starts("//") || Starts("/*")))
                {
                    var prefix = text.AsSpan(begin, _offset - begin).Trim();
                    if (lightweight || prefix is "true" or "false" or "null" ||
                        double.TryParse(prefix, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out _)) break;
                    while (Current is not ('\0' or '\r' or '\n')) Advance();
                    break;
                }
                Advance();
            }
            if (begin == _offset) throw new FormatException();
            return text[begin.._offset].TrimEnd();
        }
    }
}
