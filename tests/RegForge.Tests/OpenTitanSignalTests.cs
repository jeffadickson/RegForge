using System.Text.RegularExpressions;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62. Check interrupt and alert write data and the upstream window selection boundary.</summary>
public sealed class OpenTitanSignalTests
{
    // Use the actual upstream selector, including the integrity override. Icarus
    // lacks "inside", so lower a single inclusive range for two-state stimuli.
    private static string Probe(string top)
    {
        int start = top.IndexOf("// Create steering logic", StringComparison.Ordinal);
        Assert.True(start >= 0);
        int end = top.IndexOf("tlul_adapter_reg", start, StringComparison.Ordinal);
        Assert.True(end > start);
        string selector = top[start..end];
        const string range = @"tl_i\.a_address\[AW-1:0\]\s+inside\s+\{\[(\d+):(\d+)\]\}";
        Assert.Single(Regex.Matches(selector, range).Cast<Match>());
        selector = Regex.Replace(selector, range, "(addr >= $1 && addr <= $2)");
        var data = Regex.Matches(top, @"assign (?:intr|alert)_\w+_wd = [^;]+;");
        Assert.Equal(6, data.Count);
        return $$"""
            module signals;
              logic [6:0] addr;
              logic intg_err, reg_steer;
              logic [31:0] reg_wdata;
              wire intr_state_wd, intr_enable_wd, intr_test_wd;
              wire alert_test_recov_update_wd, alert_test_fatal_storage_wd, alert_test_regwen_wd;
              {{selector}}
              {{string.Join("\n", data.Cast<Match>().Select(m => m.Value))}}
              integer i;
              initial begin
                // Every byte address with both integrity states. Exercise all
                // 32 one-hot payloads in each contiguous 32-address range.
                for (i = 0; i < 256; i = i + 1) begin
                  {intg_err, addr} = i[7:0];
                  reg_wdata = 32'b1 << (i % 32);
                  #1;
                  $display("RF %0d %b %b%b%b%b%b%b", i, reg_steer, intr_state_wd,
                    intr_enable_wd, intr_test_wd, alert_test_recov_update_wd,
                    alert_test_fatal_storage_wd, alert_test_regwen_wd);
                end
                $finish;
              end
            endmodule
            """;
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public async Task ExchangeMatchesWindowSteeringAndCommandPayloads()
    {
        string source = Path.Combine(WaveForgeTests.Root, "examples", "interchange", "rfprobe.hjson");
        string tool = Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")!;
        using var input = File.OpenRead(source);
        var registry = TranslationRegistry.Standard();
        var imported = registry.Translate(input, "opentitan-full", "exchange", new(source, Tool: tool));
        Assert.True(imported.Success, imported.Error);
        using var saved = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(imported.Output!));
        var map = registry.Read("exchange", saved, new());
        var words = map.Block.Registers.ToDictionary(r => r.Name);
        var alert = words["ALERT_TEST"].Fields.ToDictionary(f => f.Name);
        var fields = new[]
        {
            Assert.Single(words["INTR_STATE"].Fields), Assert.Single(words["INTR_ENABLE"].Fields),
            Assert.Single(words["INTR_TEST"].Fields), alert["recov_update"], alert["fatal_storage"], alert["regwen"]
        };
        Assert.Equal(new[] { FieldAccess.W1c, FieldAccess.Rw, FieldAccess.Wo, FieldAccess.Wo,
            FieldAccess.Wo, FieldAccess.W0c }, fields.Select(f => f.Access));
        Assert.All(fields, f => Assert.Equal(f.Lsb, f.Msb));
        var window = map.Properties["rfprobe.window@40"]["window"];
        int bytes = checked(4 * window.GetProperty("items").GetInt32());
        Assert.Equal(32, bytes);
        var work = Directory.CreateTempSubdirectory("regforge-ot-signals-");
        try
        {
            await WaveForgeTests.Run(work, tool, "-r", "-t", work.FullName, source);
            string top = File.ReadAllText(Path.Combine(work.FullName, "rfprobe_reg_top.sv"));
            string probe = Probe(top);
            async Task<string[]> Simulate(string model)
            {
                File.WriteAllText(Path.Combine(work.FullName, "signals.sv"), model);
                await WaveForgeTests.Run(work, "iverilog", "-g2012", "-s", "signals", "-o", "signals.vvp", "signals.sv");
                string trace = await WaveForgeTests.Run(work, "vvp", "signals.vvp");
                string[] rows = trace.Split('\n', StringSplitOptions.TrimEntries)
                    .Where(line => line.StartsWith("RF ", StringComparison.Ordinal)).ToArray();
                Assert.Equal(256, rows.Length);
                return rows;
            }

            string[] rows = await Simulate(probe);
            for (int i = 0; i < rows.Length; ++i)
            {
                int address = i & 127;
                bool windowSelected = i < 128 && address >= 0x40 && address < 0x40 + bytes;
                string data = string.Concat(fields.Select(f => (f.Mask & (1UL << (i % 32))) != 0 ? '1' : '0'));
                Assert.Equal($"RF {i} {(windowSelected ? 0 : 1)} {data}", rows[i]);
            }

            // Require observable mismatches, not just a failed compilation.
            string[] shortWindow = await Simulate(probe.Replace("addr <= 95", "addr < 95"));
            Assert.Equal(new[] { 95 }, Enumerable.Range(0, 256).Where(i => rows[i] != shortWindow[i]));
            string[] wrongData = await Simulate(probe.Replace("alert_test_fatal_storage_wd = reg_wdata[1]",
                "alert_test_fatal_storage_wd = reg_wdata[0]"));
            Assert.Equal(Enumerable.Range(0, 256).Where(i => i % 32 < 2),
                Enumerable.Range(0, 256).Where(i => rows[i] != wrongData[i]));
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
