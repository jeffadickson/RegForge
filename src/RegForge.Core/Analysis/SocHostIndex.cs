using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Bind routes to audited local maps, including access rules that RFGP itself cannot discover.</summary>
internal static class SocHostIndex
{
    internal static void Generate(string name, IReadOnlyList<SocComposedInstance> leaves, List<GeneratedFile> files, SocLayout layout)
    {
        var maps = files.Where(f => f.Category == "leaf").ToDictionary(f => f.RelativePath);
        var routes = leaves.Select((leaf, slot) =>
        {
            string id = leaf.Spec.InstanceName;
            var map = maps[$"soc/modules/{id}.regmap.json"];
            return new
            {
                slot, path = id.Replace("__", "."), baseAddress = leaf.Spec.BaseAddress,
                schemaHash = leaf.Block.SchemaHash,
                sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(map.Content))),
                ports = leaf.Block.Registers.Select(r => new
                {
                    name = r.Name, kind = r.Kind.ToString(), depth = r.MemDepth, alias = r.AliasOf,
                    restricted = r.IsExternal || r.ReadCondition != null || r.WriteCondition != null ||
                                 r.Indirect != null || r.MailboxGroup != null,
                    commit = r.CommitGroup, snapshot = r.SnapshotGroup
                })
            };
        });
        var reservations = layout.Windows.Where(w => w.Kind == "reserved")
            .Select(w => new { path = w.Path, address = w.Base, size = w.Size });
        string text = JsonSerializer.Serialize(new { version = 1, name, routes, reservations }, new JsonSerializerOptions { WriteIndented = true });
        files.Add(new($"soc/{name.ToLowerInvariant()}.hse.json", text, "hse-index"));
    }
}
