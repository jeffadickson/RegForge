using System.Diagnostics;
using System.Text.Json;
using RegForge.Cli;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-COMMANDS. Exercise an actual MCP client session over redirected standard streams.</summary>
public sealed class CommandServiceTests(ExplorerFixture fixture) : IClassFixture<ExplorerFixture>
{
    [Fact]
    public async Task DiscoveryAndCommandErrorsStayOnProtocol()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            CreateNoWindow = true, UseShellExecute = false
        };
        start.ArgumentList.Add(typeof(CommandService).Assembly.Location);
        start.ArgumentList.Add("mcp");
        using var server = Process.Start(start)!;
        var errors = server.StandardError.ReadToEndAsync();
        async Task<JsonElement> Call(int id, string method, object parameters)
        {
            await server.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters }));
            while (await server.StandardOutput.ReadLineAsync(timeout.Token) is { } line)
            {
                using var reply = JsonDocument.Parse(line);
                if (!reply.RootElement.TryGetProperty("id", out var actual)) continue;
                Assert.Equal(id, actual.GetInt32());
                return reply.RootElement.Clone();
            }
            throw new IOException(await errors);
        }

        try
        {
            var hello = await Call(1, "initialize", new { protocolVersion = "2025-06-18", capabilities = new { },
                clientInfo = new { name = "RegForgeTests", version = "1.0" } });
            Assert.True(hello.GetProperty("result").GetProperty("capabilities").TryGetProperty("tools", out _));
            await server.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
            var tools = (await Call(2, "tools/list", new { })).GetProperty("result").GetProperty("tools")
                .EnumerateArray().ToDictionary(x => x.GetProperty("name").GetString()!);
            var wave = tools["regforge.wave-check"].GetProperty("inputSchema").GetProperty("properties");
            foreach (string name in new[] { "bench", "trace", "report" })
                Assert.True(wave.TryGetProperty(name, out _));
            foreach (string operation in CommandService.Operations)
            {
                var properties = tools[operation].GetProperty("inputSchema").GetProperty("properties");
                Assert.True(properties.TryGetProperty("arguments", out _));
                Assert.True(properties.TryGetProperty("index", out _));
            }
            Assert.True(tools["regforge.validate"].GetProperty("inputSchema").GetProperty("properties").TryGetProperty("input", out _));
            var failed = await Call(3, "tools/call", new { name = "regforge.validate", arguments = new { input = "missing-" + Guid.NewGuid() + ".rfg" } });
            Assert.Contains("false", failed.GetProperty("result").ToString(), StringComparison.OrdinalIgnoreCase);
            var invalid = await Call(4, "tools/call", new { name = "regforge.validate", arguments = new { input = 1 } });
            Assert.True(invalid.TryGetProperty("error", out _) || invalid.GetProperty("result").GetProperty("isError").GetBoolean());
            var guide = await Call(5, "tools/call", new { name = "regforge.llm-guide", arguments = new { } });
            Assert.Contains("Cameo", guide.GetProperty("result").ToString(), StringComparison.OrdinalIgnoreCase);
            // Both clients resolve the same qualified field and preserve validation failures.
            string index = fixture.PathToIndex;
            const string field = "EAST.ADC1.CONTROL.GAIN";
            var watched = await Call(6, "tools/call", new { name = "explorer.watch", arguments = new { index, arguments = new { path = field, enabled = true } } });
            Assert.Contains(field, watched.GetProperty("result").ToString());
            var sampled = await Call(7, "tools/call", new { name = "explorer.sample", arguments = new { index, arguments = new { } } });
            Assert.Contains(field, sampled.GetProperty("result").ToString());
            var denied = await Call(8, "tools/call", new { name = "explorer.watch", arguments = new { index, arguments = new { path = "UNKNOWN", enabled = true } } });
            await using var client = new CommandService();
            var failure = await client.ExecuteAsync("explorer.watch", index, new("UNKNOWN", true));
            Assert.False(failure.Success);
            Assert.Contains(failure.Error!.Message, denied.GetProperty("result").ToString());
            var retry = await client.ExecuteAsync("explorer.watch", index, new(field, true));
            Assert.True(retry.Success);
            Assert.Contains(field, retry.Watches!);
            server.StandardInput.Close();
            await server.WaitForExitAsync(timeout.Token);
            Assert.True(server.ExitCode == 0, await errors);
        }
        finally
        {
            if (!server.HasExited) server.Kill(entireProcessTree: true);
        }
    }
}
