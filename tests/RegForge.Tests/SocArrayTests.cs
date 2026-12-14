using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check named unsigned parameters, grouped array placement and ABI lock fidelity.</summary>
public sealed class SocArrayTests
{
    private static string Source => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy/array.soc.rfg"));

    private static (SocLayout Layout, List<SocComposedInstance> Instances) Plan(string source, string? locked = null) =>
        SocPlanner.Plan(source, SocProject.Read, (file, args) =>
            CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: args), 2, locked);

    [Fact]
    public void NestedArraysBindOnlyExplicitParametersAcrossAllThreeFrontends()
    {
        var (layout, instances) = Plan(Source);
        Assert.Equal(new ulong[] { 0x40000000, 0x40000400, 0x40001000, 0x40001400, 0x40003000, 0x40003400 },
            instances.Select(i => i.Spec.BaseAddress));
        Assert.Equal(new ulong[] { 7, 7, 7, 7, 3, 3 }, instances.Select(i =>
            i.Block.Registers[0].Fields.Single(f => f.Name == "GAIN").ResetValue));
        Assert.Same(instances[0].Block, instances[3].Block);
        Assert.NotSame(instances[0].Block, instances[4].Block);
        var lanes = layout.Windows.Single(w => w.Path == "LANES");
        Assert.Equal(8192UL, lanes.Size);
        Assert.Equal(2UL, lanes.Count);
        Assert.Equal(4096UL, lanes.Stride);
        Assert.Contains(layout.Windows, w => w.Path == "LANES.I1.SENSORS.ADC.I0");
        Assert.Equal(layout.Serialize(), Plan(Source, layout.Serialize()).Layout.Serialize());
        var index = layout.Windows.IndexOf(lanes);
        layout.Windows[index] = lanes with { Stride = 2048 };
        Assert.Throws<InvalidDataException>(() => layout.Audit(instances));
        Assert.Throws<InvalidDataException>(() => Plan(Source, layout.Serialize()));
    }

    [Theory]
    [InlineData("count=0 stride=4KB")]
    [InlineData("count=65536 stride=4KB")]
    [InlineData("count=2")]
    [InlineData("stride=4KB")]
    [InlineData("count=2 stride=0")]
    [InlineData("count=2 stride=1KB")]
    [InlineData("count=2 stride=2049")]
    [InlineData("count=2 stride=0x8000000000000000")]
    [InlineData("param UNKNOWN=1")]
    [InlineData("param GAIN=16")]
    [InlineData("param GAIN=MISSING")]
    [InlineData("bus_domain=CLK")]
    public void BadArrayOrOverrideFailsBeforePublication(string body)
    {
        using var project = new TempProject();
        var source = project.Source($"soc TOP {{ import \"tile.soc.cameo\" instance A : tile {{ {body} }} }}");
        Assert.Throws<InvalidDataException>(() => Plan(source));
    }

    [Fact]
    public void NamedSettingsWorkInScriptsAndKeepStridePaddingUnavailable()
    {
        using var project = new TempProject();
        string source = project.Source("""
            rf.soc("TOP", 0)
            rf.soc_param("N", 8, 3)
            rf.instance_array("CONV", "adc/adc.rfg", -1, 1024, 1024, 2, 2048)
            rf.instance_setting_from("CONV", "count", "N")
            rf.reserve("BLOCK", 1024, 1024)
            """, "test.soc.cameo");
        var (_, instances) = Plan(source);
        Assert.Equal(new ulong[] { 2048, 4096, 6144 }, instances.Select(i => i.Spec.BaseAddress));
    }

    [Fact]
    public void DomainAndNamedLeafInputSurviveExpansion()
    {
        using var project = new TempProject();
        string source = project.Source("""
            soc TOP {
                param GAIN : u4 = 9
                import "adc/adc.rfg"
                instance A : adc { param INITIAL = GAIN bus_domain = peripheral count = 2 stride = 1KB }
            }
            """);
        var (layout, instances) = Plan(source);
        Assert.All(instances, i => Assert.Equal("peripheral", i.Spec.BusDomain));
        Assert.All(instances, i => Assert.Equal(9UL, i.Block.Registers[0].Fields.Single(f => f.Name == "GAIN").ResetValue));
        var leaf = layout.Windows.FindIndex(w => w.Path == "A.I1");
        layout.Windows[leaf] = layout.Windows[leaf] with { BusDomain = "wrong" };
        Assert.Throws<InvalidDataException>(() => layout.Audit(instances));
    }

    [Fact]
    public void ByteAddressesMatchIndependentArrayArithmetic()
    {
        var random = new Random(70311);
        var file = Path.Combine(Path.GetDirectoryName(Source)!, "adc/adc.rfg");
        var model = CameoRegScriptHost.RunFromFile(file, EmitTargets.None);
        for (int trial = 0; trial < 48; trial++)
        {
            int count = random.Next(1, 12);
            ulong stride = (ulong)random.Next(1, 9) * 1024;
            ulong origin = (ulong)random.Next(1, 10) * 4096;
            var def = new SocDefinition("ARRAY", origin, [
                new SocChild("BANK", file, 2048, 1024, 1024) { Count = (ulong)count, Stride = stride }
            ]);
            var (_, instances) = SocPlanner.Plan(Source, _ => def, (_, _) => model, 1);
            Assert.Equal(Enumerable.Range(0, count).Select(i => origin + 2048 + (ulong)i * stride),
                instances.Select(i => i.Spec.BaseAddress));
        }
    }

    private sealed class TempProject : IDisposable
    {
        private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("rf-array-");

        internal string Source(string text, string name = "test.soc.rfg")
        {
            string original = Path.GetDirectoryName(SocArrayTests.Source)!;
            Directory.CreateDirectory(Path.Combine(_dir.FullName, "adc"));
            foreach (string file in new[] { "tile.soc.cameo", "channels.soc.json", "adc/adc.rfg" })
                File.Copy(Path.Combine(original, file), Path.Combine(_dir.FullName, file));
            string destination = Path.Combine(_dir.FullName, name);
            File.WriteAllText(destination, text);
            return destination;
        }

        public void Dispose() => _dir.Delete(true);
    }
}
