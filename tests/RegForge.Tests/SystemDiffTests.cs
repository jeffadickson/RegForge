using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-SOC-STABILITY. Existing offsets have priority over compactness only on request.</summary>
public sealed class SystemDiffTests
{
    [Fact]
    public void DiffNamesIndividualBreakingChanges()
    {
        var a = new SocWindow("A", "leaf", 32, 8, 4, 0, null, "", 1);
        var b = a with { Path = "B", Base = 96 };
        var start = new SocLayout("device", [a, b]);
        var changed = new SocLayout("device", [a with { Base = 64, Schema = 2 }, b with { Path = "C" }]);
        var result = SystemDiff.Compare(SystemDiff.Read(start.Serialize()), SystemDiff.Read(changed.Serialize()));
        Assert.Equal(new[] { "A", "B", "C" }, result.Select(x => x.Path));
        Assert.Equal(new[] { true, true, false }, result.Select(x => x.Breaking));
        Assert.Equal(2, result[0].Reasons.Length);
        Assert.Throws<InvalidDataException>(() => SystemDiff.Read(new SocLayout("device", [a, a]).Serialize()));
        Assert.Throws<InvalidDataException>(() => SystemDiff.Read(new SocLayout("device", [a with { Size = 0 }]).Serialize()));
    }

    [Fact]
    public void StableModeRetainsUnmovedWindowsAndSolvesResizeConflict()
    {
        var dir = Directory.CreateTempSubdirectory("rf-stability-");
        try
        {
            var source = Path.Combine(dir.FullName, "system.soc.rfg");
            var leaf = Path.Combine(dir.FullName, "adc.rfg");
            File.Copy(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                "../../../../../examples/hierarchy/adc/adc.rfg")), leaf);
            File.WriteAllText(source, "soc TEST { import \"adc.rfg\" instance A : adc { size=8 } instance B : adc { size=8 } instance C : adc { size=8 } }");
            SocLayout Plan(SocLayout? baseline = null) =>
                SocPlanner.Plan(source, SocProject.Read, (path, values) =>
                    CameoRegScriptHost.RunFromFile(path, EmitTargets.None, paramOverrides: values), baseline: baseline).Layout;
            var original = Plan();
            var sparse = original with { Windows = original.Windows.Select(w => w with { Base = w.Base + 16 }).ToList() };
            Assert.Empty(SystemDiff.Compare(sparse, Plan(sparse)));
            File.WriteAllText(source, "soc TEST { import \"adc.rfg\" instance A : adc { size=16 } instance B : adc { size=8 } instance C : adc { size=8 } instance D : adc { size=8 } }");
            var result = Plan(original);
            // One of A/B must move. The other two old offsets can remain.
            Assert.Equal(2, result.Windows.Count(w => original.Windows.Any(o => o.Path == w.Path && o.Base == w.Base)));
            Assert.Equal(result.Serialize(), Plan(original).Serialize());
            Assert.Throws<InvalidDataException>(() => Plan(original with { Name = "other" }));
        }
        finally { dir.Delete(true); }
    }
}
