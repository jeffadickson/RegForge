using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Generators.Software;
using RegForge.Core.Model;
using RegForge.Core.Validation;

namespace RegForge.Core.Analysis;

/// <summary>Incremental, variant-local RTL. The register model and hardware checks run even on cache hits.</summary>
internal static class SocModules
{
    private static readonly JsonSerializerOptions Snapshot = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    private static string Digest(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    // Distinct elaborations can have the same block name and even the same layout hash.
    // Hierarchy paths are already unique and escaped by the planner. Name each implementation
    // after its first physical slot so module identities are independent of worker scheduling.
    private static string Prefix(SocComposedInstance owner) => $"rfv_{owner.Spec.InstanceName}";

    internal static string ModelHash(RegisterBlock block) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(block, Snapshot)));

    internal static void Generate(string name, List<SocComposedInstance> leaves, List<GeneratedFile> files,
        string? previous, int jobs, SocDependencies dependencies)
    {
        // Shared blocks are read only. Use one task per variant and merge in address order.
        var variants = leaves.GroupBy(x => x.Block).ToArray();
        var owners = variants.ToDictionary(g => g.Key, g => g.First());
        string top = $"rf_{name}_top";
        string[] modules = leaves.Select(leaf => Prefix(owners[leaf.Block]) + "_regblock").ToArray();
        string wiring = SocTop.Generate(name, leaves, modules);
        var batches = new List<GeneratedFile>[variants.Length];
        Parallel.For(0, variants.Length, new ParallelOptions { MaxDegreeOfParallelism = jobs }, i =>
        {
            var group = variants[i];
            var block = group.Key;
            var view = block.RtlView(Prefix(owners[block]));
            var artifacts = new List<GeneratedFile>();
            var batch = batches[i] = [];
            string input = dependencies.Model(block);
            string generator = typeof(SocModules).Assembly.ManifestModule.ModuleVersionId.ToString("N");
            string first = owners[block].Spec.InstanceName;
            int hits = 0;
            void Unit(string suffix, Func<RegisterBlock, string> render)
            {
                // Keep the canonical source filename under the owner. The declaration itself
                // and every dependent primitive use the variant-specific HDL prefix.
                string stem = $"soc/modules/{first}/rtl/{block.Name}_{suffix}.sv";
                string key = generator + " " + input + " " + view.Name + " ";
                string? content = null;
                if (previous != null)
                {
                    string path = Path.Combine(previous, stem);
                    if (File.Exists(path) && File.Exists(path + ".stamp"))
                    {
                        string old = File.ReadAllText(path);
                        if (File.ReadAllText(path + ".stamp") == key + Digest(old))
                        {
                            content = old;
                            hits++;
                        }
                    }
                }
                content ??= render(view);
                artifacts.Add(new($"rtl/{view.Name}_{suffix}.sv", content, "rtl"));
                batch.Add(new(stem, content, "module"));
                batch.Add(new(stem + ".stamp", key + Digest(content), "stamp"));
            }
            if (block.HasAnyParity || block.HasAnySecded || block.HasAnyTmr || block.HasAnyShadow)
                Unit("hardening_prims", HardeningPrimitives.Generate);
            if (block.HasAnyCdc || block.CdcBridge) Unit("cdc_prims", CdcPrimitives.Generate);
            Unit("regblock", VerilogGenerator.GenerateRegBlock);

            // The software ABI retains the original block name. Check its map separately
            // from the specialized RTL to keep both the packing ABI and SAT harness accurate.
            string map = dependencies.Render($"soc/modules/{first}.regmap.json", () => RegMapJsonGenerator.Generate(block), input);
            var audit = DeepAudit.Inspect(block, [new($"config/{block.Name}.regmap.json", map, "config")],
                EmitTargets.RegMapJson);
            if (!audit.Passed) throw new InvalidDataException($"{first}: {string.Join(" ", audit.Diagnostics)}");
            ArtifactChecks.Compare(view, artifacts, EmitTargets.Verilog);
            HardwareAudit.Verify(view, artifacts);
            foreach (var instance in group)
                batch.Add(new($"soc/modules/{instance.Spec.InstanceName}.regmap.json", map, "leaf"));
            Diagnostics.RegForgeLog.Info("soc", $"Audited module variant", ("instance", first), ("rtlCacheHits", hits));
        });
        foreach (var batch in batches) files.AddRange(batch);
        files.Add(new($"soc/{name}_top.sv", wiring, "wired-top"));
        var sources = files.Where(f => f.Category is "module" or "fabric" or "wired-top").Select(f => f.RelativePath[4..]).ToArray();
        var slots = leaves.Select((leaf, slot) => new
        {
            instance = leaf.Spec.InstanceName,
            module = modules[slot]
        });
        files.Add(new("soc/rtl.json", JsonSerializer.Serialize(new { version = 1, top, sources, slots },
            new JsonSerializerOptions { WriteIndented = true }), "rtl-index"));
    }

    // G83. Compile in one library without a selected top. That elaborates every root and
    // catches duplicate modules and cross-variant references missed by separate leaf checks.
    internal static string Verify(IReadOnlyList<GeneratedFile> files, IReadOnlyList<SocComposedInstance> instances)
    {
        var units = files.Where(f => f.Category is "module" or "fabric" or "wired-top").ToDictionary(f => f.RelativePath);
        using var index = JsonDocument.Parse(files.Single(f => f.RelativePath == "soc/rtl.json").Content);
        string top = index.RootElement.GetProperty("top").GetString() ?? "";
        string fabric = Path.GetFileName(units.Values.Single(f => f.Category == "fabric").RelativePath);
        if (!fabric.EndsWith("_fabric.sv", StringComparison.Ordinal) || top != $"rf_{fabric[..^10]}_top" ||
            !top.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_'))
            throw new InvalidDataException("Unexpected RTL top module.");
        string wiring = units.Values.Single(f => f.Category == "wired-top").Content;
        var slots = index.RootElement.GetProperty("slots").EnumerateArray().ToArray();
        var sources = index.RootElement.GetProperty("sources").EnumerateArray().Select(j => $"soc/{j.GetString()}").ToArray();
        if (index.RootElement.GetProperty("version").GetInt32() != 1 || slots.Length != instances.Count ||
            sources.Length != units.Count || !units.Keys.ToHashSet().SetEquals(sources))
            throw new InvalidDataException("Incorrect system RTL inventory.");
        var owners = new Dictionary<RegisterBlock, string>();
        for (int i = 0; i < slots.Length; i++)
        {
            var leaf = instances[i];
            string instance = leaf.Spec.InstanceName;
            owners.TryAdd(leaf.Block, instance);
            string owner = owners[leaf.Block];
            string expected = $"rfv_{owner}_regblock";
            if (slots[i].GetProperty("instance").GetString() != instance ||
                slots[i].GetProperty("module").GetString() != expected ||
                !units.TryGetValue($"soc/modules/{owner}/rtl/{leaf.Block.Name}_regblock.sv", out var unit) ||
                !unit.Content.Contains($"module {expected} ", StringComparison.Ordinal) ||
                !wiring.Contains($"{expected} u_{instance} (", StringComparison.Ordinal))
                throw new InvalidDataException($"Incorrect RTL specialization for {instance}.");
        }

        // Fixed short names keep both source paths and command length out of tool limits.
        var dir = Directory.CreateTempSubdirectory("regforge-system-");
        try
        {
            var paths = new List<string>();
            foreach (string source in sources)
            {
                string name = $"unit{paths.Count}.sv";
                File.WriteAllText(Path.Combine(dir.FullName, name), units[source].Content);
                paths.Add(name);
            }
            File.WriteAllLines(Path.Combine(dir.FullName, "units.f"), paths);
            HardwareAudit.Run(dir.FullName, "iverilog", ["-g2012", "-tnull", "-f", "units.f"]);
            File.WriteAllText(Path.Combine(dir.FullName, "system.ys"),
                $"read_verilog -sv {string.Join(' ', paths)}\nhierarchy -check -top {top}\nproc\ncheck -assert\n");
            HardwareAudit.Run(dir.FullName, "yosys", ["-Q", "-T", "-s", "system.ys"]);
            return $"Icarus compiled {sources.Length} units together for {owners.Count} distinct RTL variants. " +
                $"Yosys checked the complete {top} hierarchy.";
        }
        finally { dir.Delete(true); }
    }
}
