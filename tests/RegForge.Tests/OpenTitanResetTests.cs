using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62 compares the complete physical reset words against the repeated JSON template.</summary>
public sealed class OpenTitanResetTests
{
    [InteropTool("REGFORGE_REGTOOL")]
    public void UpstreamResetsDifferAcrossWordsAndWithinPackedFields()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "interchange", "indexed_reset.hjson");
        using var source = File.OpenRead(path);
        var registry = TranslationRegistry.Standard();
        var result = registry.Translate(source, "opentitan-full", "exchange",
            new(path, Tool: Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")));
        Assert.True(result.Success, result.Error);
        using var saved = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
        var words = registry.Read("exchange", saved, new()).Block.Registers;
        Assert.Equal(new[] { "PORT_0", "PORT_1", "SLOT_0", "SLOT_1" }, words.Select(r => r.Name));
        Assert.Equal(new ulong[] { 0, 4, 8, 12 }, words.Select(r => r.Offset));
        // Four 6-bit slots at shifts 2,10,18,26. The fifth restarts at bit 2.
        Assert.Equal(new ulong[] { 2, 3, 0x201c1814, 0x24 }, words.Select(r => r.ResetValue));
        Assert.Equal(new ulong[] { 2, 3, 5, 6, 7, 8, 9 },
            words.SelectMany(r => r.Fields).Select(f => f.ResetValue));
    }

    private const string Model = """
        {"name":"chip","regwidth":32,"registers":[
          {"multireg":{"name":"P","count":2,"compact":false,"fields":[
            {"name":"V","bits":"7:2","resval":1,"swaccess":"rw","hwaccess":"hro"}]}},
          {"name":"CTRL","fields":[{"name":"F","bits":"0","resval":1,"swaccess":"rw","hwaccess":"hro"}]}
        ]}
        """;

    private const string Header = """
        #define CHIP_P_0_REG_REG_OFFSET 2
        #define CHIP_P_0_REG_OFFSET 0x0
        #define CHIP_P_0_REG_RESVAL 0x8u
        #define CHIP_P_1_REG_OFFSET 0x4
        #define CHIP_P_1_REG_RESVAL \
             0xcu
        #define CHIP_CTRL_REG_OFFSET 0x8
        #define CHIP_CTRL_REG_RESVAL 0x1u
        """;

    private static ExchangeMap Template()
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(Model));
        return TranslationRegistry.Standard().Read("reggen-json", input, new());
    }

    [Fact]
    public void PhysicalWordsHonorLineContinuationsAndIgnoreUnrelatedFieldMacros()
    {
        var map = Template();
        var words = map.Block.Registers;
        OpenTitanResetWords.Apply(map, words.Take(2).ToHashSet(), Header.ReplaceLineEndings("\r\n"));
        Assert.Equal(new ulong[] { 8, 12, 1 }, words.Select(r => r.ResetValue));
        Assert.Equal(new ulong[] { 2, 3, 1 }, words.SelectMany(r => r.Fields).Select(f => f.ResetValue));
    }

    [Theory]
    [InlineData("CHIP_P_1_REG_RESVAL", "CHIP_OTHER_REG_RESVAL")]
    [InlineData("CHIP_P_1_REG_OFFSET", "CHIP_P_0_REG_OFFSET")]
    [InlineData("0x4", "0x40")]
    [InlineData("0x1u", "0x0u")]
    [InlineData("0xcu", "0x10000000000000000u")]
    [InlineData("0xcu", "0xcu + 1")]
    [InlineData("0xcu", "0xcu+1u")]
    [InlineData("0xcu", "12u")]
    [InlineData("0xcu", "0xc")]
    [InlineData("0xcu", "0xdu")]
    [InlineData("0xcu", "0x10000000cu")]
    public void BadHeaderCannotPartiallyChangeResets(string original, string replacement)
    {
        var map = Template();
        var words = map.Block.Registers;
        var error = Assert.Throws<InvalidDataException>(() =>
            OpenTitanResetWords.Apply(map, words.Take(2).ToHashSet(), Header.Replace(original, replacement)));
        Assert.Contains("regtool -D", error.Message);
        Assert.Equal(new ulong[] { 4, 4, 1 }, words.Select(r => r.ResetValue));
    }
}
