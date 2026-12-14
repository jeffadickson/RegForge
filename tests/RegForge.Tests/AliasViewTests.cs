using RegForge.Core;
using RegForge.Core.Analysis;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Shared-storage regression checks independent of the generated selector text.</summary>
public sealed class AliasViewTests
{
    private static string Source => File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/relationships/aliases.rfg")));

    [Fact]
    public void AliasCrossesAddressesButRetainsOneLockAndOneShadow()
    {
        var result = RegForgePipeline.RunFromSource(Source, targets: EmitTargets.Verilog | EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        var map = RegMapManifest.LoadFromJson(result.Files.Single(x => x.RelativePath.EndsWith(".regmap.json")).Content);
        var view = map.GetRegister("MIRROR");
        Assert.Equal("CONTROL", view.AliasOf);
        Assert.Equal("PERMIT", view.Lock);
        Assert.Equal(0xFF00UL, view.GetField("SCALE").Mask);
        using var device = new RegForgeClient(map, new InMemorySimTransport(map));
        var rng = new Random(36003738);
        ulong expected = 0;
        for (int i = 0; i < 96; i++)
        {
            ulong address = i % 2 == 0 ? 8UL : 4UL;
            ulong data = (ulong)rng.Next(65536);
            byte strobe = (byte)rng.Next(1, 4);
            device.Unlock("PERMIT");
            device.WriteRaw(address, data, strobe);
            if ((strobe & 1) != 0) expected = (expected & 0xFF00) | (data & 1);
            if ((strobe & 2) != 0) expected = (expected & 1) | (data & 0xFF00);
            Assert.Throws<InvalidOperationException>(() => device.WriteRaw(12 - address, 0));
            Assert.Equal(expected, device.ReadRaw(12 - address));
        }

        device.WriteRaw(16, 0x1234);
        device.WriteRaw(12, 0x1234);
        Assert.Equal(0x1234UL, device.ReadRaw(16));
        device.WriteRaw(12, 0x5678);
        Assert.Equal(0x1234UL, device.ReadRaw(16));
        device.WriteRaw(12, 0x5678);
        Assert.Equal(0x1234UL, device.ReadRaw(12));
    }

    [Fact]
    public void ContradictoryAliasIsRejectedWithoutArtifacts()
    {
        var bad = Source.Replace("reg MIRROR { field ENABLE [0] : rw", "reg MIRROR { field ENABLE [0] : ro");
        var result = RegForgePipeline.RunFromSource(bad, targets: EmitTargets.Verilog);
        Assert.Contains(result.Diagnostics, d => d.Code == "DRC084");
        Assert.Empty(result.Files);
    }

    [Fact]
    public void AliasRetargetingChangesAbiEvenWithIdenticalLayouts()
    {
        string before = Source.Replace("    @reg(offset = 16,",
            "    @reg(offset = 20, hardening = \"shadow\") reg SECOND { field PAYLOAD [15:0] : rw = 0 }\n    @reg(offset = 16,");
        var a = RegForgePipeline.RunFromSource(before, targets: EmitTargets.None);
        var b = RegForgePipeline.RunFromSource(before.Replace("alias_of = \"CONFIG\"", "alias_of = \"SECOND\""), targets: EmitTargets.None);
        Assert.False(a.HasErrors || b.HasErrors);
        Assert.NotEqual(a.Block.SchemaHash, b.Block.SchemaHash);
        Assert.True(SpecDiffAnalyzer.Compare(a.Block, b.Block).HasBreakingChanges);
    }
}
