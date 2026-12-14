using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RegForge.Core.Analysis;

namespace RegForge.Cameo;

/// <summary>
/// Resolve offline package references in one system build. Version and source
/// hashes are exact. Only the project's own declarations may use unpinned files.
/// </summary>
internal sealed class SocPackages
{
    private sealed record Catalog(int Version, Entry[] Packages);
    private sealed record Entry(string Id, string Version, string Source, string Sha256,
        Dictionary<string, string>? Requires = null)
    {
        internal Dictionary<string, string> Dependencies { get; } = Requires ?? [];
    }

    private readonly Dictionary<string, Entry> byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Entry> byFile = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private SocPackages(string path)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Catalog catalog;
        try
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                AllowDuplicateProperties = false,
                PropertyNameCaseInsensitive = false,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
                RespectNullableAnnotations = true,
                RespectRequiredConstructorParameters = true,
                NumberHandling = JsonNumberHandling.Strict
            };
            catalog = JsonSerializer.Deserialize<Catalog>(File.ReadAllText(path), options)
                ?? throw new InvalidDataException("Missing package catalog.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid package catalog {path}: {error.Message}", error);
        }
        if (catalog.Version != 1 || catalog.Packages.Length == 0)
            throw new InvalidDataException("Expected a nonempty version 1 package catalog.");

        foreach (var p in catalog.Packages)
        {
            // A numeric x.y.z pin has one spelling and no implicit range or floating update.
            if (p == null || !Regex.IsMatch(p.Id, @"\A[A-Za-z][A-Za-z0-9_.-]*\z") ||
                !Version.TryParse(p.Version, out var version) || version.Build < 0 || version.Revision >= 0 ||
                version.ToString() != p.Version || !Regex.IsMatch(p.Sha256, @"\A[0-9a-fA-F]{64}\z") ||
                string.IsNullOrWhiteSpace(p.Source) || Path.IsPathRooted(p.Source))
                throw new InvalidDataException($"Invalid package ID, exact version, SHA-256 or relative source for '{p?.Id}'.");
            var entry = p with { Source = Path.GetFullPath(p.Source, directory), Sha256 = p.Sha256.ToUpperInvariant() };
            if (!byId.TryAdd(p.Id, entry) || !byFile.TryAdd(entry.Source, entry))
                throw new InvalidDataException($"Duplicate package ID or source for '{p.Id}'.");
        }

        // Detect cycles even in unused portions of the catalog, without recursive
        // calls proportional to the depth of an externally supplied graph.
        var incoming = byId.Keys.ToDictionary(id => id, _ => 0);
        foreach (var entry in byId.Values)
        {
            if (entry.Dependencies.Count > 0 &&
                !Regex.IsMatch(entry.Source, @"\.soc\.(rfg|json|cameo)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                throw new InvalidDataException($"Only subsystem packages can declare dependencies: {entry.Id}.");
            foreach (var (id, pin) in entry.Dependencies)
            {
                if (!byId.TryGetValue(id, out var dependency) || dependency.Version != pin)
                    throw new InvalidDataException($"Package {entry.Id} requires {id}@{pin}. Missing or conflicting pin.");
                incoming[id]++;
            }
        }
        var ready = new Queue<string>(incoming.Keys.Where(id => incoming[id] == 0));
        int remaining = byId.Count;
        while (ready.TryDequeue(out string? id))
        {
            remaining--;
            foreach (var dependency in byId[id].Dependencies.Keys)
                if (--incoming[dependency] == 0) ready.Enqueue(dependency);
        }
        if (remaining != 0)
            throw new InvalidDataException("Cyclic package dependencies in catalog.");
        Verify();
    }

    internal static SocPackages? Load(string? path) => path == null ? null : new(path);

    // Read once before elaboration and verify again before returning the batch to
    // the publisher. The manifest is trusted project input, not a signature.
    internal void Verify()
    {
        foreach (var p in byId.Values)
        {
            using var file = File.OpenRead(p.Source);
            if (Convert.ToHexString(SHA256.HashData(file)) != p.Sha256)
                throw new InvalidDataException($"Package content mismatch for {p.Id}@{p.Version}.");
        }
    }

    internal SocDefinition Read(string file)
    {
        var definition = SocProject.Read(file);
        byFile.TryGetValue(Path.GetFullPath(file), out var owner);
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < definition.Children.Count; i++)
        {
            var child = definition.Children[i];
            if (child.File is not { } source) continue;
            if (!source.StartsWith("pkg:", StringComparison.Ordinal))
            {
                if (owner != null)
                    throw new InvalidDataException($"Packaged subsystem {owner.Id} requires pkg: references for all children.");
                if (byFile.ContainsKey(Path.GetFullPath(source, Path.GetDirectoryName(Path.GetFullPath(file))!)))
                    throw new InvalidDataException($"Use a pkg: reference for catalogued source {source}.");
                continue;
            }
            string id = source[4..];
            if (!byId.TryGetValue(id, out var entry))
                throw new InvalidDataException($"Unknown package '{id}' in {file}.");
            if (owner != null && !owner.Dependencies.ContainsKey(id))
                throw new InvalidDataException($"Undeclared dependency from {owner.Id} to {id}.");
            used.Add(id);
            definition.Children[i] = child with
            {
                File = entry.Source,
                PackagePin = $"{id}@{entry.Version}#{entry.Sha256}"
            };
        }
        if (owner != null && !used.SetEquals(owner.Dependencies.Keys))
            throw new InvalidDataException($"Unused dependencies in package {owner.Id}.");
        return definition;
    }
}
