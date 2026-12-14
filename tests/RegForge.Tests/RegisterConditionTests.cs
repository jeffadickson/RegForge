using RegForge.Core;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check all values of the example mode field against independent truth tables.</summary>
public sealed class RegisterConditionTests
{
    private static string Source => File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/relationships/gated.rfg")));

    [Fact]
    public void DeniedWritesDoNotAlterEitherAddress()
    {
        var result = RegForgePipeline.RunFromSource(Source, targets: EmitTargets.Verilog | EmitTargets.RegMapJson | EmitTargets.Vhdl);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        var map = RegMapManifest.LoadFromJson(result.Files.Single(x => x.RelativePath.EndsWith(".regmap.json")).Content);
        using var device = new RegForgeClient(map, new InMemorySimTransport(map));
        ulong expected = 0;
        for (ulong mode = 0; mode < 16; mode++)
        {
            device.WriteRaw(0, mode << 4);
            if (mode is 2 or 6 or 10 or 14)
            {
                device.WriteRaw(8, mode);
                expected = mode;
            }
            else Assert.Throws<InvalidOperationException>(() => device.WriteRaw(8, 0xFE));
            if (mode == 0)
            {
                Assert.Throws<InvalidOperationException>(() => device.ReadRaw(4));
                Assert.Throws<InvalidOperationException>(() => device.ReadRaw(8));
            }
            else
            {
                Assert.Equal(expected, device.ReadRaw(4));
                Assert.Equal(expected, device.ReadRaw(8));
            }
        }
    }

    [Theory]
    [InlineData("CONFIG.PAYLOAD == 1")]
    [InlineData("MIRROR.PAYLOAD == 2")]
    [InlineData("OTHER.MODE == 1")]
    [InlineData("CONTROL.MODE & 0 == 0")]
    [InlineData("CONTROL.MODE & 3 == 4")]
    [InlineData("CONTROL.MODE == 16")]
    [InlineData("CONTROL.MODE + 1")]
    public void InvalidGuardRejectsTheWholeBatch(string invalid)
    {
        var result = RegForgePipeline.RunFromSource(Source.Replace("CONTROL.MODE != 0", invalid), targets: EmitTargets.None);
        Assert.Contains(result.Diagnostics, d => d.Code == "DRC085");
        Assert.Empty(result.Files);
    }
}
