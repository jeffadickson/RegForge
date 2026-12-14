using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G64 checks directed edges, including aliases and one-way endpoints.</summary>
public sealed class TranslationMatrixTests
{
    private const string Rw = """
        @regblock(name = "matrix", addr_width = 12, data_width = 32, auto_health = false)
        block matrix {
            @reg(offset = 0)
            reg CTRL { field MODE [1:0] : rw = 2, hw = r }
        }
        """;

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
    private static byte[] Example(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", name));

    private static TranslationResult Convert(string from, string to, byte[] source, string? tool = null)
    {
        using var stream = new MemoryStream(source);
        return TranslationRegistry.Standard().Translate(stream, from, to,
            new("matrix." + from, Tool: tool, Compatible: "example,matrix", BaseAddress: 0x100000020UL, Size: 0x1000));
    }

    private static byte[] Fixture(string from)
    {
        switch (from)
        {
            case "xlsx":
                using (var sheet = ExchangeTests.Workbook(false)) return sheet.ToArray();
            case "json":
                return Bytes("""
                    {"name":"matrix","data_width":32,"auto_health":false,"registers":[
                        {"name":"CTRL","offset":0,"fields":[{"name":"MODE","lsb":0,"msb":1,"reset":2}]}]}
                    """);
            case "reggen-json":
                return Bytes("""
                    {"name":"matrix","regwidth":32,"registers":[
                        {"name":"CTRL","fields":[{"name":"MODE","bits":"1:0","resval":2,"swaccess":"rw","hwaccess":"hro"}]}]}
                    """);
            case "yaml" or "yml":
                return Bytes("""
                    name: matrix
                    data_width: 32
                    registers:
                      - name: CTRL
                        offset: 0
                        fields:
                          - name: MODE
                            bits: "1:0"
                            access: rw
                            hw: r
                            reset: 2
                    """);
            case "sv" or "v" or "hdl":
                return Bytes("logic [1:0] ctrl; // @regforge rw offset=0 reset=2");
            case "vhd" or "vhdl":
                return Bytes("signal ctrl : std_logic_vector(1 downto 0); -- @regforge rw offset=0 reset=2");
            case "opentitan-full": return Example("matrix.hjson");
            case "systemrdl2":
                return Bytes("addrmap matrix { reg { field { sw=rw; hw=r; } MODE[1:0] = 2; } CTRL @ 0; };");
            default:
                var encoded = Convert("rfg", from, Bytes(Rw));
                Assert.True(encoded.Success, from + " " + encoded.Error);
                return Bytes(encoded.Output!);
        }
    }

    // Output-only recipes carry a device aperture or an AXI wrapper reference,
    // so inspect those contracts rather than re-reading them as register maps.
    private static void CheckRow(string from, string? tool = null, bool? platforms = null)
    {
        var registry = TranslationRegistry.Standard();
        byte[] fixture = Fixture(from);
        string reader = from;
        if (tool != null)
        {
            // Each immutable external fixture is elaborated once. The real exchange
            // writer checks the result by semantic re-import. Give every subsequent
            // writer its own freshly decoded copy since packaging elaborates in place.
            var compiled = Convert(from, "exchange", fixture, tool);
            Assert.True(compiled.Success, compiled.Error);
            Assert.Null(Convert(from, "exchange", [], tool).Output);
            fixture = Bytes(compiled.Output!);
            reader = "exchange";
        }
        foreach (string to in registry.Outputs)
        {
            if (platforms.HasValue && platforms != (to is "vivado" or "platform-designer" or "dtsi")) continue;
            string edge = from + " -> " + to;
            var invalid = Convert(reader, to, []);
            Assert.True(!invalid.Success && invalid.Output == null && invalid.Error != null, edge);
            var result = Convert(reader, to, fixture);
            if (to == "dtsi")
            {
                Assert.True(result.Success, edge + ": " + result.Error);
                Assert.Contains("reg = <0x1 0x20 0x0 0x1000>;", result.Output);
            }
            else if (to is "vivado" or "platform-designer")
            {
                Assert.True(result.Success, edge + ": " + result.Error);
                Assert.Contains("_axi4_lite", result.Output);
                Assert.Contains("_regblock.sv", result.Output);
            }
            else if (from == "opentitan-full" && to != "exchange")
            {
                // The upstream tool adds bus and clock metadata that flat formats cannot carry.
                Assert.Null(result.Output);
                Assert.Contains(result.Losses, l => l.Property == "bus_interfaces");
            }
            else if (from == "xlsx" && to is "toml" or "hdl-registers" or "hdl_registers" or "rdl" or "peakrdl" or "systemrdl")
            {
                Assert.Null(result.Output);
                Assert.Equal(new SourceSpan("matrix.xlsx", 2, 1), Assert.Single(result.Losses, l => l.Property == "width").Location);
            }
            else
            {
                Assert.True(result.Success, edge + ": " + result.Error + string.Join("|", result.Losses));
                using var bytes = new MemoryStream(Bytes(result.Output!));
                var word = Assert.Single(registry.Read(to, bytes, new("matrix." + to)).Block.Registers);
                var field = Assert.Single(word.Fields);
                Assert.Equal(0UL, word.Offset);
                Assert.Equal((FieldAccess.Rw, HwAccess.Read), (field.Access, field.HwAccess));
                Assert.Equal(from == "xlsx" ? ulong.MaxValue : from == "opentitan-full" ? 255UL : 3UL, field.Mask);
                Assert.Equal(from == "xlsx" ? 0x8000000000000001UL : 2UL, word.ResetValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryNativeReaderAndWriterAreExercisedInBothPositiveAndNegativeCases(bool platforms)
    {
        var registry = TranslationRegistry.Standard();
        foreach (string from in registry.Inputs.Except(["opentitan-full", "systemrdl2"]))
            CheckRow(from, platforms: platforms);
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void UpstreamSystemRdlToEveryWriter() =>
        CheckRow("systemrdl2", Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"));

    [InteropTool("REGFORGE_REGTOOL")]
    public void UpstreamRegtoolToEveryWriter() =>
        CheckRow("opentitan-full", Environment.GetEnvironmentVariable("REGFORGE_REGTOOL"));

    [Fact]
    public void EveryBidirectionalEffectProfileRetainsWriteOneToClearOrRecordsLoss()
    {
        var registry = TranslationRegistry.Standard();
        var status = Bytes(Rw.Replace("offset = 0", "offset = 4").Replace("rw = 2, hw = r", "w1c = 1, hw = set"));
        var formats = registry.Inputs.Intersect(registry.Outputs).ToArray();
        foreach (string from in formats)
        {
            var input = Convert("rfg", from, status);
            if (!input.Success)
            {
                Assert.Null(input.Output);
                Assert.NotEmpty(input.Losses);
                continue;
            }
            foreach (string to in formats)
            {
                var result = Convert(from, to, Bytes(input.Output!));
                if (!result.Success)
                {
                    Assert.Null(result.Output);
                    Assert.NotEmpty(result.Losses);
                    Assert.All(result.Losses, l => Assert.Contains(l.Property, new[] { "access", "offset", "hw", "sw" }));
                    continue;
                }
                using var stream = new MemoryStream(Bytes(result.Output!));
                var reg = Assert.Single(registry.Read(to, stream, new()).Block.Registers);
                var f = Assert.Single(reg.Fields);
                Assert.Equal((4UL, 1UL, 3UL), (reg.Offset, reg.ResetValue, f.Mask));
                Assert.Equal((FieldAccess.W1c, HwAccess.Set), (f.Access, f.HwAccess));
            }
        }
    }
}
