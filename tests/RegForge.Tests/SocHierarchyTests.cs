using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-SOC-HIER. Check real DSL and script inputs and independent physical byte positions.</summary>
public sealed class SocHierarchyTests
{
    private static string Source => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy/system.soc.rfg"));

    private static SocComposeResult Valid(int jobs = 2)
    {
        var result = SocProject.Build(Source, jobs);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        return result;
    }

    [Fact]
    public void ReuseAndParametersAreDeterministicAcrossWorkers()
    {
        int calls = 0;
        var system = SocPlanner.Compose(Source, SocProject.Read, (file, values) =>
        {
            Interlocked.Increment(ref calls);
            return CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: values);
        }, 3);
        Assert.Equal(3, calls);
        Assert.True(system.Audit!.Passed);
        var html = system.Files.Single(f => f.RelativePath.EndsWith("_soc_manual.html")).Content;
        Assert.Contains("href='#ip-EAST__ADC1'", html);
        Assert.Contains("0x40002804", html);
        Assert.Contains("GAIN</td><td>7:4", html);
        Assert.Equal(4, system.Files.Count(f => f.Category.StartsWith("soc-")));
        Assert.Contains(system.Audit.Checks, c => c.Rule == "AUD105" && c.Evidence.Contains("5 direct ports"));
        Assert.Equal(new ulong[] { 0x40000000, 0x40000800, 0x40002000, 0x40002800, 0x40003000 },
            system.Instances.Select(x => x.Spec.BaseAddress));
        Assert.Equal(new ulong[] { 2, 5, 2, 5 }, system.Instances.Take(4).Select(x =>
            x.Block.Registers[0].Fields.Single(f => f.Name == "GAIN").ResetValue));
        Assert.Equal(Valid(1).Files.ToArray(), system.Files.ToArray());
    }

    [Fact]
    public void FrozenLayoutIsTransactionalAndUnchangedOutputsKeepTimestamps()
    {
        var result = Valid();
        var dir = Directory.CreateTempSubdirectory("rf-hierarchy-");
        try
        {
            string frozen = Path.Combine(dir.FullName, "review.json");
            result.Publish(dir.FullName, frozen);
            string json = File.ReadAllText(frozen);
            string file = Path.Combine(dir.FullName, "soc/modules/WEST__ADC0.regmap.json");
            File.SetLastWriteTimeUtc(file, new DateTime(2020, 4, 2, 0, 0, 0, DateTimeKind.Utc));
            string unit = Path.Combine(dir.FullName, "soc/modules/WEST__ADC0/rtl/adc_regblock.sv");
            var original = File.ReadAllText(unit);
            File.AppendAllText(unit, "bad cache");
            var replay = SocProject.Build(Source, 1, json, dir.FullName);
            replay.Publish(dir.FullName, locked: frozen);
            Assert.Equal(original, File.ReadAllText(unit));
            Assert.Equal(2020, File.GetLastWriteTimeUtc(file).Year);
            Assert.Throws<IOException>(() => replay.Publish(dir.FullName, frozen));
            Assert.Throws<InvalidDataException>(() => SocProject.Build(Source, 1, json.Replace("WEST", "OTHER")));
            Assert.Equal(json, File.ReadAllText(frozen));
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("overlap")]
    [InlineData("escape")]
    [InlineData("alignment")]
    [InlineData("missing")]
    public void HierarchyAuditRejectsCorruption(string fault)
    {
        var result = SocPlanner.Plan(Source, SocProject.Read, (file, args) =>
            CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: args));
        var layout = result.Layout;
        int index = layout.Windows.FindIndex(w => w.Path == "WEST.GAP");
        var hole = layout.Windows[index];
        if (fault == "missing") layout.Windows.RemoveAll(w => w.Path == "WEST.ADC1");
        else layout.Windows[index] = fault switch
        {
            "overlap" => hole with { Base = 0x40000000, Requested = 0 },
            "escape" => hole with { Size = 8192 },
            _ => hole with { Alignment = 4096 }
        };
        Assert.Throws<InvalidDataException>(() => layout.Audit(result.Instances));
    }

    [Theory]
    [InlineData("instance A : adc { address=1 }")]
    [InlineData("instance A : adc { alignment=3 }")]
    [InlineData("instance A : adc { size=4 }")]
    [InlineData("instance A : adc { size=1KB size=2KB }")]
    [InlineData("instance A : adc { address=0 } reserved H (0,4)")]
    [InlineData("instance A : adc { size=1MHz }")]
    [InlineData("instance A : adc { } instance a : adc { }")]
    [InlineData("import \"self.soc.rfg\" instance X : self { }")]
    public void InvalidDeclarationsFailBeforePublication(string body)
    {
        var dir = Directory.CreateTempSubdirectory("rf-soc-negative-");
        try
        {
            var source = Path.Combine(dir.FullName, "self.soc.rfg");
            File.Copy(Path.Combine(Path.GetDirectoryName(Source)!, "adc/adc.rfg"), Path.Combine(dir.FullName, "adc.rfg"));
            File.WriteAllText(source, $"soc SYS {{ import \"adc.rfg\" {body} }}");
            try
            {
                var rejected = SocProject.Build(source);
                Assert.True(rejected.HasErrors);
                Assert.Empty(rejected.Files);
            }
            catch (InvalidDataException) { /* Rejected during parsing or allocation. */ }
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void SmallLayoutsMatchExhaustiveByteGrid()
    {
        var rng = new Random(54219);
        string file = Path.Combine(Path.GetDirectoryName(Source)!, "adc/adc.rfg");
        var model = CameoRegScriptHost.RunFromFile(file, EmitTargets.None);
        for (int i = 0; i < 48; i++)
        {
            ulong a = (ulong)rng.Next(2, 6) * 4, b = (ulong)rng.Next(2, 6) * 4;
            ulong hole = (ulong)rng.Next(6) * 4;
            var def = new SocDefinition("GRID", 0, [new("A", file, null, a, 8),
                new("B", file, null, b, 4), new("H", null, hole, 4, 1)]);
            var result = SocPlanner.Plan(Source, _ => def, (_, _) => model, 1);
            ulong best = ulong.MaxValue;
            for (ulong x = 0; x <= 64; x += 8)
            for (ulong y = 0; y <= 64; y += 4)
            {
                if (x < y + b && y < x + a || x <= hole && hole < x + a || y <= hole && hole < y + b) continue;
                best = Math.Min(best, Math.Max(hole + 4, Math.Max(x + a, y + b)));
            }
            Assert.Equal(best, result.Layout!.Windows.Max(w => w.Base + w.Size));
        }
    }
}
