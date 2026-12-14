using RegForge.Core.Packing;
using Xunit;
using Xunit.Abstractions;

namespace RegForge.Tests;

/// <summary>G87/G88 finite-domain model check of the production native search against all raw placements.</summary>
public sealed class PackingDomainTests(ITestOutputHelper log)
{
    private readonly record struct Place(int Word, int Bit, int Width)
    {
        internal int End => Bit + Width;
        internal bool Overlaps(Place other) => Word == other.Word && Bit < other.End && other.Bit < End;
    }

    private static Place[] Positions(int width, int alignment, bool hole) =>
        (from word in Enumerable.Range(0, 3)
         from bit in Enumerable.Range(0, 9 - width)
         where bit % alignment == 0 && (!hole || bit > 3 || bit + width <= 3)
         select new Place(word, bit, width)).ToArray();

    // Enumerate every labeled word (even permutations), using exclusive-end intervals.
    // Complete for three unpinned fields since at most three occupied words can exist.
    private static (int Words, int Splits)? Score(Place a, Place b, Place c, PackingGroup? rule)
    {
        if (a.Overlaps(b) || a.Overlaps(c) || b.Overlaps(c)) return null;
        if (rule?.Together == true && a.Word != b.Word) return null;
        if (rule?.Exclusive == true && c.Word == a.Word) return null;
        if (rule?.Ordered == true && a.End > b.Bit) return null;
        if (rule?.Contiguous == true && a.End != b.Bit && b.End != a.Bit) return null;
        return (1 + (a.Word == b.Word ? 0 : 1) + (c.Word == a.Word || c.Word == b.Word ? 0 : 1),
            rule?.PreferTogether == true && a.Word != b.Word ? 1 : 0);
    }

    [Fact]
    public void EveryBoundMatchesTheUnprunedOracle()
    {
        PackingGroup?[] rules = [null, new(), new(Contiguous: true), new(Exclusive: true), new(Ordered: true),
            new(Contiguous: true, Ordered: true, Exclusive: true), new(Together: false, PreferTogether: true)];
        int total = 0, impossible = 0, split = 0, saved = 0;
        long placements = 0;
        foreach (var rule in rules)
        foreach (bool hole in new[] { false, true })
        foreach (int alignment in new[] { 1, 2 })
        for (int x = 1; x <= (rule?.PreferTogether == true ? 5 : 3); x++)
        for (int y = 1; y <= (rule?.PreferTogether == true ? 5 : 3); y++)
        for (int z = 1; z <= 5; z++)
        {
            string? group = rule == null ? null : "pair";
            var input = new PackingRequest("tiny", [
                new("A", x, "rw", Group: group) { Rules = rule },
                new("B", y, "rw", alignment, Group: group) { Rules = rule },
                new("C", z, "rw")], 8, hole ? [new(3, 1)] : [], []);
            string label = $"a={x} b={y} c={z} align={alignment} hole={hole} rules={rule}";
            var pa = Positions(x, 1, hole);
            var pb = Positions(y, alignment, hole);
            var pc = Positions(z, 1, hole);
            (int Words, int Splits)? best = null;
            foreach (var a in pa)
            foreach (var b in pb)
            foreach (var c in pc)
            {
                placements++;
                var candidate = Score(a, b, c, rule);
                if (candidate.HasValue && (best == null || candidate.Value.CompareTo(best.Value) < 0)) best = candidate;
            }
            total++;
            if (best == null) impossible++;
            else if (best.Value.Splits > 0) split++;
            else if (rule?.PreferTogether == true) saved++;
            int capacity = RegisterPacker.Validate(input);
            if (best.HasValue && LayoutSolver.LowerBound(input.Fields, capacity) > best.Value.Words)
                throw new InvalidDataException($"Unsound lower bound at {label}.");
            LayoutSolver.Layout solved;
            try { solved = NativeSolver.Solve(input, capacity, PackingMode.Optimal, CancellationToken.None); }
            catch (InvalidDataException failure) when (best == null && failure.Message.StartsWith("No layout", StringComparison.Ordinal))
            {
                continue;
            }
            Place Read(string name, Place[] legal)
            {
                var item = solved.Items.Single(t => t.Field.Name == name);
                var p = new Place(item.Word, item.Bit, item.Field.Width);
                if (!legal.Contains(p)) throw new InvalidDataException($"Illegal placement {p} for {label}.");
                return p;
            }
            var actual = Score(Read("A", pa), Read("B", pb), Read("C", pc), rule);
            if (solved.Items.Count != 3 || best == null || actual != best || solved.Count != best.Value.Words)
                throw new InvalidDataException($"Pruned optimum {actual} differs from {best} at {label}.");
        }
        log.WriteLine($"{total} instances, {placements} candidates, {impossible} infeasible, {split} split, {saved} kept.");
        Assert.Equal(1580, total);
        // Pin the oracle census so an accidentally narrowed enumeration cannot
        // pass by agreeing with the solver only on the remaining easy cases.
        Assert.Equal(5_496_552L, placements);
        Assert.Equal(286, impossible);
        Assert.Equal(38, split);
        Assert.Equal(340, saved);
    }

    [Fact]
    public void SeededViolationsAreDistinguished()
    {
        // Each witness passes the common interval constraints but violates exactly the added rule.
        var a = new Place(0, 1, 1);
        var b = new Place(0, 3, 1);
        var c = new Place(1, 5, 1);
        Assert.NotNull(Score(a, c, b, null));
        Assert.Null(Score(a, c, b, new()));
        Assert.NotNull(Score(a, b, c, new()));
        Assert.Null(Score(a, b, c, new(Contiguous: true)));
        Assert.Null(Score(b, a, c, new(Ordered: true)));
        var same = c with { Word = 0 };
        Assert.NotNull(Score(a, b, same, new()));
        Assert.Null(Score(a, b, same, new(Exclusive: true)));
        var soft = new PackingGroup(Together: false, PreferTogether: true);
        Assert.Equal((2, 0), Score(a, b, c, soft)!.Value);
        Assert.Equal((2, 1), Score(a, c, b, soft)!.Value);
    }
}
