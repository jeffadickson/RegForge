using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63 exact-origin and negative controls for the property loss ledger.</summary>
public sealed class TranslationLocationTests
{
    private const string Origin = "file:///project/maps/drive%20control.exchange.json";

    private static string Example(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", name)).ReplaceLineEndings("\n");

    private static TranslationResult Translate(string text, string from = "exchange", string to = "csv",
        string file = Origin, string? tool = null)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(stream, from, to, new(file, Tool: tool));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void RepeatedPropertyNamesAreBoundToOriginalUtf16Columns(string newline)
    {
        // Include extra leading whitespace, fake source metadata and an escaped key.
        var text = ("\n" + Example("located.exchange.json"))
            .Replace("\"owner\":\"firmware\"", "\"own\\u0065r\":\"firmware\"")
            .Replace("\"version\":1", "\"locations\":{\"CTRL\":{\"owner\":[\"fake\",1,1]}},\"version\":1")
            .ReplaceLineEndings(newline);
        var result = Translate(text);
        Assert.Null(result.Output);
        Assert.Equal(3, result.Losses.Count);
        Assert.Equal(new SourceSpan(Origin, 5, 13), result.Losses.Single(l => l.Path == "CTRL").Location);
        Assert.Equal(new SourceSpan(Origin, 6, 18), result.Losses.Single(l => l.Property == "label").Location);
        Assert.Equal(new SourceSpan(Origin, 6, 34), result.Losses.Single(l => l.Property == "owner" && l.Path == "CTRL.MODE").Location);
    }

    [Theory]
    [InlineData("Rw", "W1t", 56)]
    [InlineData("Read", "Set", 66)]
    public void CompilerFailureDoesNotDiscardEarlierMetadataLocations(string original, string rejected, int column)
    {
        // RF212 points to the rejected key, even when the field declaration is earlier.
        var text = Example("located.exchange.json").Replace($"\"{original}\"", $"\"{rejected}\"");
        var result = Translate(text, to: "opentitan");
        Assert.Null(result.Output);
        Assert.StartsWith("TR200", result.Error);
        Assert.Equal(new SourceSpan(Origin, 4, 13), result.Losses.Single(l => l.Path == "CTRL").Location);
        Assert.Equal(new SourceSpan(Origin, 9, column), result.Losses.Single(l => l.Property == "access").Location);
    }

    [Fact]
    public void MultiregMetadataKeepsItsSingleInputDeclaration()
    {
        const string spec = """
            {"name":"matrix","regwidth":32,"registers":[
              {"multireg":{"name":"CTRL","compact":false,"count":2,
                "fields":[{"name":"F","bits":"0","resval":1,"swaccess":"rw","hwaccess":"hro"}],
                "vendor":42}},
              {"window":{"name":"RAM","items":2,"swaccess":"rw"}}
            ]}
            """;
        var result = Translate(spec, "reggen-json", file: "mem://catalog/revision4");
        Assert.Null(result.Output);
        var vendor = result.Losses.Where(l => l.Property == "vendor").ToArray();
        Assert.Equal(new[] { "CTRL_0", "CTRL_1" }, vendor.Select(l => l.Path));
        Assert.All(vendor, l => Assert.Equal(new SourceSpan("mem://catalog/revision4", 4, 5), l.Location));
        Assert.Equal(new SourceSpan("mem://catalog/revision4", 5, 4), result.Losses.Single(l => l.Property == "window").Location);
    }

    [Fact]
    public void NativeInputsKeepTheCorrectFileAndDeclarationForRejectedAccess()
    {
        var result = Translate("""
            {"name":"drive","auto_health":false,"registers":[{"name":"CTRL",
              "fields":[
                {"name":"F","lsb":0,"msb":0,"access":"w1t"}
              ]}]}
            """, "json", "opentitan", "mem://native/input.json");
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan("mem://native/input.json", 3, 6), Assert.Single(result.Losses).Location);

        var yaml = Translate("""
            name: drive
            registers:
              - name: CTRL
                fields:
                  - name: F
                    bits: 0
                    sw: w1t
            """, "yaml", "opentitan", "mem://native/input.yaml");
        Assert.Null(yaml.Output);
        Assert.Equal(new SourceSpan("mem://native/input.yaml", 5, 7), Assert.Single(yaml.Losses).Location);
    }

    [Fact]
    public void NestedHjsonPinsTheCorrectRegisterAndFieldAfterAComment()
    {
        const string text = """
            {name: "test", registers: [
              /* comment
                 containing {name: "CTRL"} */
              {name: "CTRL", desc: "https://example.org", fields: [
                {name: "FLAG", bits: "0", swaccess: "rw1c", hwaccess: "hrw"}
              ]}
            ]}
            """;
        const string file = "file:///inputs/test.hjson";
        var result = Translate(text, "hjson", "toml", file);
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan(file, 5, 5), Assert.Single(result.Losses).Location);
    }

    [Fact]
    public void AdapterSuppliedLocationOverridesDeclarationAndIsNotInventedForMissingOrigins()
    {
        var registry = TranslationRegistry.Standard();
        registry.AddImporter(new LocatedAdapter());
        using var stream = new MemoryStream();
        var result = registry.Translate(stream, "located-adapter", "csv", new("mem://wrapper"));
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan("mem://properties/sidecar", 9, 3),
            result.Losses.Single(l => l.Property == "key").Location);
        Assert.Null(result.Losses.Single(l => l.Property == "implicit").Location);
    }

    private sealed class LocatedAdapter : IRegisterImporter
    {
        public string Format => "located-adapter";
        public ExchangeMap Read(Stream source, TranslationOptions options)
        {
            using var data = new MemoryStream(Encoding.UTF8.GetBytes(Example("located.exchange.json")));
            var map = TranslationRegistry.Standard().Read("exchange", data, options);
            map.PropertyLocations[("CTRL", "key")] = new("mem://properties/sidecar", 9, 3);
            map.Losses.Add(new("CTRL", "key", "next", "unknown"));
            map.Losses.Add(new("inferred", "implicit", "unknown", "none"));
            return map;
        }
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void SystemRdlPreservesTheCallerUriAndTheRealIncludeOrigin()
    {
        var tool = Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON");
        string text = Example("hierarchy.rdl");
        const string file = "file:///project/board%20one.rdl";
        var plain = Translate(text, "systemrdl2", file: file, tool: tool);
        Assert.Null(plain.Output);
        var path = "fabric.TILE[1].PORT[0].CTRL";
        Assert.Equal(new SourceSpan(file, 14, 9), plain.Losses.Single(l => l.Path == path && l.Property == "channel_count").Location);
        Assert.Equal(new SourceSpan(file, 16, 34), plain.Losses.Single(l => l.Path == path + ".MODE" && l.Property == "owner").Location);

        var temp = Directory.CreateTempSubdirectory("rf-rdl-source-");
        try
        {
            string included = Path.Combine(temp.FullName, "tile.rdl");
            File.WriteAllText(included, text);
            string root = new Uri(Path.Combine(temp.FullName, "board.rdl")).AbsoluteUri;
            var loaded = Translate("`include \"tile.rdl\"\n", "systemrdl2", file: root, tool: tool);
            Assert.Null(loaded.Output);
            var position = loaded.Losses.Single(l => l.Path == path && l.Property == "channel_count").Location;
            Assert.True(position.HasValue, loaded.Error);
            Assert.Equal(included, Path.GetFullPath(position.Value.File));
            Assert.Equal((14, 9), (position.Value.Line, position.Value.Column));
        }
        finally { temp.Delete(true); }
    }
}
