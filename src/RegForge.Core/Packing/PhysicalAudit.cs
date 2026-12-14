using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Packing;

/// <summary>Use explicit intervals and independent field placements to challenge a physical optimum.</summary>
internal static class PhysicalAudit
{
    internal static string Verify(PackingRequest request, Dictionary<string, (int Word, int Bit)> actual,
        int count, bool minimum, string prefix)
    {
        var timer = Stopwatch.StartNew();
        var fields = request.Fields;
        var old = (request.Previous ?? []).ToDictionary(f => f.Name);
        var specials = fields.Select(f => f.Word).Concat(request.Reserved!.Select(r => r.Word))
            .Concat(old.Values.Select(a => a.Word)).OfType<int>().ToHashSet();
        long max = Math.Min(request.LastWord, specials.Count + (long)fields.Length - 1);
        // At least N ordinary slots occur in the initial N + S positions of an
        // S-exception map unless the address space itself ends first.
        var candidates = Enumerable.Range(0, checked((int)(max + 1))).Concat(specials).Distinct().ToArray();
        int capacity = Enumerable.Range(0, request.DataWidth)
            .Count(b => !request.Reserved!.Any(r => r.Word == null && r.Lsb <= b && b < r.Lsb + r.Width));
        int lower = fields.GroupBy(f => f.Policy).Sum(g => Math.Max(
            g.Select(f => f.Word).OfType<int>().Distinct().Count(), (int)((g.Sum(f => (long)f.Width) + capacity - 1) / capacity)));
        bool Changed(PackingField f, int word, int bit) => old.TryGetValue(f.Name, out var prior) &&
            (prior.Word != word || prior.Bit != bit || prior.Width != f.Width);
        int relocated = fields.Count(f => Changed(f, actual[f.Name].Word, actual[f.Name].Bit));
        int splitCount = fields.Where(f => f.Soft).GroupBy(f => (f.Group, f.Policy))
            .Count(g => g.Select(f => actual[f.Name].Word).Distinct().Count() > 1);
        Require(!request.Preserve || relocated == 0, "Published field moved in preserve mode.");
        var target = (relocated, count, splitCount);
        var choices = new (int Word, int Bit)[fields.Length];
        var occupied = new HashSet<int>();

        bool Better(int i, int moved, int splits)
        {
            if ((moved, Math.Max(lower, occupied.Count), splits).CompareTo(target) >= 0) return false;
            if (timer.Elapsed.TotalSeconds > 30 || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
                throw new InvalidDataException("Physical minimum audit unresolved.");
            if (i == fields.Length) return true;
            var field = fields[i];
            bool ordinary = false;
            foreach (int word in candidates)
            {
                if (field.Word != null && word != field.Word) continue;
                if (!specials.Contains(word) && !occupied.Contains(word))
                {
                    if (ordinary) continue;
                    ordinary = true;
                }
                for (int lo = 0; lo + field.Width <= request.DataWidth; lo += field.Alignment)
                {
                    if (field.Bit != null && lo != field.Bit) continue;
                    int hi = lo + field.Width;
                    if (request.Reserved!.Any(r => (r.Word == null || r.Word == word) &&
                        lo < r.Lsb + r.Width && r.Lsb < hi)) continue;
                    int cost = Changed(field, word, lo) ? 1 : 0;
                    if (cost + moved > relocated || cost != 0 && request.Preserve) continue;
                    int left = lo, right = hi, sum = field.Width;
                    bool legal = true;
                    bool preferredHere = false, preferredElsewhere = false;
                    for (int j = 0; j < i; j++)
                    {
                        var other = fields[j];
                        bool together = choices[j].Word == word;
                        int first = choices[j].Bit, end = first + other.Width;
                        if (together && (field.Policy != other.Policy || lo < end && first < hi)) legal = false;
                        if (field.Group == null || field.Group != other.Group)
                        {
                            if (together && (other.Rules?.Exclusive == true || field.Rules?.Exclusive == true)) legal = false;
                            continue;
                        }
                        if (field.Rules?.Together != false)
                        {
                            if (!together || field.Rules?.Ordered == true && lo <= first) legal = false;
                            left = Math.Min(left, first);
                            right = Math.Max(right, end);
                            sum += other.Width;
                        }
                        else if (field.Soft && field.Policy == other.Policy)
                        {
                            if (together) preferredHere = true;
                            else preferredElsewhere = true;
                        }
                    }
                    if (!legal || field.Rules?.Contiguous == true && right - left != sum &&
                        !fields.Skip(i + 1).Any(f => f.Group == field.Group)) continue;
                    int penalty = 0;
                    if (!preferredHere && preferredElsewhere)
                    {
                        // A group pays once, the first time a second distinct word is occupied.
                        var previousWords = Enumerable.Range(0, i).Where(j =>
                            fields[j].Group == field.Group && fields[j].Policy == field.Policy)
                            .Select(j => choices[j].Word).Distinct();
                        if (previousWords.Count() == 1) penalty = 1;
                    }
                    choices[i] = (word, lo);
                    bool added = occupied.Add(word);
                    if (Better(i + 1, moved + cost, splits + penalty)) return true;
                    if (added) occupied.Remove(word);
                }
            }
            return false;
        }
        Require(!minimum || !Better(0, 0, 0), $"A better physical placement exists for {prefix}.");
        return $"{prefix}: {count} words, {fields.Length} fields, {relocated} relocated fields, {splitCount} preferred group splits";
    }
}
