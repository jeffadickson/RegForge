namespace RegForge.Core.Packing;

/// <summary>Select the register allocation algorithm. Only Verified starts Z3.</summary>
public enum PackingMode
{
    /// <summary>Exact native minimum, failing closed if search is interrupted.</summary>
    Optimal,
    /// <summary>First fit decreasing by atomic group. Never claims a minimum.</summary>
    Fast,
    /// <summary>Exact native result checked against a separate Z3 minimization.</summary>
    Verified
}

/// <summary>Search occupied words in increasing order. All constraints use physical LSB-zero bits.</summary>
internal static class NativeSolver
{
    private sealed record Slot(PackingField Field, int[] Bits, int? Anchor, bool First);
    private readonly record struct Move(int Word, int Bit, ulong Mask);
    private sealed class Impossible(string message) : Exception(message);

    internal static LayoutSolver.Layout Solve(PackingRequest p, int capacity, PackingMode mode, CancellationToken token)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentException("Invalid packing mode.");
        if (PhysicalPacking.Required(p)) return PhysicalPacking.Solve(p, capacity, mode, token);
        var items = new List<LayoutSolver.Item>();
        var pinned = p.Fields.Select(f => f.Word).OfType<int>().ToHashSet();
        ulong reserved = p.Reserved!.Aggregate(0UL, (mask, r) => mask | LayoutSolver.Mask(r.Lsb, r.Width));
        int next = 0, count = 0;
        long probes = 0;
        try
        {
            foreach (var policy in p.Fields.GroupBy(f => f.Policy))
            {
                token.ThrowIfCancellationRequested();
                var fields = policy.ToArray();
                var anchors = fields.Select(f => f.Word).OfType<int>().Distinct().Order().ToList();
                var slots = new List<Slot>();
                // Anchored groups go first. Only use occupancy symmetry when the remaining
                // choices do not depend on which preferred members already occupy a word.
                foreach (var group in fields.GroupBy(f => (f.Atomic, Unique: f.Atomic == null ? f.Name : null))
                    .OrderByDescending(g => g.Any(f => f.Word.HasValue)).ThenByDescending(g => g.Sum(f => f.Width)))
                {
                    var words = group.Select(f => f.Word).OfType<int>().Distinct().ToArray();
                    if (words.Length > 1) throw new Impossible("No layout can split an atomic group.");
                    int? anchor = words.Length == 0 ? null : anchors.IndexOf(words[0]);
                    bool first = true;
                    int offset = 0;
                    int runWidth = group.First().Rules?.Contiguous == true ? group.Sum(x => x.Width) : 0;
                    // Reject fragmented capacity before exploring permutations of many small fields.
                    int[] starts = runWidth == 0 ? [] : Enumerable.Range(0, p.DataWidth - runWidth + 1)
                        .Where(b => (reserved & LayoutSolver.Mask(b, runWidth)) == 0).ToArray();
                    // An ordered group follows the inventory even when a later member is pinned.
                    IEnumerable<PackingField> members = group.First().Rules?.Ordered == true ? group :
                        group.OrderByDescending(f => f.Bit.HasValue).ThenByDescending(f => f.Width);
                    foreach (var f in members)
                    {
                        var bits = Enumerable.Range(0, p.DataWidth - f.Width + 1)
                            .Where(b => (f.Bit == null || f.Bit == b) && b % f.Alignment == 0 &&
                                (reserved & LayoutSolver.Mask(b, f.Width)) == 0 &&
                                (runWidth == 0 || starts.Any(start => f.Rules!.Ordered ? b == start + offset :
                                    b >= start && b + f.Width <= start + runWidth))).ToArray();
                        if (bits.Length == 0) throw new Impossible($"No layout fits {f.Name}.");
                        slots.Add(new(f, bits, anchor, first));
                        offset += f.Width;
                        first = false;
                    }
                }

                bool greedy = mode == PackingMode.Fast;
                // No class ever needs more words than groups. Adding a word after
                // every group could have its own cannot repair an infeasible group.
                int upper = slots.Count(s => s.First);
                int lower = greedy ? upper : LayoutSolver.LowerBound(fields, capacity);
                Move[]? moves = null;
                // Lexicographic objective: a saved word always beats a saved preference.
                int preferences = fields.Where(f => f.Soft).Select(f => f.Group).Distinct().Count();
                for (int limit = lower; limit <= upper && moves == null; limit++)
                    for (int splits = greedy ? preferences : 0; splits <= preferences && moves == null; splits++)
                        moves = Search(slots, limit, greedy, splits, preferences > 0, token, ref probes);
                if (moves == null) throw new Impossible(greedy ? "Greedy placement failed. Try optimal mode." :
                    $"No layout fits the group or reserved bits near {fields[0].Name}.");

                int used = moves.Max(m => m.Word) + 1;
                while (anchors.Count < used)
                {
                    while (pinned.Contains(next)) next++;
                    anchors.Add(next++);
                }
                for (int i = 0; i < moves.Length; i++)
                    items.Add(new(slots[i].Field, anchors[moves[i].Word], moves[i].Bit));
                count += used;
            }
        }
        catch (Impossible e) { throw new InvalidDataException(e.Message); }

