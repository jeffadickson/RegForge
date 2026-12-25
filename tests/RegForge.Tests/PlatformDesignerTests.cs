using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-EXCHANGE-PLATFORM. Review metadata independently of proprietary tool availability.</summary>
public sealed class PlatformDesignerTests
{
    [Fact]
    public void ChannelsRecipeMatchesEveryReviewedPortAndAssociation()
    {
        string folder = Path.Combine(WaveForgeTests.Root, "examples", "interchange");
        Assert.True(Directory.Exists(folder));
        using var source = File.OpenRead(Path.Combine(folder, "channels.rfg"));
        var result = TranslationRegistry.Standard().Translate(source, "rfg", "platform-designer", null);
        Assert.True(result.Success, result.Error);
        string recipe = result.Output!;
        var pins = File.ReadAllLines(Path.Combine(folder, "channels.ports"));
        Assert.Equal(28, pins.Length);
        Assert.Equal(19, pins.Count(row => row.StartsWith("s_axi ", StringComparison.Ordinal)));
        Assert.Equal(28, pins.Select(row => row.Split(' ')[1]).Distinct(StringComparer.Ordinal).Count());

        // Compare a multiset so duplicate declarations cannot hide missing pins.
        string[] expected = pins.Select(row => "add_interface_port " + row).Order(StringComparer.Ordinal).ToArray();
        static string[] Ports(string script) => script.ReplaceLineEndings("\n").Split('\n')
            .Where(row => row.StartsWith("add_interface_port ", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, Ports(recipe));
        Assert.Contains("set_fileset_property synth TOP_LEVEL channels_axi4_lite", recipe);
        Assert.Contains("PATH rtl/channels_axi4_lite.sv TOP_LEVEL_FILE", recipe);
        Assert.Contains("set_interface_property reset associatedClock clock", recipe);
        Assert.Contains("set_interface_property s_axi associatedClock clock", recipe);
        Assert.Contains("set_interface_property s_axi associatedReset reset", recipe);
        foreach (var (original, changed) in new[]
        {
            ("wdata Input 32", "wdata Input 16"),
            ("s_axi_arready arready", "s_axi_arready awready"),
            ("state_busy_i Input", "state_busy_i Output"),
            ("reset_n Input", "reset Input")
        })
            Assert.NotEqual(expected, Ports(recipe.Replace(original, changed, StringComparison.Ordinal)));
    }
}
