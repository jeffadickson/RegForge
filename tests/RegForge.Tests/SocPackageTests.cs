using System.Text.Json.Nodes;
using RegForge.Cameo;
using Xunit;

namespace RegForge.Tests;

/// <summary>Exercise exact package pins via the same project API used by the CLI.</summary>
public sealed class SocPackageTests
{
    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy/packages"));
    private static string Source => Path.Combine(Root, "rack.soc.rfg");
    private static string Catalog => Path.Combine(Root, "catalog.json");

    [Fact]
    public void OfflineGraphIsPortableAndPreservesEachDependencyPin()
    {
        var result = SocProject.Build(Source, jobs: 2, packages: Catalog);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        Assert.Equal(new ulong[] { 0, 256, 1024, 1280 }, result.Instances.Select(x => x.Spec.BaseAddress));
        var review = result.Layout!.Serialize();
        Assert.DoesNotContain(Root, review);
        Assert.All(result.Layout.Windows, w =>
            Assert.StartsWith(w.Kind == "system" ? "telemetry@2.1.0#" : "channel@1.3.0#", w.PackagePin!));
        var single = SocProject.Build(Path.Combine(Root, "single.soc.json"), packages: Catalog);
        Assert.Equal("CHANNEL", Assert.Single(single.Instances).Spec.InstanceName);
        Assert.Throws<InvalidDataException>(() => SocProject.Build(Source));
    }

    [Theory]
    [InlineData("duplicate-id", "Duplicate")]
    [InlineData("duplicate-file", "Duplicate")]
    [InlineData("unknown", "Unknown package")]
    [InlineData("missing", "Missing or conflicting")]
    [InlineData("conflict", "Missing or conflicting")]
    [InlineData("cycle", "Cyclic")]
    [InlineData("undeclared", "Undeclared")]
    [InlineData("hash", "content mismatch")]
    [InlineData("drift", "Reviewed")]
    [InlineData("wildcard", "Invalid package")]
    [InlineData("extra", "Invalid package catalog")]
    [InlineData("unknown-key", "Invalid package catalog")]
    public void InvalidPackageGraphFailsBeforePublication(string fault, string expected)
    {
        var temp = Directory.CreateTempSubdirectory("regforge-packages-");
        try
        {
            string catalog = Path.Combine(temp.FullName, "catalog.json");
            foreach (var file in new[] { "channel.rfg", "telemetry.soc.cameo" })
                File.Copy(Path.Combine(Root, file), Path.Combine(temp.FullName, file));
            string? review = null;
            var doc = JsonNode.Parse(File.ReadAllText(Catalog))!.AsObject();
            var packages = doc["packages"]!.AsArray();
            var telemetry = packages[0]!.AsObject();
            var dependencies = telemetry["requires"]!.AsObject();
            var channel = packages[1]!.AsObject();
            switch (fault)
            {
                case "duplicate-id": channel["id"] = "telemetry"; break;
                case "duplicate-file": channel["source"] = "telemetry.soc.cameo"; break;
                case "unknown": telemetry["id"] = "different"; break;
                case "missing": dependencies["missing"] = "1.3.0"; break;
                case "conflict": dependencies["channel"] = "1.2.0"; break;
                case "cycle": dependencies["telemetry"] = "2.1.0"; break;
                case "undeclared": dependencies.Clear(); break;
                case "hash": File.AppendAllText(Path.Combine(temp.FullName, "channel.rfg"), "\n"); break;
                case "drift":
                    review = SocProject.Build(Source, packages: Catalog).Layout!.Serialize();
                    channel["version"] = "1.3.1";
                    dependencies["channel"] = "1.3.1";
                    break;
                case "wildcard": channel["version"] = "1.*"; break;
                case "extra": doc["extra"] = true; break;
                case "unknown-key": channel["Source"] = "other.rfg"; break;
            }
            File.WriteAllText(catalog, doc.ToJsonString());
            var error = Assert.Throws<InvalidDataException>(() => SocProject.Build(Source, locked: review, packages: catalog));
            Assert.Contains(expected, error.Message);
        }
        finally { temp.Delete(true); }
    }
}
