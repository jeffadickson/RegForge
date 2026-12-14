using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>Reconstruct sequence direction and ordering from the emitted callback invocations.</summary>
internal static partial class ArtifactChecks
{
    private static void SequenceFiles(RegisterBlock b, Dictionary<string,string> paths, EmitTargets targets, List<string> kinds, HashSet<string> verified)
    {
        var groups = b.Registers.Where(r => r.CommitGroup != null || r.SnapshotGroup != null)
            .GroupBy(r => r.SnapshotGroup ?? r.CommitGroup!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.Offset).ToArray());
        var logical = b.Registers.Where(r => r.WideGroup != null).ToDictionary(r => r.Name);
        if (logical.Count + groups.Count == 0) return;
        if (paths.TryGetValue($"config/{b.Name}.regmap.json", out var json))
        {
            using var doc = JsonDocument.Parse(json);
            var saved = doc.RootElement.GetProperty("sequences").EnumerateArray().ToDictionary(e => e.GetProperty("name").GetString()!);
            Require(saved.Count == groups.Count, "Wrong group count.");
            foreach (var (name, members) in groups)
            {
                bool commit = members[0].CommitGroup != null;
                var seq = saved[name];
                Require(seq.GetProperty("mode").GetString() == (commit ? "commit" : "snapshot") &&
                    seq.GetProperty("trigger").GetString() == (commit ? members[^1] : members[0]).Name &&
                    seq.GetProperty("words").EnumerateArray().Select(x => x.GetString()).SequenceEqual(members.Select(m => m.Name)),
                    $"Incorrect trigger or word order in {name}.");
            }
            var words = doc.RootElement.GetProperty("logical_words").EnumerateArray().ToDictionary(e => e.GetProperty("register").GetString()!);
            Require(words.Count == logical.Count, "Wrong logical word count.");
            foreach (var (name, reg) in logical)
            {
                var word = words[name];
                int lane = b.Endian == Endianness.Little ? reg.WideWordIndex : (reg.WideTotalBits - 1) / b.DataWidth - reg.WideWordIndex;
                Require(word.GetProperty("logical_register").GetString() == reg.WideGroup &&
                    word.GetProperty("address_index").GetInt32() == reg.WideWordIndex &&
                    word.GetProperty("total_bits").GetInt32() == reg.WideTotalBits &&
                    word.GetProperty("logical_lsb").GetInt32() == lane * b.DataWidth, $"Wrong logical slice at {name}.");
            }
        }

        var calls = new List<(string Id, bool Read, RegisterDef[] Members)>();
        foreach (var (name, members) in groups)
            calls.Add(("Group_" + name, members[0].SnapshotGroup != null, members));
        foreach (var wide in logical.Values.GroupBy(r => r.WideGroup))
        {
            var members = wide.OrderBy(x => x.Offset).ToArray();
            if (groups.Values.Any(g => g.Intersect(members).Any() && !g.SequenceEqual(members))) continue;
            bool read = members.SelectMany(r => r.Fields).All(f => f.Access is FieldAccess.Rw or FieldAccess.RoConst or FieldAccess.Ro);
            bool write = members.All(r => r.LockName == null && !r.UsesCdc && r.Hardening != HardeningKind.Shadow &&
                                         r.Fields.All(f => f.Access == FieldAccess.Rw));
            if (read) calls.Add(("Wide_" + wide.Key, true, members));
            if (write) calls.Add(("Wide_" + wide.Key, false, members));
        }
        // The manifest and each software family can be requested independently.
        if (calls.Count == 0) return;

        void Verify(string language, string suffix, bool selected)
        {
            string path = $"sw/{language}/{b.Name}_sequences.{suffix}";
            if (!paths.TryGetValue(path, out var text))
            {
                Require(!selected, $"Missing {path}.");
                return;
            }
            foreach (var (id, read, members) in calls)
            {
                string op = read ? "read" : "write";
                var (start, end, pattern) = language switch
                {
                    "c" => ($"static inline bool {Lower(b.Name)}_{Lower(id)}_{op}(", "\n}",
                        $@"\b{op}_word\(ctx, UINT64_C\((0x[0-9A-F]+)\)"),
                    "python" => ($"def {op}_{Lower(id)}(", "\ndef ", $@"\b{op}\((0x[0-9A-F]+)"),
                    _ => ($" {(read ? "Read" : "Write")}_{id}(", "\n    }", $@"\b{op}\((0x[0-9A-F]+)")
                };
                var body = Section(text, start, end);
                var offsets = Regex.Matches(body, pattern).Select(m => m.Groups[1].Value);
                Require(offsets.SequenceEqual(members.Select(r => $"0x{r.Offset:X}")), $"Incorrect {op} sequence in {path} at {id}.");
            }
            kinds.Add("sequence-" + language);
            verified.Add(path);
        }
        Verify("c", "h", targets.HasFlag(EmitTargets.CHeader));
        Verify("csharp", "cs", targets.HasFlag(EmitTargets.Sequences));
        Verify("python", "py", targets.HasFlag(EmitTargets.Sequences));
    }
}
