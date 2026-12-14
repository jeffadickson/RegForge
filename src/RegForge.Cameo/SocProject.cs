using System.Globalization;
using System.Text.Json;
using Cameo;
using Cameo.Runtime;
using Cameo.Runtime.Interop;
using Cameo.Runtime.Vm;
using RegForge.Core;
using RegForge.Core.Analysis;
using RegForge.Core.Dsl;
using RegForge.Core.Model;

namespace RegForge.Cameo;

/// <summary>Typed system entry point. Relative paths are resolved by the planner after script evaluation.</summary>
public static class SocProject
{
    /// <summary>Build an audited system and optionally require the exact reviewed layout.</summary>
    public static SocComposeResult Build(string source, int jobs = 4, string? locked = null,
        string? previous = null, SocLayout? baseline = null, string? packages = null)
    {
        var catalog = SocPackages.Load(packages);
        var result = SocPlanner.Compose(source, catalog == null ? Read : catalog.Read, (file, parameters) =>
            CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: parameters), jobs, locked, previous, baseline);
        catalog?.Verify();
        return result;
    }

    /// <summary>Load a single system declaration without evaluating any referenced peripheral.</summary>
    public static SocDefinition Read(string path)
    {
        string text = File.ReadAllText(path);
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".json":
                using (var doc = JsonDocument.Parse(text))
                {
                    var root = doc.RootElement;
                    static ulong Number(JsonElement value)
                    {
                        string raw = value.ToString().Replace("_", "");
                        return raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                            ? ulong.Parse(raw[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                            : ulong.Parse(raw, NumberStyles.None, CultureInfo.InvariantCulture);
                    }
                    var result = new SocDefinition(root.GetProperty("name").GetString()!,
                        root.TryGetProperty("origin", out var origin) ? Number(origin) : 0, []);
                    if (root.TryGetProperty("parameters", out var declarations))
                    {
                        foreach (var p in declarations.EnumerateObject())
                        {
                            var parameter = p.Value.ValueKind == JsonValueKind.Object
                                ? new SocParameter(p.Value.GetProperty("width").GetInt32(), Number(p.Value.GetProperty("default")))
                                : new SocParameter(64, Number(p.Value));
                            result.Parameters.Add(p.Name, parameter);
                        }
                    }
                    foreach (var child in root.GetProperty("peripherals").EnumerateArray())
                    {
                        var settings = new Dictionary<string, string>();
                        ulong? ReadSetting(string key, string setting)
                        {
                            if (!child.TryGetProperty(key, out var value)) return null;
                            if (value.ValueKind == JsonValueKind.String && value.GetString() is string textValue)
                            {
                                if (setting == "address" && textValue == "auto") return null;
                                if (textValue.StartsWith('$'))
                                {
                                    settings.Add(setting, textValue[1..]);
                                    return null;
                                }
                            }
                            return Number(value);
                        }
                        var item = new SocChild(child.GetProperty("instance").GetString()!, child.GetProperty("spec").GetString(),
                            ReadSetting("base_address", "address"), ReadSetting("size_bytes", "size"),
                            ReadSetting("alignment", "alignment") ?? 1)
                        {
                            Count = ReadSetting("count", "count"),
                            Stride = ReadSetting("stride", "stride"),
                            BusDomain = child.TryGetProperty("bus_domain", out var domain) ? domain.GetString() : null
                        };
                        foreach (var setting in settings) item.SettingSources.Add(setting.Key, setting.Value);
                        if (child.TryGetProperty("parameters", out var parameters))
                            foreach (var p in parameters.EnumerateObject())
                            {
                                if (p.Value.ValueKind == JsonValueKind.String && p.Value.GetString() is string key && key.StartsWith('$'))
                                    item.ParameterSources.Add(p.Name, key[1..]);
                                else item.Parameters.Add(p.Name, Number(p.Value));
                            }
                        result.Children.Add(item);
                    }
                    return result;
                }
            case ".cameo":
                using (var engine = CameoEngine.CreateHermetic(maxSteps: 2_000_000, typeCheck: true))
                {
                    var builder = new SocScript();
                    engine.Expose("rf", builder);
                    var run = engine.TryRunString(text, path);
                    return run.Value switch
                    {
                        RunCompleted => builder.Definition,
                        CompileFailed errors => throw new InvalidDataException(string.Join(" ", errors.Diagnostics)),
                        RuntimeFailed error => throw new InvalidDataException(error.Message),
                        _ => throw new InvalidDataException($"System script did not finish: {path}.")
                    };
                }
            case ".rfg": return Parse(text, path);
            default: throw new InvalidDataException($"Unknown system format: {path}.");
        }
    }

    private static SocDefinition Parse(string text, string path)
    {
        var diagnostics = new List<Diagnostic>();
        var tokens = new CameoRegLexer(text, path).Tokenize(diagnostics).Where(t => t.Kind != TokenKind.DocComment).ToArray();
        if (diagnostics.Count != 0) throw new InvalidDataException(string.Join(" ", diagnostics));
        int pos = 0;
        Token Take(TokenKind kind)
        {
            var t = tokens[pos];
            if (t.Kind != kind) throw new InvalidDataException($"{t.Span}: expected {kind}, found '{t.Text}'.");
            pos++;
            return t;
        }
        bool Match(TokenKind kind)
        {
            if (tokens[pos].Kind != kind) return false;
            pos++;
            return true;
        }
        string Id() => Take(TokenKind.Ident).Text;
        ulong Bytes()
        {
            var t = Take(TokenKind.Number);
            if (t.Unit is not (UnitKind.None or UnitKind.Bytes) || t.Text.Contains('.') ||
                (t.Unit == UnitKind.Bytes && t.FloatValue >= 18446744073709551616d))
                throw new InvalidDataException($"Expected an integral byte value at {t.Span}.");
            return t.IntValue;
        }
        if (Id() != "soc") throw new InvalidDataException("Expected soc NAME.");
        string name = Id();
        Take(TokenKind.LBrace);
        ulong? origin = null;
        var imports = new Dictionary<string, string>(StringComparer.Ordinal);
        var children = new List<SocChild>();
        var declarations = new Dictionary<string, SocParameter>(StringComparer.OrdinalIgnoreCase);
        while (!Match(TokenKind.RBrace))
        {
            switch (Id())
            {
                case "origin" when origin == null:
                    Take(TokenKind.Equals);
                    origin = Bytes();
                    break;
                case "param":
                    string input = Id();
                    int width = 64;
                    if (Match(TokenKind.Colon))
                    {
                        string typeName = Id();
                        if (!typeName.StartsWith('u') || !int.TryParse(typeName.AsSpan(1), NumberStyles.None,
                            CultureInfo.InvariantCulture, out width) || width is < 1 or > 64)
                            throw new InvalidDataException($"Invalid parameter type {typeName}.");
                    }
                    Take(TokenKind.Equals);
                    if (!declarations.TryAdd(input, new(width, Bytes())))
                        throw new InvalidDataException($"Duplicate subsystem parameter {input}.");
                    break;
                case "import":
                    string file = Take(TokenKind.String).Text;
                    string alias = file.StartsWith("pkg:", StringComparison.Ordinal) ? file[4..] : Path.GetFileNameWithoutExtension(file);
                    if (alias.EndsWith(".soc", StringComparison.Ordinal)) alias = Path.GetFileNameWithoutExtension(alias);
                    if (tokens[pos].Kind == TokenKind.Ident && tokens[pos].Text == "as") { pos++; alias = Id(); }
                    imports.Add(alias, file);
                    break;
                case "reserved":
                    string hole = Id();
                    Take(TokenKind.LParen);
                    ulong start = Bytes();
                    Take(TokenKind.Comma);
                    children.Add(new(hole, null, start, Bytes(), 1));
                    Take(TokenKind.RParen);
                    break;
                case "instance":
                    string instance = Id();
                    Take(TokenKind.Colon);
                    string type = Id();
                    if (!imports.TryGetValue(type, out string? spec)) throw new InvalidDataException($"Unknown import {type}.");
                    Take(TokenKind.LBrace);
                    ulong? address = null, size = null, count = null, stride = null;
                    string? busDomain = null;
                    var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var settings = new Dictionary<string, string>();
                    ulong alignment = 1;
                    var seen = new HashSet<string>();
                    var parameters = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
                    while (!Match(TokenKind.RBrace))
                    {
                        string key = Id();
                        if (key == "param")
                        {
                            string param = Id();
                            Take(TokenKind.Equals);
                            if (parameters.ContainsKey(param) || sources.ContainsKey(param))
                                throw new InvalidDataException($"Duplicate override {param}.");
                            if (tokens[pos].Kind == TokenKind.Ident) sources.Add(param, Id());
                            else parameters.Add(param, Bytes());
                        }
                        else
                        {
                            if (!seen.Add(key)) throw new InvalidDataException($"Duplicate {key}.");
                            Take(TokenKind.Equals);
                            switch (key)
                            {
                                case "address" when tokens[pos].Kind == TokenKind.Ident && tokens[pos].Text == "auto": pos++; break;
                                case "bus_domain": busDomain = Id(); break;
                                case "address" or "size" or "alignment" or "count" or "stride" when tokens[pos].Kind == TokenKind.Ident:
                                    settings.Add(key, Id());
                                    break;
                                case "address": address = Bytes(); break;
                                case "count": count = Bytes(); break;
                                case "stride": stride = Bytes(); break;
                                case "size": size = Bytes(); break;
                                case "alignment": alignment = Bytes(); break;
                                default: throw new InvalidDataException($"Unknown instance setting {key}.");
                            }
                        }
                        Match(TokenKind.Semi);
                    }
                    var child = new SocChild(instance, spec, address, size, alignment)
                        { Count = count, Stride = stride, BusDomain = busDomain };
                    foreach (var p in sources) child.ParameterSources.Add(p.Key, p.Value);
                    foreach (var setting in settings) child.SettingSources.Add(setting.Key, setting.Value);
                    foreach (var p in parameters) child.Parameters.Add(p.Key, p.Value);
                    children.Add(child);
                    break;
                default: throw new InvalidDataException($"Invalid SoC declaration in {path}.");
            }
            Match(TokenKind.Semi);
        }
        Match(TokenKind.Semi);
        Take(TokenKind.Eof);
        var definition = new SocDefinition(name, origin ?? 0, children);
        foreach (var p in declarations) definition.Parameters.Add(p.Key, p.Value);
        return definition;
    }
}

