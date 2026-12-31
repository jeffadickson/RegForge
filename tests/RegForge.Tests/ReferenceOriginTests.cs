using System.Text;
using CsCheck;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Structural members, extension keys and generated coordinates have distinct owners.</summary>
public sealed class ReferenceOriginTests
{
    private const string Source = "mem://catalog/map.json";
    private const string Clean = """
        {"version":1,"name":"chip","width":32,"big":false,
          "properties":{},
          "registers":[{"name":"CTRL","offset":0,"width":32,"parents":[],
            "fields":[{"name":"MODE","lsb":0,"msb":1,"reset":0,
              "sw":"Rw","hw":"Read"}]}]}
        """;

    private static TranslationResult Convert(string text, string from = "exchange", string to = "exchange", bool allow = false)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(input, from, to, new(Source, AllowLoss: allow));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnknownMembersCannotDisappearOnExchangeReplay(bool allow)
    {
        const string document = """
            {"version":1,"name":"chip","width":32,"big":false,
              "owner":"ops",
              "properties":{},
              "registers":[{"name":"CTRL","offset":0,"width":32,
                "shadowned":true,
                "parents":[{"name":"A","base":0,
                  "vendor":false}],
                "fields":[{"name":"MODE","lsb":0,"msb":1,"reset":0,"sw":"Rw","hw":"Read",
                  "tags":[]}]}]}
            """;
        var result = Convert(document, allow: allow);
        Assert.Equal(allow, result.Success);
        Assert.Equal(allow, result.Output != null);
        Assert.Equal(4, result.Losses.Count);
        void At(string path, string key, string raw, int line, int column)
        {
            var loss = result.Losses.Single(l => l.Path == path && l.Property == key);
            Assert.Equal(raw, loss.Original);
            Assert.Equal(new SourceSpan(Source, line, column), loss.Location);
        }
        At("chip", "owner", "\"ops\"", 2, 3);
        At("A_CTRL", "shadowned", "true", 5, 5);
        At("A_CTRL.parents[0]", "vendor", "false", 7, 7);
        At("A_CTRL.MODE", "tags", "[]", 9, 7);
        if (allow) Assert.True(Convert(result.Output!).Success);
        else Assert.StartsWith("TR201", result.Error);
    }

    [Fact]
    public void ExtensionAndRejectedModeWithIdenticalKeysRetainSeparateLocations()
    {
        string text = Clean.Replace("\"properties\":{}", "\"properties\":{\"CTRL.MODE\":{\"sw\":7}}")
            .Replace("\"Rw\"", "\"W1t\"");
        Assert.True(Convert(text).Success);
        var result = Convert(text, to: "opentitan");
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan(Source, 2, 30), result.Losses.Single(l => l.Property == "sw").Location);
        Assert.Equal(new SourceSpan(Source, 5, 7), result.Losses.Single(l => l.Property == "access").Location);
    }

    [Fact]
    public void DuplicateEscapedMembersFailEvenAfterApproval()
    {
        Assert.True(Convert(Clean).Success);
        Gen.Int[0, 31].Sample(indent =>
        {
            var text = Clean.Replace("\"sw\":\"Rw\"", "\"sw\":\"Rw\"," + new string(' ', indent) + "\"s\\u0077\":\"Ro\"");
            var result = Convert(text, allow: true);
            Assert.Null(result.Output);
            Assert.Contains("Duplicate JSON member 'sw'", result.Error);
            Assert.Contains(Source, result.Error);
        }, iter: 64, seed: "0N0XIzNsQ0O2", threads: 1);
    }

    [Theory]
    [InlineData("reserved", "1")]
    [InlineData("skipto", "4")]
    [InlineData("window", "{\"items\":1}")]
    [InlineData("multireg", "{\"name\":\"A\",\"count\":1,\"fields\":[{\"bits\":\"0\",\"swaccess\":\"rw\",\"hwaccess\":\"hro\"}]}")]
    public void WrapperSiblingsAreLosses(string kind, string body)
    {
        string text = $$"""
            {"name":"chip","regwidth":32,"registers":[
              {"{{kind}}":{{body}},
                "owner":42},
              {"name":"CTRL","fields":[{"bits":"0","swaccess":"rw","hwaccess":"hro"}]}]}
            """;
        var result = Convert(text, "reggen-json");
        Assert.Null(result.Output);
        var loss = Assert.Single(result.Losses);
        Assert.Equal(("chip.registers[0]", "owner"), (loss.Path, loss.Property));
        Assert.Equal(new SourceSpan(Source, 3, 5), loss.Location);
    }

    [Fact]
    public void RegisterLevelDefaultsFollowThePhysicalField()
    {
        const string text = """
            {"name":"chip","regwidth":32,"registers":[
              {"name":"CTRL","swaccess":"rw",
                "hwaccess":"hwo",
                "fields":[{"name":"MODE","bits":"1:0",
                  "resval":"x"}]}]}
            """;
        var reset = Convert(text, "reggen-json", "csv");
        Assert.Equal(new SourceSpan(Source, 5, 7), Assert.Single(reset.Losses).Location);
        var hw = Convert(text.Replace("\"x\"", "0"), "reggen-json", "toml");
        Assert.StartsWith("TR200 RF212", hw.Error);
        Assert.Equal(new SourceSpan(Source, 3, 5), Assert.Single(hw.Losses).Location);
    }
}
