using System.Globalization;
using System.Text;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;
using Xunit;
using Xunit.Abstractions;

namespace RegForge.Tests;

/// <summary>G94. Repeated tile files with shuffled slots, reserved pages and an independent physical byte oracle.</summary>
public sealed class HierarchyStressTests(ITestOutputHelper output)
{
    private const ulong Origin = 0x40000000;
    private const int Page = 4096;
    private const int Tile = Page * 16;
    private const int Rack = Tile * 16;

    [Fact]
    public void SparseProjectsAgreeAcrossWorkerCountsAndRejectLayoutDrift()
    {
        int seed = int.Parse(Environment.GetEnvironmentVariable("REGFORGE_TREE_SEED") ?? "940617",
            CultureInfo.InvariantCulture);
        int racks = int.Parse(Environment.GetEnvironmentVariable("REGFORGE_TREE_RACKS") ?? "2",
            CultureInfo.InvariantCulture);
        Assert.InRange(racks, 1, 128);
        var parent = Environment.GetEnvironmentVariable("REGFORGE_TREE_OUT");
        if (parent != null && (!Path.IsPathFullyQualified(parent) || !Directory.Exists(parent)))
            throw new DirectoryNotFoundException(parent);
        var folder = parent == null ? Directory.CreateTempSubdirectory("rf-tree-") :
            Directory.CreateDirectory(Path.Combine(parent, $"tree-{seed}-{racks}-{Guid.NewGuid():N}"));
        output.WriteLine($"seed={seed} racks={racks} project={folder.FullName}");
        try
        {
            var expected = new Dictionary<string, (ulong Address, ulong Reset)>();
            string source = Generate(folder.FullName, seed, racks, expected);
            static PipelineResult Compile(string file, Dictionary<string, ulong> values) =>
                CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: values);
            var first = SocPlanner.Plan(source, SocProject.Read, Compile, 1);
            var snapshot = first.Layout.Serialize();
            if (parent != null) File.WriteAllText(Path.Combine(folder.FullName, "layout.json"), snapshot);
            var replay = SocPlanner.Plan(source, SocProject.Read, Compile, 4, snapshot);
            Assert.Equal(snapshot, replay.Layout.Serialize());
            Assert.Equal(racks * 64, replay.Instances.Count);
            Assert.Equal(racks * 8, replay.Layout.Windows.Count(w => w.Kind == "reserved"));
            var remaining = new Dictionary<string, (ulong Address, ulong Reset)>(expected);
            foreach (var leaf in replay.Instances)
            {
                Assert.True(remaining.Remove(leaf.Spec.InstanceName, out var oracle), leaf.Spec.InstanceName);
                Assert.Equal(oracle.Address, leaf.Spec.BaseAddress);
                Assert.Equal((ulong)Page, leaf.SizeBytes);
                var words = leaf.Block.Registers;
                Assert.Equal(8, words.Count);
                for (int i = 0; i < words.Count; ++i)
                {
                    Assert.Equal((ulong)(i * 4), words[i].Offset);
                    Assert.Equal(oracle.Reset + (ulong)i, Assert.Single(words[i].Fields).ResetValue);
                }
            }
            Assert.Empty(remaining);
            // The last leaf exercises the entire lock, including the last reused subtree.
            int index = replay.Layout.Windows.FindLastIndex(w => w.Kind == "leaf");
            var last = replay.Layout.Windows[index];
            replay.Layout.Windows[index] = last with { Base = last.Base + Page };
            Assert.Throws<InvalidDataException>(() => replay.Layout.Audit(replay.Instances));
            Assert.Throws<InvalidDataException>(() =>
                SocPlanner.Plan(source, SocProject.Read, Compile, 2, replay.Layout.Serialize()));
        }
        finally { if (parent == null) folder.Delete(true); }
    }

    // Slot numbers are independent of declaration order. Precompute the expected location from
    // the numeric rack/tile/channel coordinates before the planner sees any input text.
    private static string Generate(string folder, int seed, int racks,
        Dictionary<string, (ulong Address, ulong Reset)> expected)
    {
        var random = new Random(seed);
        void Save(string name, StringBuilder body) =>
            File.WriteAllText(Path.Combine(folder, name), body.AppendLine("}").ToString());
        var resets = new ulong[4];
        for (int k = 0; k < resets.Length; ++k)
        {
            resets[k] = (ulong)random.Next(240);
            var block = new StringBuilder($"@regblock(name = \"probe{k}\", data_width = 32, addr_width = 12, auto_health = false)\nblock probe{k} {{\n");
            for (int i = 0; i < 8; ++i)
                block.AppendLine($"@reg(offset = {4 * i}) reg DATA{i} {{ field CODE [7:0] : rw = {resets[k] + (ulong)i} }}");
            Save($"probe{k}.rfg", block);
        }
        var channels = new (int PageIndex, int Kind)[4, 8];
        for (int k = 0; k < 4; ++k)
        {
            var tile = new StringBuilder($"soc TILE{k} {{\n");
            for (int i = 0; i < 4; ++i) tile.AppendLine($"import \"probe{i}.rfg\" as probe{i}");
            tile.AppendLine($"reserved GAP (0, {Page})");
            int[] pages = Enumerable.Range(1, 15).ToArray();
            random.Shuffle(pages);
            for (int c = 0; c < 8; ++c)
            {
                int kind = random.Next(4);
                channels[k, c] = (pages[c], kind);
                tile.AppendLine($"instance C{c} : probe{kind} {{ address = {pages[c] * Page} size = {Page} }}");
            }
            Save($"tile{k}.soc.rfg", tile);
        }
        var system = new StringBuilder($"soc STRESS {{\norigin = {Origin}\n");
        for (int r = 0; r < racks; ++r) system.AppendLine($"import \"rack{r}.soc.rfg\" as rack{r}");
        for (int r = 0; r < racks; ++r)
        {
            system.AppendLine($"instance R{r} : rack{r} {{ address = {r * Rack} size = {Rack} }}");
            var rack = new StringBuilder($"soc RACK{r} {{\n");
            for (int i = 0; i < 4; ++i) rack.AppendLine($"import \"tile{i}.soc.rfg\" as tile{i}");
            int[] slots = Enumerable.Range(0, 16).ToArray();
            random.Shuffle(slots);
            for (int t = 0; t < 8; ++t)
            {
                int tile = random.Next(4);
                rack.AppendLine($"instance T{t} : tile{tile} {{ address = {slots[t] * Tile} size = {Tile} }}");
                for (int c = 0; c < 8; ++c)
                {
                    var (page, kind) = channels[tile, c];
                    ulong address = Origin + (ulong)(r * Rack + slots[t] * Tile + page * Page);
                    expected.Add($"R{r}__T{t}__C{c}", (address, resets[kind]));
                }
            }
            Save($"rack{r}.soc.rfg", rack);
        }
        Save("stress.soc.rfg", system);
        return Path.Combine(folder, "stress.soc.rfg");
    }
}
