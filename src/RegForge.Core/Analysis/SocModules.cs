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

    internal static void Generate(List<SocComposedInstance> leaves, List<GeneratedFile> files,
        string? previous, int jobs)
    {
        // Shared blocks are read only. Use one task per variant and merge in address order.
        var variants = leaves.GroupBy(x => x.Block).ToArray();
        var batches = new List<GeneratedFile>[variants.Length];
        Parallel.For(0, variants.Length, new ParallelOptions { MaxDegreeOfParallelism = jobs }, i =>
        {
            var group = variants[i];
            var block = group.Key;
            var artifacts = new List<GeneratedFile>();
            var batch = batches[i] = [];
            string input = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(block, Snapshot)));
            string generator = typeof(SocModules).Assembly.ManifestModule.ModuleVersionId.ToString("N");
            string first = group.First().Spec.InstanceName;
            int hits = 0;
            void Unit(string suffix, Func<RegisterBlock, string> render)
            {
                string local = $"rtl/{block.Name}_{suffix}.sv";
                string stem = $"soc/modules/{first}/{local}";
                string key = generator + " " + input + " ";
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
                content ??= render(block);
                artifacts.Add(new(local, content, "rtl"));
                string stamp = key + Digest(content);
                foreach (var instance in group)
                {
                    string output = $"soc/modules/{instance.Spec.InstanceName}/{local}";
                    batch.Add(new(output, content, "module"));
                    batch.Add(new(output + ".stamp", stamp, "stamp"));
                }
            }
            if (block.HasAnyParity || block.HasAnySecded || block.HasAnyTmr || block.HasAnyShadow)
                Unit("hardening_prims", HardeningPrimitives.Generate);
            if (block.HasAnyCdc || block.CdcBridge) Unit("cdc_prims", CdcPrimitives.Generate);
            Unit("regblock", VerilogGenerator.GenerateRegBlock);
            string map = RegMapJsonGenerator.Generate(block);
            artifacts.Add(new($"config/{block.Name}.regmap.json", map, "config"));
            var audit = DeepAudit.Inspect(block, artifacts, EmitTargets.Verilog | EmitTargets.RegMapJson);
            if (!audit.Passed) throw new InvalidDataException($"{first}: {string.Join(" ", audit.Diagnostics)}");
            foreach (var instance in group)
                batch.Add(new($"soc/modules/{instance.Spec.InstanceName}.regmap.json", map, "leaf"));
            Diagnostics.RegForgeLog.Info("soc", $"Audited module variant", ("instance", first), ("rtlCacheHits", hits));
        });
        foreach (var batch in batches) files.AddRange(batch);
    }
}
