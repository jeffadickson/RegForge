using System.Numerics;
using System.Text.Json;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Dsl;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>G26–31. Exercise splitting separately from the HDL probes in examples/coherent.</summary>
public sealed class WideSequenceTests
{
    private static string Example(string file) => Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "coherent", file);

    [Fact]
    public void SeparateViewsAndOrderedWordsSurviveOneManifest()
    {
        // The two optional metadata layers must compose without one replacing the other.
        const string source = """
            @regblock(name = "mixed_views", data_width = 32, addr_width = 8, auto_health = false, bus = "direct")
            block mixed_views {
                @reg(offset = 0)
                reg CONTROL { field MODE [7:4] : rw = 0 }
                @reg(offset = 4, read_when = "CONTROL.MODE != 0")
                reg CONFIG { field PAYLOAD [15:0] : rw = 0 }
                @reg(offset = 8, alias_of = "CONFIG")
                reg MIRROR { field PAYLOAD [15:0] : rw = 0 }
                @reg(offset = 16, width = 64, commit_group = "SETPOINT")
                reg TARGET { field VALUE [63:0] : rw = 0 }
            }
            """;
        var result = RegForgePipeline.RunFromSource(source, targets: EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
        var file = Assert.Single(result.Files);
        Assert.EndsWith(".regmap.json", file.RelativePath, StringComparison.Ordinal);
        using var doc = JsonDocument.Parse(file.Content);
        var root = doc.RootElement;
        Assert.Equal(2, root.GetProperty("logical_words").GetArrayLength());
        Assert.Equal("TARGET_W1", root.GetProperty("sequences")[0].GetProperty("trigger").GetString());
        var views = root.GetProperty("registers").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!);
        Assert.Equal("CONFIG", views["MIRROR"].GetProperty("alias_of").GetString());
        Assert.Equal(views["CONFIG"].GetProperty("read_when").GetRawText(),
            views["MIRROR"].GetProperty("read_when").GetRawText());
    }

    [Fact]
    public void BothFrontendsEmitTheSameLogicalAndSequenceMetadata()
    {
        const EmitTargets targets = EmitTargets.RegMapJson | EmitTargets.Sequences | EmitTargets.CHeader | EmitTargets.Verilog |
            EmitTargets.Vhdl | EmitTargets.Testbench;
        var native = CameoRegScriptHost.RunFromFile(Example("wide.rfg"), targets);
        var script = CameoRegScriptHost.RunFromFile(Example("wide.cameo"), targets);
        Assert.False(native.HasErrors, string.Join("\n", native.Diagnostics));
        Assert.False(script.HasErrors, string.Join("\n", script.Diagnostics));
        Assert.Equal(native.Block.SchemaHash, script.Block.SchemaHash);
        foreach (var result in new[] { native, script })
        {
            Assert.NotNull(result.Audit);
            string Get(string suffix) => result.Files.Single(f =>
                f.RelativePath.EndsWith(suffix, StringComparison.Ordinal)).Content;
            Assert.Equal(new ulong[] { 0x89ABCDEF, 0x01234567, 0x76543210, 0xFEDCBA98 },
                result.Block.Registers.Where(r => r.WideGroup == "TARGET").Select(r => r.ResetValue));
            using var doc = JsonDocument.Parse(Get(".regmap.json"));
            var words = doc.RootElement.GetProperty("logical_words");
            Assert.Equal(7, words.GetArrayLength());
            Assert.Equal(96, words[3].GetProperty("logical_lsb").GetInt32());
            var triggers = doc.RootElement.GetProperty("sequences").EnumerateArray()
                .ToDictionary(g => g.GetProperty("name").GetString()!, g => g.GetProperty("trigger").GetString());
            Assert.Equal("TARGET_W3", triggers["SETPOINT"]);
            Assert.Equal("TIMEBASE_W0", triggers["CLOCK"]);
            Assert.Equal("UPPER", triggers["LIMITS"]);
            Assert.Equal("COUNT", triggers["SAMPLE"]);
            Assert.Contains("Write_Wide_TARGET", Get("_sequences.cs"));
            Assert.Contains("read_group_sample", Get("_sequences.py"));
            Assert.Contains("coherent_group_limits_write", Get("_sequences.h"));
            Assert.Contains("STAGED_TARGET_W0", Get("_tb.sv"));
            Assert.Contains("SNAPSHOT_RATE", Get("_tb.sv"));
            Assert.Contains("seq_clock_step", Get("_regblock.sv"));
            Assert.Contains("seq_setpoint_step", Get("_regblock.vhd"));
        }
    }

    [Theory]
    [InlineData(8, "little")]
    [InlineData(16, "big")]
    [InlineData(24, "little")]
    [InlineData(32, "big")]
    [InlineData(64, "little")]
    [InlineData(64, "big")]
    public void RandomResetBytesReconstructInLogicalOrder(int width, string order)
    {
        var random = new Random(261031);
        for (int trial = 0; trial < 16; trial++)
        {
            int bits = random.Next(65, 257);
            var bytes = new byte[(bits + 7) / 8];
            random.NextBytes(bytes);
            bytes[0] >>= bytes.Length * 8 - bits;
            var expected = new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
            var (block, diagnostics) = CameoRegParser.Parse($$"""
                @regblock(name = "counterset", data_width = {{width}}, endian = "{{order}}", auto_health = false)
                block counterset {
                    @reg(width = {{bits}}, offset = 0)
                    reg VALUE { field DATA [{{bits - 1}}:0] : rw = "0x{{Convert.ToHexString(bytes)}}" }
                }
                """);
            Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
            Assert.Equal((bits + width - 1) / width, block.Registers.Count);
            var descending = order == "big" ? block.Registers.AsEnumerable() : block.Registers.AsEnumerable().Reverse();
            Assert.Equal(expected, descending.Aggregate(BigInteger.Zero, (value, word) => (value << width) + word.ResetValue));
            for (int i = 0; i < block.Registers.Count; i++)
                Assert.Equal((ulong)i * block.AddrStride, block.Registers[i].Offset);
        }
    }

    [Fact]
    public void CrossingFieldSpansTwoPhysicalWordsAndPreservesNeighbors()
    {
        var (block, diagnostics) = CameoRegParser.Parse("""
            @regblock(name = "mixed", data_width = 32, endian = "big", auto_health = false)
            block mixed {
                @reg(width = 68)
                reg VALUE {
                    field FLAG [67:36] : ro = 0, hw = w
                    field MID [35:28] : rw = 0xAB
                    field BOTTOM [27:0] : rw = 1
                }
            }
            """);
        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(new ulong[] { 0, 0xA, 0xB0000001 }, block.Registers.Select(r => r.ResetValue));
        Assert.Equal(FieldAccess.Ro, block.Registers[0].Fields.Single().Access);
        Assert.Equal(FieldAccess.Rw, block.Registers[1].Fields.Single(f => f.Name == "MID").Access);
        Assert.Equal(4, block.Registers[0].Fields.Single().Width);
    }

    [Theory]
    [InlineData("0xFEDCBA98", "0x1FEDCBA98")]
    [InlineData("0xFEDCBA98", "0xZZ")]
    [InlineData("width = 128", "width = 128, read_when = \"LIMIT.MODE != 0\"")]
    [InlineData("width = 128", "width = 128, indexed_bank = \"CH\"")]
    [InlineData("offset = 40", "offset = 40, write_when = \"LIMIT.MODE != 0\"")]
    [InlineData("width = 128", "width = 65537")]
    [InlineData("width = 128", "width = 0")]
    [InlineData("[127:0]", "[4294967423:0]")]
    [InlineData("offset = 40", "offset = 32")]
    [InlineData("commit_group = \"LIMITS\"", "commit_group = \"bad-name\"")]
    [InlineData("commit_group = \"LIMITS\"", "snapshot_group = \"LIMITS\"")]
    [InlineData("snapshot_group = \"CLOCK\"", "commit_group = \"ALSO\", snapshot_group = \"CLOCK\"")]
    [InlineData("commit_group = \"SETPOINT\"", "commit_group = \"CLOCK\"")]
    [InlineData("offset = 40, commit_group = \"LIMITS\"", "offset = 40")]
    public void InvalidSequencesAndResetsFailBeforePublication(string before, string after)
    {
        string text = File.ReadAllText(Example("wide.rfg"));
        Assert.Contains(before, text);
        var result = RegForgePipeline.RunFromSource(text.Replace(before, after), targets: EmitTargets.RegMapJson);
        Assert.True(result.HasErrors);
        Assert.Empty(result.Files);
    }
}
