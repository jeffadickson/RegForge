using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Contiguous logical byte interval mapped to part of a physical window.</summary>
public sealed record SocAlias(string Name, string Target, ulong Address, ulong Offset = 0, ulong? Size = null);

/// <summary>Aliases may reuse numeric addresses in different spaces.</summary>
public sealed record SocSpace(string Name, List<SocAlias> Aliases);

/// <summary>One trusted master identity and the aliases visible to that master.</summary>
public sealed record SocMaster(string Name, uint Id, string Space, List<string> Allow);

/// <summary>Software and RTL routing metadata. Addresses and sizes are in bytes.</summary>
public sealed record SocViewRoute(string Master, uint Id, string Space, string Alias, string Target,
    ulong Address, ulong Physical, ulong Size)
{
    /// <summary>Checked byte translation inside this aperture. The fabric checks leaf alignment and local holes.</summary>
    public bool TryTranslate(ulong address, out ulong physical)
    {
        physical = 0;
        if (address < Address || address - Address >= Size) return false;
        physical = checked(Physical + (address - Address));
        return true;
    }

    // Numeric identity keeps identifiers unique even if names contain underscores.
    internal string Prefix(string system) => $"{system}_VIEW_M{Id}_{Master}_{Alias}".ToUpperInvariant();
}

