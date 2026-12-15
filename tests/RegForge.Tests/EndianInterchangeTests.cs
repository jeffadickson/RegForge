using System.Text;
using System.Text.Json;
using RegForge.Core;
using RegForge.Core.Model;
using RegForge.Hse;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check authoring, interchange and generated manifests against fixed physical words.</summary>
public sealed class EndianInterchangeTests
{
    /// <summary>Cover each tuple once. Independent constants avoid sharing the fixture's mask arithmetic.</summary>
    public static IEnumerable<object[]> Cases()
    {
        foreach (var (width, reset) in new (int, ulong)[]
        {
            (8, 0x1A), (16, 0x271A), (24, 0x36271A), (32, 0x4536271A), (64, 0x817263544536271A)
        })
        for (int i = 0; i < 8; i++)
            yield return [width, reset, (i & 4) != 0, (i & 2) != 0, (i & 1) != 0];
    }

    private static string Translate(string text, string from, string to)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        var result = TranslationRegistry.Standard().Translate(stream, from, to);
        Assert.True(result.Success, $"{from} -> {to} {result.Error} {string.Join(", ", result.Losses)}");
        Assert.Empty(result.Losses);
        return result.Output!;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void PhysicalWordSurvivesEveryHop(int width, ulong reset, bool big, bool busBig, bool msb0)
    {
        string source = EndianMatrix.Source(width, big, busBig, msb0);
        var generated = RegForgePipeline.RunFromSource(source, targets: EmitTargets.RegMapJson);
        Assert.False(generated.HasErrors, string.Join(" ", generated.Diagnostics));
        Check(generated.Block);
        string manifest = Assert.Single(generated.Files, f => f.RelativePath.EndsWith(".regmap.json", StringComparison.Ordinal)).Content;
        // The HSE client speaks register values. The simulator implements the
        // protocol peer, so verify each logical byte strobe separately from MMIO.
        var map = RegMapManifest.LoadFromJson(manifest);
        using (var client = new RegForgeClient(map, new InMemorySimTransport(map)))
        {
            Assert.Equal(reset, client.ReadRegister("DATA"));
            Assert.Equal(10UL, client.ReadField("DATA", "LOW"));
            client.WriteField("DATA", "LOW", 5);
            Assert.Equal((reset & ~15UL) | 5, client.ReadRegister("DATA"));
            for (int lane = 0; lane < width / 8; lane++)
            {
                client.WriteRegister("DATA", reset);
                client.WriteRaw(0, 0, (byte)(1 << lane));
                Assert.Equal(reset & ~(0xffUL << (8 * lane)), client.ReadRegister("DATA"));
            }
        }
        using var doc = JsonDocument.Parse(manifest);
        var word = doc.RootElement.GetProperty("registers")[0];
        Assert.Equal(reset, word.GetProperty("reset_value").GetUInt64());
        var low = word.GetProperty("fields").EnumerateArray().Single(f => f.GetProperty("name").GetString() == "LOW");
        Assert.Equal(15UL, low.GetProperty("mask").GetUInt64());
        Assert.Equal(msb0 ? width - 4 : 3, low.GetProperty("declared_high").GetInt32());

        // YAML deliberately specifies the bus first. Key order has no meaning.
        string yaml = $$"""
            name: lanes
            data_width: {{width}}
            bus_endian: {{(busBig ? "big" : "little")}}
            endian: {{(big ? "big" : "little")}}
            bit_order: {{(msb0 ? "msb0" : "lsb0")}}
            auto_health: false
            registers:
              - name: DATA
                offset: 0
                fields:
                  - name: LOW
                    bits: "3:0"
                    reset: 10
                  - name: HIGH
                    bits: "{{width - 1}}:4"
                    reset: {{reset >> 4}}
            """;
        foreach (var (input, format) in new[] { (source, "rfg"), (manifest, "json"), (yaml, "yaml") })
        {
            string json = Translate(input, format, "exchange");
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            Check(TranslationRegistry.Standard().Read("exchange", stream, new()).Block);
            string rebuilt = Translate(json, "exchange", "rfg");
            var replay = RegForgePipeline.RunFromSource(rebuilt, targets: EmitTargets.RegMapJson);
            Assert.False(replay.HasErrors, string.Join(" ", replay.Diagnostics));
            Check(replay.Block);
        }

        void Check(RegisterBlock block)
        {
            Assert.Equal(width, block.DataWidth);
            Assert.Equal(big ? Endianness.Big : Endianness.Little, block.Endian);
            Assert.Equal(busBig ? Endianness.Big : Endianness.Little, block.BusEndian);
            Assert.Equal(msb0 ? BitOrder.Msb0 : BitOrder.Lsb0, block.BitOrder);
            Assert.Equal(width > 8 && big != busBig, block.NeedsByteSwap);
            var data = Assert.Single(block.Registers);
            Assert.Equal(width, data.Width);
            Assert.Equal(reset, data.ResetValue);
            var f = data.Fields.Single(x => x.Name == "LOW");
            var g = data.Fields.Single(x => x.Name == "HIGH");
            Assert.Equal((3, 0), (f.Msb, f.Lsb));
            Assert.Equal((width - 1, 4), (g.Msb, g.Lsb));
            Assert.Equal(msb0 ? (width - 4, width - 1) : (3, 0), (f.DeclaredHigh, f.DeclaredLow));
            Assert.Equal(msb0 ? (0, width - 5) : (width - 1, 4), (g.DeclaredHigh, g.DeclaredLow));
        }
    }

    [Theory]
    [InlineData("mixed32.rfg", 0x4536271AUL, true, true)]
    [InlineData("mixed24.rfg", 0x36271AUL, false, false)]
    public void ManualExamplesStayAlignedWithTheMatrix(string name, ulong expected, bool big, bool msb0)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "endian", name);
        var result = RegForgePipeline.RunFromFile(path, EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.Equal(big, result.Block.Endian == Endianness.Big);
        Assert.True(result.Block.NeedsByteSwap);
        Assert.Equal(msb0, result.Block.BitOrder == BitOrder.Msb0);
        Assert.Equal(expected, Assert.Single(result.Block.Registers).ResetValue);
    }

    [Fact]
    public void BadOrderDoesNotSilentlySelectLittleEndian()
    {
        foreach (string key in new[] { "endian", "bus_endian", "bit_order" })
        foreach (string format in new[] { "yaml", "json" })
        {
            string input = format == "json" ? $"{{\"{key}\":\"backwards\"}}" : $"{key}: backwards";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
            var rejected = TranslationRegistry.Standard().Translate(stream, format, "exchange");
            Assert.Null(rejected.Output);
            Assert.Contains("backwards", rejected.Error);
        }
    }

    [Fact]
    public void AsymmetricPartialByteLanesCannotBeReversedWithoutLosingBits()
    {
        var result = RegForgePipeline.RunFromSource(EndianMatrix.Source(12, true, false, false), targets: EmitTargets.Verilog);
        Assert.Contains(result.Diagnostics, d => d.Code == "DRC291");
        Assert.Empty(result.Files);
    }
}
