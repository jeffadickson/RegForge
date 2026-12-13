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
        var groups = new Dictionary<string, ulong>();
        var holes = new HashSet<int>();
        foreach (var range in request.Reserved ?? [])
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
                    (wanted.Group == null || groups.TryAdd(wanted.Group, word) || groups[wanted.Group] == word) &&
                    wanted.Clock == row.ClockDomain && wanted.Shadow == (row.Hardening == HardeningKind.Shadow) &&
                    f.Access == row.Fields[0].Access && wanted.Access == f.Access.ToString().ToLowerInvariant(),
                    $"Constraint violation at {prefix}.{f.Name}.");
            }
        }
        Require(originals.Count == 0, $"Missing packed fields for {prefix}.");
        int saved = 0;
        var timer = Stopwatch.StartNew();
        foreach (var policy in request.Fields.GroupBy(f => f.Policy))
        {
            var names = policy.Select(f => f.Name).ToHashSet();
            int used = rows.Count(r => names.Contains(r.Fields[0].Name));
            int slots = request.DataWidth - holes.Count;
            int lower = (int)((policy.Sum(f => (long)f.Width) + slots - 1) / slots);
            int[] anchors = policy.Where(f => f.Word != null).Select(f => f.Word!.Value).Distinct().ToArray();
            lower = Math.Max(lower, anchors.Length);
            if (used <= lower) continue;
            // Decide feasibility at k-1 using bit owner arrays, with no production mask or search helpers.
            // A smaller layout would also fit k-1, leaving the unused words empty.
            var fields = policy.OrderByDescending(f => f.Word.HasValue).ThenByDescending(f => f.Width).ToArray();
            var occupied = Enumerable.Range(0, used - 1).Select(_ =>
                Enumerable.Range(0, request.DataWidth).Select(holes.Contains).ToArray()).ToArray();
            var placed = new int[fields.Length];
            bool Fits(int index)
            {
                if (index == fields.Length) return true;
                if (timer.Elapsed.TotalSeconds > 30 || !System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
                    throw new InvalidDataException("Independent minimum check unresolved.");
                var field = fields[index];
                int forced = field.Word is int pin ? Array.IndexOf(anchors, pin) : -1;
                for (int j = 0; j < index; j++)
                    if (field.Group != null && fields[j].Group == field.Group) forced = placed[j];
                for (int w = 0; w < occupied.Length; w++)
                {
                    if (forced >= 0 && forced != w) continue;
                    for (int bit = 0; bit <= request.DataWidth - field.Width; bit += field.Alignment)
                    {
                        if (field.Bit != null && field.Bit != bit) continue;
                        if (occupied[w].AsSpan(bit, field.Width).Contains(true)) continue;
                        occupied[w].AsSpan(bit, field.Width).Fill(true);
                        placed[index] = w;
                        if (Fits(index + 1)) return true;
                        occupied[w].AsSpan(bit, field.Width).Clear();
                    }
                }
                return false;
            }
            if (Fits(0)) saved++;
        }
        Require(!minimum || saved == 0, $"Smaller layout exists for {prefix}.");
        return $"{prefix}: {rows.Length} words, {request.Fields.Length} fields, {request.DataWidth * (long)rows.Length - request.Fields.Sum(f => (long)f.Width)} unused bits including reservations, {saved} improvable policies";
    }
}
