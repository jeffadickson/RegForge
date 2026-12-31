using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Every unmodeled key has a reviewable value and its own physical source token.</summary>
public sealed class LegacyOriginTests
{
    private const string Source = "mem://maps/example";

    private static TranslationResult Translate(string text, string from, bool approve = false, string target = "exchange")
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(stream, from, target, new(Source, AllowLoss: approve));
    }

    [Theory]
    [InlineData("toml", "[ctrl]\n   owner = 7\n[ctrl.run]\n  priority = 4", 2, 4, 4, 3)]
    [InlineData("yaml", "name: chip\nregisters:\n  - owner: 7\n    name: CTRL\n    fields:\n      - priority: 4\n        name: RUN\n        bits: 0", 3, 5, 6, 9)]
    [InlineData("hjson", "{name:\"chip\",registers:[{name:\"CTRL\",\n  owner: 7, fields:[{name:\"RUN\",bits:\"0\",\n priority: 4}]}]}", 2, 3, 3, 2)]
    [InlineData("json", "{\"name\":\"chip\",\"auto_health\":false,\"registers\":[{\"name\":\"CTRL\",\n \"owner\":7,\"fields\":[{\"name\":\"RUN\",\"lsb\":0,\"msb\":0,\n  \"priority\":4}]}]}", 2, 2, 3, 3)]
    public void NestedExtensionsAreNotSilentlyDiscarded(string format, string input, int line, int col, int second, int last)
    {
        foreach (string ending in new[] { "\n", "\r\n", "\r" })
        {
            var strict = Translate(input.ReplaceLineEndings(ending), format);
            Assert.StartsWith("TR201", strict.Error);
            Assert.Null(strict.Output);
            Assert.Equal(2, strict.Losses.Count);
            var owner = Assert.Single(strict.Losses, loss => loss.Path == "CTRL" && loss.Property == "owner");
            Assert.Equal("7", owner.Original);
            Assert.Equal(new SourceSpan(Source, line, col), owner.Location);
            var priority = Assert.Single(strict.Losses, loss => loss.Path == "CTRL.RUN" && loss.Property == "priority");
            Assert.Equal("4", priority.Original);
            Assert.Equal(new SourceSpan(Source, second, last), priority.Location);
            var approved = Translate(input.ReplaceLineEndings(ending), format, true);
            Assert.True(approved.Success, approved.Error);
            Assert.Equal(strict.Losses.ToArray(), approved.Losses.ToArray());
        }
    }

    [Fact]
    public void LightweightReaderCannotUseNestedMetadataToSupplyARegisterOrField()
    {
        const string text = """
            {name:"chip", registers:[
             {vendor:{name:"FAKE", fields:[{bits:"9"}]}, name:"CTRL",
              swaccess:"rw1c", hwaccess:"hro", fields:[
               {name:"RUN",bits:"0", desc:"literal } // not a comment"}]}]}
            """;
        var result = Translate(text, "reggen", true, "toml");
        Assert.Null(result.Output);
        Assert.StartsWith("TR200 RF212", result.Error);
        var vendor = Assert.Single(result.Losses, l => l.Property == "vendor");
        Assert.Equal("CTRL", vendor.Path);
        Assert.Equal(new SourceSpan(Source, 2, 3), vendor.Location);
        Assert.Contains("FAKE", vendor.Original);
        var access = Assert.Single(result.Losses, l => l.Property == "access");
        Assert.Equal("CTRL.RUN", access.Path);
        Assert.Equal(new SourceSpan(Source, 3, 3), access.Location);
    }

    [Theory]
    [InlineData("reserved: 2")]
    [InlineData("skipto: 16")]
    [InlineData("window: {name: \"RAM\"}")]
    public void UnknownAddressChangesCannotBeApproved(string directive)
    {
        var result = Translate("{name:\"chip\",registers:[{" + directive +
            "},{name:\"CTRL\",fields:[{bits:\"0\"}]}]}", "opentitan", true);
        Assert.Null(result.Output);
        Assert.Contains("opentitan-full", result.Error);
    }

    [Theory]
    [InlineData("hardening: unreviewed")]
    [InlineData("cdc: wrong")]
    [InlineData("scrub: sometimes")]
    public void InvalidYamlPolicyCannotBeApprovedAsAnImplicitDefault(string setting)
    {
        var result = Translate("name: chip\nregisters:\n  - name: CTRL\n    " + setting, "yml", true);
        Assert.Null(result.Output);
        Assert.Contains(Source + ":4:5:", result.Error);
        Assert.Contains(setting.Split(':')[1].Trim(), result.Error);
    }

    [Fact]
    public void NamedTomlResetResolvesAfterElementTableOrFails()
    {
        const string input = """
            [ctrl]
            [ctrl.state]
            type = "enumeration"
            default_value = "go"
            [ctrl.state.element]
            stop = "Stop"
            go = "Start"
            """;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
        var map = TranslationRegistry.Standard().Read("hdl-registers", stream, new(Source));
        Assert.Equal(1UL, Assert.Single(Assert.Single(map.Block.Registers).Fields).ResetValue);
        Assert.Equal(new SourceSpan(Source, 4, 1), map.PropertyLocations[("CTRL.STATE", "reset")]);
        Assert.Null(Translate(input.Replace("\"go\"", "\"missing\""), "hdl_registers", true).Output);
    }
}
