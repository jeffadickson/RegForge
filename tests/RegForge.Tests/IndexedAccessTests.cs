using RegForge.Core;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check portal traffic against the independent physical register addresses.</summary>
public sealed class IndexedAccessTests
{
    private static string Source => File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/relationships/indexed.rfg")));

    [Fact]
    public void StridedMembersRetainSeparateStateAndRejectReservedIndex()
    {
        var result = RegForgePipeline.RunFromSource(Source, targets: EmitTargets.Verilog | EmitTargets.RegMapJson | EmitTargets.Vhdl);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        var map = RegMapManifest.LoadFromJson(result.Files.Single(x => x.RelativePath.EndsWith(".regmap.json")).Content);
        using var dev = new RegForgeClient(map, new InMemorySimTransport(map));
        const string port = "DATA_PORT";
        for (int i = 0; i < 3; i++)
        {
            dev.WriteIndexed(port, i, 0xCAFE);
            Assert.Equal((ulong)i * 16, dev.ReadRaw(0));
            dev.WriteRaw((ulong)(32 + 8 * i), (ulong)(i + 7), 1);
        }
        for (int i = 2; i >= 0; i--)
            Assert.Equal((ulong)(0xCA07 + i), dev.ReadIndexed(port, i));
        Assert.Throws<ArgumentOutOfRangeException>(() => dev.ReadIndexed(port, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => dev.WriteIndexed(port, 3, 0));
        Assert.Throws<ArgumentException>(() => dev.ReadIndexed("SELECTOR", 1));
        Assert.Equal(0UL, dev.ReadRaw(0));
        dev.WriteRaw(0, 0x30);
        Assert.Throws<InvalidOperationException>(() => dev.ReadRaw(4));
        Assert.Throws<InvalidOperationException>(() => dev.WriteRaw(4, 0));
        for (int i = 0; i < 3; i++)
            Assert.Equal((ulong)(0xCA07 + i), dev.ReadRaw((ulong)(32 + i * 8)));
    }

    [Theory]
    [InlineData("count = 3", "count = 5")]
    [InlineData("SELECTOR.CHANNEL", "SELECTOR.ABSENT")]
    [InlineData("SELECTOR.CHANNEL", "DATA_PORT.VALUE")]
    [InlineData("SELECTOR.CHANNEL", "SELECTOR")]
    [InlineData("indexed_bank", "missing_bank")]
    [InlineData("field CHANNEL", "field OTHER [0] : rw = 0 field CHANNEL")]
    [InlineData("reg DEVICE { field VALUE", "reg DEVICE { field OTHER")]
    [InlineData("reg DEVICE { field VALUE [15:0] : rw", "reg DEVICE { field VALUE [15:0] : ro")]
    public void MalformedRouteHasNoOutputs(string from, string to)
    {
        var result = RegForgePipeline.RunFromSource(Source.Replace(from, to), targets: EmitTargets.None);
        Assert.Contains(result.Diagnostics, d => d.Code == "DRC086");
        Assert.Empty(result.Files);
    }
}
