using System.Diagnostics;
using System.Text;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62 verifies indexed write enables against upstream physical RTL bindings.</summary>
public sealed class OpenTitanRegwenTests
{
    // Place the controls last to exercise forward resolution on canonical JSON.
    private const string Grid = """
        {"name":"bank","regwidth":32,"registers":[
          {"multireg":{"name":"PORT","count":2,"regwen":"PORT_REGWEN","regwen_multi":true,
           "fields":[{"name":"DATA","bits":"7:0","resval":0,"swaccess":"rw","hwaccess":"hro"}]}},
          {"multireg":{"name":"PORT_REGWEN","count":2,"compact":false,
           "fields":[{"name":"EN","bits":"0","resval":1,"swaccess":"rw0c","hwaccess":"hro"}]}}
        ]}
        """;

    private static MemoryStream Input(string text) => new(Encoding.UTF8.GetBytes(text));

    [Theory]
    [InlineData(1, "PORT", "PORT_REGWEN")]
    [InlineData(2, "PORT_1", "PORT_REGWEN_1")]
    public void HardwareManagedEnablesResolveForwardAndKeepSingletonNames(int count, string word, string enable)
    {
        string text = Grid.Replace("\"count\":2", $"\"count\":{count}")
            .Replace("\"resval\":1,\"swaccess\":\"rw0c\",\"hwaccess\":\"hro\"",
                     "\"resval\":0,\"swaccess\":\"ro\",\"hwaccess\":\"hwo\"");
        using var input = Input(text);
        var map = TranslationRegistry.Standard().Read("reggen-json", input, new());
        Assert.Equal(enable, map.Properties[word]["regwen"].GetString());
        Assert.Equal("PORT_REGWEN", map.Properties[word]["regwen_template"].GetString());
        Assert.True(map.Properties[word]["regwen_multi"].GetBoolean());
        Assert.Contains(map.Block.Registers, r => r.Name == enable && r.ResetValue == 0);
    }

    [Theory]
    [InlineData("\"regwen\":\"PORT_REGWEN\",", "")]
    [InlineData("\"regwen\":\"PORT_REGWEN\"", "\"regwen\":\"BAD_REGWEN\"")]
    [InlineData("\"regwen\":\"PORT_REGWEN\"", "\"regwen\":\"PORT\"")]
    [InlineData("\"regwen_multi\":true", "\"regwen_multi\":true,\"regwen_template\":\"BAD\"")]
    [InlineData("\"regwen_multi\":true", "\"regwen_multi\":true,\"compact\":true")]
    [InlineData("\"name\":\"PORT\",\"count\":2", "\"name\":\"PORT\",\"count\":3")]
    [InlineData("\"compact\":false", "\"compact\":true")]
    [InlineData("\"compact\":false", "\"compact\":false,\"reinit\":\"restart\"")]
    [InlineData("\"bits\":\"0\"", "\"bits\":\"1\"")]
    [InlineData("\"bits\":\"0\"", "\"bits\":\"3:0\"")]
    [InlineData("\"resval\":1", "\"resval\":0")]
    [InlineData("\"rw0c\"", "\"rw\"")]
    [InlineData("\"rw0c\"", "\"ro\"")]
    public void InvalidBindingsFailEvenWhenLossIsAllowed(string before, string after)
    {
        Assert.Contains(before, Grid);
        using var input = Input(Grid.Replace(before, after));
        var result = TranslationRegistry.Standard().Translate(input, "reggen-json", "exchange", new(AllowLoss: true));
        Assert.False(result.Success);
        Assert.Null(result.Output);
        Assert.Contains("TR200", result.Error);
    }

    [Theory]
    [InlineData("vivado", false)]
    [InlineData("platform-designer", true)]
    public void PackagingCannotDropGatesEvenAfterExchangeReplay(string target, bool allowLoss)
    {
        var registry = TranslationRegistry.Standard();
        using var source = Input(Grid);
        var saved = registry.Translate(source, "reggen-json", "exchange");
        Assert.True(saved.Success, saved.Error);
        using var replay = Input(saved.Output!);
        var result = registry.Translate(replay, "exchange", target, new(AllowLoss: allowLoss));
        Assert.Null(result.Output);
        Assert.Contains("REGWEN", result.Error);
        Assert.Equal(2, result.Losses.Count);
        Assert.All(result.Losses, loss =>
        {
            Assert.NotNull(loss.Location);
            Assert.Equal("regwen", loss.Property);
        });
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public async Task ExchangeBindingsMatchUpstreamRtlAndRejectDisabledSecondWord()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "interchange", "indexed_regwen.hjson"));
        string tool = Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")!;
        string text = File.ReadAllText(path);
        var options = new TranslationOptions(path, Tool: tool);
        var registry = TranslationRegistry.Standard();
        using var input = Input(text);
        var result = registry.Translate(input, "opentitan-full", "exchange", options);
        Assert.True(result.Success, result.Error);
        using var saved = Input(result.Output!);
        var map = registry.Read("exchange", saved, new());
        Assert.Equal(new ulong[] { 0, 4, 8, 12 }, map.Block.Registers.Select(r => r.Offset));
        Assert.Equal(new ulong[] { 1, 1, 2, 3 }, map.Block.Registers.Select(r => r.ResetValue));

        string rtl = await GenerateRtl(tool, path);
        foreach (string word in new[] { "PORT_0", "PORT_1" })
        {
            string enable = map.Properties[word]["regwen"].GetString()!;
            Assert.Equal("PORT_REGWEN", map.Properties[word]["regwen_template"].GetString());
            Assert.Equal("True", map.Properties[word]["regwen_multi"].GetString());
            string port = word.ToLowerInvariant();
            Assert.Contains($"assign {port}_gated_we = {port}_we & {enable.ToLowerInvariant()}_qs;", rtl);
        }
        saved.Position = 0;
        var flat = registry.Translate(saved, "exchange", "csv", new());
        Assert.Null(flat.Output);
        Assert.Contains(flat.Losses, l => l.Path == "PORT_1" && l.Property == "regwen");

        // -j only reports the first reset. Physical word 1 must be checked after -D.
        using var disabled = Input(text.Replace("resval: \"1\"", "resval: \"1 - multireg_idx\""));
        var bad = registry.Translate(disabled, "opentitan-full", "exchange", options with { AllowLoss = true });
        Assert.Null(bad.Output);
        Assert.Contains("Invalid indexed REGWEN PORT_REGWEN_1", bad.Error);
    }

    private static async Task<string> GenerateRtl(string tool, string source)
    {
        var scratch = Directory.CreateTempSubdirectory("regforge-regwen-");
        try
        {
            var start = new ProcessStartInfo(tool)
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                ArgumentList = { "-r", "-t", scratch.FullName, source }
            };
            using var process = Process.Start(start) ?? throw new IOException("Cannot launch regtool.");
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60)); }
            catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
            string log = await stdout + await stderr;
            Assert.True(process.ExitCode == 0, log);
            return await File.ReadAllTextAsync(Path.Combine(scratch.FullName, "indexed_regwen_reg_top.sv"));
        }
        finally { scratch.Delete(recursive: true); }
    }
}
