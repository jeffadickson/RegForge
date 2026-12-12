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
    // Counts come from the reviewed, checked-in output inventories. Combined
    // and individual runs can both omit the same file, so compare independently.
    private static readonly (string Input, int Count)[] Inputs =
    [
        ("01_spacecraft_telemetry.rfg", 74), ("06_watchdog_seq_lock.rfg", 57),
        ("08_bus_adapters_fifo_mem.rfg", 66), ("10_cameoreg_v2_showcase.rfg", 56)
    ];

    [Theory]
    [InlineData("parity_even")]
    [InlineData("secded")]
    [InlineData("tmr")]
    public void EachStorageProtectionRequiresItsOwnSupportingFiles(string hardening)
    {
        // Isolate each feature. A fixture with several protections can hide a
        // missing disjunct in either the RTL or formal emission condition.
        var result = RegForgePipeline.RunFromSource($$"""
            @regblock(name = "storage", data_width = 32, addr_width = 8, auto_health = false)
            block storage {
                @reg(offset = 0, hardening = "{{hardening}}")
                reg DATA {
                    field VALUE [31:0] : rw = 0
                }
            }
            """, targets: EmitTargets.Verilog | EmitTargets.Formal);
        Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
        Assert.Contains(result.Files, f => f.RelativePath == "rtl/storage_hardening_prims.sv");
        Assert.Contains(result.Files, f => f.RelativePath == "formal/storage_hardening.vfc");
    }

    [Fact]
    public void StaticAllocationChecksRunOnBothCppArtifacts()
    {
        // This legal DSL identifier becomes a forbidden token in both generated
        // namespaces. Require a separate source location for each diagnostic.
        var result = RegForgePipeline.RunFromSource("""
            @regblock(name = "malloc", data_width = 32, addr_width = 8, auto_health = false)
            block malloc {
                @reg(offset = 4)
                reg PLAIN {
                    field TAG [7:0] : rw = 0
                }
                @reg(offset = 0)
                reg DATA {
                    field LEVEL [15:0] : rw = 0, scale = 1.0, units = "V"
                    field MODE [31:16] : rw = 0
                }
            }
            """, targets: EmitTargets.Cpp | EmitTargets.SharpTestBench);
        var rejected = result.Diagnostics.Where(d => d.Code == "RF_CPP_HEAP_OP").Select(d => d.Span?.File);
        Assert.Contains("sw/cpp/malloc_regs.hpp", rejected);
        Assert.Contains("sw/cpp/malloc_unit_tests.cpp", rejected);
        Assert.Contains(result.Files, f => f.RelativePath == "tb/malloc_HseUnitTests.cs");
    }

    [Fact]
    public void IndividualTargetsPartitionAllArtifacts()
    {
        var flags = Enum.GetValues<EmitTargets>().Where(t => ulong.IsPow2((ulong)t)).ToArray();
        var reached = new HashSet<EmitTargets>();
        string examples = Path.Combine(Root, "examples");
        Assert.True(Directory.Exists(examples));
        foreach (var (input, count) in Inputs)
        {
            string file = Path.Combine(examples, input);
            var all = RegForgePipeline.RunFromFile(file, EmitTargets.All);
            Assert.False(all.HasErrors, string.Join("\n", all.Diagnostics));
            Assert.Empty(RegForgePipeline.RunFromFile(file, EmitTargets.None).Files);
            string output = Path.Combine(examples, "output", all.Block.Name);
            Assert.True(Directory.Exists(output));
            Assert.Equal(count, all.Files.Count);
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
