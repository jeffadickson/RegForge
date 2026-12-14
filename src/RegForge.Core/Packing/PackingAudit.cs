using System.Diagnostics;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Packing;

/// <summary>Compare actual physical fields to the original constraints after elaboration.</summary>
internal static class PackingAudit
{
    internal static string Check(PackingRequest request, RegisterBlock block, string prefix, ulong start,
        int expectedCount, bool minimum)
    {
        var rows = block.Registers.Where(r => r.Name.StartsWith(prefix + "_", StringComparison.Ordinal) &&
            int.TryParse(r.Name.AsSpan(prefix.Length + 1), out _)).ToArray();
        Require(rows.Length == expectedCount, $"Wrong word count for {prefix}.");
        var originals = request.Fields.ToDictionary(f => f.Name);
        var actual = new Dictionary<string, (int Word, int Bit)>();
        var holes = new HashSet<int>();
        foreach (var range in (request.Reserved ?? []).Where(r => r.Word == null))
            holes.UnionWith(Enumerable.Range(range.Lsb, range.Width));
        foreach (var row in rows)
        {
            Require(row.Offset >= start && (row.Offset - start) % block.AddrStride == 0, "Invalid packed base.");
            ulong word = (row.Offset - start) / block.AddrStride;
            Require(row.Name == $"{prefix}_{word}" && row.Fields.Count > 0, "Invalid packed word identity.");
            foreach (var f in row.Fields)
            {
                if (!originals.Remove(f.Name, out var wanted)) throw new InvalidDataException($"Unexpected placement {f.Name}.");
                Require(f.Width == wanted.Width && f.ResetValue == wanted.Reset && f.Lsb % wanted.Alignment == 0 &&
                    (wanted.Bit == null || wanted.Bit == f.Lsb) && (wanted.Word == null || (ulong)wanted.Word == word) &&
                    !Enumerable.Range(f.Lsb, f.Width).Any(holes.Contains) &&
                    !request.Reserved!.Any(r => r.Word == (int)word && f.Lsb < r.Lsb + r.Width && r.Lsb <= f.Msb) &&
                    word <= (ulong)request.LastWord &&
                    word <= int.MaxValue && actual.TryAdd(wanted.Name, ((int)word, f.Lsb)) &&
                    wanted.Clock == row.ClockDomain && wanted.Shadow == (row.Hardening == HardeningKind.Shadow) &&
                    f.Access == row.Fields[0].Access && wanted.Access == f.Access.ToString().ToLowerInvariant(),
                    $"Constraint violation at {prefix}.{f.Name}.");
            }
        }
        Require(originals.Count == 0, $"Missing packed fields for {prefix}.");
        int saved = 0, splitCount = 0;
        // Inspect the actual ABI in source order, independently of the solver's slot ordering.
        foreach (var group in request.Fields.Where(f => f.Group != null).GroupBy(f => f.Group))
        {
            var rules = group.First().Rules ?? new PackingGroup();
            var members = group.Select(f => actual[f.Name]).ToArray();
            if (!rules.Together) continue;
            Require(members.All(m => m.Word == members[0].Word), $"Split group {group.Key}.");
            if (rules.Exclusive)
                Require(actual.Values.Count(m => m.Word == members[0].Word) == members.Length, $"Shared exclusive group {group.Key}.");
            if (rules.Ordered)
                Require(members.Select(m => m.Bit).SequenceEqual(members.Select(m => m.Bit).Order()), $"Reordered group {group.Key}.");
            if (rules.Contiguous)
            {
                var bits = group.SelectMany(f => Enumerable.Range(actual[f.Name].Bit, f.Width)).Order().ToArray();
                Require(bits.SequenceEqual(Enumerable.Range(bits[0], bits.Length)), $"Gap in group {group.Key}.");
            }
        }
        if (PhysicalPacking.Required(request)) return PhysicalAudit.Verify(request, actual, expectedCount, minimum, prefix);
        var timer = Stopwatch.StartNew();
        foreach (var policy in request.Fields.GroupBy(f => f.Policy))
        {
            var names = policy.Select(f => f.Name).ToHashSet();
            int used = rows.Count(r => names.Contains(r.Fields[0].Name));
            int slots = request.DataWidth - holes.Count;
            int lower = (int)((policy.Sum(f => (long)f.Width) + slots - 1) / slots);
            int[] anchors = policy.Where(f => f.Word != null).Select(f => f.Word!.Value).Distinct().ToArray();
            lower = Math.Max(lower, anchors.Length);
            var preferences = policy.Where(f => f.Rules?.PreferTogether == true).GroupBy(f => f.Group).ToArray();
            int splits = preferences.Count(g => g.Select(f => actual[f.Name].Word).Distinct().Count() > 1);
            splitCount += splits;
            if (used <= lower && splits == 0) continue;
            // Reconstruct feasibility with bit-owner arrays, without using production masks or slot order.
            var fields = policy.OrderByDescending(f => f.Word.HasValue).ThenByDescending(f => f.Width).ToArray();
            var sourceOrder = policy.Select((f, i) => (f.Name, i)).ToDictionary(x => x.Name, x => x.i);
            var placed = new (int Word, int Bit)[fields.Length];
            var occupied = Enumerable.Range(0, used).Select(_ =>
                Enumerable.Range(0, request.DataWidth).Select(holes.Contains).ToArray()).ToArray();

            bool Compatible(int index, int word, int bit)
            {
                var f = fields[index];
                int low = bit, high = bit + f.Width, width = f.Width;
                for (int j = 0; j < index; j++)
                {
                    var other = fields[j];
                    bool sameWord = placed[j].Word == word;
                    if (f.Group == null || f.Group != other.Group)
                    {
                        if (sameWord && (f.Rules?.Exclusive == true || other.Rules?.Exclusive == true)) return false;
                        continue;
                    }
                    if (f.Rules?.Together != false && !sameWord) return false;
                    if (f.Rules?.Ordered == true &&
                        (sourceOrder[f.Name] < sourceOrder[other.Name]) != (bit < placed[j].Bit)) return false;
                    low = Math.Min(low, placed[j].Bit);
                    high = Math.Max(high, placed[j].Bit + other.Width);
                    width += other.Width;
                }
                return f.Rules?.Contiguous != true || high - low == width ||
                    fields.Skip(index + 1).Any(x => x.Group == f.Group);
            }

            bool Fits(int index, int limit, int allowed)
            {
                if (index == fields.Length) return true;
                if (timer.Elapsed.TotalSeconds > 30 || !System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
                    throw new InvalidDataException("Independent minimum check unresolved.");
                var field = fields[index];
                int forced = field.Word is int pin ? Array.IndexOf(anchors, pin) : -1;
                int previous = -1;
                for (int j = 0; j < index; j++)
                    if (field.Group != null && fields[j].Group == field.Group)
                    {
                        if (field.Rules?.Together != false) forced = placed[j].Word;
                        if (previous == -1) previous = placed[j].Word;
                        else if (previous != placed[j].Word) previous = -2;
                    }
                for (int w = 0; w < limit; w++)
                {
                    if (forced >= 0 && forced != w) continue;
                    int cost = field.Rules?.PreferTogether == true && previous >= 0 && w != previous ? 1 : 0;
                    if (cost > allowed) continue;
                    for (int bit = 0; bit <= request.DataWidth - field.Width; bit += field.Alignment)
                    {
                        if (field.Bit != null && field.Bit != bit) continue;
                        if (occupied[w].AsSpan(bit, field.Width).Contains(true) || !Compatible(index, w, bit)) continue;
                        occupied[w].AsSpan(bit, field.Width).Fill(true);
                        placed[index] = (w, bit);
                        bool found = Fits(index + 1, limit, allowed - cost);
                        occupied[w].AsSpan(bit, field.Width).Clear();
                        if (found) return true;
                    }
                }
                return false;
            }
            // Any smaller solution fits k-1. At k, independently rule out a better preference score.
            if (used > lower && Fits(0, used - 1, preferences.Length)) saved++;
            else if (splits > 0 && Fits(0, used, splits - 1)) saved++;
        }
        Require(!minimum || saved == 0, $"Smaller layout exists for {prefix}.");
        return $"{prefix}: {rows.Length} words, {request.Fields.Length} fields, {request.DataWidth * (long)rows.Length - request.Fields.Sum(f => (long)f.Width)} unused bits including reservations, {saved} improvable policies, {splitCount} preferred group splits";
    }
}
