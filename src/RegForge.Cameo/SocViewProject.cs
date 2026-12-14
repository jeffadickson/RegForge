using System.Text.Json;
using System.Text.Json.Serialization;
using Cameo;
using Cameo.Runtime;
using Cameo.Runtime.Interop;
using Cameo.Runtime.Vm;
using RegForge.Core;
using RegForge.Core.Analysis;
using RegForge.Core.Dsl;
using RegForge.Core.Model;

namespace RegForge.Cameo;

/// <summary>Read optional master address views alongside any hierarchical system source.</summary>
public static class SocViewProject
{
    /// <summary>Compile an audited system with a separate address view declaration for the root.</summary>
    public static SocComposeResult Build(string source, string views, int jobs = 4, string? locked = null,
        string? previous = null, SocLayout? baseline = null, string? packages = null)
    {
        var declaration = Read(views);
        var catalog = SocPackages.Load(packages);
        string root = Path.GetFullPath(source);
        SocDefinition ReadDefinition(string file)
        {
            var system = catalog == null ? SocProject.Read(file) : catalog.Read(file);
            return file == root ? system with { Views = declaration } : system;
        }
        var result = SocPlanner.Compose(source, ReadDefinition, (file, parameters) =>
            CameoRegScriptHost.RunFromFile(file, EmitTargets.None, paramOverrides: parameters),
            jobs, locked, previous, baseline);
        catalog?.Verify();
        return result;
    }

    /// <summary>Load declarations without opening referenced hardware. Resolution occurs after address allocation.</summary>
    public static SocAddressViews Read(string path)
    {
        string text = File.ReadAllText(path);
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".json":
                return JsonSerializer.Deserialize<SocAddressViews>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    PropertyNameCaseInsensitive = false,
                    RespectRequiredConstructorParameters = true,
                    RespectNullableAnnotations = true,
                    AllowDuplicateProperties = false,
                    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
                }) ?? throw new InvalidDataException("Expected an address views object.");
            case ".rfg":
                return Parse(text, path);
            case ".cameo":
                using (var engine = CameoEngine.CreateHermetic(maxSteps: 2_000_000, typeCheck: true))
                {
                    var script = new SocViewScript();
                    engine.Expose("rf", script);
                    return engine.TryRunString(text, path).Value switch
                    {
                        RunCompleted => script.Model,
                        CompileFailed errors => throw new InvalidDataException(string.Join(" ", errors.Diagnostics)),
                        RuntimeFailed error => throw new InvalidDataException(error.Message),
                        _ => throw new InvalidDataException($"View script did not finish: {path}.")
                    };
                }
            default: throw new InvalidDataException($"Unknown address view format: {path}.");
        }
    }

    private static SocAddressViews Parse(string text, string path)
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
        ulong Value(bool bytes = true)
        {
            var token = Take(TokenKind.Number);
            if (token.Unit != UnitKind.None && !(bytes && token.Unit == UnitKind.Bytes) ||
                token.Text.Contains('.') || token.Unit == UnitKind.Bytes && token.FloatValue >= 18446744073709551616d)
                throw new InvalidDataException($"Expected a whole unsigned value at {token.Span}.");
            return token.IntValue;
        }

        var views = new SocAddressViews([], []);
        while (!Match(TokenKind.Eof))
        {
            string kind = Id(), name = Id();
            if (kind == "space")
            {
                var space = new SocSpace(name, []);
                Take(TokenKind.LBrace);
                while (!Match(TokenKind.RBrace))
                {
                    if (Id() != "alias") throw new InvalidDataException($"Expected alias in {name}.");
                    string alias = Id();
                    string target = Take(TokenKind.String).Text;
                    Take(TokenKind.LParen);
                    ulong address = Value();
                    ulong offset = Match(TokenKind.Comma) ? Value() : 0;
                    ulong? size = Match(TokenKind.Comma) ? Value() : null;
                    Take(TokenKind.RParen);
                    space.Aliases.Add(new(alias, target, address, offset, size));
                    Match(TokenKind.Semi);
                }
                views.Spaces.Add(space);
            }
            else if (kind == "master")
            {
                Take(TokenKind.LParen);
                uint id = checked((uint)Value(false));
                Take(TokenKind.RParen);
                Take(TokenKind.Colon);
                var master = new SocMaster(name, id, Id(), []);
                Take(TokenKind.LBrace);
                while (!Match(TokenKind.RBrace))
                {
                    if (Id() != "allow") throw new InvalidDataException($"Expected allow in {name}.");
                    master.Allow.Add(Id());
                    Match(TokenKind.Semi);
                }
                views.Masters.Add(master);
            }
            else if (kind == "network")
            {
                if (views.Network != null) throw new InvalidDataException("Duplicate network declaration.");
                Take(TokenKind.LParen);
                int depth = checked((int)Value(false));
                Take(TokenKind.Comma);
                int stages = checked((int)Value(false));
                Take(TokenKind.Comma);
                int timeout = checked((int)Value(false));
                Take(TokenKind.RParen);
                var fabric = new SocNetwork(name, depth, stages, timeout, []);
                Take(TokenKind.LBrace);
                while (!Match(TokenKind.RBrace))
                {
                    string access = Id();
                    fabric.Restrict.Add(new(Id(), Id(), access));
                    Match(TokenKind.Semi);
                }
                views.Network = fabric;
            }
            else throw new InvalidDataException($"Expected space, master or network in {path}.");
            Match(TokenKind.Semi);
        }
        return views;
    }
}

/// <summary>Restricted Cameo declarations for per-master logical views.</summary>
public sealed class SocViewScript
{
    internal SocAddressViews Model { get; } = new([], []);

    /// <summary>Enable the optional network. Timeout zero disables the watchdog.</summary>
    [Expose("view_network")]
    public void Network(string arbitration, int depth, int stages, int timeout)
    {
        if (Model.Network != null) throw new InvalidDataException("Duplicate network declaration.");
        Model.Network = new(arbitration, depth, stages, timeout, []);
    }

    /// <summary>Narrow an already-visible alias to one direction.</summary>
    [Expose("view_restrict")]
    public void Restrict(string master, string alias, string access)
    {
        var network = Model.Network ?? throw new InvalidDataException("Declare the network first.");
        network.Restrict.Add(new(master, alias, access));
    }

    /// <summary>Define a named address space.</summary>
    [Expose("view_space")]
    public void Space(string name) => Model.Spaces.Add(new(name, []));

    /// <summary>Map a logical base to a target and byte offset. Size -1 means through the end of the target.</summary>
    [Expose("view_alias")]
    public void Alias(string space, string name, string target, long address, long offset, long size) =>
        Model.Spaces.Single(s => s.Name == space).Aliases.Add(new(name, target, checked((ulong)address),
            checked((ulong)offset), size == -1 ? null : checked((ulong)size)));

    /// <summary>Bind a trusted numeric master identifier to an address space.</summary>
    [Expose("view_master")]
    public void Master(string name, long id, string space) =>
        Model.Masters.Add(new(name, checked((uint)id), space, []));

    /// <summary>Make one declared alias visible to a master.</summary>
    [Expose("view_allow")]
    public void Allow(string master, string alias) => Model.Masters.Single(m => m.Name == master).Allow.Add(alias);
}
