using RegForge.Core;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>
/// Comprehensive tests for Cameo-Reg v2 specification language enhancements:
/// multi-file import, param + CLI overrides, if/else conditionals, reusable group + instantiate,
/// align/reserve layout directives, physical unit literals (50MHz, 10ms, 60s), key_ascii,
/// typed bus lists ([direct, axi4_lite, tlul]), field range/scale/format + DRC checks,
/// and first-class safety invariants emitted to HTML5, JSON, and VeloFormal contracts.
/// </summary>
public sealed class CameoRegV2Tests
{
    private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void CameoRegV2_ShowcaseFile_ImportsGroupsUnitsParamsInvariantsAndGeneratesCleanly()
    {
        string spec = Path.Combine(RepoRoot, "examples", "10_cameoreg_v2_showcase.rfg");
        var res = RegForgePipeline.RunFromFile(spec, EmitTargets.Verilog | EmitTargets.Cpp | EmitTargets.Html | EmitTargets.Formal | EmitTargets.RegMapJson);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));

        var blk = res.Block;
        Assert.Equal("v2_telemetry_hub", blk.Name);
        Assert.Equal(50_000_000UL, blk.BusClockHz);
        Assert.Contains(BusProtocol.Direct, blk.Buses);
        Assert.Contains(BusProtocol.Axi4Lite, blk.Buses);
        Assert.Contains(BusProtocol.TileLinkUl, blk.Buses);
        Assert.Contains("common/flight_common.rfg", blk.Imports);
        Assert.Equal("DO-254 DAL-B SHARED LIBRARY", blk.Banner.Classification);

        // Lock: key_ascii = "ARM" (0x41, 0x52, 0x4D), 10ms @ 50MHz = 500_000, 60s @ 50MHz = 3_000_000_000
        var lk = Assert.Single(blk.Locks);
        Assert.Equal([0x41UL, 0x52UL, 0x4DUL], lk.Keys);
        Assert.Equal(500_000UL, lk.SeqTimeoutCycles);
        Assert.Equal(3_000_000_000UL, lk.TimeoutCycles);

        // Conditional ECC branch active by default
        var cal = blk.Registers.First(r => r.Name == "CAL_SCALE");
        Assert.Equal(HardeningKind.SecdedHsiao, cal.Hardening);

        // Instantiated group CH[2] @ 0x40 += 0x10
        var ch0Ctrl = blk.Registers.First(r => r.Name == "CH0_CTRL");
        var ch1Data = blk.Registers.First(r => r.Name == "CH1_DATA");
        Assert.Equal(0x40UL, ch0Ctrl.Offset);
        Assert.Equal(0x54UL, ch1Data.Offset);
        var gainField = ch0Ctrl.Fields.First(f => f.Name == "GAIN");
        Assert.Equal(1UL, gainField.MinValue);
        Assert.Equal(200UL, gainField.MaxValue);
        Assert.Equal(0.05, gainField.Scale);
        Assert.Equal("u8", gainField.Format);

        // Safety invariant propagated to HTML5 datasheet, RegMap JSON, and VeloFormal .vfc
        Assert.Single(blk.Invariants);
        string html = res.Files.First(f => f.RelativePath.EndsWith("_datasheet.html")).Content;
        Assert.Contains("Safety Invariants", html);
        Assert.Contains("Channels cannot activate in SAFE_MODE", html);
        Assert.Contains("Range: 1..200", html);

        string cpp = res.Files.First(f => f.RelativePath.EndsWith("_regs.hpp")).Content;
        Assert.Contains("in_range(", cpp);
        Assert.Contains("to_physical(", cpp);

        string vfc = res.Files.First(f => f.RelativePath.EndsWith("_regblock.vfc")).Content;
        Assert.Contains("Channels cannot activate in SAFE_MODE", vfc);

        string json = res.Files.First(f => f.RelativePath.EndsWith(".regmap.json")).Content;
        Assert.Contains("\"invariants\"", json);
    }

    [Fact]
    public void CameoRegV2_ParamOverrides_SwitchConditionalBranchesAndChannelCount()
    {
        string spec = Path.Combine(RepoRoot, "examples", "10_cameoreg_v2_showcase.rfg");
        var overrides = new Dictionary<string, ulong>
        {
            ["NUM_CHANNELS"] = 4,
            ["ENABLE_ECC"] = 0
        };
        var res = RegForgePipeline.RunFromFile(spec, EmitTargets.None, paramOverrides: overrides);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));

        var cal = res.Block.Registers.First(r => r.Name == "CAL_SCALE");
        Assert.Equal(HardeningKind.None, cal.Hardening);
        Assert.Contains(res.Block.Registers, r => r.Name == "CH3_DATA" && r.Offset == 0x74UL);
    }

    [Fact]
    public void CameoRegV2_FieldRangeDrc_DetectsInvertedAndOverflowRanges()
    {
        string badSpec = """
            @regblock(name = "bad_range", data_width = 32)
            block bad_range {
                @reg(offset = 0x00)
                reg CFG {
                    field INV [7:0] : rw = 5, range = 100..10
                    field OVF [3:0] : rw = 0, range = 0..99
                }
            }
            """;
        var res = RegForgePipeline.RunFromSource(badSpec, "bad.rfg", EmitTargets.None);
        Assert.True(res.HasErrors);
        Assert.Contains(res.Diagnostics, d => d.Code == "DRC065");
        Assert.Contains(res.Diagnostics, d => d.Code == "DRC066");
    }
}
