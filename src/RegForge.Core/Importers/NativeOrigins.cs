using System.Globalization;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using RegForge.Core.Translators;

namespace RegForge.Core.Importers;

public static partial class SpecImporters
{
    // Both exchange v1 and the rf_buses UDP carry enum names. Numeric
    // spellings and duplicate selections must fail in both profiles.
    internal static void ReadBusNames(RegisterBlock block, IEnumerable<string?> names)
    {
        block.Buses.Clear();
        foreach (var label in names)
        {
            if (!Enum.TryParse<BusProtocol>(label, true, out var protocol) ||
                !Enum.IsDefined(protocol) || !protocol.ToString().Equals(label, StringComparison.OrdinalIgnoreCase) ||
                block.Buses.Contains(protocol))
                throw new InvalidDataException($"Invalid or duplicate bus {label}.");
            block.Buses.Add(protocol);
        }
        if (block.Buses.Count == 0) throw new InvalidDataException("Expected at least one bus.");
    }

    // The direct compiler has no loss-approval step. Only registry reads can
    // return a model accompanied by an explicit record of omitted properties.
    internal static ExchangeMap ReadNativeTranslation(string format, string text, string file)
    {
        var map = new ExchangeMap(new RegisterBlock { AutoHealth = false });
        var (_, diagnostics) = format is "rdl" or "systemrdl" or "peakrdl"
            ? ReadRdl(text, file, map)
            : ReadHdlSignals(text, file, map);
        if (diagnostics.Count != 0)
            throw new InvalidDataException(string.Join(Environment.NewLine, diagnostics));
        return map;
    }

    // Flattening moves regfile names and offsets. Inspect each original body
    // first so statements between registers cannot disappear during rewriting.
    private static void CheckRdlRegfile(string item, int start, string prefix, int depth,
        Func<int, SourceSpan> at, ExchangeMap? ledger, List<string> strings, ref SourceSpan current)
    {
        current = at(start);
        var file = Regex.Match(item, @"^regfile\s*\{([\s\S]*)\}\s*(\w+)\s*(?:@\s*(?:0x[\da-fA-F_]+|\d+))?\s*;$");
        if (!file.Success || depth > 64) throw new InvalidDataException("Unsupported SystemRDL regfile.");
        string path = prefix + file.Groups[2].Value;
        foreach (var (nested, index) in RdlStatements(file.Groups[1].Value))
        {
            int location = start + file.Groups[1].Index + index;
            if (Regex.IsMatch(nested, @"^regfile\b"))
                CheckRdlRegfile(nested, location, path + "_", depth + 1, at, ledger, strings, ref current);
            else if (!Regex.IsMatch(nested, @"^reg\s*(?:\w+\s*)?\{"))
            {
                current = at(location);
                OmittedRdlScalar(nested, path, current, ledger, strings);
            }
        }
    }

    private static void OmittedRdlScalar(string item, string path, SourceSpan span, ExchangeMap? ledger, List<string> strings)
    {
        var match = Regex.Match(item, @"^([A-Za-z_]\w*)(?:\s*=\s*(\w+|""\d+""))?\s*;$");
        if (ledger == null || !match.Success)
            throw new InvalidDataException($"Unsupported declaration in {path}: {item[..Math.Min(80, item.Length)]}");
        string value = match.Groups[2].Success ? match.Groups[2].Value : "true";
        if (value.StartsWith('"')) value = strings[int.Parse(value.AsSpan(1, value.Length - 2), CultureInfo.InvariantCulture)];
        ledger.Losses.Add(new(path, match.Groups[1].Value, value, "omitted") { Location = span });
    }

    // Parse each statement at its own scope. Looking for property substrings
    // across a whole register would also match the properties of its fields.
    private static Dictionary<string, string> RdlProperties(string source, List<string> strings,
        string path, bool field, Func<int, SourceSpan> at, ExchangeMap? ledger, ref SourceSpan current)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        var declaration = current;
        foreach (var (item, index) in RdlStatements(source))
        {
            if (!field && Regex.IsMatch(item, @"^field\s*\{")) continue;
            current = at(index);
            var match = Regex.Match(item, @"^([A-Za-z_]\w*)(?:\s*=\s*(\w+|""\d+""))?\s*;$");
            if (!match.Success)
                throw new InvalidDataException($"Unsupported property {item} in {path}.");
            string key = match.Groups[1].Value;
            string literal = match.Groups[2].Success ? match.Groups[2].Value : "true";
            bool quoted = literal.StartsWith('"');
            string value = quoted ? strings[int.Parse(literal.AsSpan(1, literal.Length - 2), CultureInfo.InvariantCulture)] : literal;
            if (field && key is "woclr" or "woset" or "rclr" or "rset")
            {
                if (quoted || value is not ("true" or "false"))
                    throw new InvalidDataException($"Invalid {key} in {path}.");
                if (value == "false") continue;
                value = key;
                key = key.StartsWith('r') ? "onread" : "onwrite";
            }
            if (!properties.TryAdd(key, value))
                throw new InvalidDataException($"Repeated property {key} in {path}.");

            string? property = key switch
            {
                "name" or "desc" => "description",
                "regwidth" when !field => "width",
                "counter" when !field => "kind",
                "paritycheck" or "rf_hardening" when !field => "hardening",
                "rf_domain" when !field => "clock",
                "rf_cdc" when !field => "cdc",
                "sw" or "onread" or "onwrite" or "singlepulse" when field => "sw",
                "hw" or "hwset" or "hwclr" when field => "hw",
                "reset" when field => "reset",
                "encode" when field => "enum",
                _ => null
            };
            if (property == null)
            {
                if (ledger == null)
                    throw new InvalidDataException($"Unsupported property {key} in {path}.");
                ledger.Losses.Add(new(path, key, value, "omitted") { Location = current });
                continue;
            }

            bool valid = key switch
            {
                "name" or "desc" or "rf_hardening" or "rf_domain" or "rf_cdc" => quoted,
                "counter" or "paritycheck" or "singlepulse" or "hwset" or "hwclr" => !quoted && value is "true" or "false",
                "regwidth" or "reset" => Regex.IsMatch(literal, @"^(0x[0-9A-Fa-f_]+|\d+)$"),
                _ => !quoted && match.Groups[2].Success
            };
            if (!valid) throw new InvalidDataException($"Invalid {key} in {path}.");
            if (ledger == null) continue;
            // An effect is the rejected operand even when sw/hw follows it.
            if (key is "sw" or "hw" or "name" or "rf_domain")
                ledger.PropertyLocations.TryAdd((path, property), current);
            else if (key is not ("singlepulse" or "hwset" or "hwclr") || value == "true")
                ledger.PropertyLocations[(path, property)] = current;
            if (key == "rf_domain") ledger.PropertyLocations.TryAdd((path, "cdc"), current);
            if (key == "regwidth") ledger.PropertyLocations.TryAdd((ledger.Block.Name, "data_width"), current);
        }
        current = declaration;
        return properties;
    }
}
