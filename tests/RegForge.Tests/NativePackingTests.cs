using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Model;
using RegForge.Core.Packing;
using Xunit;

namespace RegForge.Tests;

/// <summary>Exercise both real frontends and ABI replay through the ordinary compilation pipeline.</summary>
public sealed class NativePackingTests
{
    private static string Example(string ext) =>
        Path.Combine(AppContext.BaseDirectory, "../../../../../examples/packing/native." + ext);

    private static PipelineResult Compile(string body, PackingSession? session = null) =>
        RegForgePipeline.RunFromSource("@regblock(name=\"probe\",addr_width=12,auto_health=false) block probe { " +
            body + " }", targets: EmitTargets.RegMapJson, packing: session);

    [Theory]
    [InlineData("rfg")]
    [InlineData("cameo")]
    public void NativeMapsSurviveReplay(string ext)
    {
        var result = CameoRegScriptHost.RunFromFile(Example(ext), EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        var regs = result.Block.Registers;
        Assert.Equal(new[] { "VERSION", "CONTROL_0", "CONTROL_1", "ENDPOINT" }, regs.Select(r => r.Name));
        Assert.Equal(new ulong[] { 0, 4, 8, 12 }, regs.Select(r => r.Offset));
        Assert.Equal(HardeningKind.Shadow, regs[2].Hardening);
        Assert.Equal(5, regs[1].Fields.Count);
        Assert.Equal(0, regs[1].Fields.Single(f => f.Name == "ENABLE").Lsb);
        Assert.Equal(0, regs[1].Fields.Single(f => f.Name == "GAIN").Lsb % 4);
        Assert.All(regs[1].Fields, f => Assert.True(f.Msb < 12 || f.Lsb > 15));
        string report = result.Block.Packing.Export();
        Assert.Contains("\"utilization\": 0.5", report);
        var replay = CameoRegScriptHost.RunFromFile(Example(ext), EmitTargets.RegMapJson, packing: new PackingSession(report));
        Assert.False(replay.HasErrors);
        Assert.Equal(report, replay.Block.Packing.Export());
        Assert.Equal(result.Block.SchemaHash, replay.Block.SchemaHash);
        Assert.Throws<ArgumentException>(() => new PackingSession(report.Replace("ENABLE", "DISABLE")));
    }

    [Fact]
    public void BothLanguagesEmitTheSameManifest()
    {
        string Manifest(string ext) => Assert.Single(CameoRegScriptHost.RunFromFile(
            Example(ext), EmitTargets.RegMapJson).Files).Content;
        Assert.Equal(Manifest("rfg"), Manifest("cameo"));
    }

    [Fact]
    public void FuzzOutOfRangeFieldPins()
    {
        // Every generated pin is invalid regardless of solver choice. Retain a fixed seed for replay.
        var random = new Random(30571);
        for (int i = 0; i < 128; i++)
        {
            long pin = random.NextInt64(32, 1L << 40);
            var result = Compile($"pack X {{ field A : rw, bit={pin} }}");
            Assert.True(result.HasErrors && result.Files.Count == 0, $"pin={pin}");
        }
    }

    [Fact]
    public void LockRejectsConstraintAndManualAbiDrift()
    {
        const string body = "pack X { field F (3) : rw } @reg(offset=12) reg Y { field M [0] : rw }";
        string report = Compile(body).Block.Packing.Export();
        foreach (string changed in new[] { body.Replace("(3)", "(4)"), body.Replace("12", "16"),
            body.Replace("[0]", "[2]"), "reg Y { field M [0] : rw }", body + " pack Z { field A : ro }" })
        {
            var result = Compile(changed, new PackingSession(report));
            Assert.True(result.HasErrors);
            Assert.Empty(result.Files);
        }
    }

    [Fact]
    public void ClockGroupAndPinOverridePlacement()
    {
        var result = Compile("""
            @clock_domain(name="adc_clk", reset="adc_rst_n", freq_mhz=50.0)
            @pack(offset=16)
            pack X {
                group pair {
                    field A (4) : rw = 5, clock="adc_clk", word=3, bit=8, units="ticks"
                    field B (4) : rw = 2, clock="adc_clk"
                }
                field C : rw
            }
            """);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        var reg = result.Block.Registers.Single(r => r.Offset == 28);
        Assert.Equal(CdcKind.McpHandshake, reg.CdcKind);
        Assert.Equal(2, reg.Fields.Count);
        var a = reg.Fields.Single(f => f.Name == "A");
        Assert.Equal("ticks", a.Units);
        Assert.Equal(8, a.Lsb);
        Assert.Equal(5UL, a.ResetValue);
    }

    [Theory]
    [InlineData("field A (0) : rw")]
    [InlineData("field A : rw, shadow = maybe")]
    [InlineData("field A : rw, alignment = 0")]
    [InlineData("field A : rw, aligment = 4")]
    [InlineData("field A [1] : rw, bit = 0")]
    [InlineData("field A [2] : rw reserved [3:0]")]
    [InlineData("field A : rw, word=1 field B : ro, word=1")]
    [InlineData("group G { field A : rw, word=1 field B : rw, word=2 }")]
    [InlineData("field A : rw, word=4294967296")]
    [InlineData("reserved [4:9] field A : rw")]
    [InlineData("field A : rw, clock=\"missing\"")]
    public void InvalidPackingPublishesNothing(string body)
    {
        var result = Compile("pack X { " + body + " }");
        Assert.True(result.HasErrors);
        Assert.Empty(result.Files);
    }

    [Theory]
    [InlineData("rf.end_pack()")]
    [InlineData("rf.pack(\"X\", -1)")]
    [InlineData("rf.pack(\"X\", -1) rf.pack(\"Y\", -1)")]
    [InlineData("rf.reserved(7, 4)")]
    public void InvalidScriptScopeFails(string extra)
    {
        string source = File.ReadAllText(Example("cameo"));
        var (_, diagnostics, _) = CameoRegScriptHost.Evaluate(source[..source.IndexOf("rf.reg(", StringComparison.Ordinal)] + extra);
        Assert.Contains(diagnostics, d => d.Code == "RF_PACK");
    }
}
