using System.Text.Json;

namespace RegForge.Core.Analysis;

/// <summary>Classify changes to byte-addressed ABI locks without rerunning either input script.</summary>
public static class SystemDiff
{
    /// <summary>A stable instance path and reasons for an addition or an incompatible change.</summary>
    public sealed record Change(string Path, bool Breaking, string[] Reasons);

    /// <summary>Read version 1 locks, rejecting ambiguous paths and invalid windows.</summary>
    public static SocLayout Read(string text)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (root.GetProperty("version").GetInt32() != 1 ||
            root.Deserialize<SocLayout>(JsonSerializerOptions.Web) is not { Name.Length: > 0, Windows.Count: > 0 } layout)
            throw new InvalidDataException("Expected a nonempty version 1 SoC lock.");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in layout.Windows)
            if (w == null || string.IsNullOrWhiteSpace(w.Path) || !paths.Add(w.Path) ||
                w.Kind is not ("leaf" or "system" or "reserved") || w.Size == 0 ||
                w.Alignment == 0 || (w.Alignment & (w.Alignment - 1)) != 0 || w.Base % w.Alignment != 0 ||
                w.Base > ulong.MaxValue - (w.Size - 1))
                throw new InvalidDataException("Invalid or ambiguous SoC lock window.");
        foreach (var window in layout.Windows)
        {
            int split = window.Path.LastIndexOf('.');
            if (split > 0 && !paths.Contains(window.Path[..split])) throw new InvalidDataException("Missing parent in SoC lock.");
        }
        return layout;
    }

    /// <summary>Compare by path. A reservation is a contract and consuming it requires review.</summary>
    public static IReadOnlyList<Change> Compare(SocLayout before, SocLayout after)
    {
        var left = before.Windows.ToDictionary(w => w.Path, StringComparer.Ordinal);
        var right = after.Windows.ToDictionary(w => w.Path, StringComparer.Ordinal);
        var changes = new List<Change>();
        if (before.Name != after.Name) changes.Add(new(before.Name, true, [$"renamed to {after.Name}"]));
        if (JsonSerializer.Serialize(before.Views) != JsonSerializer.Serialize(after.Views))
            changes.Add(new(before.Name, true, ["master address views"]));
        foreach (var path in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
        {
            if (!left.TryGetValue(path, out var a)) { changes.Add(new(path, false, ["added"])); continue; }
            if (!right.TryGetValue(path, out var b)) { changes.Add(new(path, true, ["removed"])); continue; }
            List<string> reasons = [];
            if (a.Kind != b.Kind) reasons.Add($"kind {a.Kind} -> {b.Kind}");
            if (a.Base != b.Base) reasons.Add($"base 0x{a.Base:X} -> 0x{b.Base:X}");
            if (a.Size != b.Size) reasons.Add($"size {a.Size} -> {b.Size} bytes");
            if (a.Parameters != b.Parameters) reasons.Add("parameters");
            if (a.Schema != b.Schema) reasons.Add($"schema {a.Schema:X8} -> {b.Schema:X8}");
            if (a.Count != b.Count || a.Stride != b.Stride) reasons.Add("array shape");
            if (a.PackagePin != b.PackagePin) reasons.Add("package version or contents");
            if (a.BusDomain != b.BusDomain) reasons.Add("bus domain");
            if (reasons.Count != 0) changes.Add(new(path, true, reasons.ToArray()));
        }
        return changes;
    }
}
