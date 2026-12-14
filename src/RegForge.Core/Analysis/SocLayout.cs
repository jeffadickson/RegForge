using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Relative byte placement and optional parameters owned by a parent system. A null file reserves space.</summary>
public sealed record SocChild(string Name, string? File, ulong? Address, ulong? Size, ulong Alignment)
{
    /// <summary>Unsigned leaf parameter overrides, canonicalized for reuse across instances.</summary>
    public SortedDictionary<string, ulong> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>One system declaration, with a byte origin relative to its enclosing window.</summary>
public sealed record SocDefinition(string Name, ulong Origin, List<SocChild> Children);

/// <summary>Physical window and its original constraints. Paths use dots to separate hierarchy levels.</summary>
public sealed record SocWindow(string Path, string Kind, ulong Base, ulong Size, ulong Alignment,
    ulong Origin, ulong? Requested, string Parameters, uint Schema);

/// <summary>Source-independent review record. Canonical ordering makes worker scheduling irrelevant.</summary>
public sealed record SocLayout(string Name, List<SocWindow> Windows)
{
    /// <summary>Portable address and register ABI lock without checkout paths or timestamps.</summary>
    public string Serialize() => JsonSerializer.Serialize(new { version = 1, Name, Windows },
        new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });

    /// <summary>Reconstruct sibling sets and check every parent boundary independently of allocation.</summary>
    public string Audit(IReadOnlyList<SocComposedInstance> instances)
    {
        var byPath = Windows.ToDictionary(w => w.Path, StringComparer.OrdinalIgnoreCase);
        var leaves = instances.ToDictionary(i => i.Spec.InstanceName);
        foreach (var siblings in Windows.GroupBy(w => w.Path.Contains('.') ? w.Path[..w.Path.LastIndexOf('.')] : ""))
        {
            var parent = siblings.Key == "" ? null : byPath[siblings.Key];
            if (parent != null && parent.Kind != "system") throw new InvalidDataException("Invalid parent.");
            UInt128 start = parent?.Base ?? 0;
            UInt128 end = parent == null ? (UInt128)ulong.MaxValue + 1 : start + parent.Size;
            UInt128 cursor = start;
            foreach (var w in siblings.OrderBy(w => w.Base))
            {
                if (w.Size == 0 || w.Alignment == 0 || (w.Alignment & (w.Alignment - 1)) != 0 ||
                    w.Base % w.Alignment != 0 || w.Base < cursor || w.Base < start + w.Origin ||
                    (w.Requested.HasValue && w.Base != start + w.Origin + w.Requested.Value) ||
                    (UInt128)w.Base + w.Size > end)
                    throw new InvalidDataException($"Invalid placement at {w.Path}.");
                cursor = (UInt128)w.Base + w.Size;
                if (w.Kind == "reserved") continue;
                if (w.Kind == "system")
                {
                    if (!Windows.Any(c => c.Path.StartsWith(w.Path + ".", StringComparison.Ordinal)))
                        throw new InvalidDataException($"Empty system {w.Path}.");
                    continue;
                }
                if (w.Kind != "leaf" || !leaves.Remove(Symbol(w.Path), out var leaf) ||
                    leaf.Spec.BaseAddress != w.Base || leaf.SizeBytes != w.Size || leaf.Block.SchemaHash != w.Schema)
                    throw new InvalidDataException($"Missing or changed peripheral {w.Path}.");
                foreach (var r in leaf.Block.Registers)
                {
                    int words = r.Kind == RegisterKind.MemWindow ? r.MemDepth : 1;
                    if (words < 1 || (UInt128)r.Offset + (UInt128)words * leaf.Block.AddrStride > w.Size)
                        throw new InvalidDataException($"Register outside {w.Path}: {r.Name}.");
                }
            }
        }
        if (leaves.Count != 0 || instances.Count == 0) throw new InvalidDataException("Incomplete system.");
        return $"{Windows.Count} windows, {instances.Count} leaves, aligned and contained";
    }

    internal static string Symbol(string path) => path.Replace(".", "__", StringComparison.Ordinal);
}

/// <summary>Resolve each distinct module variant once. Only independent leaf compiles run in parallel.</summary>
public static class SocPlanner
{
    private sealed record Variant(string File, string Params);
    private sealed class Node(SocChild input, string path, Variant? variant)
    {
        internal readonly SocChild Input = input;
        internal readonly string Path = path;
        internal readonly Variant? Variant = variant;
        internal List<Node> Children = [];
        internal ulong Size, Alignment, Start, Origin;
        internal RegisterBlock? Block;
    }

