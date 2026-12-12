using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check each public emitter selection against the reviewed example artifacts.</summary>
public sealed class GeneratorContractTests
{
    private static string Root => Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
        ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));

    // Representative features are spread over multiple examples. A target must actually
    // produce a file somewhere. Matching two empty sets is never a passing contract.
    private static readonly string[] Inputs =
    [
        "01_spacecraft_telemetry.rfg", "06_watchdog_seq_lock.rfg",
        "08_bus_adapters_fifo_mem.rfg", "10_cameoreg_v2_showcase.rfg"
    ];

    [Fact]
    public void IndividualTargetsPartitionAllArtifacts()
    {
        var flags = Enum.GetValues<EmitTargets>().Where(t => ulong.IsPow2((ulong)t)).ToArray();
        var reached = new HashSet<EmitTargets>();
        string examples = Path.Combine(Root, "examples");
        Assert.True(Directory.Exists(examples));
        foreach (string input in Inputs)
        {
            string file = Path.Combine(examples, input);
            var all = RegForgePipeline.RunFromFile(file, EmitTargets.All);
            Assert.False(all.HasErrors, string.Join("\n", all.Diagnostics));
            Assert.Empty(RegForgePipeline.RunFromFile(file, EmitTargets.None).Files);
            string output = Path.Combine(examples, "output", all.Block.Name);
            Assert.True(Directory.Exists(output));
            var expected = all.Files.ToDictionary(f => f.RelativePath);
            foreach (var target in flags)
            {
                var one = RegForgePipeline.RunFromFile(file, target);
                Assert.False(one.HasErrors, string.Join("\n", one.Diagnostics));
                foreach (var artifact in one.Files)
                {
                    reached.Add(target);
                    Assert.True(expected.Remove(artifact.RelativePath, out var combined), artifact.RelativePath);
                    // Standalone Markdown intentionally omits links to unrequested SVG assets.
                    if (target == EmitTargets.Markdown)
                    {
                        Assert.DoesNotContain("svg/", artifact.Content);
                        Assert.Contains("svg/", combined.Content);
                    }
                    else Assert.Equal(combined.Content, artifact.Content);
                    // A bad category can be identical in both runs and silently break
                    // --out-* routing. The reviewed layout names each category except tb.
                    string folder = artifact.RelativePath.Split('/')[^2];
                    Assert.Equal(folder == "tb" ? "testbench" : folder, artifact.Category);
                    Assert.Equal(combined.Category, artifact.Category);
                    Assert.False(string.IsNullOrWhiteSpace(artifact.Content));
                    string path = Path.Combine(output, artifact.RelativePath);
                    Assert.True(File.Exists(path), path);
                    Assert.Equal(File.ReadAllText(path).ReplaceLineEndings(), combined.Content.ReplaceLineEndings());
                }
            }
            Assert.Empty(expected);
        }
        Assert.Empty(flags.Except(reached));
    }
}
