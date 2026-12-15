using System.Text;
using RegForge.Core;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62. Keep the upstream distinction between a known zero and unspecified data.</summary>
public sealed class OpenTitanUnknownTests
{
    private const string Template = """
        {"name":"bank","regwidth":32,"registers":[
          {"name":"CFG","swaccess":"rw","hwaccess":"hro","fields":[
            {"name":"MODE","bits":"7:4","resval":10},
            {"name":"F","bits":"3:0","resval":"x"}]}]}
        """;

    private static MemoryStream Input(string text) => new(Encoding.UTF8.GetBytes(text));

    private static ExchangeMap Read(string text, string from = "reggen-json")
    {
        using var stream = Input(text);
        return TranslationRegistry.Standard().Read(from, stream, new("fixture.json"));
    }

    [Theory]
    [InlineData("hjson")]
    [InlineData("opentitan")]
    [InlineData("reggen")]
    public void LightweightRoundTripKeepsXAndRejectsExpressions(string format)
    {
        using var input = Input(Template);
        var registry = TranslationRegistry.Standard();
        var result = registry.Translate(input, "reggen-json", format);
        Assert.True(result.Success, result.Error);
        Assert.Contains("resval: \"x\"", result.Output);
        Assert.Equal(15UL, Read(result.Output!, format).Block.Registers[0].UnknownResetMask);
        foreach (string invalid in new[] { "2 + 1", "-1", "\"xx\"", "null" })
        {
            using var source = Input(result.Output!.Replace("resval: \"x\"", "resval: " + invalid));
            var rejected = registry.Translate(source, format, "exchange");
            Assert.Null(rejected.Output);
            Assert.Contains("TR102", rejected.Error);
        }
    }

    [Fact]
    public void ExternalDefaultAndExplicitUnknownSurviveAtTheUpperBit()
    {
        const string external = """
            { name: "device", regwidth: "64", registers: [
              { name: "STATE", hwext: true, swaccess: "ro", hwaccess: "hwo",
                fields: [{name: "READY", bits: "63"}] }
            ] }
            """;
        var word = Assert.Single(Read(external, "hjson").Block.Registers);
        Assert.True(word.IsExternal);
        Assert.Equal(1UL << 63, word.UnknownResetMask);
        using var source = Input(external.Replace("hwext: true", "resval: 2"));
        var rejected = TranslationRegistry.Standard().Translate(source, "hjson", "exchange");
        Assert.Contains("opentitan-full", rejected.Error);
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public void HeaderPlaceholdersDoNotResolveUnknownFields()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "interchange", "unknown_reset.hjson");
        using var source = File.OpenRead(path);
        var result = TranslationRegistry.Standard().Translate(source, "opentitan-full", "exchange",
            new(path, Tool: Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")));
        Assert.True(result.Success, result.Error);
        Assert.Empty(result.Losses);
        var words = Read(result.Output!, "exchange").Block.Registers;
        Assert.Equal(new ulong[] { 1, 31, 0xF0F0F0F0, 0xF0, 0 }, words.Select(r => r.UnknownResetMask));
        Assert.Equal(new ulong?[] { null, 0, 10 }, words[0].Fields.Select(f => f.ResetOrUnknown));
        Assert.Equal(new ulong?[] { null, null, 18 }, words[1].Fields.Select(f => f.ResetOrUnknown));
        Assert.Equal(0x35UL, words[4].ResetValue);
    }

    [Fact]
    public void UnknownsRequireExplicitResolutionBeforeGeneration()
    {
        var map = Read(Template);
        var word = Assert.Single(map.Block.Registers);
        Assert.Equal(15UL, word.UnknownResetMask);
        Assert.Throws<InvalidOperationException>(() => word.ResetValue);
        var output = RegForgePipeline.ElaborateAndGenerate(map.Block, [], EmitTargets.RegMapJson);
        Assert.Empty(output.Files);
        Assert.Contains(output.Diagnostics, d => d.Code == "DRC290");
        word.Fields[1].ResetValue = 0;
        Assert.Equal(0xA0UL, word.ResetValue);
        Assert.Equal(0UL, word.UnknownResetMask);
        Assert.Contains(SemanticRegisterCheck.Compare(Read(Template), map),
            l => l.Path == "CFG.F" && l.Property == "reset" && l.Original == "x" && l.Replacement == "0");
        Assert.NotEmpty(RegForgePipeline.ElaborateAndGenerate(map.Block, [], EmitTargets.RegMapJson).Files);
    }

    [Theory]
    [InlineData("csv", false)]
    [InlineData("rdl", true)]
    [InlineData("vivado", true)]
    public void CannotPublishInventedNumbers(string target, bool allow)
    {
        using var stream = Input(Template);
        var result = TranslationRegistry.Standard().Translate(stream, "reggen-json", target, new("fixture.json", allow));
        Assert.Null(result.Output);
        var loss = Assert.Single(result.Losses);
        Assert.Equal(("CFG.F", "reset", "x"), (loss.Path, loss.Property, loss.Original));
        Assert.Equal(4, loss.Location?.Line);
    }

    [Fact]
    public void ExplicitWordResetResolvesXAndPhysicalHeaderCannotForgeIt()
    {
        var map = Read(Template);
        var word = Assert.Single(map.Block.Registers);
        const string header = "#define BANK_CFG_REG_OFFSET 0x0\n#define BANK_CFG_REG_RESVAL 0xa1u";
        Assert.Throws<InvalidDataException>(() => OpenTitanResetWords.Apply(map, new HashSet<RegForge.Core.Model.RegisterDef> { word }, header));
        Assert.Null(word.Fields[1].ResetOrUnknown);
        string explicitReset = Template.Replace("\"fields\":", "\"resval\":165,\"fields\":");
        Assert.Equal(165UL, Read(explicitReset).Block.Registers[0].ResetValue);
        foreach (string invalid in new[] { "null", "\"xx\"", "16", "-1" })
        {
            using var bad = Input(Template.Replace("\"x\"", invalid));
            var rejected = TranslationRegistry.Standard().Translate(bad, "reggen-json", "exchange");
            Assert.Null(rejected.Output);
            Assert.Contains("TR200", rejected.Error);
        }
    }
}
