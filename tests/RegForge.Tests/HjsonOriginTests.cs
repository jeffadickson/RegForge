using CsCheck;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check original Hjson diagnostics independently of generated JSON formatting.</summary>
public sealed class HjsonOriginTests
{
    private const string Uri = "mem://catalog/board.hjson";

    [Fact]
    public void CommentDecoysAndTruncationCannotMoveAProperty()
    {
        Gen.Int[0, 65535].Sample(bits =>
        {
            string newline = (bits % 3) switch { 0 => "\n", 1 => "\r", _ => "\r\n" };
            string indent = new(' ', (bits >> 2) % 12);
            string prefix = string.Concat(Enumerable.Repeat("# {name:decoy}" + newline, bits % 17));
            string marker = (bits & 1) == 0 ? "/*🚦*/" : "/*name*/";
            string source = prefix + "{registers:[{" + newline + indent + marker + "name:\"CTRL\"}]}";
            var index = HjsonOrigins.TryIndex(source, new TranslationOptions(Uri));
            Assert.NotNull(index);
            var map = new ExchangeMap(new RegisterBlock { Name = "chip" });
            var word = new RegisterDef { Name = "CTRL" };
            map.Add(word, []);
            index.TrackRegister(map, word, "CTRL", false);
            Assert.Equal(new SourceSpan(Uri, bits % 17 + 2, indent.Length + marker.Length + 1), word.Span);
            // Removing any of the three closing delimiters leaves an incomplete enclosing document.
            Assert.Null(HjsonOrigins.TryIndex(source[..^(1 + bits % 3)], new TranslationOptions(Uri)));
        }, iter: 512, seed: "0N0XIzNsQ0O2", threads: 1);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void TemplateAndInheritedAccessUseOriginalKeys(string newline)
    {
        string text = """
            # registers: [ {name: "shadow"} ]
            name: chip
            desc: '''
                Decoy: {name:"MODE"}
            '''
            registers: {
              A: [{name:"CTRL", fields:[{name:"MODE"}]}]
              B: [
                {multireg: {name:"CTRL", swaccess:"ro",
                  fields:[{ /*💡*/ "name":"MODE", bits:"3:0"}]}}
              ]
            }
            """.ReplaceLineEndings(newline);
        var index = HjsonOrigins.TryIndex(text, new TranslationOptions(Uri, Top: "B"));
        Assert.NotNull(index);
        var map = new ExchangeMap(new RegisterBlock { Name = "chip" });
        var word = new RegisterDef { Name = "CTRL_2" };
        word.Fields.Add(new FieldDef { Name = "MODE_16" });
        map.Add(word, []);
        index.TrackRegister(map, word, "CTRL", true);
        map.Losses.Add(new TranslationLoss("CTRL_2.MODE_16", "access", "ro", "rw"));
        map.LocateLosses();
        Assert.Equal(new SourceSpan(Uri, 9, 17), word.Span);
        Assert.Equal(new SourceSpan(Uri, 10, 24), word.Fields[0].Span);
        Assert.Equal(new SourceSpan(Uri, 9, 30), Assert.Single(map.Losses).Location);
    }

    [Theory]
    [InlineData("{registers:[{name:\"D\"},{name:\"D\"}]}")]
    [InlineData("{/* unfinished")]
    [InlineData("{name:\"unfinished")]
    [InlineData("{registers:[{}")]
    [InlineData("{a:1,a:2}")]
    public void AmbiguousOrTruncatedIndexIsDiscarded(string text)
        => Assert.Null(HjsonOrigins.TryIndex(text, new TranslationOptions(Uri)));

    [InteropTool("REGFORGE_REGTOOL")]
    public void FullReaderUsesTrueOriginsAfterUpstreamInsertionAndExpansion()
    {
        string folder = Path.Combine(WaveForgeTests.Root, "examples", "interchange");
        Assert.True(Directory.Exists(folder));
        using var input = File.OpenRead(Path.Combine(folder, "rfprobe.hjson"));
        var options = new TranslationOptions(Uri, Tool: Environment.GetEnvironmentVariable("REGFORGE_REGTOOL"));
        var registry = TranslationRegistry.Standard();
        var map = registry.Read("opentitan-full", input, options);
        var words = map.Block.Registers.ToDictionary(r => r.Name);
        Assert.Equal(new SourceSpan(Uri, 3, 3), map.Block.Span);
        Assert.Equal(new SourceSpan(Uri, 19, 7), map.PropertyLocations[("CTRL_SHADOWED.MODE", "sw")]);
        Assert.Equal(new SourceSpan(Uri, 19, 23), map.PropertyLocations[("CTRL_SHADOWED.MODE", "hw")]);
        Assert.Equal(new SourceSpan(Uri, 9, 3), words["INTR_STATE"].Span);
        Assert.Equal(new SourceSpan(Uri, 9, 21), Assert.Single(words["INTR_ENABLE"].Fields).Span);
        Assert.Equal(new SourceSpan(Uri, 10, 3), words["ALERT_TEST"].Span);
        Assert.Equal(new SourceSpan(Uri, 11, 6), words["ALERT_TEST"].Fields[0].Span);
        Assert.Null(words["ALERT_TEST"].Fields.Single(f => f.Name == "regwen").Span);
        Assert.Equal(new SourceSpan(Uri, 24, 17), Assert.Single(words["PORT_1"].Fields).Span);
        Assert.Equal(new SourceSpan(Uri, 27, 17), Assert.Single(words["SLOT_1"].Fields).Span);
        input.Position = 0;
        var result = registry.Translate(input, "opentitan-full", "csv", options);
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan(Uri, 28, 6), result.Losses.Single(l => l.Property == "window").Location);
        // Upstream creates INTR_STATE.hwqe. Its only token is in regtool -j, never line 20 of the Hjson.
        Assert.Equal(new SourceSpan($"generated:{Uri}#regtool-j", 20, 7),
            result.Losses.Single(l => l.Path == "INTR_STATE" && l.Property == "hwqe").Location);
        Assert.Equal(new SourceSpan(Uri, 19, 40),
            result.Losses.Single(l => l.Property == "regwen" && l.Path == "CTRL_SHADOWED").Location);
    }
}
