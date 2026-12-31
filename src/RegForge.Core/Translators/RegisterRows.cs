using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;
using RegForge.Core.Model;
using static RegForge.Core.Translators.TranslationRegistry;

namespace RegForge.Core.Translators;

/// <summary>Both inputs feed one typed row mapper. Accept the published RegForge CSV column names.</summary>
internal static class RegisterRows
{
    internal static ExchangeMap Csv(Stream source, TranslationOptions options)
    {
        using var parser = new TextFieldParser(source, new UTF8Encoding(false, true), true, true)
        {
            TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        IEnumerable<string[]> Rows()
        {
            while (!parser.EndOfData)
                yield return parser.ReadFields() ?? throw new InvalidDataException("Incomplete CSV record.");
        }
        try { return Read(Rows(), options); }
        catch (MalformedLineException e) { throw new InvalidDataException($"CSV row {e.LineNumber}: {e.Message}", e); }
    }

    internal static ExchangeMap Workbook(Stream source, TranslationOptions options)
    {
        using var book = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
        XNamespace s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XDocument Load(string name)
        {
            var part = book.GetEntry(name) ?? throw new InvalidDataException($"Missing XLSX part {name}.");
            if (part.Length > 32 * 1024 * 1024) throw new InvalidDataException($"Oversized XLSX part {name}.");
            using var stream = part.Open();
            return MapSchema.Parse(stream);
        }
        string CellText(XElement e) => string.Concat(e.Descendants(s + "t").Select(t => t.Value));
        List<string> strings = book.GetEntry("xl/sharedStrings.xml") == null ? [] :
            Load("xl/sharedStrings.xml").Descendants(s + "si").Select(CellText).ToList();
        var sheets = Load("xl/workbook.xml").Descendants(s + "sheet")
            .Where(e => options.Top == null || (string?)e.Attribute("name") == options.Top).ToArray();
        if (sheets.Length != 1 || sheets[0].Attribute(rel + "id") is not { } id)
            throw new InvalidDataException("Select exactly one worksheet with --top.");
        var refs = Load("xl/_rels/workbook.xml.rels").Descendants()
            .Where(e => e.Name.LocalName == "Relationship" && (string?)e.Attribute("Id") == id.Value).ToList();
        if (refs.Count != 1 || refs[0].Attribute("TargetMode")?.Value == "External" ||
            refs[0].Attribute("Target") is not { } target)
            throw new InvalidDataException("Missing or external worksheet target.");
        string path = target.Value.StartsWith('/') ? target.Value[1..] : "xl/" + target.Value;
        if (!path.StartsWith("xl/worksheets/", StringComparison.Ordinal) || path.Contains("..", StringComparison.Ordinal))
            throw new InvalidDataException($"Invalid worksheet target {path}.");
        string sheet = (string?)sheets[0].Attribute("name") ?? "worksheet";
        int rowNumber = 0;
        IEnumerable<string[]> Rows()
        {
            int width = 0;
            foreach (var row in Load(path).Descendants(s + "row"))
            {
                int current = (int?)row.Attribute("r") ?? rowNumber + 1;
                if (current <= rowNumber) throw new InvalidDataException($"Nonascending row {sheet}!{current}.");
                rowNumber = current;
                var cells = new List<string>();
                foreach (var cell in row.Elements(s + "c"))
                {
                    string reference = (string?)cell.Attribute("r") ?? "";
                    var match = Regex.Match(reference, @"^([A-Z]{1,3})[1-9]\d*$");
                    int index = match.Groups[1].Value.Aggregate(0, (n, c) => n * 26 + c - 'A' + 1);
                    if (!match.Success || index > 256 || index <= cells.Count || cell.Element(s + "f") != null ||
                        reference[match.Groups[1].Length..] != rowNumber.ToString(CultureInfo.InvariantCulture))
                        throw new InvalidDataException($"Invalid, duplicate, unordered or formula cell {sheet}!{reference}.");
                    while (cells.Count < index - 1) cells.Add("");
                    string raw = cell.Element(s + "v")?.Value ?? "";
                    string? type = (string?)cell.Attribute("t");
                    string value = type switch
                    {
                        "inlineStr" => CellText(cell),
                        "s" when int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var shared) && shared < strings.Count => strings[shared],
                        "str" => raw,
                        null or "n" when raw.Length <= 15 && raw.All(char.IsAsciiDigit) => raw,
                        _ => throw new InvalidDataException($"Cell {sheet}!{reference} requires exact text or a small unsigned integer.")
                    };
                    cells.Add(value);
                }
                if (cells.Count == 0) continue;
                if (width == 0) width = cells.Count;
                while (cells.Count < width) cells.Add("");
                yield return cells.ToArray();
            }
        }
        return Read(Rows(), options, sheet, () => rowNumber);
    }

