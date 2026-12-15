using System.Globalization;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>
/// Reconcile regtool's compact JSON model with its independent physical C defines.
/// Only closed hexadecimal integer literals from regtool -D are accepted. No C
/// expressions or user-provided source fragments are evaluated by this reader.
/// </summary>
internal static class OpenTitanResetWords
{
    internal static void Apply(ExchangeMap map, IReadOnlySet<RegisterDef> repeated, string header)
    {
        SemanticRegisterCheck.Validate(map);
        string Prefix(RegisterDef word) => $"{map.Block.Name}_{word.Name}_REG_".ToUpperInvariant();
        // Scope the check to the requested interface. Unrelated fields may also have
        // names ending in _REG_OFFSET but those defines have different syntax.
        var definitions = new Dictionary<string, ulong?>(StringComparer.Ordinal);
        foreach (var word in map.Block.Registers)
        {
            string prefix = Prefix(word);
            definitions.Add(prefix + "OFFSET", null);
            definitions.Add(prefix + "RESVAL", null);
        }
        // gen_define wraps long macro names with a line continuation after the name.
        using var lines = new StringReader(header.ReplaceLineEndings("\n").Replace("\\\n", ""));
        while (lines.ReadLine() is { } line)
        {
            if (!line.StartsWith("#define ", StringComparison.Ordinal)) continue;
            var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2) continue;
            string key = tokens[1];
            if (!definitions.TryGetValue(key, out var previous)) continue;
            bool reset = key.EndsWith("_REG_RESVAL", StringComparison.Ordinal);
            if (tokens.Length != 3 || !tokens[2].StartsWith("0x", StringComparison.Ordinal) ||
                reset && !tokens[2].EndsWith('u'))
                throw new InvalidDataException($"Unexpected regtool -D definition for {key}.");
            var hex = tokens[2].AsSpan(2);
            if (reset) hex = hex[..^1];
            if (previous.HasValue || !ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong value))
                throw new InvalidDataException($"Invalid or duplicate regtool -D definition for {key}.");
            definitions[key] = value;
        }

        ulong Require(string key) => definitions[key] ??
            throw new InvalidDataException($"Missing regtool -D definition for {key}.");

        // Validate the complete interface before updating any field. In particular,
        // bits in unmodeled padding cannot be represented by silently dropping them.
        var changes = new List<(FieldDef Field, ulong Value)>();
        foreach (var word in map.Block.Registers)
        {
            string prefix = Prefix(word);
            if (Require(prefix + "OFFSET") != word.Offset)
                throw new InvalidDataException($"regtool -D disagrees with the address of {word.Name}.");
            ulong expected = Require(prefix + "RESVAL");
            // The header fills unknown fields with zero. These placeholders
            // cannot establish a numeric reset for an unspecified field.
            if ((expected & word.UnknownResetMask) != 0)
                throw new InvalidDataException($"regtool -D sets unknown reset bits on {word.Name}.");
            ulong known = 0;
            foreach (var field in word.Fields)
                if (field.ResetOrUnknown is ulong value) known |= value << field.Lsb;
            if (known == expected) continue;
            if (!repeated.Contains(word))
                throw new InvalidDataException($"regtool -D disagrees with the reset of {word.Name}.");

            ulong rebuilt = 0;
            foreach (var field in word.Fields)
            {
                if (!field.ResetOrUnknown.HasValue) continue;
                ulong reset = (expected >> field.Lsb) & field.RawMask;
                rebuilt |= reset << field.Lsb;
                changes.Add((field, reset));
            }
            if (rebuilt != expected)
                throw new InvalidDataException($"regtool -D sets unmodeled reset bits on {word.Name}.");
        }
        foreach (var change in changes) change.Field.ResetValue = change.Value;
    }
}
