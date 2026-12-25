using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-GPIO-INDUCTION. A live input supplies the pins while the reset literal supplies reserved bits.</summary>
public sealed class VhdlLiveInputTests
{
    [Fact]
    public void NoResetOnlyStorageForLiveInputs()
    {
        string path = Path.Combine(WaveForgeTests.Root, "examples", "03_minimal_direct.rfg");
        var design = RegForgePipeline.RunFromSource(File.ReadAllText(path), targets: EmitTargets.Vhdl);
        Assert.False(design.HasErrors, string.Join(" ", design.Diagnostics));
        string rtl = design.Files.Single(file => file.Category == "vhdl").Content;
        Assert.Contains("constant reg_gpio_in_q", rtl);
        Assert.DoesNotContain("reg_gpio_in_q <=", rtl);
        Assert.Contains("v_rdata(15 downto 0) := gpio_in_pins_i;", rtl);
        Assert.Contains("reg_gpio_dir_q <= v_next;", rtl);
    }
}
