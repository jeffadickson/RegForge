using RegForge.Core;
using RegForge.Core.Generators;
using Generator = RegForge.Core.Generators.Rtl.VerilogGenerator;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check complete adapter text separately from the executable traffic model.</summary>
public sealed class AdapterContractTests
{
    [Fact]
    public void AdapterTemplatesMatchReviewedExamples()
    {
        string root = Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        string examples = Path.Combine(root, "examples");
        Assert.True(Directory.Exists(examples));
        // Parameterized and plain modules, with and without auxiliary domains.
        foreach (string input in new[] { "01_spacecraft_telemetry.rfg", "08_bus_adapters_fifo_mem.rfg" })
        {
            var result = RegForgePipeline.RunFromFile(Path.Combine(examples, input), EmitTargets.None);
            Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
            var block = result.Block;
            void Check(string suffix, string body)
            {
                string path = $"rtl/{block.Name}_{suffix}.sv";
                string fixture = Path.Combine(examples, "output", block.Name, path);
                Assert.True(File.Exists(fixture));
                string generated = FileBannerFormatter.Wrap(block, path, "rtl", body);
                Assert.Equal(File.ReadAllText(fixture).ReplaceLineEndings(), generated.ReplaceLineEndings());
            }
            Check("axi4_lite", Generator.GenerateAxi4LiteWrapper(block));
            Check("apb4", Generator.GenerateApb4Wrapper(block));
        }

        // The watchdog has four timeout parameters. Check separators in
        // declarations and instance overrides, including the final entry.
        var watchdog = RegForgePipeline.RunFromFile(
            Path.Combine(examples, "06_watchdog_seq_lock.rfg"), EmitTargets.None);
        Assert.False(watchdog.HasErrors, string.Join("\n", watchdog.Diagnostics));
        (string Name, ulong Cycles)[] parameters =
        [
            ("LK_WDT_LOCK_SEQ_TIMEOUT", 24), ("LK_WDT_LOCK_UNLOCK_TIMEOUT", 40),
            ("LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT", 500000), ("LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT", 3000000000)
        ];
        foreach (string wrapper in new[] { Generator.GenerateAxi4LiteWrapper(watchdog.Block),
                                           Generator.GenerateApb4Wrapper(watchdog.Block) })
        {
            var lines = wrapper.Split('\n').Select(line => line.Trim()).ToArray();
            for (int i = 0; i < parameters.Length; ++i)
            {
                var (name, cycles) = parameters[i];
                string separator = i == parameters.Length - 1 ? "" : ",";
                Assert.Contains($"parameter [63:0] {name} = 64'd{cycles}{separator}", lines);
                Assert.Contains($".{name}({name}){separator}", lines);
            }
        }

        // Both external resets are active-low, even with an active-high register bank.
        foreach (string style in new[] { "async_high", "sync_high", "sync_low", "async_low" })
        {
            var result = RegForgePipeline.RunFromSource($$"""
                @regblock(name = "probe", reset = "{{style}}", auto_health = false)
                block probe {
                    @reg(offset = 0)
                    reg VALUE {
                        field DATA [7:0] : rw = 0
                    }
                }
                """, targets: EmitTargets.None);
            Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
            var axi = Generator.GenerateAxi4LiteWrapper(result.Block);
            var apb = Generator.GenerateApb4Wrapper(result.Block);
            bool high = style.EndsWith("_high", StringComparison.Ordinal);
            Assert.Contains(high ? ".rst(~s_axi_aresetn)" : ".rst_n(s_axi_aresetn)", axi);
            Assert.Contains(high ? ".rst(~presetn)" : ".rst_n(presetn)", apb);
            Assert.Contains(style.StartsWith("async", StringComparison.Ordinal)
                ? "always @(posedge s_axi_aclk or negedge s_axi_aresetn)"
                : "always @(posedge s_axi_aclk)", axi);
        }
    }
}
