using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62 offset, field, access and extension checks against a fixed OpenTitan grid.</summary>
public sealed class OpenTitanInterchangeTests
{
    private static MemoryStream Input(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public void CompactLayoutsUseTheHighBitPlusOneAndDoNotWrapFieldNumbers()
    {
        const string spec = """
            {"name":"channels","regwidth":32,"registers":[
              {"multireg":{"name":"BANK","count":"5","compact":"True","swaccess":"rw","hwaccess":"hro",
                "fields":[{"name":"B","bits":"7:2","resval":"5"}]}},
              {"multireg":{"name":"FLAG","count":"2","swaccess":"ro","hwaccess":"hwo",
                "fields":[{"name":"P","bits":"0","resval":"True"}]}}
            ]}
            """;
        using var stream = Input(spec);
        var registry = TranslationRegistry.Standard();
        var map = registry.Read("reggen-json", stream, new());
        var words = map.Block.Registers;
        Assert.Equal(new[] { "BANK_0", "BANK_1", "FLAG" }, words.Select(x => x.Name));
        Assert.Equal(new ulong[] { 0x14141414, 0x14, 3 }, words.Select(x => x.ResetValue));
        Assert.Equal("B_4", Assert.Single(words[1].Fields).Name);
        Assert.Equal(new[] { 2, 10, 18, 26 }, words[0].Fields.Select(f => f.Lsb));
        foreach (string bad in new[] { spec.Replace("7:2", "32:2"), spec.Replace("7:2", "1:2"),
            spec.Replace("\"5\"}", "\"True\"}"), spec.Replace("\"count\":\"5\"", "\"count\":\"0\"") })
        {
            using var broken = Input(bad);
            Assert.Null(registry.Translate(broken, "reggen-json", "exchange", new()).Output);
        }
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public void UpstreamElaborationMatchesGridAndPreservesControlMetadata()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "interchange", "rfprobe.hjson");
        string text = File.ReadAllText(path);
        var registry = TranslationRegistry.Standard();
        var options = new TranslationOptions(path, Tool: Environment.GetEnvironmentVariable("REGFORGE_REGTOOL"));
        using var stream = Input(text);
        var translated = registry.Translate(stream, "opentitan-full", "exchange", options);
        Assert.True(translated.Success, translated.Error + string.Join(", ", translated.Losses));
        using var saved = Input(translated.Output!);
        var map = registry.Read("exchange", saved, new());
        // Independently expected offsets also appear in the upstream -D C header.
        var words = map.Block.Registers.ToDictionary(x => x.Name);
        Assert.Equal(new[] { "INTR_STATE", "INTR_ENABLE", "INTR_TEST", "ALERT_TEST", "CTRL_REGWEN",
            "CTRL_SHADOWED", "PORT_0", "PORT_1", "SLOT_0", "SLOT_1", "TAIL" }, map.Block.Registers.Select(x => x.Name));
        Assert.Equal(new ulong[] { 0, 4, 8, 12, 16, 20, 24, 28, 32, 36, 96 }, map.Block.Registers.Select(x => x.Offset));
        Assert.Equal(FieldAccess.W1c, Assert.Single(words["INTR_STATE"].Fields).Access);
        Assert.Equal(FieldAccess.Rw, Assert.Single(words["INTR_ENABLE"].Fields).Access);
        Assert.Equal(FieldAccess.Wo, Assert.Single(words["INTR_TEST"].Fields).Access);
        Assert.Equal(new[] { "recov_update", "fatal_storage", "regwen" }, words["ALERT_TEST"].Fields.Select(f => f.Name));
        Assert.Equal(FieldAccess.W0c, Assert.Single(words["CTRL_REGWEN"].Fields).Access);
        Assert.Equal(1UL, words["CTRL_REGWEN"].ResetValue);
        Assert.Equal(HardeningKind.Shadow, words["CTRL_SHADOWED"].Hardening);
        Assert.Equal("fatal_storage", map.Properties["CTRL_SHADOWED"]["storage_err_alert"].GetString());
        Assert.Equal("recov_update", map.Properties["CTRL_SHADOWED"]["update_err_alert"].GetString());
        foreach (string name in new[] { "CTRL_SHADOWED", "PORT_0", "PORT_1" })
            Assert.Equal("CTRL_REGWEN", map.Properties[name]["regwen"].GetString());
        Assert.Equal("RATE_1", Assert.Single(words["PORT_1"].Fields).Name);
        Assert.Equal("DATA_4", Assert.Single(words["SLOT_1"].Fields).Name);
        Assert.Equal(0x14141414UL, words["SLOT_0"].ResetValue);
        var window = map.Properties["rfprobe.window@40"]["window"];
        Assert.Equal(8, window.GetProperty("items").GetInt32());
        Assert.True(window.GetProperty("byte-write").GetBoolean());

        // Unapproved loss must block formats without REGWEN or window metadata.
        saved.Position = 0;
        var flat = registry.Translate(saved, "exchange", "csv", new());
        Assert.Null(flat.Output);
        Assert.Contains(flat.Losses, l => l.Property == "regwen");
        Assert.Contains(flat.Losses, l => l.Property == "window");
        using var invalid = Input(text.Replace("regwen: \"CTRL_REGWEN\"", "regwen: \"BAD_REGWEN\""));
        Assert.Null(registry.Translate(invalid, "opentitan-full", "exchange", options).Output);
    }
}