/// <summary>Hermetic Cameo system builder. All addresses, sizes and alignments are bytes.</summary>
public sealed class SocScript
{
    private SocDefinition? _definition;
    internal SocDefinition Definition => _definition ?? throw new InvalidDataException("Call rf.soc first.");

    /// <summary>Declare one system with a local origin.</summary>
    [Expose("soc")]
    public void Begin(string name, long origin)
    {
        if (_definition != null) throw new InvalidDataException("Duplicate system declaration.");
        _definition = new(name, checked((ulong)origin), []);
    }

    /// <summary>Add a child. Use -1 for automatic address or inferred size.</summary>
    [Expose("instance")]
    public void Instance(string name, string spec, long address, long size, long alignment) =>
        Definition.Children.Add(new(name, spec, address == -1 ? null : checked((ulong)address),
            size == -1 ? null : checked((ulong)size), checked((ulong)alignment)));

    /// <summary>Declare an unsigned subsystem input with a width of 1 to 64 bits.</summary>
    [Expose("soc_param")]
    public void Declare(string name, long width, long value) =>
        Definition.Parameters.Add(name, new(checked((int)width), checked((ulong)value)));

    /// <summary>Allocate an array with identical elements and a fixed stride in bytes.</summary>
    [Expose("instance_array")]
    public void Array(string name, string spec, long address, long size, long alignment, long count, long stride) =>
        Definition.Children.Add(new(name, spec, address == -1 ? null : checked((ulong)address),
            size == -1 ? null : checked((ulong)size), checked((ulong)alignment))
            { Count = checked((ulong)count), Stride = checked((ulong)stride) });

