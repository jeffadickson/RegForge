using System.Text;
using CsCheck;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Do not publish XML register controls as ordinary read/write data.</summary>
public sealed class XmlLossTests
{
    private const string Source = "mem://catalog/effects.svd";
    private static string Example(string name = "effects.svd") => File.ReadAllText(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "interchange", name));

    private static TranslationResult Translate(string xml, bool approve = false, string? schema = null)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return TranslationRegistry.Standard().Translate(stream, "svd", "exchange",
            new(Source, AllowLoss: approve, InputSchema: schema));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void RegisterEffectsRequireExplicitApprovalAndKeepSourceTokens(string newline)
    {
        string xml = Example().ReplaceLineEndings(newline);
        var result = Translate(xml);
        Assert.Null(result.Output);
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(new[] { "disableCondition", "protection", "modifiedWriteValues", "readAction" },
            result.Losses.Select(x => x.Property));
        Assert.Equal(new[] { "LINK.STATUS == 0", "s", "oneToClear", "clear" }, result.Losses.Select(x => x.Original));
        Assert.Equal("effects.LINK", result.Losses[0].Path);
        Assert.Equal(new SourceSpan(Source, 13, 8), result.Losses[0].Location);
        for (int i = 1; i <= 3; i++)
        {
            Assert.Equal("effects.LINK.STATUS", result.Losses[i].Path);
            Assert.Equal(new SourceSpan(Source, 18 + i, 12), result.Losses[i].Location);
        }
        var approved = Translate(xml, approve: true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(result.Losses.ToArray(), approved.Losses.ToArray());
    }

    [Fact]
    public void DerivedArraysReportOnlyTheOriginalDeclarationAndKeepFieldEffects()
    {
        string xml = Example("inherited.svd");
        var clean = Translate(xml);
        Assert.True(clean.Success, clean.Error);
        Assert.Empty(clean.Losses);
        var changed = Translate(xml.Replace("<fields>", "<readAction>clear</readAction><fields>"));
        Assert.Null(changed.Output);
        var loss = Assert.Single(changed.Losses);
        Assert.Equal("timers.TIMER.BANK_%s.CHANNEL_%s.STATUS", loss.Path);
        Assert.Equal("readAction", loss.Property);
    }

    [Theory]
    [InlineData("alternateGroup", "register")]
    [InlineData("alternateCluster", "cluster")]
    [InlineData("alternatePeripheral", "peripheral")]
    public void AlternateDeclarationsCannotDisappear(string tag, string scope)
    {
        string xml = Example("nested.svd").Replace($"<{scope}>", $"<{scope}><{tag}>OTHER</{tag}>");
        var result = Translate(xml);
        Assert.Null(result.Output);
        Assert.Equal(tag, Assert.Single(result.Losses).Property);
    }

    [Fact]
    public void ProtectionIsReportedAtEachOriginalScope()
    {
        // The mirrored peripheral and both dimensions must not multiply the
        // ledger. Distinguish two address blocks by their declared offsets.
        string xml = Example("inherited.svd")
            .Replace("<resetValue>", "<protection>s</protection><resetValue>", StringComparison.Ordinal)
            .Replace("<registers>", """
                <protection>n</protection>
                <addressBlock><offset>0</offset><size>128</size><usage>registers</usage><protection>p</protection></addressBlock>
                <addressBlock><offset>128</offset><size>32</size><usage>reserved</usage><protection>s</protection></addressBlock>
                <registers>
                """, StringComparison.Ordinal)
            .Replace("</addressOffset>", "</addressOffset><protection>p</protection>", StringComparison.Ordinal);
        var rejected = Translate(xml);
        Assert.Null(rejected.Output);
        Assert.Equal(new[]
        {
            "timers", "timers.TIMER", "timers.TIMER.addressBlock@0", "timers.TIMER.addressBlock@128",
            "timers.TIMER.BANK_%s", "timers.TIMER.BANK_%s.CHANNEL_%s", "timers.TIMER.BANK_%s.CHANNEL_%s.STATUS"
        }, rejected.Losses.Select(item => item.Path));
        Assert.All(rejected.Losses, item =>
        {
            Assert.Equal("protection", item.Property);
            Assert.Equal("omitted", item.Replacement);
            Assert.NotNull(item.Location);
        });
    }

    [Fact]
    public void ExtensionPayloadIsOpaqueToStandardControlChecks()
    {
        string xml = Example("inherited.svd").Replace("</device>", """
            <vendorExtensions>
              <register><name>PRIVATE</name><readAction>clear</readAction></register>
              <x:protection xmlns:x="urn:example">private</x:protection>
            </vendorExtensions></device>
            """, StringComparison.Ordinal);
        var rejected = Translate(xml);
        Assert.Null(rejected.Output);
        Assert.Equal("vendorExtensions", Assert.Single(rejected.Losses).Property);
    }

    [Fact]
    public void DecoysAndTruncationsCannotHideRegisterEffects()
    {
        // Keep the expected location independent of the XML parser. Vary the
        // prefix, line ending and indentation around the actual declaration.
        string template = Example().ReplaceLineEndings("\n");
        Gen.Int[0, 65535].Sample(bits =>
        {
            int extra = bits % 11;
            int indent = (bits >> 4) % 16;
            string prefix = string.Concat(Enumerable.Repeat("<!-- <readAction>set</readAction> -->\n", extra));
            string marker = prefix + new string(' ', indent) + "<readAction>";
            string xml = template.Replace("<readAction>", marker, StringComparison.Ordinal)
                .ReplaceLineEndings((bits % 3) switch { 0 => "\n", 1 => "\r", _ => "\r\n" });
            var strict = Translate(xml);
            Assert.Null(strict.Output);
            var effect = Assert.Single(strict.Losses, x => x.Property == "readAction");
            Assert.Equal(new SourceSpan(Source, 21 + extra, (extra == 0 ? 12 : 2) + indent), effect.Location);
            // Cut before the closing register tag, including within element names.
            int limit = xml.IndexOf("</register>", StringComparison.Ordinal);
            Assert.Null(Translate(xml[..(bits % limit)], approve: true).Output);
        }, iter: 256, seed: "0N0XIzNsQ0O2", threads: 1);
    }

    [Fact]
    public void ApprovalCannotPublishBrokenXml()
    {
        var result = Translate(Example().Replace("</register>", ""), approve: true);
        Assert.Null(result.Output);
        Assert.StartsWith("TR200", result.Error);
    }

    [InteropTool("REGFORGE_SVD_XSD")]
    public void OfficialSchemaAcceptsTheControlledExample()
    {
        var result = Translate(Example(), schema: Environment.GetEnvironmentVariable("REGFORGE_SVD_XSD"));
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(4, result.Losses.Count);
    }
}
