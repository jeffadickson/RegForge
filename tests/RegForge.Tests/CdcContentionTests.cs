using Xunit;

namespace RegForge.Tests;

/// <summary>RF-CDC-STRESS. Compare the example 06 AXI slave to a destination-side scoreboard.</summary>
public sealed class CdcContentionTests
{
    // AXI period is 10 ns. Include a phase-shifted equal clock and faster and slower peripherals.
    [Theory]
    [InlineData(3, 0)]
    [InlineData(5, 2)]
    [InlineData(7, 1)]
    [InlineData(13, 4)]
    public async Task OverlappingResponsesStayStableAcrossClockRatios(int halfPeriod, int phase)
    {
        string root = WaveForgeTests.Root;
        string rtl = Path.Combine(root, "examples", "output", "watchdog_ctrl", "rtl");
        string bench = Path.Combine(root, "examples", "cdc_contention.sv");
        Assert.True(Directory.Exists(rtl) && File.Exists(bench));
        var work = Directory.CreateTempSubdirectory("regforge-cdc-");
        try
        {
            foreach (int stages in new[] { 2, 3, 4 })
            {
                string image = $"cdc-{stages}.vvp";
                string diagnostics = await WaveForgeTests.Run(work, "iverilog",
                    ["-g2012", "-Wall", "-s", "cdc_contention", $"-Pcdc_contention.STAGES={stages}",
                        $"-Pcdc_contention.HALF={halfPeriod}", $"-Pcdc_contention.PHASE={phase}",
                        "-o", image, .. Directory.GetFiles(rtl, "*.sv"), bench]);
                Assert.DoesNotContain("warning:", diagnostics, StringComparison.OrdinalIgnoreCase);
                string result = await WaveForgeTests.Run(work, "vvp", image);
                Assert.Contains("CDC PASS pairs=48 reads=50 writes=48 pulses=12 timeouts=1 overlap=153", result);
            }
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