    /// <summary>Override a child parameter with a declared value from this scope.</summary>
    [Expose("instance_param_from")]
    public void Forward(string name, string key, string source) =>
        Definition.Children.Single(c => c.Name == name).ParameterSources.Add(key, source);

    /// <summary>Bind count, stride, size, alignment or address to a declared local input.</summary>
    [Expose("instance_setting_from")]
    public void Setting(string name, string key, string source) =>
        Definition.Children.Single(c => c.Name == name).SettingSources.Add(key, source);

    /// <summary>Select the bus clock domain of a peripheral before generating the fabric.</summary>
    [Expose("instance_domain")]
    public void Domain(string name, string domain)
    {
        var child = Definition.Children.Single(c => c.Name == name);
        if (child.BusDomain != null) throw new InvalidDataException($"Duplicate domain at {name}.");
        child.BusDomain = domain;
    }

    /// <summary>Override a named child parameter after declaring the instance.</summary>
    [Expose("instance_param")]
    public void Parameter(string name, string key, long value) =>
        Definition.Children.Single(c => c.Name == name).Parameters.Add(key, checked((ulong)value));

    /// <summary>Exclude an interval from the local address space.</summary>
    [Expose("reserve")]
    public void Reserve(string name, long address, long size) =>
        Definition.Children.Add(new(name, null, checked((ulong)address), checked((ulong)size), 1));
}