/// <summary>Explicit address spaces and named master allowlists for a physical SoC layout.</summary>
public sealed record SocAddressViews(List<SocSpace> Spaces, List<SocMaster> Masters)
{
    /// <summary>Optional parallel access fabric. Omitted from legacy layouts and locks.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SocNetwork? Network { get; set; }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Resolve allowed mappings and reject ambiguous, overflowing or invisible targets.</summary>
    public List<SocViewRoute> Resolve(SocLayout layout, IReadOnlyList<SocComposedInstance> instances)
    {
        static void Identifier(string value)
        {
            if (string.IsNullOrEmpty(value) || !Regex.IsMatch(value, @"\A[A-Za-z][A-Za-z0-9_]*\z") ||
                value.Contains("__") || value.EndsWith('_'))
                throw new InvalidDataException($"Invalid address view identifier '{value}'.");
        }
        if (Spaces == null || Masters == null || Spaces.Count == 0 || Masters.Count == 0)
            throw new InvalidDataException("Declare both address spaces and masters.");
        var windows = layout.Windows.ToDictionary(w => w.Path, StringComparer.Ordinal);
        var resolved = new Dictionary<string, Dictionary<string, SocViewRoute>>(StringComparer.OrdinalIgnoreCase);
        foreach (var space in Spaces)
        {
            Identifier(space.Name);
            var aliases = new Dictionary<string, SocViewRoute>(StringComparer.OrdinalIgnoreCase);
            if (!resolved.TryAdd(space.Name, aliases) || space.Aliases == null || space.Aliases.Count == 0)
                throw new InvalidDataException($"Duplicate or empty address space {space.Name}.");
            UInt128 previousEnd = 0;
            foreach (var a in space.Aliases.OrderBy(x => x.Address))
            {
                Identifier(a.Name);
                if (!windows.TryGetValue(a.Target, out var target) || target.Kind is not ("leaf" or "system") ||
                    a.Offset >= target.Size)
                    throw new InvalidDataException($"Invalid view target {a.Target} for {space.Name}.{a.Name}.");
                ulong size = a.Size ?? target.Size - a.Offset;
                UInt128 end = (UInt128)a.Address + size;
                if (size == 0 || size > target.Size - a.Offset || a.Address < previousEnd ||
                    end > (UInt128)ulong.MaxValue + 1)
                    throw new InvalidDataException($"Overlapping, empty or oversized aperture {space.Name}.{a.Name}.");
                previousEnd = end;
                ulong physical = checked(target.Base + a.Offset);
                // Narrowed windows must not make part of a word accessible in isolation.
                // A subsystem aperture can include holes. They remain fabric errors.
                bool found = false;
                foreach (var leaf in instances)
                {
                    ulong start = leaf.Spec.BaseAddress;
                    UInt128 limit = (UInt128)start + leaf.SizeBytes, last = (UInt128)physical + size;
                    if (physical >= limit || last <= start) continue;
                    ulong stride = leaf.Block.AddrStride;
                    if (physical % stride != a.Address % stride ||
                        (physical > start && (physical - start) % stride != 0) ||
                        (last < limit && (last - start) % stride != 0))
                        throw new InvalidDataException($"View {space.Name}.{a.Name} splits a word or changes alignment.");
                    found = true;
                }
                if (!found || !aliases.TryAdd(a.Name, new("", 0, space.Name, a.Name, a.Target, a.Address, physical, size)))
                    throw new InvalidDataException($"Duplicate or unpopulated alias {space.Name}.{a.Name}.");
            }
        }

        var routes = new List<SocViewRoute>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<uint>();
        foreach (var master in Masters.OrderBy(m => m.Id))
        {
            Identifier(master.Name);
            if (!names.Add(master.Name) || !ids.Add(master.Id) || master.Allow == null || master.Allow.Count == 0 ||
                !resolved.TryGetValue(master.Space, out var aliases))
                throw new InvalidDataException($"Invalid or duplicate master {master.Name}.");
            var visible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in master.Allow.Order(StringComparer.Ordinal))
            {
                if (!visible.Add(name) || !aliases.TryGetValue(name, out var route))
                    throw new InvalidDataException($"Unknown or repeated alias {name} for {master.Name}.");
                routes.Add(route with { Master = master.Name, Id = master.Id });
            }
        }
        Network?.Validate(routes, instances);
        return routes;
    }

    internal void Emit(SocLayout layout, List<SocComposedInstance> instances, List<GeneratedFile> files)
    {
        var routes = Resolve(layout, instances);
        string key = layout.Name.ToLowerInvariant();
        var header = new StringBuilder("#pragma once\n#include <stdint.h>\n");
        foreach (var route in routes)
        {
            string p = route.Prefix(layout.Name);
            header.AppendLine($"#define {p}_ID UINT32_C({route.Id})");
            header.AppendLine($"#define {p}_BASE UINT64_C(0x{route.Address:X})");
            header.AppendLine($"#define {p}_PHYSICAL UINT64_C(0x{route.Physical:X})");
            header.AppendLine($"#define {p}_SIZE UINT64_C(0x{route.Size:X})");
        }
        files.Add(new($"soc/{key}_views.json", JsonSerializer.Serialize(routes, Json), "view-json"));
        files.Add(new($"soc/{key}_views.h", header.ToString(), "view-header"));
        files.Add(new($"soc/{key}_views.sv", SocViewRtl.Emit(key, routes), "view-rtl"));
        Network?.Emit(key, routes, instances, files);
    }

    internal void AppendHtml(StringBuilder html, SocLayout layout, List<SocComposedInstance> instances)
    {
        html.Append("<h2>Master address views</h2><table><tr><th>Master</th><th>Space</th><th>Alias</th><th>Logical</th><th>Target</th><th>Physical</th><th>Bytes</th></tr>");
        foreach (var r in Resolve(layout, instances))
            html.Append($"<tr><td>{r.Master} ({r.Id})</td><td>{r.Space}</td><td>{r.Alias}</td><td>0x{r.Address:X}</td><td>{r.Target}</td><td>0x{r.Physical:X}</td><td>{r.Size}</td></tr>");
        html.Append("</table>");
        if (Network is { } fabric)
        {
            html.Append($"<h2>Network</h2><p>{fabric.Arbitration}, depth {fabric.Depth}, stages {fabric.Stages}, timeout {fabric.Timeout} clocks</p>");
            foreach (var policy in fabric.Restrict)
                html.Append($"<p>{policy.Master}.{policy.Alias} permits {policy.Access} only.</p>");
        }
    }

    internal string Verify(SocLayout layout, List<SocComposedInstance> instances, List<GeneratedFile> files)
    {
        var routes = Resolve(layout, instances);
        var json = files.Single(f => f.Category == "view-json").Content;
        var metadata = JsonSerializer.Deserialize<List<SocViewRoute>>(json, Json);
        if (metadata == null || !routes.SequenceEqual(metadata))
            throw new InvalidDataException("View metadata does not match the physical system.");
        var lines = files.Single(f => f.Category == "view-header").Content.Split('\n', StringSplitOptions.TrimEntries)
            .Where(line => line.StartsWith("#define ", StringComparison.Ordinal)).ToArray();
        if (lines.Length != routes.Count * 4) throw new InvalidDataException("Wrong view header entry count.");
        var macros = lines.ToHashSet(StringComparer.Ordinal);
        foreach (var route in routes)
        {
            var p = route.Prefix(layout.Name);
            if (!macros.Contains($"#define {p}_ID UINT32_C({route.Id})") ||
                !macros.Contains($"#define {p}_BASE UINT64_C(0x{route.Address:X})") ||
                !macros.Contains($"#define {p}_PHYSICAL UINT64_C(0x{route.Physical:X})") ||
                !macros.Contains($"#define {p}_SIZE UINT64_C(0x{route.Size:X})"))
                throw new InvalidDataException($"Incorrect view header entry {p}.");
        }
        return SocViewRtl.Verify(layout.Name.ToLowerInvariant(), this, layout,
            files.Single(f => f.Category == "view-rtl").Content) +
            Network?.Verify(layout.Name.ToLowerInvariant(), routes, instances, files);
    }
}
