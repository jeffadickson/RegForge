using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Model;
using RegForge.Core.Packing;
using RegForge.Core.Validation;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-PACK-GROUPS. Exercise both parsers, optimization, ABI replay and independent audit.</summary>
public sealed class PackingGroupTests
{
    private static string Example(string ext) =>
        Path.Combine(AppContext.BaseDirectory, "../../../../../examples/packing/groups." + ext);

    private static PipelineResult Compile(string body, PackingSession? session = null) =>
        RegForgePipeline.RunFromSource("@regblock(name=\"probe\", data_width=8, addr_width=12, auto_health=false) " +
            "block probe { pack X { " + body + " } }", targets: EmitTargets.RegMapJson, packing: session);

    private static RegisterBlock Success(PipelineResult result)
    {
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        return result.Block;
    }

    [Fact]
    public void BothLanguagesProduceTheSameLayoutAndReplay()
    {
        string Run(string ext)
        {
            var result = CameoRegScriptHost.RunFromFile(Example(ext), EmitTargets.RegMapJson);
            var block = Success(result);
            Assert.Equal(2, block.Registers.Count);
            var calibration = block.Registers.Single(r => r.Fields.Any(f => f.Name == "TRIM"));
            Assert.Equal(2, calibration.Fields.Count);
            Assert.Contains(calibration.Fields, f => f.Name == "SCALE");
            var rest = block.Registers.Single(r => r != calibration);
            Assert.Equal(4, rest.Fields.Count);
            Assert.Equal(rest.Fields.Single(f => f.Name == "DIVIDER").Msb + 1,
                rest.Fields.Single(f => f.Name == "PERIOD").Lsb);
            var replay = CameoRegScriptHost.RunFromFile(Example(ext), EmitTargets.RegMapJson,
                packing: new PackingSession(block.Packing.Export()));
            Success(replay);
            Assert.Equal(Assert.Single(result.Files).Content, Assert.Single(replay.Files).Content);
            return result.Files.Single().Content;
        }
        Assert.Equal(Run("rfg"), Run("cameo"));
    }

    [Theory]
    [InlineData("together=true", "field A : rw, word=0 field B : rw, word=1")]
    [InlineData("ordered=true", "field A [5] : rw field B [1] : rw")]
    [InlineData("contiguous=true", "field A [2] : rw field B [4] : rw")]
    [InlineData("prefer_together=true, ordered=true", "field A : rw")]
    [InlineData("together=true, prefer_together=true", "field A : rw")]
    [InlineData("contiguous=true, together=false", "field A : rw")]
    [InlineData("exclusive=1", "field A : rw")]
    [InlineData("contiguos=true", "field A : rw")]
    [InlineData("ordered=true, ordered=false", "field A : rw")]
    [InlineData("ordered=true", "")]
    public void ImpossibleOrMalformedGroupsPublishNothing(string options, string fields)
    {
        var result = Compile($"@group({options}) group G {{ {fields} }}");
        Assert.True(result.HasErrors);
        Assert.Empty(result.Files);
    }

    [Theory]
    [InlineData("rf.pack_group(\"G\", true, true, false, false, false)")]
    [InlineData("rf.pack_group(\"DISPLAY\", true, false, false, false, false)")]
    public void ScriptRejectsUnusedAndLateDeclarations(string command)
    {
        string source = File.ReadAllText(Example("cameo")).Replace("rf.end_pack()", command + "\nrf.end_pack()");
        var (_, diagnostics, _) = CameoRegScriptHost.Evaluate(source);
        Assert.Contains(diagnostics, d => d.Code == "RF_PACK");
    }

    [Fact]
    public void HardOptionsAreIndependentAndAffectLockIdentity()
    {
        const string body = "@group(ordered=true) group G { field A [1] : rw field B [6] : rw }";
        var block = Success(Compile(body));
        var change = Compile(body.Replace("ordered", "together"), new PackingSession(block.Packing.Export()));
        Assert.True(change.HasErrors);
        Assert.Empty(change.Files);
        Success(Compile("@group(contiguous=true) group G { field A [5] : rw field B [4] : rw }"));
        Success(Compile("@group(together=false) group G { field A : rw, word=0 field B : rw, word=1 }"));
        var exclusive = Success(Compile("@group(exclusive=true) group G { field A : rw } field B : rw"));
        Assert.Equal(2, exclusive.Registers.Count);
        Assert.True(Compile("@group(exclusive=true) group G { field A : rw, word=0 } field B : rw, word=0").HasErrors);
    }

    [Fact]
    public void PreferenceCannotIncreaseWordCountAndSplitLockReplays()
    {
        const string body = "field A (5) : rw field B (5) : rw " +
            "@group(prefer_together=true) group G { field C (3) : rw field D (3) : rw }";
        var block = Success(Compile(body));
        Assert.Equal(2, block.Registers.Count);
        Assert.All(block.Registers, r => Assert.Equal(2, r.Fields.Count));
        Success(Compile(body, new PackingSession(block.Packing.Export())));
        Assert.Equal(3, Success(Compile(body.Replace("prefer_together", "together"))).Registers.Count);
    }

