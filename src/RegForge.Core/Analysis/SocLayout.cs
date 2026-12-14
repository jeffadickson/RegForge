using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Relative byte placement and optional parameters owned by a parent system. A null file reserves space.</summary>
public sealed record SocChild(string Name, string? File, ulong? Address, ulong? Size, ulong Alignment)
{
    /// <summary>Unsigned child overrides, canonicalized for reuse across instances.</summary>
    public SortedDictionary<string, ulong> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Map child parameter names to parameters in this instance's parent.</summary>
    public Dictionary<string, string> ParameterSources { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Resolve placement settings from parameters in the instance's parent.</summary>
    public Dictionary<string, string> SettingSources { get; } = new(StringComparer.Ordinal);

    /// <summary>Array element count. A scalar has neither count nor stride.</summary>
    public ulong? Count { get; set; }

    /// <summary>Byte allocation per array element, including trailing padding.</summary>
    public ulong? Stride { get; set; }

    /// <summary>Optional leaf bus clock domain for a generated crossing bridge.</summary>
    public string? BusDomain { get; set; }

    /// <summary>Exact offline package identity and content digest after resolving an import.</summary>
    public string? PackagePin { get; init; }
}

/// <summary>Named unsigned subsystem input. Width bounds every instance override.</summary>
public sealed record SocParameter(int Width, ulong Default);

/// <summary>One system declaration, with a byte origin relative to its enclosing window.</summary>
public sealed record SocDefinition(string Name, ulong Origin, List<SocChild> Children)
{
    /// <summary>Optional master address spaces bound to the root physical system.</summary>
    public SocAddressViews? Views { get; init; }

    /// <summary>Only explicitly declared parameters are visible inside this scope.</summary>
    public Dictionary<string, SocParameter> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Physical window and its original constraints. Paths use dots to separate hierarchy levels.</summary>
public sealed record SocWindow(string Path, string Kind, ulong Base, ulong Size, ulong Alignment,
    ulong Origin, ulong? Requested, string Parameters, uint Schema)
{
    /// <summary>Element count on the enclosing array window.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ulong? Count { get; init; }

    /// <summary>Bytes per element including padding.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ulong? Stride { get; init; }

    /// <summary>Distinct bus clock domain on a leaf, if requested.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BusDomain { get; init; }

    /// <summary>Portable package pin at this window, absent for local source files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PackagePin { get; init; }
}

/// <summary>Source-independent review record. Canonical ordering makes worker scheduling irrelevant.</summary>
public sealed record SocLayout(string Name, List<SocWindow> Windows)
{
    /// <summary>Optional master address spaces bound to the root physical system.</summary>
    public SocAddressViews? Views { get; init; }

    /// <summary>Portable address and register ABI lock without checkout paths or timestamps.</summary>
    public string Serialize() => JsonSerializer.Serialize<object>(Views == null ? new { version = 1, Name, Windows } : new { version = 1, Name, Windows, Views },
        new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });

    /// <summary>Reconstruct sibling sets and check every parent boundary independently of allocation.</summary>
    public string Audit(IReadOnlyList<SocComposedInstance> instances)
    {
        var byPath = Windows.ToDictionary(w => w.Path, StringComparer.OrdinalIgnoreCase);
        var leaves = instances.ToDictionary(i => i.Spec.InstanceName);
        foreach (var w in Windows)
        {
            if (w.BusDomain != null && w.Kind != "leaf")
                throw new InvalidDataException($"Unexpected bus domain at {w.Path}.");
            if (w.Count == null && w.Stride == null) continue;
            if (w.Kind != "system" || w.Count is not ulong count || count == 0 || count > 65536 ||
                w.Stride is not ulong stride || stride == 0 || (UInt128)count * stride != w.Size)
                throw new InvalidDataException($"Invalid array dimensions at {w.Path}.");
            for (ulong i = 0; i < count; i++)
                if (!byPath.TryGetValue($"{w.Path}.I{i}", out var child) || child.Kind == "reserved" ||
                    child.Base != (UInt128)w.Base + (UInt128)stride * i || child.Size > stride || child.Requested != i * stride)
                    throw new InvalidDataException($"Invalid element {w.Path}.I{i}.");
        }
        foreach (var siblings in Windows.GroupBy(w => w.Path.Contains('.') ? w.Path[..w.Path.LastIndexOf('.')] : ""))
        {
            var parent = siblings.Key == "" ? null : byPath[siblings.Key];
            if (parent != null && parent.Kind != "system") throw new InvalidDataException("Invalid parent.");
            if (parent?.Count is ulong count && (ulong)siblings.Count() != count)
                throw new InvalidDataException($"Unexpected array member at {parent.Path}.");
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
                    leaf.Spec.BaseAddress != w.Base || leaf.SizeBytes != w.Size || leaf.Block.SchemaHash != w.Schema ||
                    leaf.Spec.BusDomain != w.BusDomain)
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
        Views?.Resolve(this, instances);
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
        internal string EffectiveParameters = variant?.Params ?? "";
    }

