using System.Globalization;
using System.Text.Json;
using Xunit;

namespace RegForge.Tests;

/// <summary>Every reviewed word goal must be observed in an actual tagged RTL simulation.</summary>
[Collection("CLI publication")]
public sealed class WaveClosureTests
{
    [Theory]
    [InlineData("adc24_ctrl", "07_custom_24bit_adc.rfg", 21)]
    [InlineData("io_hub", "08_bus_adapters_fifo_mem.rfg", 35)]
    [InlineData("minimal_gpio", "03_minimal_direct.rfg", 13)]
    [InlineData("phased_array_dsp", "11_cameo_script_phased_array.cameo", 39)]
    [InlineData("sensor_hub", "04_sensor_hub.rdl", 12)]
    [InlineData("spacecraft_ctrl", "01_spacecraft_telemetry.rfg", 55)]
    [InlineData("spacewire_dsp", "02_big_endian_spacewire.rfg", 23)]
    [InlineData("startracker_g4", "09_startracker_flight_computer.rfg", 51)]
    [InlineData("uart_periph", "05_uart_peripheral.yaml", 21)]
    [InlineData("v2_telemetry_hub", "10_cameoreg_v2_showcase.rfg", 27)]
    [InlineData("watchdog_ctrl", "06_watchdog_seq_lock.rfg", 26)]
    public async Task EveryReviewedBinHasAnObservedHit(string block, string spec, int count)
    {
        string root = WaveForgeTests.Root;
        string baseline = Path.Combine(root, "docs", "waveforge-bins.csv");
        Assert.True(File.Exists(baseline), baseline);
        // The original hit/unhit distinction is historical. Both sets must pass
        // now. Derive expectations independently of the simulator's manifest.
        var remaining = File.ReadLines(baseline).Skip(1)
            .Select(line => line.Split(','))
            .Where(row => row[0] == block)
            .ToDictionary(row => uint.Parse(row[1], NumberStyles.None, CultureInfo.InvariantCulture), row => row[2]);
        Assert.Equal(count, remaining.Count);

        var work = Directory.CreateTempSubdirectory("regforge-wave-closure-");
        try
        {
            // A stale checked-in bench must not hide a generator regression.
            string bench = Path.Combine(root, "examples", "output", block, "tb", block + "_tb.sv");
            string output = Path.Combine(work.FullName, "generated");
            string input = Path.Combine(root, "examples", spec);
            Assert.Equal(0, Cli.Program.Main(["generate", input, "-o", output, "--emit", "all"]));
            string fresh = Path.Combine(output, "tb", block + "_tb.sv");
            Assert.Equal(File.ReadAllText(bench).ReplaceLineEndings(), File.ReadAllText(fresh).ReplaceLineEndings());
            await WaveForgeTests.Simulate(work, block, tagged: true);
            string trace = Path.Combine(work.FullName, "capture.vcd");
            string report = Path.Combine(work.FullName, "report.json");
            Assert.Equal(0, Cli.Program.Main(["wave-check", bench, trace, report]));
            using var doc = JsonDocument.Parse(File.ReadAllText(report));
            var result = doc.RootElement;
            Assert.True(result.GetProperty("valid").GetBoolean());

            // Use the word-specific bins. Other WaveForge channels can reuse
            // these numeric IDs for unrelated fault or recovery events.
            var missed = new List<string>();
            foreach (var bin in result.GetProperty("bins").EnumerateArray())
            {
                uint id = bin.GetProperty("id").GetUInt32();
                Assert.True(remaining.Remove(id, out string? label), $"{block} has an unexpected or duplicate bin {id}");
                Assert.Equal(label, bin.GetProperty("label").GetString());
                if (bin.GetProperty("hits").GetInt64() <= 0) missed.Add($"{id} {label}");
            }
            if (remaining.Count != 0) Assert.Fail($"{block} omitted bin IDs {string.Join(", ", remaining.Keys)}");
            if (missed.Count != 0) Assert.Fail($"{block} missed {string.Join(", ", missed)}");
            Assert.Empty(result.GetProperty("unhitBins").EnumerateArray());
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
