using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Core.Analysis;
using RegForge.Core.Model;

namespace RegForge.Core.Validation;

/// <summary>Independently verify the association of slot, physical address, local map and special operations.</summary>
internal static class SocHostAudit
{
    internal static void Verify(IReadOnlyList<GeneratedFile> files, IReadOnlyList<SocComposedInstance> instances, string name)
    {
        var index = files.Single(f => f.Category == "hse-index");
        using var doc = JsonDocument.Parse(index.Content);
        var root = doc.RootElement;
        var routes = root.GetProperty("routes");
        using var layout = JsonDocument.Parse(files.Single(f => f.Category == "layout").Content);
        var expected = layout.RootElement.GetProperty("windows").EnumerateArray()
            .Where(w => w.GetProperty("kind").GetString() == "reserved")
            .Select(w => (w.GetProperty("path").GetString(), w.GetProperty("base").GetUInt64(), w.GetProperty("size").GetUInt64()));
        if (!expected.SequenceEqual(root.GetProperty("reservations").EnumerateArray()
            .Select(w => (w.GetProperty("path").GetString(), w.GetProperty("address").GetUInt64(), w.GetProperty("size").GetUInt64()))))
            throw new InvalidDataException("Invalid HSE reservations.");
        if (root.GetProperty("name").GetString() != name || root.GetProperty("version").GetInt32() != 1 ||
            routes.GetArrayLength() != instances.Count || index.RelativePath != $"soc/{name.ToLowerInvariant()}.hse.json")
            throw new InvalidDataException("Invalid hierarchy index.");
        var maps = files.Where(f => f.Category == "leaf").ToDictionary(f => f.RelativePath);
        for (int i = 0; i < instances.Count; i++)
        {
            var leaf = instances[i];
            string id = leaf.Spec.InstanceName;
            var route = routes[i];
            var ports = route.GetProperty("ports");
            if (!maps.Remove($"soc/modules/{id}.regmap.json", out var map) ||
                route.GetProperty("path").GetString()?.Replace(".", "__") != id ||
                route.GetProperty("slot").GetInt32() != i ||
                route.GetProperty("baseAddress").GetUInt64() != leaf.Spec.BaseAddress ||
                route.GetProperty("schemaHash").GetUInt32() != leaf.Block.SchemaHash ||
                route.GetProperty("sha256").GetString() != Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(map.Content))) ||
                ports.GetArrayLength() != leaf.Block.Registers.Count)
                throw new InvalidDataException($"Invalid HSE route for {id}.");
            var registers = leaf.Block.Registers.ToDictionary(r => r.Name);
            foreach (var port in ports.EnumerateArray())
            {
                if (!registers.Remove(port.GetProperty("name").GetString() ?? "", out var reg) ||
                    port.GetProperty("kind").GetString() != reg.Kind.ToString() ||
                    port.GetProperty("depth").GetInt32() != reg.MemDepth ||
                    port.GetProperty("alias").GetString() != reg.AliasOf ||
                    port.GetProperty("commit").GetString() != reg.CommitGroup ||
                    port.GetProperty("snapshot").GetString() != reg.SnapshotGroup ||
                    port.GetProperty("restricted").GetBoolean() != (reg.Indirect != null || reg.ReadCondition != null ||
                        reg.WriteCondition != null || reg.IsExternal || reg.MailboxGroup != null))
                    throw new InvalidDataException($"Invalid HSE operation metadata for {id}.");
            }
        }
        if (maps.Count != 0) throw new InvalidDataException("Orphan HSE module.");
    }
}