    [Theory]
    [InlineData("ordered")]
    [InlineData("contiguous")]
    [InlineData("exclusive")]
    [InlineData("prefer_together")]
    public void AuditorRejectsTamperedPhysicalLayout(string option)
    {
        string others = option is "exclusive" or "prefer_together" ? "field C (5) : rw field D : rw" : "";
        var result = Compile($"@group({option}=true) group G {{ field A (2) : rw field B (2) : rw }} " + others);
        var block = Success(result);
        var row = block.Registers.Single(r => r.Fields.Any(f => f.Name == "A"));
        var a = row.Fields.Single(f => f.Name == "A");
        var b = row.Fields.Single(f => f.Name == "B");
        static void Move(FieldDef f, int bit)
        {
            int width = f.Width;
            f.Lsb = bit;
            f.Msb = bit + width - 1;
        }
        if (option == "ordered") { Move(a, 4); Move(b, 0); }
        else if (option == "contiguous") Move(b, 5);
        else
        {
            var other = block.Registers.Single(r => r != row);
            var d = block.Registers.SelectMany(r => r.Fields).Single(f => f.Name == "D");
            other.Fields.Remove(d);
            row.Fields.Remove(d);
            Move(a, 0);
            Move(b, 2);
            Move(d, 4);
            row.Fields.Add(d);
            if (option == "prefer_together")
            {
                row.Fields.Remove(b);
                Move(other.Fields.Single(), 0);
                Move(b, 5);
                other.Fields.Add(b);
            }
        }
        var report = DeepAudit.Inspect(block, result.Files, EmitTargets.RegMapJson);
        Assert.Contains(report.Checks, c => c.Rule == "AUD102" && !c.Passed);
    }

    [Theory]
    [InlineData(PackingMode.Fast)]
    [InlineData(PackingMode.Optimal)]
    public void StackedOptionsAndLatePinPreserveOrder(PackingMode mode)
    {
        var result = Compile("@group(contiguous=true) @group(ordered=true) @group(exclusive=true) " +
            "group G { field A : rw field B : rw field C [4] : rw } field D : rw, word=0",
            new PackingSession(mode));
        var regs = Success(result).Registers;
        Assert.Equal(2, regs.Count);
        Assert.Equal(new[] { 2, 3, 4 }, regs.Single(r => r.Name == "X_1").Fields.Select(f => f.Lsb));
    }

    [Fact]
    public void ReservedHoleCannotBridgeAContiguousGroup()
    {
        const string body = "reserved [4] @group(contiguous=true) group G { field A (3) : rw field B (3) : rw }";
        Assert.True(Compile(body).HasErrors);
        Success(Compile(body.Replace("contiguous", "together")));
    }

    [Fact]
    public void CrossPolicyAndPinnedSoftGroupsMaySplit()
    {
        const string body = "@group(prefer_together=true) group G { field A : rw, word=1 field B : rw, word=2 field C : ro }";
        var regs = Success(Compile(body)).Registers;
        Assert.Equal(3, regs.Count);
    }

    [Fact]
    public void MalformedBooleanFuzzRejectsEveryUnknownOption()
    {
        var rng = new Random(72961);
        for (int i = 0; i < 32; i++)
        {
            string option = $"ordered_{rng.Next(100000)}";
            var invalid = Compile($"@group({option}=true) group G {{ field A : rw }}");
            Assert.True(invalid.HasErrors);
            Assert.Empty(invalid.Files);
        }
    }

    [Fact]
    public void PreferredPairsMatchIndependentEnumeration()
    {
        // All 4^4 assignments are small enough to enumerate without search pruning.
        var random = new Random(7419);
        for (int trial = 0; trial < 64; trial++)
        {
            int[] widths = Enumerable.Range(0, 4).Select(_ => random.Next(1, 9)).ToArray();
            var best = (Words: 5, Splits: 3);
            for (int mask = 0; mask < 256; mask++)
            {
                var words = Enumerable.Range(0, 4).Select(i => (mask >> (2 * i)) & 3).ToArray();
                if (Enumerable.Range(0, 4).GroupBy(i => words[i]).Any(g => g.Sum(i => widths[i]) > 8)) continue;
                var score = (words.Distinct().Count(), (words[0] == words[1] ? 0 : 1) + (words[2] == words[3] ? 0 : 1));
                if (score.CompareTo(best) < 0) best = score;
            }
            string Pair(int i) => $"@group(prefer_together=true) group G{i} {{ field A{i} ({widths[i]}) : rw field B{i} ({widths[i+1]}) : rw }}";
            var regs = Success(Compile(Pair(0) + " " + Pair(2))).Registers;
            int Splits(int i) => regs.Any(r => r.Fields.Any(f => f.Name == $"A{i}") && r.Fields.Any(f => f.Name == $"B{i}")) ? 0 : 1;
            Assert.Equal(best, (regs.Count, Splits(0) + Splits(2)));
        }
    }
}