    /// <summary>Compose a recursive project. Callbacks must use fresh compiler state per leaf.</summary>
    public static SocComposeResult Compose(string source, Func<string, SocDefinition> read,
        Func<string, Dictionary<string, ulong>, PipelineResult> compile, int jobs = 4, string? locked = null,
        string? previous = null)
    {
        var (layout, instances) = Plan(source, read, compile, jobs, locked);
        return SocComposer.Render(new(layout.Name, "1.0.0", "", instances.Select(i => i.Spec).ToList()),
            instances, [], layout, previous, jobs);
    }

    /// <summary>Validate and place a hierarchy without generating or publishing artifacts.</summary>
    public static (SocLayout Layout, List<SocComposedInstance> Instances) Plan(string source, Func<string, SocDefinition> read,
        Func<string, Dictionary<string, ulong>, PipelineResult> compile, int jobs = 4, string? locked = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(jobs, 1);
        var active = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        var variants = new Dictionary<Variant, SocChild>();
        int nodes = 0;
        string root = Path.GetFullPath(source);
        var top = read(root);
        ValidateId(top.Name);
        List<Node> Expand(string file, SocDefinition def, string prefix)
        {
            if (!active.Add(file) || active.Count > 64) throw new InvalidDataException($"Cycle or excessive depth at {file}.");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var children = new List<Node>();
            foreach (var c in def.Children)
            {
                ValidateId(c.Name);
                if (++nodes > 65536 || !names.Add(c.Name) || c.Size == 0 || c.Alignment == 0 ||
                    (c.Alignment & (c.Alignment - 1)) != 0)
                    throw new InvalidDataException($"Duplicate or invalid window {prefix}{c.Name}.");
                string path = prefix + c.Name;
                string? target = c.File == null ? null : Path.GetFullPath(c.File, Path.GetDirectoryName(file)!);
                bool nested = target != null && (target.EndsWith(".soc.rfg", StringComparison.OrdinalIgnoreCase) ||
                    target.EndsWith(".soc.cameo", StringComparison.OrdinalIgnoreCase) ||
                    target.EndsWith(".soc.json", StringComparison.OrdinalIgnoreCase));
                if (target != null && !File.Exists(target)) throw new FileNotFoundException($"Missing module {target}.");
                if ((nested || target == null) && c.Parameters.Count != 0)
                    throw new InvalidDataException($"Only leaf overrides are supported at {path}.");
                var key = target == null || nested ? null : new Variant(target, JsonSerializer.Serialize(c.Parameters));
                var node = new Node(c, path, key) { Origin = def.Origin };
                if (nested) node.Children = Expand(target!, read(target!), path + ".");
                else if (key != null) variants.TryAdd(key, c);
                else if (c.Address == null || c.Size == null) throw new InvalidDataException($"Unbounded reservation {path}.");
                children.Add(node);
            }
            active.Remove(file);
            if (children.Count == 0) throw new InvalidDataException($"Empty system {file}.");
            return children;
        }

        var roots = Expand(root, top, "");
        var leaves = variants.ToArray();
        var compiled = new PipelineResult[leaves.Length];
        Parallel.For(0, leaves.Length, new ParallelOptions { MaxDegreeOfParallelism = jobs }, i =>
        {
            var child = leaves[i];
            compiled[i] = compile(child.Key.File, new(child.Value.Parameters, StringComparer.OrdinalIgnoreCase));
        });
        var blocks = new Dictionary<Variant, RegisterBlock>();
        for (int i = 0; i < leaves.Length; i++)
        {
            var result = compiled[i];
            if (result.HasErrors || result.Audit?.Passed != true)
                throw new InvalidDataException($"{leaves[i].Key.File}: {string.Join(" ", result.Diagnostics)}");
            blocks.Add(leaves[i].Key, result.Block);
        }

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        ulong Place(List<Node> children)
        {
            foreach (var n in children)
            {
                n.Alignment = n.Input.Alignment;
                if (n.Variant != null)
                {
                    n.Block = blocks[n.Variant];
                    if (n.Block.AddrWidth is < 1 or > 63) throw new InvalidDataException($"Invalid address width at {n.Path}.");
                    n.Size = n.Input.Size ?? (1UL << n.Block.AddrWidth);
                    if (n.Size > (1UL << n.Block.AddrWidth)) throw new InvalidDataException($"Window aliases local addresses at {n.Path}.");
                    n.Alignment = Math.Max(n.Alignment, n.Block.AddrStride);
                }
                else if (n.Children.Count > 0)
                {
                    ulong span = Place(n.Children);
                    n.Size = n.Input.Size ?? span;
                    if (span > n.Size) throw new InvalidDataException($"Subsystem exceeds {n.Path}.");
                    n.Alignment = Math.Max(n.Alignment, n.Children.Max(x => x.Alignment));
                }
                else n.Size = n.Input.Size!.Value;
            }
            return Allocate(children, deadline.Token);
        }
        Place(roots);
        var windows = new List<SocWindow>();
        var instances = new List<SocComposedInstance>();
        void Flatten(List<Node> children, ulong parent)
        {
            foreach (var n in children.OrderBy(n => n.Start))
            {
                ulong address = checked(parent + n.Start);
                windows.Add(new(n.Path, n.Block != null ? "leaf" : n.Children.Count > 0 ? "system" : "reserved",
                    address, n.Size, n.Alignment, n.Origin, n.Input.Address, n.Variant?.Params ?? "", n.Block?.SchemaHash ?? 0));
                if (n.Block != null)
                    instances.Add(new(new(SocLayout.Symbol(n.Path), n.Variant!.File, address, n.Size), n.Block, n.Size));
                else Flatten(n.Children, address);
            }
        }
        Flatten(roots, 0);
        var layout = new SocLayout(top.Name, windows);
        if (locked != null && locked.Trim().ReplaceLineEndings() != layout.Serialize().ReplaceLineEndings())
            throw new InvalidDataException("Reviewed SoC address map or leaf ABI changed.");
        layout.Audit(instances);
        return (layout, instances);
    }