    private static ExchangeMap Read(IEnumerable<string[]> rows, TranslationOptions options,
        string? sheet = null, Func<int>? physicalRow = null)
    {
        var block = new RegisterBlock { AutoHealth = false, AddrWidth = 32, Name = "registers" };
        var map = new ExchangeMap(block);
        using var it = rows.GetEnumerator();
        if (!it.MoveNext()) throw new InvalidDataException("Missing column headings.");
        var header = it.Current.Select(s => s.Trim()).ToArray();
        if (header.Length == 0 || header.Any(string.IsNullOrWhiteSpace) ||
            header.Distinct(StringComparer.OrdinalIgnoreCase).Count() != header.Length)
            throw new InvalidDataException("Duplicate or blank column heading.");
        var allowed = "Block,DataWidth,RegOffset,Register,RegReset,Hardening,Scrub,WriteMask,Lock,ClockDomain,CDC,Field,MSB,LSB,Width,SWAccess,HWAccess,FieldReset,EnumType,Units,Description,CopyOf".Split(',');
        foreach (string h in header.Except(allowed, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException($"Unknown column {h}.");
        // Logical CSV record/column or worksheet row/column, both one-based.
        var columns = header.Select((key, i) => (key, i)).ToDictionary(x => x.key, x => x.i + 1, StringComparer.OrdinalIgnoreCase);
        (string Property, string Column)[] policies = [("hardening", "Hardening"), ("scrub", "Scrub"),
            ("write_mask", "WriteMask"), ("lock", "Lock"), ("clock", "ClockDomain"), ("cdc", "CDC")];
        (string Property, string Column)[] attributes = [("sw", "SWAccess"), ("hw", "HWAccess"),
            ("reset", "FieldReset"), ("enum", "EnumType"), ("conversion", "Units"), ("mask", "LSB")];
        // A copy uses the complete definition already read. Subsequent fields on the
        // template would make identical references depend on row order, so reject them.
        var closed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, RegisterDef>(StringComparer.OrdinalIgnoreCase);
        var resets = new Dictionary<RegisterDef, ulong>();
        int number = 1;
        while (it.MoveNext())
        {
            if (++number > 262145 || it.Current.Length != header.Length)
                throw new InvalidDataException($"Invalid column count or row limit at record {number}.");
            var values = header.Zip(it.Current).ToDictionary(pair => pair.First, pair => pair.Second, StringComparer.OrdinalIgnoreCase);
            int line = physicalRow?.Invoke() ?? number;
            void Record(string path, string property, string key)
            {
                if (!string.IsNullOrWhiteSpace(values.GetValueOrDefault(key)))
                    map.PropertyLocations[(path, property)] = new(options.SourceName, line, columns[key]);
            }
            string reading = "Register";
            string? Maybe(string key)
            {
                reading = key;
                return values.GetValueOrDefault(key)?.Trim() is { Length: > 0 } v ? v : null;
            }
            string Location(string key)
            {
                int column = columns.GetValueOrDefault(key);
                if (sheet == null || column == 0) return $"{options.SourceName} record {line}, {key}";
                string letters = "";
                for (; column > 0; column = (column - 1) / 26) letters = (char)('A' + (column - 1) % 26) + letters;
                return $"{options.SourceName} {sheet}!{letters}{line}";
            }
            try
            {
                string Need(string key) => Maybe(key) ?? throw new InvalidDataException($"Missing {key} at record {number}.");
                T Option<T>(string key, T fallback) where T : struct, Enum
                {
                    if (Maybe(key) is not { } text) return fallback;
                    if (Enum.TryParse<T>(text, true, out var parsed) && Enum.IsDefined(parsed) &&
                        parsed.ToString().Equals(text, StringComparison.OrdinalIgnoreCase)) return parsed;
                    throw new InvalidDataException($"Invalid {key} at record {number}.");
                }
                string name = Need("Register");
                string title = Maybe("Block") ?? "registers";
                int width = Integer(Maybe("DataWidth") ?? "32");
                if (number == 2) { block.Name = title; block.DataWidth = width; }
                if (block.DataWidth != width || block.Name != title) throw new InvalidDataException($"Inconsistent block at record {number}.");
                var span = new SourceSpan(options.SourceName, line, columns["Register"]);
                if (number == 2) Record(title, "data_width", "DataWidth");
                if (closed.Contains(name)) throw new InvalidDataException($"Template or copy {name} is already complete.");
                if (Maybe("CopyOf") is { } original)
                {
                    if (byName.ContainsKey(name) || !byName.TryGetValue(original, out var template))
                        throw new InvalidDataException($"Copy {name} requires a distinct name and an earlier register.");
                    var overrides = values.Where(kv => !string.IsNullOrWhiteSpace(kv.Value) &&
                        !new[] { "Block", "DataWidth", "RegOffset", "Register", "CopyOf" }.Contains(kv.Key, StringComparer.OrdinalIgnoreCase));
                    if (overrides.FirstOrDefault().Key is { } conflict)
                    {
                        reading = conflict;
                        throw new InvalidDataException("A copy cannot redefine a field or policy.");
                    }
                    var copy = new RegisterDef
                    {
                        Name = name, Offset = Number(Need("RegOffset")), Span = span, Width = width,
                        Hardening = template.Hardening, Scrub = template.Scrub, WriteMask = template.WriteMask,
                        CdcKind = template.CdcKind, ClockDomain = template.ClockDomain, LockName = template.LockName
                    };
                    foreach (var field in template.Fields)
                        copy.Fields.Add(new FieldDef
                        {
                            Name = field.Name, Lsb = field.Lsb, Msb = field.Msb, DeclaredLow = field.DeclaredLow,
                            DeclaredHigh = field.DeclaredHigh, Access = field.Access, HwAccess = field.HwAccess,
                            ResetValue = field.ResetValue, Units = field.Units, Description = field.Description,
                            EnumType = field.EnumType, Span = span
                        });
                    // The copy owns its address. Its policies and fields still come
                    // from the template, which may span several source records.
                    void Inherit(string source, string destination, string property)
                    {
                        if (map.PropertyLocations.TryGetValue((source, property), out var origin))
                            map.PropertyLocations[(destination, property)] = origin;
                    }
                    Record(name, "offset", "RegOffset");
                    Record(name, "width", "DataWidth");
                    foreach (var policy in policies) Inherit(template.Name, name, policy.Property);
                    foreach (var field in template.Fields)
                        foreach (var attribute in attributes)
                            Inherit(template.Name + "." + field.Name, name + "." + field.Name, attribute.Property);
                    closed.Add(original);
                    closed.Add(name);
                    block.Registers.Add(copy);
                    byName.Add(name, copy);
                    continue;
                }
                var definition = new RegisterDef
                {
                    Name = name, Offset = Number(Need("RegOffset")), Width = width, Span = span,
                    Hardening = Option("Hardening", HardeningKind.None), Scrub = bool.Parse(Maybe("Scrub") ?? "false"),
                    WriteMask = Option("WriteMask", WriteMaskMode.ByteStrobe), LockName = Maybe("Lock"),
                    CdcKind = Option("CDC", CdcKind.None), ClockDomain = Maybe("ClockDomain") is "bus_clk" ? null : Maybe("ClockDomain")
                };
                if (!byName.TryGetValue(name, out var r))
                {
                    Record(name, "offset", "RegOffset");
                    Record(name, "width", "DataWidth");
                    foreach (var policy in policies) Record(name, policy.Property, policy.Column);
                    r = definition;
                    block.Registers.Add(r);
                    byName.Add(name, r);
                }
                else if (r.Offset != definition.Offset || r.Hardening != definition.Hardening || r.Scrub != definition.Scrub ||
                    r.WriteMask != definition.WriteMask || r.LockName != definition.LockName || r.ClockDomain != definition.ClockDomain ||
                    r.CdcKind != definition.CdcKind) throw new InvalidDataException($"Conflicting definition of {name} at record {number}.");
                if (Maybe("RegReset") is { } reset)
                {
                    ulong expected = Number(reset);
                    if (resets.TryGetValue(r, out var previous) && previous != expected)
                        throw new InvalidDataException($"Conflicting reset of {name} at record {number}.");
                    resets[r] = expected;
                }
                int first = Integer(Need("LSB"));
                if (first >= width) throw new InvalidDataException("LSB outside register.");
                int last = Integer(Need("MSB"));
                if (last >= width || last < first) throw new InvalidDataException("MSB outside field range.");
                if (Maybe("Width") is { } fieldWidth && Integer(fieldWidth) != last - first + 1)
                    throw new InvalidDataException($"Width mismatch at record {number}.");
                var sw = Access(Need("SWAccess"));
                ulong fieldReset = Number(Need("FieldReset"));
                if (last - first < 63 && fieldReset >> (last - first + 1) != 0)
                    throw new InvalidDataException("Reset exceeds field width.");
                r.Fields.Add(new FieldDef
                {
                    Name = Need("Field"), Msb = last, Lsb = first, DeclaredHigh = last, DeclaredLow = first, Access = sw,
                    HwAccess = Option("HWAccess", DefaultHardware(sw)), ResetValue = fieldReset, Span = new(options.SourceName, line, columns.GetValueOrDefault("Field")),
                    EnumType = Maybe("EnumType"), Units = Maybe("Units"), Description = values.GetValueOrDefault("Description", "")
                });
                string path = r.Name + "." + r.Fields[^1].Name;
                foreach (var attribute in attributes) Record(path, attribute.Property, attribute.Column);
            }
            catch (Exception e) when (e is InvalidDataException or FormatException or OverflowException)
            {
                throw new InvalidDataException($"{Location(reading)}: {e.Message}", e);
            }
        }
        foreach (var (register, reset) in resets)
            if (register.ResetValue != reset) throw new InvalidDataException($"Register and field resets differ on {register.Name}.");
        return map;
    }

    internal static string Write(ExchangeMap map, TranslationOptions options)
    {
        var sb = new StringBuilder("Block,DataWidth,RegOffset,Register,Field,MSB,LSB,SWAccess,HWAccess,FieldReset,Description\n");
        foreach (var r in map.Block.Registers)
        foreach (var f in r.Fields)
        {
            string quoted = "\"" + f.Description.Replace("\"", "\"\"") + "\"";
            sb.AppendLine(FormattableString.Invariant($"{map.Block.Name},{map.Block.DataWidth},0x{r.Offset:X},{r.Name},{f.Name},{f.Msb},{f.Lsb},{f.Access},{f.HwAccess},0x{f.ResetValue:X},{quoted}"));
        }
        return sb.ToString();
    }
}
