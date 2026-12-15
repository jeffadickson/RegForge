using System.Diagnostics;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-WAVE-TAGS. Exercise the published self-contained bench in both build modes.</summary>
public sealed class WaveForgeTests
{
    internal static string Root => Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
        ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));

    internal static async Task<string> Run(DirectoryInfo work, string program, params string[] args)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = work.FullName, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (string arg in args) start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new IOException(program);
        var output = child.StandardOutput.ReadToEndAsync();
        var errors = child.StandardError.ReadToEndAsync();
        try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(2)); }
        catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
        string text = await output + await errors;
        Assert.True(child.ExitCode == 0, text);
        return text;
    }

    internal static async Task<string> Simulate(DirectoryInfo work, string name, bool tagged)
    {
        string folder = Path.Combine(Root, "examples", "output", name);
        string source = Path.Combine(folder, "tb", name + "_tb.sv");
        string rtl = Path.Combine(folder, "rtl");
        Assert.True(File.Exists(source) && Directory.Exists(rtl));
        var options = new List<string> { "-g2012", "-s", name + "_tb", "-o", "run.vvp" };
        if (tagged) options.Add("-DWAVEFORGE_TAGS");
        options.AddRange(Directory.GetFiles(rtl, "*.sv"));
        options.Add(source);
        await Run(work, "iverilog", options.ToArray());
        string output = await Run(work, "vvp", "run.vvp", "+rf_wave=capture.vcd");
        Assert.Contains("PASSED, 0 FAILED", output);
        return output.Split('\n').Single(line => line.Contains("TB Complete:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TagsAreOptionalAndDoNotChangeSelfChecks()
    {
        var work = Directory.CreateTempSubdirectory("regforge-wave-");
        try
        {
            string clean = await Simulate(work, "minimal_gpio", false);
            Assert.Empty(work.GetFiles("*.vcd"));
            Assert.Equal(clean, await Simulate(work, "minimal_gpio", true));
            string vcd = File.ReadAllText(Path.Combine(work.FullName, "capture.vcd"));
            foreach (string lane in new[] { "wf_tag", "wf_fields", "wf_text0", "wf_text1", "wf_text2", "wf_text3" })
                Assert.Contains(" " + lane + " [63:0]", vcd);
            // Icarus suppresses leading zeroes in binary vectors.
            Assert.Contains("b1010111010001100000000000000001", vcd);
            Assert.Contains("b1010111010001110000000000000001", vcd);
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
