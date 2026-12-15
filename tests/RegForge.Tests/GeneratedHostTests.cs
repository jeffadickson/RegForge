using RegForge.GeneratedTests;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Run every published physical-unit suite in ordinary .NET tests and CI.</summary>
public sealed class GeneratedHostTests
{
    [Theory]
    [InlineData("phased_array_dsp", 37)]
    [InlineData("startracker_g4", 3)]
    [InlineData("v2_telemetry_hub", 9)]
    public void PublishedPhysicalConversionsRunAgainstTheirOwnManifest(string block, int expected)
    {
        string root = Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        string path = Path.Combine(root, "examples", "output", block, "config", block + ".regmap.json");
        Assert.True(File.Exists(path), path);
        var manifest = RegMapManifest.LoadFromFile(path);
        // Count completed assertions as well as checking for conversion failures.
        int actual = block switch
        {
            "phased_array_dsp" => PhasedArrayDspHseUnitTests.RunAll(manifest),
            "startracker_g4" => StartrackerG4HseUnitTests.RunAll(manifest),
            "v2_telemetry_hub" => V2TelemetryHubHseUnitTests.RunAll(manifest),
            _ => throw new ArgumentException(block)
        };
        Assert.Equal(expected, actual);
    }
}
