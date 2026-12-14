using System.Runtime.CompilerServices;

namespace RegForge.Core.Packing;

/// <summary>Published placement, in physical zero-based word and LSB coordinates. A missing
/// word means the original byte address is no longer reachable from this region.</summary>
public sealed record PriorField(string Name, int? Word, int Bit, int Width);

/// <summary>Fixed word labels require a joint search across policies. Compress only the
/// ordinary words, which have identical constraints and no prior-position preference.</summary>
internal static class PhysicalPacking
{
    internal static bool Required(PackingRequest p) =>
        p.Previous is { Length: > 0 } || p.Reserved!.Any(r => r.Word != null);

    internal static int[] Words(PackingRequest p)
    {
        var labels = p.Fields.Select(f => f.Word).Concat(p.Reserved!.Select(r => r.Word))
            .Concat((p.Previous ?? []).Select(f => f.Word)).OfType<int>().ToHashSet();
        // Every placement uses at most one new ordinary word per field. Any later
        // ordinary indices can be relabeled to these without affecting the score.
        int remaining = p.Fields.Length;
        for (long w = 0; w <= p.LastWord && remaining > 0; w++)
            if (labels.Add((int)w)) remaining--;
        return labels.Order().ToArray();
    }

    internal static LayoutSolver.Layout Solve(PackingRequest p, int capacity, PackingMode mode, CancellationToken token)
    {
        if (mode == PackingMode.Fast && p.Previous is { Length: > 0 })
            throw new ArgumentException("Previous positions require optimal or verified packing.");
        var fields = p.Fields;
        var labels = Words(p);
        var holes = labels.ToDictionary(w => w, w => p.Reserved!.Where(r => r.Word == null || r.Word == w)
            .Aggregate(0UL, (mask, r) => mask | LayoutSolver.Mask(r.Lsb, r.Width)));
        var occupied = labels.ToDictionary(w => w, _ => 0UL);
        var previous = (p.Previous ?? []).ToDictionary(a => a.Name);
        var distinguished = p.Fields.Select(f => f.Word).Concat(p.Reserved!.Select(r => r.Word))
            .Concat(previous.Values.Select(f => f.Word)).OfType<int>().ToHashSet();
        var chosen = new LayoutSolver.Item[fields.Length];
        int lower = fields.GroupBy(f => f.Policy).Sum(g => LayoutSolver.LowerBound(g.ToArray(), capacity));
        (int Moved, int Used, int Splits) best = (int.MaxValue, int.MaxValue, int.MaxValue);
        LayoutSolver.Layout? answer = null;
        long probes = 0;

        bool Search(int i, int moved, int used, int splits)
        {
            token.ThrowIfCancellationRequested();
            if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
                throw new InvalidDataException("Physical packing search depth unresolved.");
            if ((moved, Math.Max(lower, used), splits).CompareTo(best) >= 0) return false;
            if (i == fields.Length)
            {
                best = (moved, used, splits);
                answer = new(used, chosen.ToList());
                return mode == PackingMode.Fast || best == (0, lower, 0);
            }
            var f = fields[i];
            previous.TryGetValue(f.Name, out var prior);
            bool ordinary = false;
            foreach (int word in PriorFirst(labels, prior?.Word))
            {
                token.ThrowIfCancellationRequested();
                if (f.Word != null && f.Word != word) continue;
                if (occupied[word] == 0 && !distinguished.Contains(word))
                {
                    if (ordinary) continue;
                    ordinary = true;
                }
                bool compatible = true;
                int? firstPreferred = null;
                bool alreadySplit = false;
                ulong members = 0;
                int after = 0;
                for (int j = 0; j < i; j++)
                {
                    var earlier = chosen[j];
                    bool same = f.Atomic != null && earlier.Field.Atomic == f.Atomic;
                    if (earlier.Word == word)
                    {
                        if (earlier.Field.Policy != f.Policy || !same &&
                            (f.Rules?.Exclusive == true || earlier.Field.Rules?.Exclusive == true)) compatible = false;
                    }
                    else if (same) compatible = false;
                    if (same)
                    {
                        members |= LayoutSolver.Mask(earlier.Bit, earlier.Field.Width);
                        if (f.Rules?.Ordered == true) after = earlier.Bit + earlier.Field.Width;
                    }
                    if (f.Soft && earlier.Field.Group == f.Group && earlier.Field.Policy == f.Policy)
                    {
                        firstPreferred ??= earlier.Word;
                        alreadySplit |= earlier.Word != firstPreferred;
                    }
                }
                if (!compatible) continue;
                int extra = !alreadySplit && firstPreferred != null && firstPreferred != word ? 1 : 0;
                int next = used + (occupied[word] == 0 ? 1 : 0);
                int width = p.DataWidth - f.Width + 1;
                foreach (int bit in PriorFirst(Enumerable.Range(0, width), prior?.Bit))
                {
                    if (bit < after || bit >= width || bit % f.Alignment != 0 || f.Bit != null && f.Bit != bit) continue;
                    ulong mask = LayoutSolver.Mask(bit, f.Width);
                    if ((mask & (holes[word] | occupied[word])) != 0) continue;
                    if (f.Rules?.Contiguous == true && !fields.Skip(i + 1).Any(x => x.Atomic == f.Atomic))
                    {
                        ulong run = mask | members;
                        run >>= System.Numerics.BitOperations.TrailingZeroCount(run);
                        if ((run & unchecked(run + 1)) != 0) continue;
                    }
                    int delta = prior != null && (prior.Word != word || prior.Bit != bit || prior.Width != f.Width) ? 1 : 0;
                    if (p.Preserve && delta != 0) continue;
                    probes++;
                    chosen[i] = new(f, word, bit);
                    occupied[word] |= mask;
                    if (Search(i + 1, moved + delta, next, splits + extra)) return true;
                    occupied[word] ^= mask;
                }
            }
            return false;
        }
        Search(0, 0, 0, 0);
        if (answer == null) throw new InvalidDataException("No physical layout satisfies pins, policies, reservations and preservation.");
        if (mode == PackingMode.Verified) LayoutSolver.Solve(p, capacity, token, answer);
        return answer with { Probes = probes };

        static IEnumerable<int> PriorFirst(IEnumerable<int> values, int? prior)
        {
            if (prior is int first) yield return first;
            foreach (int v in values)
                if (v != prior) yield return v;
        }
    }
}
