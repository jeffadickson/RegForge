using System.Text.Json;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-WAVE-REPORT. Replay real tagged traffic and reject damaged captures.</summary>
[Collection("CLI publication")]
public sealed class WaveReportTests
{
    [Theory]
    [InlineData("1'b0", "fail")]
    [InlineData("1'bx", "unknown")]
    [InlineData("1'bz", "unknown")]
    public async Task APassingBenchCannotHideABadObservedVerdict(string value, string outcome)
    {
        var work = Directory.CreateTempSubdirectory("regforge-verdict-");
        try
        {
            string folder = Path.Combine(WaveForgeTests.Root, "examples", "output", "minimal_gpio");
            string rtl = Path.Combine(folder, "rtl");
            Assert.True(Directory.Exists(rtl));
            string source = File.ReadAllText(Path.Combine(folder, "tb", "minimal_gpio_tb.sv"));
            string bench = Path.Combine(work.FullName, "changed.sv");
            // Mutate only the recorded observation. The original counters must still pass.
            string changed = source.Replace("check_eq.got == check_eq.exp, \"UNMAPPED_ERR\"",
                value + ", \"UNMAPPED_ERR\"");
            Assert.NotEqual(source, changed);
            File.WriteAllText(bench, changed);
            await WaveForgeTests.Run(work, "iverilog", ["-g2012", "-DWAVEFORGE_TAGS", "-s", "minimal_gpio_tb",
                "-o", "run.vvp", .. Directory.GetFiles(rtl, "*.sv"), bench]);
            Assert.Contains("PASSED, 0 FAILED", await WaveForgeTests.Run(work, "vvp", "run.vvp", "+rf_wave=bad.vcd"));
            string json = Path.Combine(work.FullName, "bad.json");
            Assert.Equal(2, Cli.Program.Main(["wave-check", bench, Path.Combine(work.FullName, "bad.vcd"), json]));
            using var doc = JsonDocument.Parse(File.ReadAllText(json));
            Assert.Equal(1, doc.RootElement.GetProperty("assertions").GetProperty(outcome).GetInt32());
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }

    [Fact]
    public async Task ReportTracksWritesAndDetectsMissingEvidence()
    {
        var work = Directory.CreateTempSubdirectory("regforge-report-");
        try
        {
            await WaveForgeTests.Simulate(work, "minimal_gpio", true);
            string bench = Path.Combine(WaveForgeTests.Root, "examples", "output", "minimal_gpio", "tb", "minimal_gpio_tb.sv");
            string trace = Path.Combine(work.FullName, "capture.vcd");
            string report = Path.Combine(work.FullName, "report.json");
            int Run(string source, string capture, string output) =>
                Cli.Program.Main(["wave-check", source, capture, output]);

            Assert.Equal(0, Run(bench, trace, report));
            string original = File.ReadAllText(report);
            using var doc = JsonDocument.Parse(original);
            var root = doc.RootElement;
            Assert.True(root.GetProperty("valid").GetBoolean());
            Assert.Equal(10, root.GetProperty("assertions").GetProperty("pass").GetInt32());
            Assert.Equal(14, root.GetProperty("transactions").GetProperty("complete").GetInt32());
            var bins = root.GetProperty("bins").EnumerateArray().ToDictionary(
                item => item.GetProperty("label").GetString()!, item => item);
            Assert.Equal(2, bins["WRITE_OK GPIO_DIR"].GetProperty("hits").GetInt32());
            Assert.Equal("03_minimal_direct.rfg:15", bins["READ_OK GPIO_OUT"].GetProperty("source").GetString());
            Assert.Equal(1, bins["READ_ERR"].GetProperty("hits").GetInt32());
            for (int i = 0; i < 4; i++) Assert.Equal(4, bins[$"WSTRB {i}"].GetProperty("hits").GetInt32());
            Assert.Equal(1, bins["WRITE_ERR"].GetProperty("hits").GetInt32());
            Assert.Equal(1, bins["READ_OK GPIO_IN"].GetProperty("hits").GetInt32());
            Assert.Contains(root.GetProperty("unhitBins").EnumerateArray(), bin =>
                bin.GetProperty("label").GetString() == "WRITE_OK PWM_CFG");
            Assert.Equal(1, Run(bench, trace, report));
            Assert.Equal(original, File.ReadAllText(report));

            string source = File.ReadAllText(bench);
            string vcd = File.ReadAllText(trace);
            int ordinal = 0;
            void Reject(string changedSource, string changedTrace)
            {
                Assert.True(source != changedSource || vcd != changedTrace);
                string changedBench = Path.Combine(work.FullName, "mutant.sv");
                string changedVcd = Path.Combine(work.FullName, "mutant.vcd");
                string path = Path.Combine(work.FullName, $"rejection{ordinal++}.json");
                File.WriteAllText(changedBench, changedSource);
                File.WriteAllText(changedVcd, changedTrace);
                Assert.Equal(2, Run(changedBench, changedVcd, path));
                using var invalid = JsonDocument.Parse(File.ReadAllText(path));
                Assert.False(invalid.RootElement.GetProperty("valid").GetBoolean());
                Assert.False(string.IsNullOrEmpty(invalid.RootElement.GetProperty("error").GetString()));
            }

            Reject(source.Replace("Reset released", "Wrong source"), vcd);
            Reject(source.Replace("RF_WF_BIN 1 READ_ERR", "RF_WF_BIN 1 WRONG"), vcd);
            Reject(source + "\n// RF_WF_BIN 1 duplicate", vcd);
            Reject(source.Replace("03_minimal_direct.rfg:15", "../wrong:0"), vcd);
            Reject(source, vcd.Replace(" wf_text2 ", " missing "));
            Reject(source, vcd[..vcd.LastIndexOf("\n#", StringComparison.Ordinal)]);
            Reject(source, vcd.Replace("b101011101000111", "bx01011101000111"));
            Reject(source, vcd + "\n#0\n");
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