    /// <summary>Compose a recursive project. Callbacks must use fresh compiler state per leaf.</summary>
    public static SocComposeResult Compose(string source, Func<string, SocDefinition> read,
        Func<string, Dictionary<string, ulong>, PipelineResult> compile, int jobs = 4, string? locked = null,
        string? previous = null, SocLayout? baseline = null)
    {
        var dependencies = new SocDependencies(source, previous);
        var (layout, instances) = Plan(source, dependencies.Track(read), dependencies.Track(compile), jobs, locked, baseline);
        return SocComposer.Render(new(layout.Name, "1.0.0", "", instances.Select(i => i.Spec).ToList()),
            instances, [], layout, previous, jobs, dependencies: dependencies);
    }

    /// <summary>Validate and place a hierarchy without generating or publishing artifacts.</summary>
    public static (SocLayout Layout, List<SocComposedInstance> Instances) Plan(string source, Func<string, SocDefinition> read,
        Func<string, Dictionary<string, ulong>, PipelineResult> compile, int jobs = 4, string? locked = null, SocLayout? baseline = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(jobs, 1);
        var active = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        var variants = new Dictionary<Variant, SocChild>();
        int nodes = 0;
        string root = Path.GetFullPath(source);
        // Read an imported subsystem once. Every expansion binds its own parameter
        // scope and produces fresh nodes. Do not mutate the shared source declaration.
        var systems = new Dictionary<string, SocDefinition>(active.Comparer);
        SocDefinition Load(string path)
        {
            if (!systems.TryGetValue(path, out var definition)) systems.Add(path, definition = read(path));
            return definition;
        }

        List<Node> Expand(string file, string prefix, Node? owner)
        {
            if (!active.Add(file) || active.Count > 64) throw new InvalidDataException($"Cycle or excessive depth at {file}.");
            var def = Load(file);
            ValidateId(def.Name);
            var scope = Bind(def, owner?.Input.Parameters);
            if (owner != null && scope.Count != 0) owner.EffectiveParameters = JsonSerializer.Serialize(scope);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var children = new List<Node>();
            foreach (var declaration in def.Children)
            {
                var c = Resolve(declaration, scope);
                ValidateId(c.Name);
                if (++nodes > 65536 || !names.Add(c.Name) || c.Size == 0 || c.Alignment == 0 ||
                    (c.Alignment & (c.Alignment - 1)) != 0)
                    throw new InvalidDataException($"Duplicate or invalid window {prefix}{c.Name}.");
                string path = prefix + c.Name;
                if (c.File?.StartsWith("pkg:", StringComparison.Ordinal) == true)
                    throw new InvalidDataException($"Use --packages to resolve {c.File}.");
                string? target = c.File == null ? null : Path.GetFullPath(c.File, Path.GetDirectoryName(file)!);
                bool nested = target != null && (target.EndsWith(".soc.rfg", StringComparison.OrdinalIgnoreCase) ||
                    target.EndsWith(".soc.cameo", StringComparison.OrdinalIgnoreCase) ||
                    target.EndsWith(".soc.json", StringComparison.OrdinalIgnoreCase));
                if (target != null && !File.Exists(target)) throw new FileNotFoundException($"Missing module {target}.");
                if (target == null && (c.Parameters.Count != 0 || c.Count != null || c.Stride != null))
                    throw new InvalidDataException($"Reservations cannot take parameters or dimensions at {path}.");
                if (c.BusDomain != null)
                {
                    ValidateId(c.BusDomain);
                    if (nested || target == null) throw new InvalidDataException($"A bus domain requires a leaf at {path}.");
                }
                var key = target == null || nested ? null : new Variant(target, JsonSerializer.Serialize(c.Parameters));
                Node Element(SocChild input, string elementPath, ulong origin)
                {
                    var node = new Node(input, elementPath, key) { Origin = origin };
                    if (nested) node.Children = Expand(target!, elementPath + ".", node);
                    else if (key != null) variants.TryAdd(key, input);
                    else if (input.Address == null || input.Size == null)
                        throw new InvalidDataException($"Unbounded reservation {elementPath}.");
                    return node;
                }
                if (c.Count == null && c.Stride == null)
                {
                    children.Add(Element(c, path, def.Origin));
                    continue;
                }

                // Allocate the full span as one movable unit. Fixed element offsets
                // prevent ordinary automatic allocations from filling stride padding.
                if (c.Count is not ulong count || c.Stride is not ulong stride || count == 0 ||
                    count > (ulong)(65536 - nodes) || stride == 0 || stride % c.Alignment != 0 ||
                    (UInt128)count * stride > ulong.MaxValue)
                    throw new InvalidDataException($"Invalid count or byte stride at {path}.");
                var group = new SocChild(c.Name, null, c.Address, count * stride, c.Alignment)
                    { Count = count, Stride = stride };
                var array = new Node(group, path, null) { Origin = def.Origin };
                nodes += (int)count;
                for (ulong i = 0; i < count; i++)
                {
                    var item = c with { Name = $"I{i}", Address = i * stride, Count = null, Stride = null };
                    array.Children.Add(Element(item, path + "." + item.Name, 0));
                }
                children.Add(array);
            }
            active.Remove(file);
            if (children.Count == 0) throw new InvalidDataException($"Empty system {file}.");
            return children;
        }

        var roots = Expand(root, "", null);
        var top = systems[root];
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
        if (baseline != null && top.Name != baseline.Name)
            throw new InvalidDataException("Baseline belongs to a different system.");
        var prior = baseline?.Windows.ToDictionary(w => w.Path, StringComparer.Ordinal);
        ulong Place(List<Node> children, ulong? capacity = null)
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
                    ulong span = Place(n.Children, n.Input.Size);
                    n.Size = n.Input.Size ?? span;
                    if (span > n.Size) throw new InvalidDataException($"Subsystem exceeds {n.Path}.");
                    n.Alignment = Math.Max(n.Alignment, n.Children.Max(x => x.Alignment));
                }
                else n.Size = n.Input.Size!.Value;
            }
            return prior == null ? Allocate(children, deadline.Token) :
                Preserve(children, prior, capacity, deadline.Token);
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
                    address, n.Size, n.Alignment, n.Origin, n.Input.Address, n.EffectiveParameters, n.Block?.SchemaHash ?? 0)
                    { Count = n.Input.Count, Stride = n.Input.Stride, BusDomain = n.Input.BusDomain, PackagePin = n.Input.PackagePin });
                if (n.Block != null)
                    instances.Add(new(new SocInstanceSpec(SocLayout.Symbol(n.Path), n.Variant!.File, address, n.Size)
                        { BusDomain = n.Input.BusDomain }, n.Block, n.Size));
                else Flatten(n.Children, address);
            }
        }
        Flatten(roots, 0);
        var layout = new SocLayout(top.Name, windows) { Views = top.Views };
        if (locked != null && locked.Trim().ReplaceLineEndings() != layout.Serialize().ReplaceLineEndings())
            throw new InvalidDataException("Reviewed SoC address map or leaf ABI changed.");
        layout.Audit(instances);
        return (layout, instances);
    }

    private static SortedDictionary<string, ulong> Bind(SocDefinition definition, SortedDictionary<string, ulong>? overrides)
    {
        var scope = new SortedDictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, parameter) in definition.Parameters)
        {
            ValidateId(name);
            ulong value = overrides?.GetValueOrDefault(name, parameter.Default) ?? parameter.Default;
            if (parameter.Width is < 1 or > 64 ||
                (parameter.Width < 64 && (value | parameter.Default) >= (1UL << parameter.Width)))
                throw new InvalidDataException($"Value outside u{parameter.Width} for {definition.Name}.{name}.");
            scope.Add(name, value);
        }
        if (overrides != null)
            foreach (string name in overrides.Keys)
                if (!scope.ContainsKey(name)) throw new InvalidDataException($"Unknown parameter {definition.Name}.{name}.");
        return scope;
    }

    private static SocChild Resolve(SocChild child, SortedDictionary<string, ulong> scope)
    {
        ulong Lookup(string key) => scope.TryGetValue(key, out var value) ? value :
            throw new InvalidDataException($"Unknown parent parameter {key} in {child.Name}.");
        var result = new SocChild(child.Name, child.File, child.Address, child.Size, child.Alignment)
            { Count = child.Count, Stride = child.Stride, BusDomain = child.BusDomain, PackagePin = child.PackagePin };
        foreach (var (name, value) in child.Parameters) result.Parameters.Add(name, value);
        foreach (var (name, key) in child.ParameterSources)
            if (!result.Parameters.TryAdd(name, Lookup(key)))
                throw new InvalidDataException($"Duplicate parameter {child.Name}.{name}.");
        foreach (var (setting, key) in child.SettingSources)
        {
            ulong value = Lookup(key);
            result = setting switch
            {
                "count" => result with { Count = value },
                "stride" => result with { Stride = value },
                "address" => result with { Address = value },
                "size" => result with { Size = value },
                "alignment" => result with { Alignment = value },
                _ => throw new InvalidDataException($"Unknown parameterized setting {setting} in {child.Name}.")
            };
        }
        return result;
    }

    private static void ValidateId(string name)
    {
        if (!Regex.IsMatch(name, @"\A[A-Za-z][A-Za-z0-9_]*\z") || name.Contains("__") || name.EndsWith('_'))
            throw new InvalidDataException($"Invalid system identifier {name}.");
    }

    // For a fixed parent origin, every retained subset defines an ordinary pinned
    // placement problem. Maximize the count of retained sibling offsets, then minimize
    // span. A timeout fails the build instead of returning an unverified optimum.
    private static ulong Preserve(List<Node> children, Dictionary<string, SocWindow> prior, ulong? capacity, CancellationToken token)
    {
        ulong smallest = Allocate(children, token);
        if (capacity.HasValue && smallest > capacity.Value) return smallest;
        var best = children.Select(n => n.Start).ToArray();
        var candidates = new List<(int Index, ulong Offset)>();
        for (int i = 0; i < children.Count; ++i)
        {
            var n = children[i];
            if (n.Input.Address != null || !prior.TryGetValue(n.Path, out var old)) continue;
            int separator = n.Path.LastIndexOf('.');
            ulong parentBase = separator < 0 ? 0 : prior[n.Path[..separator]].Base;
            if (old.Base < parentBase || old.Base - parentBase < n.Origin) continue;
            ulong start = old.Base - parentBase;
            if (start % n.Alignment == 0 && (UInt128)start + n.Size <= (capacity ?? ulong.MaxValue))
                candidates.Add((i, start));
        }
        if (candidates.Count == 0) return smallest;
        int kept = candidates.Count(c => best[c.Index] == c.Offset);
        var trial = children.ToArray();
        var occupied = children.Where(n => n.Input.Address.HasValue).Select(n => (n.Start, n.Size)).ToList();
        void Select(int pos, int pins)
        {
            if (token.IsCancellationRequested || !System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
                throw new InvalidDataException("Stable placement search unresolved.");
            if (pins + candidates.Count - pos < kept || kept == candidates.Count) return;
            if (pos == candidates.Count)
            {
                ulong end = Allocate(trial.ToList(), token);
                if (capacity.HasValue && end > capacity.Value) return;
                int score = candidates.Count(c => trial[c.Index].Start == c.Offset);
                if (score > kept || score == kept && end < smallest)
                {
                    kept = score;
                    smallest = end;
                    for (int i = 0; i < trial.Length; i++) best[i] = trial[i].Start;
                }
                return;
            }
            var (index, at) = candidates[pos];
            var n = children[index];
            if (!occupied.Any(p => (UInt128)p.Start + p.Size > at && (UInt128)at + n.Size > p.Start))
            {
                trial[index] = new Node(n.Input with { Address = at - n.Origin }, n.Path, n.Variant)
                    { Origin = n.Origin, Size = n.Size, Alignment = n.Alignment };
                occupied.Add((at, n.Size));
                Select(pos + 1, pins + 1);
                occupied.RemoveAt(occupied.Count - 1);
                trial[index] = n;
            }
            Select(pos + 1, pins);
        }
        Select(0, 0);
        for (int i = 0; i < children.Count; ++i) children[i].Start = best[i];
        return smallest;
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
