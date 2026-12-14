using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Packing;
using Xunit;

namespace RegForge.Tests;

/// <summary>G32, G33 and G35. Independently score physical addresses and bit positions.</summary>
public sealed class PhysicalPackingTests
{
    private static string Example(string name) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/packing", name));

    [Theory]
    [InlineData("revision.rfg")]
    [InlineData("revision.cameo")]
    public void KeepPriorAbiAndLockItsReoptimizedResult(string name)
    {
        var old = RegForgePipeline.RunFromFile(Example("previous.rfg"), EmitTargets.None);
        Assert.False(old.HasErrors);
        var packing = new PackingSession(old.Block, true, PackingMode.Verified);
        var result = CameoRegScriptHost.RunFromFile(Example(name), EmitTargets.None, packing: packing);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.Equal(2, result.Block.Registers.Count);
        Assert.Equal(0, result.Block.Registers[0].Fields.Single(f => f.Name == "RED").Lsb);
        Assert.Equal(4UL, result.Block.Registers[1].Offset);
        Assert.Equal(0, result.Block.Registers[1].Fields.Single(f => f.Name == "BLUE").Lsb);
        var replay = CameoRegScriptHost.RunFromFile(Example(name), EmitTargets.None,
            packing: new PackingSession(packing.Export()));
        Assert.False(replay.HasErrors);
        Assert.Equal(result.Block.SchemaHash, replay.Block.SchemaHash);
    }

    [Fact]
    public void PreferMovesExactlyOneSurvivingFieldWhenAPublishedBitIsUnavailable()
    {
        var old = RegForgePipeline.RunFromFile(Example("previous.rfg"), EmitTargets.None);
        string next = File.ReadAllText(Example("revision.rfg"));
        string revision = next.Replace("reserved [31:24]", "reserved [7:0]");
        var conflict = RegForgePipeline.RunFromSource(revision, targets: EmitTargets.None,
            packing: new PackingSession(old.Block, true, PackingMode.Optimal));
        Assert.True(conflict.HasErrors);
        var reset = RegForgePipeline.RunFromSource(next.Replace("rw = 1", "rw = 3"), targets: EmitTargets.None,
            packing: new PackingSession(old.Block, true, PackingMode.Optimal));
        Assert.True(reset.HasErrors);
        var preferred = RegForgePipeline.RunFromSource(revision, targets: EmitTargets.None,
            packing: new PackingSession(old.Block, false, PackingMode.Verified));
        Assert.False(preferred.HasErrors, string.Join(" ", preferred.Diagnostics));
        var row = Assert.Single(preferred.Block.Registers);
        Assert.Equal(4UL, row.Offset);
        Assert.Equal(0, row.Fields.Single(f => f.Name == "BLUE").Lsb);
        Assert.Contains(preferred.Audit!.Checks, c => c.Rule == "AUD102" && c.Evidence.Contains("1 relocated fields"));
    }

    [Fact]
    public void GlobalSearchHandlesPolicyAndSparseReservationConflicts()
    {
        var p = new PackingRequest("color", [new("A", 8, "rw"), new("B", 8, "ro", Word: 0)], 8,
            [new(0, 8) { Word = 1 }, new(2, 3) { Word = 1 }, new(0, 8) { Word = 99999 }]);
        var result = RegisterPacker.Pack(p, PackingMode.Verified);
        Assert.True(result.Success, result.Error);
        var parsed = RegForgePipeline.RunFromSource(result.Source!, targets: EmitTargets.None);
        Assert.Equal(new ulong[] { 0, 2 }, parsed.Block.Registers.Select(r => r.Offset));
        Assert.False(RegisterPacker.Pack(p with { Reserved = [new(0, 1) { Word = 0 }] }).Success);
        Assert.False(RegisterPacker.Pack(p with { Reserved = [new(0, 1) { Word = -1 }] }).Success);
        Assert.False(RegisterPacker.Pack(p with { Previous = [new("A", 1, 0, 8), new("B", 1, 0, 8)] }).Success);
    }

    [Fact]
    public void MeasurementsRequireComparableCandidatesBeforeRunningTools()
    {
        var first = RegForgePipeline.RunFromFile(Example("cost_a.rfg"), EmitTargets.None);
        var second = RegForgePipeline.RunFromFile(Example("previous.rfg"), EmitTargets.None);
        Assert.False(first.HasErrors);
        Assert.False(second.HasErrors);
        var dir = Directory.CreateTempSubdirectory("rf-cost-negative-");
        try
        {
            PackingCandidate[] cases = [new("first", first), new("second", second)];
            Assert.Throws<ArgumentException>(() => PackingCost.Measure(cases, "unknown", dir.FullName));
            Assert.Throws<ArgumentException>(() => PackingCost.Measure(cases, "area", dir.FullName));
            Assert.Empty(dir.EnumerateFileSystemInfos());
            var marker = Path.Combine(dir.FullName, "mine.txt");
            File.WriteAllText(marker, "old");
            Assert.Throws<ArgumentException>(() => PackingCost.Measure(cases, "area", dir.FullName));
            Assert.Equal("old", File.ReadAllText(marker));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void PhysicalScoresMatchExhaustiveSmallGrids()
    {
        var rng = new Random(54235);
        for (int trial = 0; trial < 48; trial++)
        {
            int widthA = rng.Next(1, 6), widthB = rng.Next(1, 6), hole = rng.Next(0, 8);
            bool shared = rng.Next(2) == 0;
            var p = new PackingRequest("pair", [new("A", widthA, "rw"), new("B", widthB, shared ? "rw" : "ro")],
                8, [new(hole, 1) { Word = 0 }])
                { Previous = [new("A", 0, 0, widthA), new("B", 1, 0, widthB)] };
            var result = RegisterPacker.Pack(p);
            Assert.True(result.Success, result.Error);
            var parsed = RegForgePipeline.RunFromSource(result.Source!, targets: EmitTargets.None);
            var found = parsed.Block.Registers.SelectMany(r => r.Fields.Select(f => (f.Name, r.Offset, f.Lsb)));
            int moved = found.Count(f => f.Lsb != 0 || f.Offset != (f.Name == "A" ? 0UL : 1UL));
            var best = (3, 3);
            for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            for (int i = 0; i + widthA <= 8; i++)
            for (int j = 0; j + widthB <= 8; j++)
            {
                if (a == 0 && i <= hole && hole < i + widthA || b == 0 && j <= hole && hole < j + widthB) continue;
                if (a == b && (!shared || i < j + widthB && j < i + widthA)) continue;
                int delta = (a == 0 && i == 0 ? 0 : 1) + (b == 1 && j == 0 ? 0 : 1);
                var score = (delta, a == b ? 1 : 2);
                if (score.CompareTo(best) < 0) best = score;
            }
            Assert.Equal(best, (moved, result.RegisterCount));
        }
    }
}
