using RegForge.Core.Dsl;
using RegForge.Core.Model;
using System.Text;
using System.Text.Json;

namespace RegForge.Cli;

/// <summary>A sequential LSP 3.17 endpoint. Full-document sync keeps each read at one editor revision.</summary>
public sealed class LanguageServer
{
    private readonly Dictionary<string, string> _open = new(OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly Dictionary<string, (string Path, int Line, int Column)> _definitions = new(StringComparer.Ordinal);
    private readonly HashSet<string> _seen = [];
    private readonly List<string> _imports = [];
    private const int Limit = 16 * 1024 * 1024;

    /// <summary>Serve until exit or EOF. Only file URIs are supported. No files are written.</summary>
    public int Run(Stream input, Stream output)
    {
        bool shutdown = false;
        while (true)
        {
            using var request = Read(input);
            if (request == null) return 0;
            var root = request.RootElement;
            bool response = root.TryGetProperty("id", out var id);
            try
            {
                string? method = root.GetProperty("method").GetString();
                if (method == "exit") return shutdown ? 0 : 1;
                if (shutdown) throw new InvalidDataException("Server stopped.");
                root.TryGetProperty("params", out var p);
                object? result;
                switch (method)
                {
                    case "initialize":
                        result = new { capabilities = new { textDocumentSync = 1, definitionProvider = true,
                            completionProvider = new { resolveProvider = false } } };
                        break;
                    case "shutdown": shutdown = true; result = null; break;
                    case "textDocument/didOpen":
                    case "textDocument/didChange":
                    case "textDocument/didClose":
                    {
                        var doc = p.GetProperty("textDocument");
                        string path = PathFor(doc);
                        if (method.EndsWith("Close", StringComparison.Ordinal))
                        {
                            _open.Remove(path);
                            Publish(output, path, []);
                        }
                        else
                        {
                            var data = method.EndsWith("Open", StringComparison.Ordinal) ? doc :
                                p.GetProperty("contentChanges").EnumerateArray().Last();
                            if (data.TryGetProperty("range", out _)) throw new InvalidDataException("Full synchronization required.");
                            _open[path] = data.GetProperty("text").GetString() ?? throw new InvalidDataException("Missing text.");
                        }
                        // An unsaved change in a dependency can invalidate a parent.
                        foreach (var file in _open.Keys) Diagnose(file, output);
                        continue;
                    }
                    case "textDocument/completion":
                    case "textDocument/definition":
                    {
                        string path = PathFor(p.GetProperty("textDocument"));
                        Index(path);
                        if (method.EndsWith("completion", StringComparison.Ordinal))
                        {
                            result = _definitions.Keys.Concat(["block", "field", "reg", "import", "param", "enum", "group", "pack", "const"])
                                .Distinct().Order(StringComparer.Ordinal).Select(label => new { label }).ToArray();
                            break;
                        }
                        var pos = p.GetProperty("position");
                        int line = pos.GetProperty("line").GetInt32(), col = pos.GetProperty("character").GetInt32();
                        string row = Source(path).ReplaceLineEndings("\n").Split('\n')[line];
                        int start = col, end = col;
                        static bool IsId(char c) => c == '_' || char.IsAsciiLetterOrDigit(c);
                        while (start > 0 && IsId(row[start - 1])) start--;
                        while (end < row.Length && IsId(row[end])) end++;
                        result = _definitions.TryGetValue(row[start..end], out var entry)
                            ? new { uri = new Uri(entry.Path).AbsoluteUri, range = Range(entry.Line, entry.Column, end - start) }
                            : null;
                        break;
                    }
                    default:
                        if (response) ReplyError(output, id, -32601, "Unsupported method.");
                        continue;
                }
                if (response) Write(output, new { jsonrpc = "2.0", id, result });
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or KeyNotFoundException or
                InvalidOperationException or InvalidDataException or IndexOutOfRangeException or FormatException or UnauthorizedAccessException)
            {
                if (response) ReplyError(output, id, -32602, ex.Message);
                else Write(output, new { jsonrpc = "2.0", method = "window/logMessage", @params = new { type = 1, message = ex.Message } });
            }
        }
    }

    private static string PathFor(JsonElement doc)
    {
        var uri = new Uri(doc.GetProperty("uri").GetString()!, UriKind.Absolute);
        if (!uri.IsFile) throw new InvalidDataException("Expected file URI.");
        return Path.GetFullPath(uri.LocalPath);
    }

    private string Source(string path) => _open.TryGetValue(path, out var text) ? text : File.ReadAllText(path);

    private void Index(string root)
    {
        _seen.Clear();
        _definitions.Clear();
        _imports.Clear();
        _imports.Add(root);
        for (int i = 0; i < _imports.Count; i++)
        {
            string file = _imports[i];
            if (!_seen.Add(file) || !(_open.ContainsKey(file) || File.Exists(file))) continue;
            var tokens = new CameoRegLexer(Source(file), file).Tokenize([]);
            for (int t = 1; t < tokens.Count; t++)
            {
                var name = tokens[t];
                var keyword = tokens[t - 1];
                if (keyword.Kind != TokenKind.Ident) continue;
                if (keyword.Text == "import" && name.Kind == TokenKind.String)
                    _imports.Add(Path.GetFullPath(name.Text, Path.GetDirectoryName(file)!));
                else if (keyword.Text is "param" or "const" or "group" or "enum" or "block" or "reg" or "field" &&
                    name.Kind == TokenKind.Ident)
                    _definitions.TryAdd(name.Text, (file, name.Span.Line - 1, name.Span.Column - 1));
            }
        }
    }

    private void Diagnose(string file, Stream output)
    {
        var (_, diagnostics) = CameoRegParser.Parse(Source(file), file, buffers: _open);
        Publish(output, file, diagnostics.Select(d =>
        {
            var location = d.Span;
            bool local = location != null && location.Value.File == file;
            return (object)new { range = local ? Range(location!.Value.Line - 1, location.Value.Column - 1, 1) : Range(0, 0, 1),
                severity = d.Severity == DiagnosticSeverity.Error ? 1 : 2, code = d.Code, source = "RegForge",
                message = local ? d.Message : d.ToString() };
        }).ToArray());
    }

    private static object Range(int line, int character, int length) =>
        new { start = new { line, character }, end = new { line, character = character + length } };

    private static void Publish(Stream stream, string path, object[] diagnostics) =>
        Write(stream, new { jsonrpc = "2.0", method = "textDocument/publishDiagnostics", @params = new { uri = new Uri(path).AbsoluteUri, diagnostics } });

    private static void ReplyError(Stream stream, JsonElement id, int code, string message) =>
        Write(stream, new { jsonrpc = "2.0", id, error = new { code, message } });

    private static void Write(Stream output, object message)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(message);
        output.Write(Encoding.ASCII.GetBytes($"Content-Length: {data.Length}\r\n\r\n"));
        output.Write(data);
        output.Flush();
    }

    // Count UTF-8 bytes on the wire, independently of UTF-16 cursor positions in the editor.
    private static JsonDocument? Read(Stream input)
    {
        var header = new List<byte>();
        while (header.Count < 8192)
        {
            int next = input.ReadByte();
            if (next == -1 && header.Count == 0) return null;
            if (next == -1) throw new EndOfStreamException();
            header.Add((byte)next);
            int n = header.Count;
            if (n < 4 || header[^4] != 13 || header[^3] != 10 || header[^2] != 13 || header[^1] != 10) continue;
            string? size = Encoding.ASCII.GetString(header.ToArray()).Split("\r\n")
                .SingleOrDefault(h => h.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase));
            if (size == null || !int.TryParse(size[15..], out int length) || length is < 1 or > Limit)
                throw new InvalidDataException("Invalid LSP content length.");
            var payload = new byte[length];
            input.ReadExactly(payload);
            return JsonDocument.Parse(payload);
        }
        throw new InvalidDataException("Excessive LSP header length.");
    }
}
