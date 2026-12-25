using System.Diagnostics;
using System.Text;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G53 and G62 preserve enum encodings and non-power-of-two window addresses.</summary>
public sealed class ElaboratedLayoutTests
{
    private static string Example(string file) => Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", file);

    private static MemoryStream Input(string text) => new(Encoding.UTF8.GetBytes(text));

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void ParameterizedTilesPreserveSparseEnumDefinitionsAcrossExchange()
    {
        var registry = TranslationRegistry.Standard();
        string path = Example("encoded_tiles.rdl");
        string source = File.ReadAllText(path);
        var options = new TranslationOptions(path, Tool: Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"));
        using var input = Input(source);
        var saved = registry.Translate(input, "systemrdl2", "exchange", options);
        Assert.True(saved.Success, saved.Error);
        using var replay = Input(saved.Output!);
        var map = registry.Read("exchange", replay, new());
        Assert.Equal(4, map.Block.Registers.Count);
        for (int tile = 0; tile < 2; tile++)
        for (int port = 0; port < 2; port++)
        {
            var word = map.Block.Registers.Single(r => r.Name == $"TILE_{tile}_PORT_{port}_CTRL");
            Assert.Equal((ulong)(0x124 + tile * 0x100 + port * 0x10), word.Offset);
            Assert.Equal(0x30UL, word.ResetValue);
            var encoded = map.Properties[$"encoded_tiles.TILE[{tile}].PORT[{port}].CTRL.MODE"]["rdl:encode"];
            Assert.Equal("channel_t", encoded.GetProperty("scope").GetString());
            Assert.Equal("mode_t", encoded.GetProperty("type").GetString());
            var members = encoded.GetProperty("members").EnumerateArray().ToArray();
            Assert.Equal(new[] { "IDLE", "RUN", "ERROR" }, members.Select(m => m.GetProperty("name").GetString()!));
            Assert.Equal(new[] { 0, 3, 7 }, members.Select(m => m.GetProperty("value").GetInt32()));
            Assert.Equal("Run", members[1].GetProperty("display").GetString());
            Assert.Equal("Collect samples.", members[1].GetProperty("description").GetString());
        }

        replay.Position = 0;
        var flat = registry.Translate(replay, "exchange", "csv");
        Assert.Null(flat.Output);
        Assert.Equal(4, flat.Losses.Count(loss => loss.Property == "rdl:encode"));
        using var invalid = Input(source.Replace("ERROR = 7", "ERROR = 8"));
        var rejected = registry.Translate(invalid, "systemrdl2", "exchange", options with { AllowLoss = true });
        Assert.Null(rejected.Output);
        Assert.Contains("not wide enough", rejected.Error);
    }

    private const string Canonical = """
        {"name":"bank","regwidth":32,"registers":[
          {"reserved":1},
          {"window":{"name":"BUF","desc":"Buffer","items":5,"validbits":17,"unusual":true,"swaccess":"rw"}},
          {"name":"CTRL","fields":[{"name":"RUN","bits":"0","swaccess":"rw","hwaccess":"hro","resval":0}]}
        ]}
        """;

    [Fact]
    public void WindowAlignmentDoesNotPadTheEnd()
    {
        var registry = TranslationRegistry.Standard();
        for (int words = 1; words <= 65; words++)
        {
            using var input = Input(Canonical.Replace("\"items\":5", $"\"items\":{words}"));
            var map = registry.Read("reggen-json", input, new());
            // With one reserved word the first possible aligned offset is a
            // single alignment unit. Find it by doubling from the bus stride.
            int start = 4;
            while (start < words * 4) start *= 2;
            Assert.True(map.Properties.ContainsKey($"bank.window@{start:X}"));
            Assert.Equal((ulong)(start + words * 4), Assert.Single(map.Block.Registers).Offset);
        }
    }

    [Theory]
    [InlineData("\"unusual\":true", "\"unusual\":false")]
    [InlineData("\"items\":5", "\"items\":0")]
    [InlineData("\"items\":5", "\"items\":1073741825")]
    [InlineData("\"validbits\":17", "\"validbits\":0")]
    [InlineData("\"validbits\":17", "\"validbits\":33")]
    [InlineData("\"reserved\":1", "\"skipto\":4294967292")]
    public void MalformedWindowsCannotBeAuthorizedByAllowLoss(string old, string replacement)
    {
        using var broken = Input(Canonical.Replace(old, replacement));
        var result = TranslationRegistry.Standard().Translate(broken, "reggen-json", "exchange", new(AllowLoss: true));
        Assert.Null(result.Output);
        Assert.Contains("TR200", result.Error);
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public async Task WindowMatchesIndependentRegtoolHeader()
    {
        string path = Example("windowdemo.hjson");
        string tool = Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")!;
        var registry = TranslationRegistry.Standard();
        var options = new TranslationOptions(path, Tool: tool);
        string source = File.ReadAllText(path);
        using var input = Input(source);
        var saved = registry.Translate(input, "opentitan-full", "exchange", options);
        Assert.True(saved.Success, saved.Error);
        using var replay = Input(saved.Output!);
        var map = registry.Read("exchange", replay, new());
        var window = map.Properties["windowdemo.window@20"]["window"];
        Assert.True(window.GetProperty("unusual").GetBoolean());
        Assert.Equal(17, window.GetProperty("validbits").GetInt32());
        Assert.Equal(5, window.GetProperty("items").GetInt32());
        Assert.Equal(0x34UL, Assert.Single(map.Block.Registers).Offset);

        // -j leaves offsets implicit. The C header independently resolves them.
        var start = new ProcessStartInfo(tool)
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            ArgumentList = { "-D", path }
        };
        using var process = Process.Start(start) ?? throw new IOException("Cannot launch regtool.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60)); }
        catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
        string header = await stdout;
        Assert.True(process.ExitCode == 0, await stderr);
        Assert.Contains("#define WINDOWDEMO_BUF_REG_OFFSET 0x20", header);
        Assert.Contains("#define WINDOWDEMO_BUF_SIZE_BYTES 20", header);
        Assert.Contains("#define WINDOWDEMO_CTRL_REG_OFFSET 0x34", header);

        using var broken = Input(source.Replace("unusual:true", "unusual:false"));
        Assert.Null(registry.Translate(broken, "opentitan-full", "exchange", options).Output);
    }
}
