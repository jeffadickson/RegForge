using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;
using Xunit;

namespace RegForge.Tests;

/// <summary>Clock selection is instance metadata and part of the reviewed system contract.</summary>
public sealed class SocBusCrossingTests
{
    private static string Source => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy/cdc/dual.soc.rfg"));

    [Fact]
    public void ClockAssignmentSurvivesSharedVariantsAndDetectsDrift()
    {
        var result = SocProject.Build(Source, 2);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        Assert.Equal(new string?[] { null, "slow", "slow", "fast" },
            result.Instances.Select(x => x.Spec.BusDomain));
        Assert.Same(result.Instances[0].Block, result.Instances[3].Block);
        string top = result.Files.Single(x => x.RelativePath.EndsWith("_top.sv", StringComparison.Ordinal)).Content;
        Assert.Equal(1, top.Split("input wire bus_slow_clk").Length - 1);
        Assert.Equal(1, top.Split("input wire bus_fast_clk").Length - 1);
        Assert.DoesNotContain("cross_0_bridge", top);
        Assert.Contains("cross_1_bridge", top);
        Assert.Contains("cross_2_bridge", top);
        Assert.Contains("cross_3_bridge", top);

        string review = result.Layout!.Serialize();
        Assert.Contains("slow", review);
        Assert.Throws<InvalidDataException>(() => SocProject.Build(Source, 1, review.Replace("slow", "fast")));
    }

    [Fact]
    public void LayoutAuditRejectsRewiredDomain()
    {
        var result = SocPlanner.Plan(Source, SocProject.Read, (file, values) =>
            CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: values));
        var slot = result.Instances.Single(i => i.Spec.InstanceName == "PEER");
        result.Instances[result.Instances.IndexOf(slot)] = slot with { Spec = slot.Spec with { BusDomain = null } };
        Assert.Throws<InvalidDataException>(() => result.Layout.Audit(result.Instances));
    }
}
