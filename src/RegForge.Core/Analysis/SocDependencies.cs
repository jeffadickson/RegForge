using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>
/// Per-build input graph and validated render cache. Always elaborate and audit current
/// inputs. Cache read paths come only from the current graph and the current emitters.
/// </summary>
internal sealed class SocDependencies
{
    private sealed record Output(string Input, string Sha256);
    private sealed record Memo(int Version, string Build, Dictionary<string, Output>? Outputs);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _directory;
    private readonly string? _previous;
    private readonly string _build = typeof(SocDependencies).Assembly.ManifestModule.ModuleVersionId.ToString("N");
    private readonly ConcurrentDictionary<string, string> _inputs = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<(string Owner, string Dependency), byte> _edges = new();
    private readonly ConcurrentDictionary<string, string> _keys = new(StringComparer.Ordinal);
    private readonly Dictionary<RegisterBlock, string> _models = [];
    private readonly Dictionary<string, Output> _old = [];
    private string _aggregate = "";
    private int _hits;
    internal int Hits => _hits;

    internal SocDependencies(string source, string? previous)
    {
        _directory = Path.GetDirectoryName(Path.GetFullPath(source))!;
        _previous = previous;
        if (previous == null) return;
        string index = Path.Combine(previous, "soc", "dependencies.json");
        if (!File.Exists(index)) return;
        try
        {
            var state = JsonSerializer.Deserialize<Memo>(File.ReadAllText(index), Json);
            if (state is { Version: 1, Outputs: not null } && state.Build == _build) _old = state.Outputs;
        }
        catch (JsonException) { /* Malformed metadata means a cold build. */ }
    }

    private string Label(string path) => Path.GetRelativePath(_directory, path).Replace('\\', '/');
    private static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content));
    private static string Hash(string content) => Hash(Encoding.UTF8.GetBytes(content));
    private void Record(string path) => _inputs.GetOrAdd(path, p => Hash(File.ReadAllBytes(p)));

    internal Func<string, SocDefinition> Track(Func<string, SocDefinition> read) => file =>
    {
        if (File.Exists(file)) Record(file); // Public Compose also accepts a virtual root.
        var definition = read(file);
        foreach (var child in definition.Children)
            if (child.File != null)
                _edges.TryAdd((file, Path.GetFullPath(child.File, Path.GetDirectoryName(file)!)), 0);
        return definition;
    };

    internal Func<string, Dictionary<string, ulong>, PipelineResult> Track(
        Func<string, Dictionary<string, ulong>, PipelineResult> compile) => (file, args) =>
    {
        Record(file);
        var result = compile(file, args);
        foreach (var edge in result.Block.ImportEdges)
        {
            Record(edge.Dependency);
            _edges.TryAdd(edge, 0);
        }
        return result;
    };

    // Match an aggregate against effective values, not file timestamps. Even an external
    // callback that changes its output without touching the source changes this key.
    internal void Index(SocManifest manifest, SocLayout layout, IReadOnlyList<SocComposedInstance> leaves)
    {
        foreach (var leaf in leaves)
            if (!_models.ContainsKey(leaf.Block)) _models.Add(leaf.Block, SocModules.ModelHash(leaf.Block));
        _aggregate = Hash(JsonSerializer.SerializeToUtf8Bytes(new
        {
            manifest.Name, manifest.Description, manifest.Version, layout,
            models = leaves.Select(l => _models[l.Block]),
            culture = System.Globalization.CultureInfo.CurrentCulture.Name, Environment.NewLine
        }));
    }

    internal string Model(RegisterBlock block) => _models[block];

    private bool TryRead(string path, string key, out string content)
    {
        content = "";
        _keys[path] = key;
        if (_previous == null || !_old.TryGetValue(path, out var entry) || entry == null || entry.Input != key) return false;
        string full = Path.Combine(_previous, path);
        if (!File.Exists(full)) return false;
        byte[] bytes = File.ReadAllBytes(full);
        if (Hash(bytes) != entry.Sha256) return false;
        content = Encoding.UTF8.GetString(bytes);
        Interlocked.Increment(ref _hits);
        return true;
    }

    internal string Render(string path, Func<string> render, string? input = null) =>
        TryRead(path, input ?? _aggregate, out string content) ? content : render();

    // Slots with new field values can keep an unchanged decoder. Clock and reset compatibility
    // are checked when the wired top is built regardless of this cache hit.
    internal string Fabric(string name, IReadOnlyList<SocComposedInstance> leaves)
    {
        var ranges = leaves.Select(l => new { l.Spec.BaseAddress, l.SizeBytes, l.Block.DataWidth, l.Block.AddrStride });
        string key = Hash(JsonSerializer.SerializeToUtf8Bytes(new { name, ranges }));
        return Render($"soc/{name}_fabric.sv", () => SocFabric.Generate(name, leaves), key);
    }

    internal bool RestoreBindings(string name, List<GeneratedFile> files)
    {
        var batch = new List<GeneratedFile>();
        foreach (var (suffix, kind) in new[] { ("h","c"), ("cs","cs"), ("hpp","cpp"), ("rs","rust"), ("py","python") })
        {
            string path = $"soc/{name}_fields.{suffix}";
            if (!TryRead(path, _aggregate, out var text)) return false;
            batch.Add(new(path, text, "soc-" + kind));
        }
        files.AddRange(batch);
        return true;
    }

    internal void Append(IReadOnlyList<SocComposedInstance> leaves, List<GeneratedFile> files)
    {
        // Never publish an inconsistent snapshot when a parent or leaf changed during the build.
        foreach (var (path, hash) in _inputs)
            if (Hash(File.ReadAllBytes(path)) != hash)
                throw new InvalidDataException($"Source changed during system generation: {path}.");
        var imports = _edges.Keys.ToLookup(e => e.Owner, e => Label(e.Dependency));
        var inputs = _inputs.Select(pair => new
        {
            path = Label(pair.Key), sha256 = pair.Value, imports = imports[pair.Key].Order(StringComparer.Ordinal)
        }).OrderBy(x => x.path, StringComparer.Ordinal);
        var slots = leaves.Select(l => new { slot = l.Spec.InstanceName, source = Label(l.Spec.SpecPath), model = Model(l.Block) });
        var outputs = files.ToDictionary(f => f.RelativePath,
            f => new Output(_keys.GetValueOrDefault(f.RelativePath, _aggregate), Hash(f.Content)));
        string json = JsonSerializer.Serialize(new { version = 1, build = _build, inputs, slots, outputs }, Json);
        files.Add(new("soc/dependencies.json", json, "dependencies"));
        Diagnostics.RegForgeLog.Info("soc", $"Checked project dependencies", ("inputFiles", _inputs.Count),
            ("renderCacheHits", _hits));
    }
}
