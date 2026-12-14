using System.Diagnostics;
using RegForge.Cameo;
using RegForge.Core.Analysis;
using Xunit;
using Xunit.Abstractions;

namespace RegForge.Tests;

/// <summary>Replay normal project generation with independent network and protocol drivers.</summary>
public sealed class SocNetworkTests(ITestOutputHelper output)
{
    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
    private static string Example(string name) => Path.Combine(Root, "examples", "network", name);
    private static string SystemFile => Example("bench.soc.rfg");
    private static string Views => Example("bench.views.rfg");

    [Fact]
    public void ScriptAndDeclarativeViewsAreEquivalent()
    {
        var a = SocViewProject.Read(Views);
        var b = SocViewProject.Read(Example("bench.views.cameo"));
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(a), System.Text.Json.JsonSerializer.Serialize(b));
    }

    [Theory]
    [InlineData("round_robin", "random")]
    [InlineData("(4, 1, 32)", "(0, 1, 32)")]
    [InlineData("(4, 1, 32)", "(4, 9, 32)")]
    [InlineData("(4, 1, 32)", "(4, 1, 65536)")]
    [InlineData("read DMA", "allow DMA")]
    [InlineData("read DMA", "read NONE")]
    [InlineData("read DMA FASTREG", "read DMA BAD")]
    [InlineData("write DMA SLOWREG", "write DMA FASTREG")]
    public void InvalidOptionsAreRejectedBeforePublishing(string original, string invalid)
    {
        var dir = Directory.CreateTempSubdirectory("rf-invalid-network-");
        try
        {
            string path = Path.Combine(dir.FullName, "bad.rfg");
            File.WriteAllText(path, File.ReadAllText(Views).Replace(original, invalid));
            var views = SocViewProject.Read(path);
            var layout = new SocLayout("bench", [
                new("FAST", "leaf", 0x2000, 256, 4, 0, null, "{}", 0),
                new("SLOW", "leaf", 0x3000, 256, 4, 0, null, "{}", 0)]);
            var instances = layout.Windows.Select(w => new SocComposedInstance(
                new SocInstanceSpec(w.Path, "words.rfg", w.Base), new RegForge.Core.Model.RegisterBlock(), w.Size)).ToList();
            Assert.Equal(4, SocViewProject.Read(Views).Resolve(layout, instances).Count);
            Assert.Throws<InvalidDataException>(() => views.Resolve(layout, instances));
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("round_robin", 0)]
    [InlineData("round_robin", 1)]
    [InlineData("round_robin", 3)]
    [InlineData("fixed", 1)]
    public async Task ReplayConcurrentMasters(string arbitration, int stages)
    {
        var dir = Directory.CreateTempSubdirectory("rf-soc-net-");
        try
        {
            string view = Path.Combine(dir.FullName, "bench.views.rfg");
            string settings = File.ReadAllText(Views).Replace("round_robin(4, 1,", $"{arbitration}(4, {stages},");
            File.WriteAllText(view, settings);
            var system = SocViewProject.Build(SystemFile, view, jobs: 1);
            Assert.False(system.HasErrors, string.Join(" ", system.Diagnostics));
            Assert.True(system.Audit!.Passed);
            Assert.Contains(arbitration, system.Layout!.Serialize());
            Assert.Contains(system.Files, f => f.Category == "network-top");
            File.WriteAllText(Path.Combine(dir.FullName, "network.sv"), system.Files.Single(f => f.Category == "network").Content);
            File.Copy(Path.Combine(Root, "tests", "rtl_verify", "network_test.sv"), Path.Combine(dir.FullName, "probe.sv"));
            File.WriteAllText(Path.Combine(dir.FullName, "checks.sv"), system.Files.Single(f => f.Category == "network-checks").Content);
            await Run(dir, "iverilog", ["-g2012", "-s", "network_test", "-o", "net.vvp", "network.sv", "checks.sv", "probe.sv"]);
            string[] args = arbitration == "fixed" ? ["net.vvp", "+FIXED"] : ["net.vvp"];
            string log = await Run(dir, "vvp", args);
            Assert.Contains("PASS", log);
            var lines = log.Split('\n', StringSplitOptions.TrimEntries);
            int[] totals = lines.Single(s => s.StartsWith("METRICS ", StringComparison.Ordinal)).Split(' ').Skip(1).Select(int.Parse).ToArray();
            var samples = lines.Where(s => s.StartsWith("LAT ", StringComparison.Ordinal))
                .Select(s => s.Split(' ').Skip(1).Select(int.Parse).ToArray()).ToArray();
            Assert.Equal(192, samples.Length);
            Assert.Equal(192, totals[1]);
            Assert.True(totals[2] > 0 && totals[3] > 0);
            int[] sorted = samples.Select(s => s[2]).Order().ToArray();
            int Rank(int p) => sorted[(p * sorted.Length + 99) / 100 - 1];
            int[] finishes = [0, 0];
            foreach (var sample in samples) finishes[sample[0]] = sample[1];
            Assert.Equal(96, samples.Count(s => s[0] == 0));
            if (arbitration == "fixed") Assert.True(finishes[0] < finishes[1] / 2 + 30);
            else Assert.InRange(Math.Abs(finishes[0] - finishes[1]), 0, 40);
            output.WriteLine($"100 MHz, seed 0x534F4334, {arbitration}, stages {stages}, {totals[0]} cycles, " +
                $"{totals[1]} transfers, {totals[2]} stalled requests, {totals[3]} held replies, " +
                $"p50/p95/p99/max {Rank(50)}/{Rank(95)}/{Rank(99)}/{sorted[^1]}, finish {finishes[0]}/{finishes[1]}");
            if (stages != 1 || arbitration != "round_robin") return;
            Assert.Contains("RF_PROTOCOL network", await Run(dir, "vvp", ["net.vvp", "+BAD_TRACE"], fault: true));
            var frozen = system.Layout.Serialize();
            Assert.Throws<InvalidDataException>(() => SocViewProject.Build(SystemFile, view, jobs: 1,
                locked: frozen.Replace("round_robin", "fixed")));
            File.WriteAllText(Path.Combine(dir.FullName, "bridges.sv"), system.Files.Single(f => f.Category == "network-bridges").Content);
            File.Copy(Path.Combine(Root, "tests", "rtl_verify", "bridge_test.sv"), Path.Combine(dir.FullName, "bridge_test.sv"));
            // Share the protocol drivers with a second run against the complete generated
            // system. This also checks pin names and actual 32/64-bit register responses.
            var implementation = new List<string>();
            foreach (var unit in system.Files.Where(f => f.Category is "module" or "fabric" or "wired-top" or "network-top" ||
                         f.Category.StartsWith("top-", StringComparison.Ordinal)))
            {
                string name = $"unit{implementation.Count}.sv";
                File.WriteAllText(Path.Combine(dir.FullName, name), unit.Content);
                implementation.Add(name);
            }
            foreach (string protocol in new[] { "AXI", "APB", "WB", "AHB", "AVALON" })
            {
                await Run(dir, "iverilog", ["-g2012", "-D" + protocol, "-s", "bridge_test",
                    "-o", "bus.vvp", "network.sv", "checks.sv", "bridges.sv", "bridge_test.sv"]);
                Assert.Contains("BRIDGE_PASS", await Run(dir, "vvp", ["bus.vvp"]));
                Assert.Contains("RF_PROTOCOL ", await Run(dir, "vvp", ["bus.vvp", "+BAD_TRACE"], fault: true));
                await Run(dir, "iverilog", ["-g2012", "-DREAL_SYSTEM", "-D" + protocol, "-s", "bridge_test",
                    "-o", "live.vvp", "network.sv", "bridges.sv", "checks.sv", "bridge_test.sv", .. implementation]);
                Assert.Contains("BRIDGE_PASS", await Run(dir, "vvp", ["live.vvp"]));
            }
        }
        finally { dir.Delete(true); }
    }

    private static async Task<string> Run(DirectoryInfo dir, string tool, string[] args, bool fault = false)
    {
        var info = new ProcessStartInfo(tool) { WorkingDirectory = dir.FullName, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException($"Cannot start {tool}.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(120)); }
        catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
        string log = await stdout + await stderr;
        Assert.True(fault ? process.ExitCode != 0 : process.ExitCode == 0, log);
        return log;
    }
}
