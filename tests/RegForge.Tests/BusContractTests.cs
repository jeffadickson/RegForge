using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Structural guardrails for the executable bus oracles in tests/conformance.</summary>
public sealed class BusContractTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void MaskedEventSlicesRespectTheDataBoundary(int width)
    {
        // Probe each legal start bit and its first illegal extension into the mask.
        // Simulators independently check actual W1C behavior at 32 bits.
        int half = width / 2;
        for (int low = 0; low < half; low++)
        {
            foreach (int high in new[] { half - 1, half })
            {
                string spec = $$"""
                    @regblock(name = "events", data_width = {{width}}, addr_width = 8, auto_health = false)
                    block events {
                        @reg(offset = 0, write_mask = "upper_half")
                        reg STATUS {
                            field FLAGS [{{high}}:{{low}}] : w1c = 0, hw = set
                        }
                    }
                    """;
                var result = RegForgePipeline.RunFromSource(spec, targets: EmitTargets.Verilog | EmitTargets.Vhdl);
                if (high == half)
                {
                    Assert.Contains(result.Diagnostics, d => d.Code == "DRC053");
                    Assert.Empty(result.Files);
                    continue;
                }
                Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
                Assert.Equal(2, result.Files.Count);
                var vhdl = Assert.Single(result.Files, file => file.Category == "vhdl");
                // The highest data bit pairs with the top bit of the word even
                // when the field begins in the middle of a byte.
                string paired = $"{width - 1} downto {low + half}";
                Assert.Contains($"wdata_int({paired}) and wmask({paired})", vhdl.Content);
                Assert.Contains($"reg_status_q({high} downto {low}) and not", vhdl.Content);
            }
        }
    }
}
