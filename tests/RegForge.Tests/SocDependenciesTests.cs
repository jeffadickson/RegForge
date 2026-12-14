using System.Text.Json;
using RegForge.Cameo;
using Xunit;

namespace RegForge.Tests;

/// <summary>G24. Nested declaration edits, input provenance, cache replay and stale bytes.</summary>
public sealed class SocDependenciesTests
{
    [Fact]
    public void NestedParameterChangesInvalidateOnlyDependentOutputs()
    {
        var dir = Directory.CreateTempSubdirectory("rf-deps-");
        try
        {
            string source = Path.Combine(dir.FullName, "panel.soc.rfg");
            string config = Path.Combine(dir.FullName, "section.soc.rfg");
            File.WriteAllText(source, """
                soc PANEL {
                    import "section.soc.rfg"
                    instance WEST : section { address = 0 }
                    instance EAST : section { address = 512 }
                }
                """);
            static string Section(int reset) => $$"""
                soc section {
                    import "lamp.rfg"
                    instance A : lamp { address = 0 param INITIAL = {{reset}} }
                    instance B : lamp { address = 256 param INITIAL = 3 }
                }
                """;
            File.WriteAllText(config, Section(2));
            File.WriteAllText(Path.Combine(dir.FullName, "lamp.rfg"), """
                import "geometry.rfg";
                param INITIAL = 1;
                @regblock(name="lamp", addr_width=8, data_width=32, auto_health=false)
                block lamp {
                    @reg(offset=0)
                    reg COLOR { field VALUE [7:0] : rw = INITIAL }
                }
                """);
            File.WriteAllText(Path.Combine(dir.FullName, "geometry.rfg"), """
                import "constants.rfg";
                const WORDS = 1;
                """);
            File.WriteAllText(Path.Combine(dir.FullName, "constants.rfg"), "const LEDS = 2;");
            var first = SocProject.Build(source);
            Assert.False(first.HasErrors, string.Join(" ", first.Diagnostics));
            string root = dir.FullName;
            first.Publish(root);
            string index = Path.Combine(root, "soc/dependencies.json");
            using var meta = JsonDocument.Parse(File.ReadAllText(index));
            var nodes = meta.RootElement.GetProperty("inputs").EnumerateArray()
                .ToDictionary(e => e.GetProperty("path").GetString()!, e => e.GetProperty("imports"));
            Assert.Equal("section.soc.rfg", nodes["panel.soc.rfg"][0].GetString());
            Assert.Equal("lamp.rfg", nodes["section.soc.rfg"][0].GetString());
            Assert.Equal("geometry.rfg", nodes["lamp.rfg"][0].GetString());
            Assert.Equal("constants.rfg", nodes["geometry.rfg"][0].GetString());

            var warm = SocProject.Build(source, previous: root);
            Assert.True(warm.Audit!.Passed);
            Assert.True(warm.RenderCacheHits >= 11);
            Assert.Equal(first.Files.ToArray(), warm.Files.ToArray());
            File.WriteAllText(config, Section(7));
            var delta = SocProject.Build(source, previous: root);
            Assert.True(delta.Audit!.Passed);
            Assert.True(delta.RenderCacheHits >= 2);
            var old = first.Files.ToDictionary(x => x.RelativePath, x => x.Content);
            var changed = delta.Files.Where(x => x.Content != old[x.RelativePath]).Select(x => x.RelativePath).ToHashSet();
            Assert.Contains("soc/modules/WEST__A/rtl/lamp_regblock.sv", changed);
            Assert.Contains("soc/modules/EAST__A.regmap.json", changed);
            Assert.Contains("soc/dependencies.json", changed);
            Assert.DoesNotContain("soc/panel_fabric.sv", changed);
            Assert.DoesNotContain("soc/modules/WEST__B/rtl/lamp_regblock.sv", changed);
            Assert.DoesNotContain("soc/modules/EAST__B.regmap.json", changed);
            delta.Publish(root);

            // Integrity of a cached binding and the index are separate failure modes.
            File.WriteAllText(Path.Combine(root, "soc/panel_fields.py"), "damaged");
            var repaired = SocProject.Build(source, previous: root);
            Assert.True(repaired.Audit!.Passed);
            Assert.Equal(delta.Files.ToArray(), repaired.Files.ToArray());
            File.WriteAllText(index, "{");
            var cold = SocProject.Build(source, previous: root);
            Assert.Equal(0, cold.RenderCacheHits);
            Assert.Equal(delta.Files.ToArray(), cold.Files.ToArray());
        }
        finally { dir.Delete(true); }
    }
}