    private static void ValidateId(string name)
    {
        if (!Regex.IsMatch(name, @"\A[A-Za-z][A-Za-z0-9_]*\z") || name.Contains("__") || name.EndsWith('_'))
            throw new InvalidDataException($"Invalid system identifier {name}.");
    }

    // Any feasible order can slide left up to its first legal aligned gap without
    // increasing its end. Enumerate orders, skipping equivalent shapes and dominated prefixes.
    private static ulong Allocate(List<Node> children, CancellationToken token)
    {
        var fixedNodes = children.Where(n => n.Input.Address.HasValue).OrderBy(n => n.Input.Address).ToArray();
        var autos = children.Where(n => !n.Input.Address.HasValue).OrderByDescending(n => n.Alignment)
            .ThenByDescending(n => n.Size).ThenBy(n => n.Path, StringComparer.Ordinal).ToArray();
        UInt128 origin = children[0].Origin, fixedEnd = origin, total = origin;
        foreach (var n in children)
        {
            if ((n.Alignment & (n.Alignment - 1)) != 0) throw new InvalidDataException("Stride must be a power of two.");
            total += n.Size;
        }
        foreach (var n in fixedNodes)
        {
            n.Start = checked(n.Origin + n.Input.Address!.Value);
            if (n.Start < fixedEnd || n.Start % n.Alignment != 0) throw new InvalidDataException($"Overlapping or misaligned {n.Path}.");
            fixedEnd = (UInt128)n.Start + n.Size;
        }
        UInt128 floor = UInt128.Max(total, fixedEnd), best = UInt128.MaxValue;
        var chosen = new bool[autos.Length];
        var positions = new ulong[autos.Length];
        void Search(int depth, UInt128 cursor)
        {
            if (token.IsCancellationRequested || !System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
                throw new InvalidDataException("Address search unresolved.");
            if (best == floor || cursor >= best || cursor > ulong.MaxValue) return;
            if (depth == autos.Length)
            {
                best = UInt128.Max(cursor, fixedEnd);
                for (int i = 0; i < autos.Length; i++) positions[i] = autos[i].Start;
                return;
            }
            var shapes = new HashSet<(ulong, ulong)>();
            for (int i = 0; i < autos.Length && best != floor; i++)
            {
                var n = autos[i];
                if (chosen[i] || !shapes.Add((n.Size, n.Alignment))) continue;
                UInt128 Align(UInt128 x) => (x + n.Alignment - 1) / n.Alignment * n.Alignment;
                var at = Align(cursor);
                foreach (var pin in fixedNodes)
                {
                    if (at + n.Size <= pin.Start) break;
                    var end = (UInt128)pin.Start + pin.Size;
                    if (at < end) at = Align(end);
                }
                if (at > ulong.MaxValue) continue;
                n.Start = (ulong)at;
                chosen[i] = true;
                Search(depth + 1, at + n.Size);
                chosen[i] = false;
            }
        }
        Search(0, origin);
        if (best > ulong.MaxValue) throw new InvalidDataException("System extent exceeds 64-bit byte addressing.");
        for (int i = 0; i < autos.Length; i++) autos[i].Start = positions[i];
        return (ulong)best;
    }
}