        Check(p, items, count, reserved);
        if (mode == PackingMode.Verified)
        {
            var other = LayoutSolver.Solve(p, capacity, token);
            if (other.Count != count || SplitCount(other.Items) != SplitCount(items))
                throw new InvalidDataException("Z3 and native packing objectives disagree.");
        }
        return new(count, items) { Probes = probes };
    }

    private static int SplitCount(List<LayoutSolver.Item> items) =>
        items.Where(x => x.Field.Soft).GroupBy(x => (x.Field.Policy, x.Field.Group))
            .Count(g => g.Any(x => x.Word != g.First().Word));

    // Check the physical result independently from DFS bookkeeping before any caller can publish it.
    private static void Check(PackingRequest request, List<LayoutSolver.Item> items, int count, ulong reserved)
    {
        var byName = request.Fields.ToDictionary(f => f.Name);
        var groups = new Dictionary<string, int>();
        foreach (var row in items.GroupBy(x => x.Word))
        {
            ulong occupied = reserved;
            var policy = row.First().Field.Policy;
            foreach (var (field, word, bit) in row)
            {
                if (!byName.Remove(field.Name, out var expected) || expected != field || field.Policy != policy ||
                    word < 0 || bit < 0 || bit > request.DataWidth - field.Width || bit % field.Alignment != 0 ||
                    (field.Word ?? word) != word || (field.Bit ?? bit) != bit ||
                    (field.Atomic != null && !groups.TryAdd(field.Atomic, word) && groups[field.Atomic] != word))
                    throw new InvalidDataException($"Invalid native placement for {field.Name}.");
                ulong bits = LayoutSolver.Mask(bit, field.Width);
                if ((occupied & bits) != 0) throw new InvalidDataException($"Native overlap at {field.Name}.");
                occupied |= bits;
            }
            count--;
        }
        if (count != 0 || byName.Count != 0) throw new InvalidDataException("Incomplete native layout.");
    }

    // Iterative depth-first search keeps the process stack bounded for large inventories.
    // At each failure undo the exact mask added at this depth. Memoization is optional
    // and bounded. A full cache changes runtime only, never the set of legal placements.
    private static Move[]? Search(List<Slot> slots, int limit, bool greedy, int budget, bool soft,
        CancellationToken token, ref long probes)
    {
        var masks = new ulong[limit];
        // One charge per split group. Undo it at exactly the depth that introduced the split.
        var costs = new int[slots.Count + 1];
        var moves = new Move[slots.Count];
        var stack = new IEnumerator<Move>?[slots.Count];
        var failed = new HashSet<(int Depth, string State)>();
        int depth = 0, floor = 0;
        while (depth < slots.Count)
        {
            token.ThrowIfCancellationRequested();
            var slot = slots[depth];
            if (greedy && slot.First) floor = depth;
            var choices = stack[depth] ??= Options(depth).GetEnumerator();
            if (choices.MoveNext())
            {
                probes++;
                var move = moves[depth++] = choices.Current;
                masks[move.Word] |= move.Mask;
            }
            else
            {
                choices.Dispose();
                stack[depth] = null;
                if (depth == floor) return null;
                var prior = moves[--depth];
                masks[prior.Word] ^= prior.Mask;
            }
        }
        return moves;

        IEnumerable<Move> Options(int index)
        {
            var s = slots[index];
            int? fixedWord = s.First ? s.Anchor : moves[index - 1].Word;
            bool cache = !soft && !greedy && fixedWord == null && limit <= 32 && failed.Count < 16384;
            // Retain complete masks, so a hash collision cannot prune a feasible state.
            string state = cache ? Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(masks.AsSpan())) : "";
            if (cache && failed.Contains((index, state))) yield break;
            var seen = new HashSet<ulong>();
            var rules = s.Field.Rules;
            int preferred = -1;
            if (s.Field.Soft)
                for (int j = 0; j < index; j++)
                {
                    if (slots[j].Field.Group != s.Field.Group) continue;
                    if (preferred < 0) preferred = moves[j].Word;
                    else if (preferred != moves[j].Word) { preferred = -1; break; }
                }
            // Try a previous member's word first, including in greedy mode.
            for (int candidate = fixedWord ?? (preferred >= 0 ? -1 : 0); candidate < (fixedWord + 1 ?? limit); candidate++)
            {
                token.ThrowIfCancellationRequested();
                if (candidate >= 0 && fixedWord == null && candidate == preferred) continue;
                int w = candidate < 0 ? preferred : candidate;
                costs[index + 1] = costs[index] + (preferred >= 0 && w != preferred ? 1 : 0);
                if (costs[index + 1] > budget) continue;
                // Equal nonempty masks can have different preferred members.
                if ((!soft || masks[w] == 0) && !seen.Add(masks[w])) continue;
                if (rules?.Exclusive == true && s.First && masks[w] != 0) continue;
                foreach (int bit in s.Bits)
                {
                    ulong mask = LayoutSolver.Mask(bit, s.Field.Width);
                    if ((masks[w] & mask) != 0) continue;
                    if (!s.First && rules?.Ordered == true && bit <= moves[index - 1].Bit) continue;
                    if (!s.First && rules is { Ordered: true, Contiguous: true } &&
                        bit != moves[index - 1].Bit + slots[index - 1].Field.Width) continue;
                    bool last = index + 1 == slots.Count || slots[index + 1].First;
                    if (last && rules?.Contiguous == true)
                    {
                        // All bits of this group must form one run, in any permutation.
                        ulong run = mask;
                        for (int j = index; !slots[j].First; j--) run |= moves[j - 1].Mask;
                        run >>= System.Numerics.BitOperations.TrailingZeroCount(run);
                        if ((run & unchecked(run + 1)) != 0) continue;
                    }
                    // Close an exclusive word on its last move. XOR rollback restores earlier members.
                    if (last && rules?.Exclusive == true) mask = ~masks[w];
                    yield return new(w, bit, mask);
                }
            }
            if (cache) failed.Add((index, state));
        }
    }
}
