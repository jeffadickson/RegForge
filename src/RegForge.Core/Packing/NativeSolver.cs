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
                // Anchored groups go first. Once they are placed every word with the same
                // occupancy is interchangeable, even if one word has a fixed address.
                foreach (var group in fields.GroupBy(f => (f.Group, Unique: f.Group == null ? f.Name : null))
                    .OrderByDescending(g => g.Any(f => f.Word.HasValue)).ThenByDescending(g => g.Sum(f => f.Width)))
                {
                    var words = group.Select(f => f.Word).OfType<int>().Distinct().ToArray();
                    if (words.Length > 1) throw new Impossible("No layout can split an atomic group.");
                    int? anchor = words.Length == 0 ? null : anchors.IndexOf(words[0]);
                    bool first = true;
                    foreach (var f in group.OrderByDescending(f => f.Bit.HasValue).ThenByDescending(f => f.Width))
                    {
                        var bits = Enumerable.Range(0, p.DataWidth - f.Width + 1)
                            .Where(b => (f.Bit == null || f.Bit == b) && b % f.Alignment == 0 &&
                                (reserved & LayoutSolver.Mask(b, f.Width)) == 0).ToArray();
                        if (bits.Length == 0) throw new Impossible($"No layout fits {f.Name}.");
                        slots.Add(new(f, bits, anchor, first));
                        first = false;
                    }
                }

                bool greedy = mode == PackingMode.Fast;
                // No class ever needs more words than groups. Adding a word after
                // every group could have its own cannot repair an infeasible group.
                int upper = slots.Count(s => s.First);
                int lower = greedy ? upper : LayoutSolver.LowerBound(fields, capacity);
                Move[]? moves = null;
                for (int limit = lower; limit <= upper && moves == null; limit++)
                    moves = Search(slots, limit, greedy, token, ref probes);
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
        if (mode == PackingMode.Verified && LayoutSolver.Solve(p, capacity, token).Count != count)
            throw new InvalidDataException("Z3 and native register counts disagree.");
        return new(count, items) { Probes = probes };
    }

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
                    (field.Group != null && !groups.TryAdd(field.Group, word) && groups[field.Group] != word))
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
    private static Move[]? Search(List<Slot> slots, int limit, bool greedy, CancellationToken token, ref long probes)
    {
        var masks = new ulong[limit];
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
            bool cache = !greedy && fixedWord == null && limit <= 32 && failed.Count < 16384;
            // Retain complete masks, so a hash collision cannot prune a feasible state.
            string state = cache ? Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(masks.AsSpan())) : "";
            if (cache && failed.Contains((index, state))) yield break;
            var seen = new HashSet<ulong>();
            for (int w = fixedWord ?? 0; w < (fixedWord + 1 ?? limit); w++)
            {
                token.ThrowIfCancellationRequested();
                if (!seen.Add(masks[w])) continue;
                foreach (int bit in s.Bits)
                {
                    ulong mask = LayoutSolver.Mask(bit, s.Field.Width);
                    if ((masks[w] & mask) == 0) yield return new(w, bit, mask);
                }
            }
            if (cache) failed.Add((index, state));
        }
    }
}
