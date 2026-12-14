using RegForge.Cameo;
using Xunit;

namespace RegForge.Tests;

/// <summary>G20–G22. Check physical slot routing, shared peripheral domains and reset contracts.</summary>
public sealed class SocTopTests
{
    private static string Led(string name, string reset, string pixReset, double frequency) => $$"""
        @regblock(name = "{{name}}", addr_width = 8, data_width = 16, reset = "{{reset}}", auto_health = false)
        block {{name}} {
            @clock_domain(name = "pix_clk", reset = "{{pixReset}}", freq_mhz = {{frequency}})
            @reg(offset = 0, domain = "pix_clk", cdc = "mcp_handshake", cdc_stages = 2)
            reg LEVEL { field VALUE [7:0] : rw = 1 }
        }
        """;

    [Theory]
    [InlineData("async_high", "pix_rst", 25, true)]
    [InlineData("async_high", "pix_rst", 50, false)]
    [InlineData("async_high", "other_rst", 25, false)]
    [InlineData("sync_high", "pix_rst", 25, false)]
    [InlineData("async_low", "pix_rst", 25, false)]
    public void SharedDomainMustMatch(string reset, string pixReset, int frequency, bool valid)
    {
        var dir = Directory.CreateTempSubdirectory("rf-top-");
        try
        {
            string source = Path.Combine(dir.FullName, "display.soc.rfg");
            File.WriteAllText(Path.Combine(dir.FullName, "red.rfg"), Led("red", "async_high", "pix_rst", 25));
            File.WriteAllText(Path.Combine(dir.FullName, "blue.rfg"), Led("blue", reset, pixReset, frequency));
            File.WriteAllText(source, """
                soc DISPLAY {
                    import "red.rfg"
                    import "blue.rfg"
                    instance R : red { address = 0 }
                    instance B : blue { address = 256 }
                }
                """);
            if (!valid)
            {
                var error = Assert.Throws<InvalidDataException>(() => SocProject.Build(source, 2));
                Assert.Contains("Conflicting clock or reset", error.Message);
                return;
            }
            var result = SocProject.Build(source, 2);
            Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
            var top = result.Files.Single(f => f.RelativePath == "soc/display_top.sv").Content;
            Assert.Equal(2, top.Split("input wire domain_pix_clk").Length);
            Assert.Equal(2, top.Split("input wire domain_pix_rst").Length);
            Assert.Equal(3, top.Split(".pix_clk(domain_pix_clk)").Length);
            Assert.Equal(3, top.Split(".pix_rst(domain_pix_rst)").Length);
            Assert.Equal(3, top.Split(".rst(~rst_n)").Length);
            Assert.Contains(".req_addr(leaf_addr[64 +: 8])", top);
            Assert.Contains(".req_wstrb(leaf_wstrb[1:0])", top);
            Assert.Contains("assign leaf_rdata[80 +: 48] = 48'b0;", top);
            Assert.Contains(".level_cdc_valid_o(p_B__level_cdc_valid_o)", top);
            Assert.Contains(".irq_o(leaf_irq_o[1])", top);
            Assert.Contains(result.Audit!.Checks, c => c.Rule == "AUD105" &&
                c.Evidence.Contains("Yosys checked the complete rf_display_top hierarchy."));
        }
        finally { dir.Delete(true); }
    }
}
