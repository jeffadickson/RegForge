using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-FIELD-CROSS. Cross the physical strobes with independent field and lock expectations.</summary>
public sealed class FieldCrossTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public async Task AllValuesStrobesAndProtectionStates(bool big, bool busBig, bool msb0)
    {
        string example = Path.Combine(WaveForgeTests.Root, "examples", "verification");
        Assert.True(Directory.Exists(example));
        string source = File.ReadAllText(Path.Combine(example, "field_cross.rfg"));
        // Preserve physical bits 11:4. The reversal applies to the declarations
        // only. Physical bus bytes depend solely on the two byte orders.
        Assert.Contains(" endian = \"little\"", source);
        Assert.Contains("bus_endian = \"little\"", source);
        Assert.Contains("lsb0", source);
        Assert.Equal(3, source.Split("[11:4]", StringSplitOptions.None).Length - 1);
        if (big) source = source.Replace(" endian = \"little\"", " endian = \"big\"", StringComparison.Ordinal);
        if (busBig) source = source.Replace("bus_endian = \"little\"", "bus_endian = \"big\"", StringComparison.Ordinal);
        if (msb0) source = source.Replace("lsb0", "msb0", StringComparison.Ordinal)
            .Replace("[11:4]", "[20:27]", StringComparison.Ordinal);

        var result = RegForgePipeline.RunFromSource(source, targets: EmitTargets.Verilog);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        var work = Directory.CreateTempSubdirectory("regforge-field-cross-");
        try
        {
            string rtl = result.Files.Single(f => f.Category == "rtl").Content;
            File.WriteAllText(Path.Combine(work.FullName, "dut.sv"), rtl);
            string bench = Path.Combine(example, "field_cross_tb.sv");
            await WaveForgeTests.Run(work, "iverilog", "-g2012", "-Wall", "-s", "field_cross_tb",
                $"-Pfield_cross_tb.REVERSE={(big == busBig ? 0 : 1)}", "-o", "test.vvp", "dut.sv", bench);
            Assert.Contains("FIELD_CROSS_PASS 24576", await WaveForgeTests.Run(work, "vvp", "test.vvp"));
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
