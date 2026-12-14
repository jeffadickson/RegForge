using System.Xml.Linq;
using RegForge.Cameo;
using RegForge.Core.Analysis;
using RegForge.Core.Model;
using RegForge.Core.Validation;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-GAP-EXPORT. Compare hardware definitions with independently consumed artifacts.</summary>
public sealed class SocExportTests
{
    private static string Source => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy/system.soc.rfg"));

    [Fact]
    public void EveryFieldSurvivesAndCorruptBindingsAreRejected()
    {
        var board = SocProject.Build(Source, 2);
        Assert.True(board.Audit?.Passed, string.Join(" ", board.Diagnostics));
        var svd = XDocument.Parse(board.Files.Single(f => f.RelativePath.EndsWith(".svd")).Content);
        Assert.Equal(32, (int)svd.Root!.Element("width")!);
        Assert.Equal(board.Instances.Sum(i => i.Block.Registers.Sum(r => r.Fields.Count)), svd.Descendants("field").Count());
        foreach (var ip in board.Instances)
        {
            var p = svd.Descendants("peripheral").Single(x => x.Element("name")!.Value == ip.Spec.InstanceName);
            foreach (var reg in ip.Block.Registers)
            {
                var r = p.Descendants("register").Single(x => x.Element("name")!.Value == reg.Name);
                foreach (var field in reg.Fields)
                {
                    var f = r.Descendants("field").Single(x => x.Element("name")!.Value == field.Name);
                    Assert.Equal(field.Lsb, (int)f.Element("bitOffset")!);
                    Assert.Equal(field.Width, (int)f.Element("bitWidth")!);
                    Assert.Equal(field.IsSwWritable, (string?)f.Element("access") != "read-only");
                }
            }
        }
        var cpp = board.Files.Single(x => x.Category == "cpp").Content;
        Assert.DoesNotContain("__", cpp);
        Assert.Equal(5, cpp.Split("kBase_").Length - 1);
        const string gain = "0x40002800, 0xF0, 4, 4, 3, \"rw/ByteStrobe/None/\"";
        foreach (var category in new[] { "soc-cs", "soc-python", "soc-rust", "soc-cpp", "soc-c" })
        {
            var file = board.Files.Single(x => x.Category == category);
            Assert.Contains(gain, file.Content);
            for (int i = 0; i < 6; ++i)
            {
                var args = gain.Split(", ");
                args[i] = i == 5 ? "\"ro/ByteStrobe/None/\"" : "0";
                var bad = file with { Content = file.Content.Replace(gain, string.Join(", ", args)) };
                var files = board.Files.Select(f => f == file ? bad : f).ToArray();
                Assert.Throws<InvalidDataException>(() => BindingAudit.Verify(files, board.Instances, "BOARD"));
            }
        }
    }

    [Fact]
    public void ZeroNeutralCommandsAreSeparateFromMixedAndShadowWrites()
    {
        var system = SocProject.Build(Path.Combine(Path.GetDirectoryName(Source)!, "effects.soc.rfg"), 1);
        Assert.True(system.Audit?.Passed, string.Join(" ", system.Diagnostics));
        foreach (var f in system.Files.Where(x => x.Category.StartsWith("soc-")))
        {
            Assert.Contains("0x80000000, 0x1, 0, 4, 7, \"w1c/", f.Content);
            Assert.Contains("0x80000000, 0x10, 4, 4, 7, \"w1s/", f.Content);
            Assert.Contains("0x80000004, 0x4, 2, 4, 1, \"rc/", f.Content);
            Assert.Contains("0x80000004, 0xF0, 4, 4, 11, \"rw/", f.Content);
            Assert.Contains("0x8000000C, 0xF, 0, 4, 11, \"rw/ByteStrobe/None/CONFIG", f.Content);
            Assert.Contains("0x80000008, 0xF, 0, 4, 11, \"rw/ByteStrobe/Shadow/", f.Content);
        }
    }

    [Theory]
    [InlineData(16, 16)]
    [InlineData(64, 64)]
    [InlineData(16, 64)]
    public void WidestLeafDeterminesDeviceWidth(int first, int second)
    {
        var folder = Directory.CreateTempSubdirectory("rf-width-");
        try
        {
            var file = Path.Combine(folder.FullName, "system.json");
            File.WriteAllText(file, """
                {"name":"mixed","peripherals":[
                {"instance":"left","spec":"system.json","base_address":0},
                {"instance":"right","spec":"system.json","base_address":4096}]}
                """);
            int i = 0;
            var result = SocComposer.ComposeFromJson(file, _ => (new RegisterBlock
                { Name = "word", DataWidth = i++ == 0 ? first : second, AddrWidth = 8, AutoHealth = false }, []));
            var xml = XDocument.Parse(result.Files.Single(f => f.RelativePath.EndsWith(".svd")).Content);
            Assert.Equal(Math.Max(first, second), (int)xml.Root!.Element("width")!);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void RetireOnlyUnchangedOwnedModulesAfterSuccessfulPublication()
    {
        var folder = Directory.CreateTempSubdirectory("rf-retire-");
        try
        {
            var root = folder.FullName;
            var prior = SocProject.Build(Source, 2);
            prior.Publish(root);
            string old = Path.Combine(root, "soc/modules/EAST__ADC0.regmap.json");
            string edited = Path.Combine(root, "soc/modules/EAST__ADC1.regmap.json");
            string other = Path.Combine(root, "soc/modules/notes.txt");
            File.WriteAllText(edited, "keep");
            File.WriteAllText(other, "mine");
            string source = Path.Combine(root, "system.soc.rfg");
            File.Copy(Path.Combine(Path.GetDirectoryName(Source)!, "adc/adc.rfg"), Path.Combine(root, "adc.rfg"));
            File.WriteAllText(source, "soc BOARD { import \"adc.rfg\" instance ADC : adc { } }");
            var current = SocProject.Build(source, 1);
            Assert.True(current.Audit?.Passed, string.Join(" ", current.Diagnostics));
            Assert.Throws<IOException>(() => current.Publish(root, locked: old));
            Assert.True(File.Exists(old));
            current.Publish(root);
            Assert.False(File.Exists(old));
            Assert.Equal("keep", File.ReadAllText(edited));
            Assert.Equal("mine", File.ReadAllText(other));
        }
        finally { folder.Delete(true); }
    }
}
