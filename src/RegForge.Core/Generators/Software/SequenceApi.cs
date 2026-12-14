using System.Text;
using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Software;

/// <summary>Expose ordered, full-word logical transfers without truncating values to UInt64.</summary>
internal static class SequenceApi
{
    internal static string Manifest(RegisterBlock block, object payload)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var wide = block.Registers.Where(r => r.WideGroup != null).ToList();
        var sequences = WideRegisters.Groups(block).ToArray();
        if (wide.Count == 0 && sequences.Length == 0) return JsonSerializer.Serialize(payload, options);
        var root = JsonSerializer.SerializeToNode(payload)!.AsObject();
        root["logical_words"] = JsonSerializer.SerializeToNode(wide.Select(r => new
        {
            register = r.Name, logical_register = r.WideGroup, total_bits = r.WideTotalBits,
            address_index = r.WideWordIndex, logical_lsb = Shift(block, r)
        }));
        root["sequences"] = JsonSerializer.SerializeToNode(sequences.Select(g => new
        {
            name = g.Name, mode = g.Commit ? "commit" : "snapshot", words = g.Words.Select(w => w.Name).ToArray(),
            trigger = (g.Commit ? g.Words[^1] : g.Words[0]).Name
        }));
        return root.ToJsonString(options);
    }

    private static int Shift(RegisterBlock block, RegisterDef word)
    {
        int count = (word.WideTotalBits + block.DataWidth - 1) / block.DataWidth;
        return (block.Endian == Endianness.Big ? count - 1 - word.WideWordIndex : word.WideWordIndex) * block.DataWidth;
    }

    private sealed record Transfer(string Name, RegisterDef[] Words, bool Wide, bool Read, bool Write);

    private static IEnumerable<Transfer> Transfers(RegisterBlock b)
    {
        var sequences = WideRegisters.Groups(b).ToList();
        foreach (var sequence in sequences)
            yield return new("Group_" + sequence.Name, sequence.Words, false, !sequence.Commit, sequence.Commit);
        foreach (var wide in b.Registers.Where(r => r.WideGroup != null).GroupBy(r => r.WideGroup!))
        {
            var words = wide.OrderBy(r => r.Offset).ToArray();
            // A single logical register must never bypass a larger group.
            if (sequences.Any(g => g.Words.Intersect(words).Any() && !g.Words.SequenceEqual(words))) continue;
            bool read = words.All(r => r.Fields.All(f => f.Access is FieldAccess.Rw or FieldAccess.Ro or FieldAccess.RoConst));
            bool write = words.All(r => r.LockName == null && !r.UsesCdc && r.Hardening != HardeningKind.Shadow &&
                r.Fields.All(f => f.Access == FieldAccess.Rw));
            if (read || write) yield return new("Wide_" + wide.Key, words, true, read, write);
        }
    }

    internal static void Generate(RegisterBlock block, EmitTargets targets, List<GeneratedFile> files)
    {
        var transfers = Transfers(block).ToArray();
        if (transfers.Length == 0) return;
        var cs = new StringBuilder($$"""
            // Callbacks transfer a complete logical word at a byte offset and throw on bus errors.
            using System;
            using System.Numerics;
            public static class {{block.Name}}_Sequences
            {
            """).AppendLine();
        var py = new StringBuilder("# Bus callbacks use normalized full words and raise on transfer errors.\n");
        var c = new StringBuilder("#pragma once\n#include <stdint.h>\n#include <stdbool.h>\n");
        foreach (var transfer in transfers)
        {
            var words = transfer.Words;
            int count = words.Length;
            var offsets = words.Select(r => $"0x{r.Offset:X}").ToArray();
            var masks = words.Select(r => r.Fields.Aggregate(0UL, (m, f) => m | f.Mask)).ToArray();
            string name = transfer.Name;
            string lower = name.ToLowerInvariant();
            string prefix = $"{block.Name.ToLowerInvariant()}_{lower}";
            string fullMask = block.DataWidth == 64 ? "0xFFFFFFFFFFFFFFFF" : $"0x{(1UL << block.DataWidth) - 1:X}";
            if (transfer.Read)
            {
                cs.AppendLine($"    public static {(transfer.Wide ? "BigInteger" : "ulong[]")} Read_{name}(Func<ulong,ulong> read)");
                cs.AppendLine("    {");
                cs.AppendLine(transfer.Wide ? "        BigInteger value = 0;" : $"        var value = new ulong[{count}];");
                py.AppendLine($"\ndef read_{lower}(read):");
                py.AppendLine(transfer.Wide ? "    value = 0" : "    value = []");
                c.AppendLine($"static inline bool {prefix}_read(void *ctx, bool (*read_word)(void *, uint64_t, uint64_t *), uint64_t out_words[{count}]) {{");
                c.AppendLine($"    uint64_t data[{count}];");
                for (int i = 0; i < count; i++)
                {
                    string offset = offsets[i];
                    string read = $"(read({offset}) & {fullMask})";
                    int shift = transfer.Wide ? Shift(block, words[i]) : 0;
                    cs.AppendLine(transfer.Wide ? $"        value |= (BigInteger){read} << {shift};" : $"        value[{i}] = {read};");
                    py.AppendLine(transfer.Wide ? $"    value |= {read} << {shift}" : $"    value.append({read})");
                    c.AppendLine($"    if (!read_word(ctx, UINT64_C({offset}), &data[{i}])) return false;");
                }
                c.AppendLine($"    for (unsigned i = 0; i < {count}U; ++i) out_words[i] = data[i];\n    return true;\n}}");
                cs.AppendLine("        return value;\n    }");
                py.AppendLine("    return value");
            }
            if (transfer.Write)
            {
                cs.AppendLine($"    public static void Write_{name}(Action<ulong,ulong> write, {(transfer.Wide ? "BigInteger" : "ReadOnlySpan<ulong>")} value)");
                cs.AppendLine("    {");
                py.AppendLine($"\ndef write_{lower}(write, value):");
                c.AppendLine($"static inline bool {prefix}_write(void *ctx, bool (*write_word)(void *, uint64_t, uint64_t), const uint64_t words[{count}]) {{");
                if (transfer.Wide)
                {
                    int width = words[0].WideTotalBits;
                    cs.AppendLine($"        if (value.Sign < 0 || value.GetBitLength() > {width}) throw new ArgumentOutOfRangeException(nameof(value));");
                    py.AppendLine($"    if value < 0 or value.bit_length() > {width}: raise ValueError('value outside logical width')");
                }
                else
                {
                    cs.AppendLine($"        if (value.Length != {count}) throw new ArgumentException(\"Wrong group length\", nameof(value));");
                    py.AppendLine($"    if len(value) != {count}: raise ValueError('wrong group length')");
                }
                // Validate the complete sequence before the first transfer, including holes.
                for (int i = 0; i < count; i++)
                {
                    string word = transfer.Wide ? $"((value >> {Shift(block, words[i])}) & {fullMask})" : $"value[{i}]";
                    cs.AppendLine($"        ulong w{i} = (ulong){word};");
                    cs.AppendLine($"        if ((w{i} & ~0x{masks[i]:X}UL) != 0) throw new ArgumentOutOfRangeException(nameof(value));");
                    py.AppendLine($"    w{i} = {word}");
                    py.AppendLine($"    if w{i} & ~0x{masks[i]:X}: raise ValueError('reserved bits set')");
                    c.AppendLine($"    if (words[{i}] & ~UINT64_C(0x{masks[i]:X})) return false;");
                }
                for (int i = 0; i < count; i++)
                {
                    cs.AppendLine($"        write({offsets[i]}, w{i});");
                    py.AppendLine($"    write({offsets[i]}, w{i})");
                    c.AppendLine($"    if (!write_word(ctx, UINT64_C({offsets[i]}), words[{i}])) return false;");
                }
                cs.AppendLine("    }");
                c.AppendLine("    return true;\n}");
            }
        }
        if (targets.HasFlag(EmitTargets.Sequences))
        {
            files.Add(new($"sw/csharp/{block.Name}_sequences.cs", cs.AppendLine("}").ToString(), "csharp"));
            files.Add(new($"sw/python/{block.Name}_sequences.py", py.ToString(), "python"));
        }
        if (targets.HasFlag(EmitTargets.CHeader))
            files.Add(new($"sw/c/{block.Name}_sequences.h", c.ToString(), "c"));
    }
}
