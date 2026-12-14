using System.Text.RegularExpressions;
using RegForge.Core.Analysis;
using RegForge.Core.Model;

namespace RegForge.Core.Validation;

/// <summary>Read emitted declarations independently of the source generator's scope tree.</summary>
public static class BindingAudit
{
    // These simple line grammars only accept declarations emitted by the four system backends.
    // Depth identifies the owner even when several instances use the same register and field.
    private static readonly (string Kind, string Root, string Owner, string Field)[] Grammars =
    [
        ("soc-cs", "public static class ", @"public (?:static )?RfScope\d+ (\w+) => default;", @"public RfField (\w+) => new\((.*)\);"),
        ("soc-cpp", "namespace ", @"namespace (\w+) \{", @"inline constexpr RfField (\w+)\{(.*)\};"),
        ("soc-rust", "#[allow(non_snake_case)] pub mod ", @"pub mod (\w+) \{", @"pub const (\w+): (?:super::)+RfField = (?:super::)+RfField\((.*)\);"),
        ("soc-python", "class ", @"class (\w+):", @"(\w+) = RfField\((.*)\)")
    ];

    /// <summary>Require a one-to-one match between model fields and emitted path, address and access data.</summary>
    public static string Verify(IReadOnlyList<GeneratedFile> files, IReadOnlyList<SocComposedInstance> instances, string name)
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var instance in instances)
        foreach (var register in instance.Block.Registers)
        foreach (var field in register.Fields)
        {
            var path = $"{instance.Spec.InstanceName.Replace("__", ".")}.{register.Name}.{field.Name}".ToUpperInvariant();
            var address = checked(instance.Spec.BaseAddress + register.Offset);
            ulong mask = (ulong)(((UInt128.One << (field.Msb - field.Lsb + 1)) - 1) << field.Lsb);
            int flags = (field.IsSwWritable ? 2 : 0) | (field.IsSwReadable && field.Access != FieldAccess.Wo1 ? 1 : 0);
            if (field.IsSwWritable)
            {
                var accesses = register.Fields.Select(f => f.Access).Except([FieldAccess.Ro, FieldAccess.RoConst]).ToArray();
                bool direct = accesses.All(a => a is FieldAccess.W1s or FieldAccess.W1c or FieldAccess.W1t or FieldAccess.W1p);
                bool special = register.Kind != RegisterKind.Standard || register.IsExternal || register.IsLockRegister ||
                    register.Hardening == HardeningKind.Shadow || register.WriteMask != WriteMaskMode.ByteStrobe ||
                    register.MailboxGroup != null || register.Indirect != null || register.ReadCondition != null ||
                    register.WriteCondition != null || register.SnapshotGroup != null || register.CommitGroup != null ||
                    !string.IsNullOrEmpty(register.LockName);
                if (special || (!direct && accesses.Any(a => a != FieldAccess.Rw))) flags += 8;
                else if (direct) flags += 4;
            }
            var policy = string.Join("/", field.Access.ToString().ToLowerInvariant(), register.WriteMask, register.Hardening, register.LockName);
            expected.Add(path, $"0x{address:X}, 0x{mask:X}, {field.Lsb}, {(instance.Block.DataWidth + 7) / 8}, {flags}, \"{policy}\"");
        }
        foreach (var (kind, root, owner, field) in Grammars)
        {
            var remaining = new Dictionary<string, string>(expected);
            var scopes = new List<string>();
            string top = root + name.ToUpperInvariant() + (kind switch { "soc-python" => ":", "soc-cs" => "", _ => " {" });
            bool started = false;
            foreach (string line in files.Single(x => x.Category == kind).Content.Split('\n'))
            {
                string text = line.Trim();
                if (!started) { started = text == top; continue; }
                if (text is "" or "{" or "}" or "pass" || text.StartsWith("public readonly struct RfScope", StringComparison.Ordinal)) continue;
                int indent = line.Length - line.TrimStart().Length;
                int depth = indent / 4 - 1;
                if (indent % 4 != 0 || depth < 0 || depth > scopes.Count) throw new InvalidDataException($"Invalid {kind} nesting.");
                scopes.RemoveRange(depth, scopes.Count - depth);
                var node = Regex.Match(text, "^" + owner + "$");
                if (node.Success) { scopes.Add(node.Groups[1].Value); continue; }
                var declaration = Regex.Match(text, "^" + field + "$");
                var key = string.Join(".", scopes.Append(declaration.Groups[1].Value));
                if (!declaration.Success || !remaining.Remove(key, out var model) || model != declaration.Groups[2].Value)
                    throw new InvalidDataException($"Unexpected {kind} declaration at {key}.");
            }
            if (!started || remaining.Count != 0) throw new InvalidDataException($"Incomplete {kind} bindings for {name}.");
        }
        var macros = expected.ToDictionary(x => $"RF_{name.ToUpperInvariant()}__{x.Key.Replace(".", "__")}",
            x => x.Value);
        foreach (var line in files.Single(f => f.Category == "soc-c").Content.Split('\n'))
        {
            if (!line.StartsWith("#define", StringComparison.Ordinal)) continue;
            var decl = Regex.Match(line.TrimEnd(), @"^#define (\w+) \(\(rf_field\)\{(.*)\}\)$");
            if (!decl.Success || !macros.Remove(decl.Groups[1].Value, out var data) ||
                decl.Groups[2].Value != data)
                throw new InvalidDataException($"Unexpected C binding: {line}.");
        }
        if (macros.Count != 0) throw new InvalidDataException("Incomplete C bindings.");
        SocHostAudit.Verify(files, instances, name);
        return $"{expected.Count} field paths verified in five languages and {instances.Count} HSE routes";
    }
}
