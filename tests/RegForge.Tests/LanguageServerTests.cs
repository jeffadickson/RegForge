using RegForge.Cli;
using System.Text;
using System.Text.Json;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-EDITOR. Test through the same framed streams a language client uses.</summary>
public sealed class LanguageServerTests
{
    [Fact]
    public void UnsavedImportsChangeNavigationAndDiagnostics()
    {
        using var input = new MemoryStream();
        using var output = new MemoryStream();
        string root = new Uri(Path.Combine(Path.GetTempPath(), $"a-{Guid.NewGuid():N}.rfg")).AbsoluteUri;
        string dep = $"b-{Guid.NewGuid():N}.rfg";
        string child = new Uri(new Uri(root), dep).AbsoluteUri;
        void Send(object data)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data);
            input.Write(Encoding.ASCII.GetBytes($"Content-Length: {bytes.Length}\r\n\r\n"));
            input.Write(bytes);
        }
        void Open(string uri, string text) => Send(new { jsonrpc = "2.0", method = "textDocument/didOpen", @params = new { textDocument = new { uri, text } } });
        Send(new { jsonrpc = "2.0", id = 1, method = "initialize" });
        Open(child, "const FREQ = 4;\nblock controls { }");
        Open(root, $"import \"{dep}\"\nblock main {{\n@reg(offset = FREQ)\nreg MODE {{ field RATE [1:0] : rw = 0 }}\n}}");
        var position = new { textDocument = new { uri = root }, position = new { line = 2, character = 15 } };
        Send(new { jsonrpc = "2.0", id = 2, method = "textDocument/definition", @params = position });
        Send(new { jsonrpc = "2.0", id = 3, method = "textDocument/completion", @params = position });
        Send(new { jsonrpc = "2.0", method = "textDocument/didChange", @params = new { textDocument = new { uri = child }, contentChanges = new[]{ new { text = "const FREQ = ;" } } } });
        Send(new { jsonrpc = "2.0", id = 4, method = "shutdown" });
        Send(new { jsonrpc = "2.0", method = "exit" });
        input.Position = 0;
        Assert.Equal(0, new LanguageServer().Run(input, output));
        var messages = Encoding.UTF8.GetString(output.ToArray()).Split("Content-Length: ", StringSplitOptions.RemoveEmptyEntries)
            .Select(part => JsonDocument.Parse(part.Split("\r\n\r\n")[1]).RootElement).ToArray();
        var answers = messages.Where(m => m.TryGetProperty("id", out _)).ToDictionary(m => m.GetProperty("id").GetInt32());
        Assert.Equal(child, answers[2].GetProperty("result").GetProperty("uri").GetString());
        Assert.Contains(answers[3].GetProperty("result").EnumerateArray(), o => o.GetProperty("label").GetString() == "FREQ");
        var diagnostics = messages.Where(m => m.TryGetProperty("method", out var method) && method.GetString() == "textDocument/publishDiagnostics")
            .Select(m => m.GetProperty("params")).Where(p => p.GetProperty("uri").GetString() == root).ToArray();
        Assert.Empty(diagnostics.First().GetProperty("diagnostics").EnumerateArray());
        Assert.NotEmpty(diagnostics.Last().GetProperty("diagnostics").EnumerateArray());
        Assert.False(File.Exists(new Uri(child).LocalPath));
    }

    [Theory]
    [InlineData("Content-Length: -1\r\n\r\n")]
    [InlineData("Content-Length: 999999999\r\n\r\n")]
    public void RejectInvalidFrameSize(string frame)
    {
        using var input = new MemoryStream(Encoding.ASCII.GetBytes(frame));
        Assert.Throws<InvalidDataException>(() => new LanguageServer().Run(input, Stream.Null));
    }
}
