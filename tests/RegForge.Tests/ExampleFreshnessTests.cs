using RegForge.Cameo;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Keep the published blocks used by downstream tests in sync with source and emitters.</summary>
public sealed class ExampleFreshnessTests
{
    [Theory]
    [InlineData("01_spacecraft_telemetry.rfg", "spacecraft_ctrl")]
    [InlineData("02_big_endian_spacewire.rfg", "spacewire_dsp")]
    [InlineData("03_minimal_direct.rfg", "minimal_gpio")]
    [InlineData("04_sensor_hub.rdl", "sensor_hub")]
    [InlineData("05_uart_peripheral.yaml", "uart_periph")]
    [InlineData("06_watchdog_seq_lock.rfg", "watchdog_ctrl")]
    [InlineData("07_custom_24bit_adc.rfg", "adc24_ctrl")]
    [InlineData("08_bus_adapters_fifo_mem.rfg", "io_hub")]
    [InlineData("09_startracker_flight_computer.rfg", "startracker_g4")]
    [InlineData("10_cameoreg_v2_showcase.rfg", "v2_telemetry_hub")]
    [InlineData("11_cameo_script_phased_array.cameo", "phased_array_dsp")]
    public void PublishedBlockMatchesFreshGeneration(string input, string name)
    {
        string root = Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        string source = Path.Combine(root, "examples", input);
        string directory = Path.Combine(root, "examples", "output", name);
        Assert.True(File.Exists(source), source);
        Assert.True(Directory.Exists(directory), directory);

        // Keep generation entirely in memory. Publishing here could overwrite the
        // very example we are supposed to check and hide a stale or missing file.
        var result = CameoRegScriptHost.RunFromFile(source, EmitTargets.All);
        Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
        Assert.True(result.Audit is { Passed: true }, $"Deep audit failed for {input}");
        Assert.Equal(name, result.Block.Name);
        Assert.NotEmpty(result.Files);

        var published = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(directory, path).Replace('\\', '/'))
            .Where(path => path != $"audit/{name}.audit.json" && !path.Split('/').Contains("__pycache__"))
            .ToHashSet(StringComparer.Ordinal);
        var differences = new List<string>();
        foreach (var file in result.Files)
        {
            string path = file.RelativePath.Replace('\\', '/');
            if (!published.Remove(path))
            {
                differences.Add($"Missing {path}");
                continue;
            }

            string expected = file.Content.ReplaceLineEndings("\n");
            string actual = File.ReadAllText(Path.Combine(directory, path)).ReplaceLineEndings("\n");
            if (expected == actual) continue;
            int first = 0;
            while (first < Math.Min(expected.Length, actual.Length) && expected[first] == actual[first]) first++;
            differences.Add($"Stale {path} at line {1 + actual.AsSpan(0, first).Count('\n')}");
        }

        // Check the reverse direction too, so retired targets cannot stay in use.
        foreach (string path in published.Order(StringComparer.Ordinal))
            differences.Add($"Unexpected {path}");
        if (differences.Count != 0) Assert.Fail($"{input} -> {name}\n{string.Join("\n", differences)}");
    }
}
