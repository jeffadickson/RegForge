using RegForge.Cameo;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check hierarchy against explicit byte offsets rather than regenerating expected paths.</summary>
public sealed class SocUvmTests
{
    [Fact]
    public void RootLocksAfterAllRepeatedBlocksAndMemories()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../examples/uvm/rack.soc.rfg"));
        var design = SocProject.Build(path, jobs: 1);
        Assert.False(design.HasErrors, string.Join(" ", design.Diagnostics));
        Assert.True(design.Audit!.Passed);
        var image = design.Files.Single(f => f.Category == "hierarchy-uvm").Content;
        Assert.Contains("default_map.add_submap(child_TILE.default_map, 64'h1000);", image);
        Assert.Contains("default_map.add_submap(child_LANE.default_map, 64'h200);", image);
        Assert.Contains("default_map.add_submap(child_I0.default_map, 64'h0);", image);
        Assert.Contains("default_map.add_submap(child_I1.default_map, 64'h100);", image);
        Assert.Equal(2, image.Split("lock_model();").Length);
        Assert.True(image.LastIndexOf("lock_model();", StringComparison.Ordinal) >
            image.LastIndexOf("add_submap(", StringComparison.Ordinal));
        foreach (var expected in new[] {
            "f_gain.configure(this, 8, 0, \"RW\", 0, 32'h5A, 1, 1, 0);",
            "default_map.add_reg(r_control, 'h4, \"RW\");",
            "r_ram = new(\"RAM\", 8, 32, \"RW\");",
            "default_map.add_mem(r_ram, 'h40, \"RW\");",
            "cp_f_gain: coverpoint word[7:0]", "access_f_gain: cross op, cp_f_gain;"
        }) Assert.Equal(3, image.Split(expected).Length);
        Assert.DoesNotContain("uvm_reg_map default_map;", image);
        // Mutate only the second array element. Even a syntactically valid model
        // must not be published against a stale audit of different byte offsets.
        var dir = Directory.CreateTempSubdirectory("rf-ral-mutated-");
        try
        {
            int at = design.Files.FindIndex(f => f.Category == "hierarchy-uvm");
            design.Files[at] = design.Files[at] with
            {
                Content = image.Replace("child_I1.default_map, 64'h100", "child_I1.default_map, 64'h0")
            };
            Assert.Throws<InvalidDataException>(() => design.Publish(dir.FullName));
            Assert.Empty(dir.EnumerateFileSystemInfos());
        }
        finally { dir.Delete(true); }
    }
}
