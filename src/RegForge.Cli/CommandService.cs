using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Server;
using RegForge.Hse;

namespace RegForge.Cli;

/// <summary>Stable command result. Exit status and diagnostics remain distinct from emitted documents.</summary>
public sealed record CommandReply(bool Success, int ExitCode, string Output, string Diagnostics);

/// <summary>Shared explorer session. Queued requests observe one coherent device and selection.</summary>
public sealed class CommandService : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1);
    private SystemExplorer? _explorer;
    private string? _index;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    /// <summary>Available explorer identifiers, also used for MCP registration.</summary>
    public static IReadOnlyList<string> Operations { get; } = Enum.GetNames<ExplorerOperation>()
        .Select(x => "explorer." + x.ToLowerInvariant()).ToArray();

    /// <summary>Use the same typed handlers as the WinForms explorer. Simulation is the default.</summary>
    public async Task<ExplorerReply> ExecuteAsync(string operation, string index, ExplorerArguments args,
        CancellationToken token = default)
    {
        if (!Operations.Contains(operation, StringComparer.Ordinal)) throw new ArgumentException("Unknown explorer operation.");
        var action = Enum.Parse<ExplorerOperation>(operation["explorer.".Length..], true);
        string path = Path.GetFullPath(index);
        await _gate.WaitAsync(token);
        try
        {
            if (path != _index)
            {
                var opened = await SystemExplorer.OpenAsync(path, token: token);
                if (_explorer != null) await _explorer.DisposeAsync();
                _explorer = opened;
                _index = path;
            }
            return await _explorer!.ExecuteAsync(action, args, token);
        }
        finally { _gate.Release(); }
    }

    /// <summary>One request or a sequence of JSON lines with shared state. No interactive requests.</summary>
    internal async Task<int> ExplorerCli(string[] args)
    {
        if (args.Length < 1 || args.Length > 3) throw new ArgumentException("Expected index [operation [arguments.json]].");
        if (args.Length > 1)
        {
            var values = args.Length == 2 ? new ExplorerArguments() :
                JsonSerializer.Deserialize<ExplorerArguments>(File.ReadAllText(args[2]), Json) ?? throw new ArgumentException("Expected explorer arguments.");
            var result = await ExecuteAsync(args[1], args[0], values);
            Console.WriteLine(JsonSerializer.Serialize(result, Json));
            return result.Success ? 0 : 2;
        }
        int code = 0;
        while (Console.ReadLine() is { } line)
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var item = doc.RootElement;
                string op = item.GetProperty("operation").GetString() ?? "";
                var data = item.TryGetProperty("arguments", out var a) ? a.Deserialize<ExplorerArguments>(Json) : null;
                var reply = await ExecuteAsync(op, args[0], data ?? new());
                Console.WriteLine(JsonSerializer.Serialize(reply, Json));
                if (!reply.Success) code = 2;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or KeyNotFoundException or IOException or InvalidOperationException)
            {
                Console.WriteLine(JsonSerializer.Serialize(new { success = false, error = ex.Message }));
                code = 2;
            }
        }
        return code;
    }

    /// <summary>Run CLI handlers in a worker process so their streams cannot corrupt the MCP transport.</summary>
    internal static async Task<CommandReply> Invoke(string name, string[] arguments, CancellationToken token)
    {
        if (!Program.Commands.ContainsKey(name)) return new(false, 1, "", "Unknown command.");
        token.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
        };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.ArgumentList.Add(name);
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new IOException("Could not launch command.");
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        // Publication may already be in its rename phase. Observe the outcome of
        // an accepted command rather than terminating it between file moves.
        await process.WaitForExitAsync();
        return new(process.ExitCode == 0, process.ExitCode, await output, await errors);
    }

    /// <summary>Discover command tools from the same registry used for CLI dispatch.</summary>
    internal McpServerOptions Options()
    {
        var options = new McpServerOptions
        {
            ServerInfo = new() { Name = "RegForge", Version = typeof(Program).Assembly.GetName().Version!.ToString() },
            ToolCollection = new()
        };
        foreach (string op in Operations)
        {
            Task<ExplorerReply> Explore(string index, ExplorerArguments arguments, CancellationToken cancellationToken)
                => ExecuteAsync(op, index, arguments, cancellationToken);
            options.ToolCollection.Add(McpServerTool.Create((Func<string, ExplorerArguments, CancellationToken, Task<ExplorerReply>>)Explore,
                new() { Name = op, Description = "Run " + op + " on a simulated system. Session state is retained for the current index." }));
        }
        foreach (string name in Program.Commands.Keys)
        {
            // Bind positional roles by name. Ordered switches still go through the
            // CLI parser, including repeated -P pairs and per-target directories.
            Task<CommandReply> Run(string[] values, CancellationToken ct) => Invoke(name, values, ct);
            Task<CommandReply> Source(string input, CancellationToken cancellationToken, string[]? options = null)
                => Run([input, .. options ?? []], cancellationToken);
            Task<CommandReply> Destination(string input, string output, CancellationToken cancellationToken, string[]? options = null)
                => Run([input, "-o", output, .. options ?? []], cancellationToken);
            Task<CommandReply> Diff(string before, string after, CancellationToken cancellationToken, bool system = false, bool markdown = false)
                => Run([before, after, .. system ? new[] { "--system" } : [], .. markdown ? new[] { "--md" } : []], cancellationToken);
            Task<CommandReply> Measure(string objective, string directory, string[] candidates, CancellationToken cancellationToken)
                => Run([objective, directory, .. candidates], cancellationToken);
            Task<CommandReply> Guide(CancellationToken cancellationToken) => Run([], cancellationToken);
            Task<CommandReply> Initialize(string block, string output, CancellationToken cancellationToken)
                => Run([block, "-o", output], cancellationToken);
            Task<CommandReply> WaveCheck(string bench, string trace, string report, CancellationToken cancellationToken)
                => Run([bench, trace, report], cancellationToken);
            Delegate handler = name switch
            {
                "diff" => Diff,
                "wave-check" => WaveCheck,
                "measure-pack" => Measure,
                "init" => Initialize,
                "pack" => Destination,
                "llm" or "llm-guide" => Guide,
                _ => Source
            };
            options.ToolCollection.Add(McpServerTool.Create(handler,
                new() { Name = "regforge." + name, Description = $"Run regforge {name}. Supply each optional CLI switch or value as a separate options item. Output files persist." }));
        }
        return options;
    }

    internal async Task<int> Serve()
    {
        var options = Options();
        await using var server = McpServer.Create(new StdioServerTransport(options), options);
        await server.RunAsync();
        return 0;
    }

    internal static async Task<int> Run(bool mcp, string[] args)
    {
        await using var service = new CommandService();
        return mcp ? await service.Serve() : await service.ExplorerCli(args);
    }

    /// <summary>Close the active simulated system and release the queue.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_explorer != null) await _explorer.DisposeAsync();
        _gate.Dispose();
    }
}
