using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Cameo;
using Xunit;

namespace RegForge.Tests;

/// <summary>G03, G19 and G83. One source reused across slots and parameter tuples must compile in one library.</summary>
public sealed class SocVariantTests
{
    [Fact]
    public void SpecializationCoversPrimitivesAndRejectsDuplicateTopOnCacheReplay()
    {
        var dir = Directory.CreateTempSubdirectory("rf-variants-");
        try
        {
            string spec = Path.Combine(dir.FullName, "panel.soc.rfg");
            File.WriteAllText(Path.Combine(dir.FullName, "led.rfg"), """
                param INITIAL = 1;
                @regblock(name = "led", addr_width = 8, data_width = 32, auto_health = false)
                block led {
                    @clock_domain(name = "pix_clk", reset = "pix_rst_n", freq_mhz = 25.0)
                    @reg(offset = 0, hardening = "parity_even")
                    reg LEVEL { field VALUE [7:0] : rw = INITIAL }
                    @reg(offset = 4, domain = "pix_clk", cdc = "mcp_handshake", cdc_stages = 3)
                    reg RATE { field DIVISOR [7:0] : rw = 2 }
                }
                """);
            File.WriteAllText(spec, """
                soc PANEL {
                    import "led.rfg"
                    instance REUSE : led { address = 512 param INITIAL = 7 }
                    instance SECOND : led { address = 256 param INITIAL = 9 }
                    instance FIRST : led { address = 0 param INITIAL = 7 }
                }
                """);
            var result = SocProject.Build(spec, 2);
            Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
            Assert.All(result.Instances, i => Assert.Equal("led", i.Block.Name));
            Assert.Contains(result.Audit!.Checks, c => c.Rule == "AUD105" &&
                c.Evidence.Contains("8 units together for 2 distinct RTL variants"));
            using var index = JsonDocument.Parse(result.Files.Single(f => f.RelativePath == "soc/rtl.json").Content);
            Assert.Equal(new[] { "rfv_FIRST_regblock", "rfv_SECOND_regblock", "rfv_FIRST_regblock" },
                index.RootElement.GetProperty("slots").EnumerateArray().Select(e => e.GetProperty("module").GetString()));
            foreach (string owner in new[] { "FIRST", "SECOND" })
            {
                string text = string.Join("\n", result.Files.Where(f => f.Category == "module" &&
                    f.RelativePath.StartsWith($"soc/modules/{owner}/")).Select(f => f.Content));
                Assert.Contains($"module rfv_{owner}_mcp_reg ", text);
                Assert.Contains($"module rfv_{owner}_parity_reg ", text);
            }

            // Inject an extra top-level definition into one unit. Both leaves remain valid
            // on their own. The collision can only be detected during combined elaboration.
            result.Publish(dir.FullName);
            var path = Path.Combine(dir.FullName, "soc/modules/SECOND/rtl/led_regblock.sv");
            string content = File.ReadAllText(path) + "\nmodule rfv_FIRST_regblock; endmodule\n";
            File.WriteAllText(path, content);
            string stamp = File.ReadAllText(path + ".stamp");
            string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
            File.WriteAllText(path + ".stamp", stamp[..^digest.Length] + digest);
            var replay = SocProject.Build(spec, 1, previous: dir.FullName);
            Assert.True(replay.HasErrors);
            Assert.Contains(replay.Audit!.Checks, c => c.Rule == "AUD105" && !c.Passed && c.Evidence.Contains("iverilog"));
            Assert.Throws<InvalidDataException>(() => replay.Publish(dir.FullName));
        }
        finally { dir.Delete(true); }
    }
}
