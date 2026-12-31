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

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void RegisterMaskIdentifiesEveryDerivedFieldAndItsSource(string newline)
    {
        string xml = Example("inherited.svd").ReplaceLineEndings("\n")
            .Replace("<fields>", "<resetMask>0xFFFFFFFE</resetMask>\n            <fields>", StringComparison.Ordinal)
            .ReplaceLineEndings(newline);
        var rejected = Translate(xml);
        Assert.Null(rejected.Output);
        Assert.StartsWith("TR201", rejected.Error);
        Assert.Equal(8, rejected.Losses.Count);
        foreach (string peripheral in new[] { "TIMER", "MIRROR" })
        for (int bank = 0; bank < 2; bank++)
        for (int channel = 0; channel < 2; channel++)
        {
            string path = $"{peripheral}_BANK_{bank}_CHANNEL_{channel}_STATUS.PENDING";
            var loss = Assert.Single(rejected.Losses, x => x.Path == path);
            Assert.Equal("resetMask", loss.Property);
            Assert.Equal("0x0", loss.Original);
            Assert.Equal(new SourceSpan(Source, 33, 14), loss.Location);
        }
        var approved = Translate(xml, approve: true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(rejected.Losses.ToArray(), approved.Losses.ToArray());
    }

    [Fact]
    public void FieldRelativeMaskAndResetUseLocalRegisterDefaults()
    {
        const string xml = """
            <device>
              <name>demo</name><width>32</width>
              <size>16</size><access>read-only</access><resetValue>0</resetValue>
              <peripherals><peripheral><name>LINK</name><baseAddress>0</baseAddress>
                <registers><register><name>CTRL</name><addressOffset>0</addressOffset>
                  <size>32</size><access>read-write</access><resetValue>0xA0</resetValue>
                  <resetMask>0x50</resetMask>
                  <fields><field><name>MODE</name><bitRange>[7:4]</bitRange></field></fields>
                </register></registers>
              </peripheral></peripherals>
            </device>
            """;
        var result = Translate(xml, approve: true);
        Assert.True(result.Success, result.Error);
        var loss = Assert.Single(result.Losses);
        Assert.Equal("0x5", loss.Original);
        Assert.Equal("assumed known 0xF", loss.Replacement);
        Assert.Equal(new SourceSpan(Source, 7, 8), loss.Location);
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
        var word = Assert.Single(TranslationRegistry.Standard().Read("exchange", bytes, new()).Block.Registers);
        Assert.Equal(32, word.Width);
        var field = Assert.Single(word.Fields);
        Assert.Equal(FieldAccess.Rw, field.Access);
        Assert.Equal(10UL, field.ResetValue);

        var invalid = Translate(xml.Replace("0xA0", "0x100000000", StringComparison.Ordinal), approve: true);
        Assert.Null(invalid.Output);
        Assert.Contains("Reset wider than register.", invalid.Error);
    }

    [Fact]
    public void ReaderKeepsBothOriginsBeforeWriterLocationFallback()
    {
        // Inspect the raw map. Translate can fill a missing field location
        // from its register, which would hide a defect in the reader itself.
        const string xml = """
            <device><name>unit</name><width>32</width><size>32</size><access>read-write</access>
              <peripherals><peripheral><name>P</name><baseAddress>0</baseAddress><registers>
                <register><name>MODE</name><addressOffset>0</addressOffset>
                  <fields>
                    <field><name>BIT</name><bitRange>[0:0]</bitRange></field>
                  </fields>
                </register>
                <register><name>WORD</name><addressOffset>4</addressOffset></register>
              </registers></peripheral></peripherals>
            </device>
            """;
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var map = TranslationRegistry.Standard().Read("svd", source, new(Source));
        foreach (var (name, line, column) in new[] { ("P_MODE", 5, 10), ("P_WORD", 8, 6) })
        {
            var register = Assert.Single(map.Block.Registers, word => word.Name == name);
            var field = Assert.Single(register.Fields);
            var loss = Assert.Single(map.Losses, item => item.Path == name + "." + field.Name);
            Assert.Equal(new SourceSpan(Source, line, column), field.Span);
            Assert.Equal(field.Span, loss.Location);
        }
    }

    [Fact]
    public void WholeWordWithoutResetFallsBackToTheRegisterDeclaration()
    {
        const string xml = """
            <device><name>demo</name><width>32</width><size>32</size><access>read-write</access>
              <peripherals><peripheral><name>LINK</name><baseAddress>0</baseAddress><registers>
                <register><name>CTRL</name><addressOffset>0</addressOffset></register>
              </registers></peripheral></peripherals>
            </device>
            """;
        var rejected = Translate(xml);
        Assert.Null(rejected.Output);
        var loss = Assert.Single(rejected.Losses);
        Assert.Equal("LINK_CTRL.VALUE", loss.Path);
        Assert.Equal(new SourceSpan(Source, 3, 6), loss.Location);
    }

    [Fact]
    public void MissingResetKeepsTheFieldOriginAcrossTwoInheritanceSteps()
    {
        string xml = Example("inherited.svd").Replace("<resetValue>1</resetValue>", "", StringComparison.Ordinal)
            .Replace("</peripherals>", """
                <peripheral derivedFrom="MIRROR">
                  <name>THIRD</name>
                  <baseAddress>0x500</baseAddress>
                </peripheral>
                </peripherals>
                """, StringComparison.Ordinal);
        var result = Translate(xml);
        Assert.Null(result.Output);
        Assert.Equal(12, result.Losses.Count);
        Assert.Equal(12, result.Losses.Select(loss => loss.Path).Distinct().Count());
        Assert.Contains(result.Losses, loss => loss.Path == "THIRD_BANK_1_CHANNEL_1_STATUS.PENDING");
        Assert.All(result.Losses, loss => Assert.Equal(new SourceSpan(Source, 34, 16), loss.Location));
    }

    [Fact]
    public void PeripheralOverridePointsAtTheWinningMaskOnly()
    {
        string xml = Example("inherited.svd").Replace("<baseAddress>0x300</baseAddress>",
            "<baseAddress>0x300</baseAddress>\n      <resetMask>0</resetMask>", StringComparison.Ordinal);
        var result = Translate(xml);
        Assert.Null(result.Output);
        Assert.Equal(4, result.Losses.Count);
        Assert.All(result.Losses, loss =>
        {
            Assert.StartsWith("MIRROR_", loss.Path);
            Assert.Equal(new SourceSpan(Source, 48, 8), loss.Location);
        });
    }

    [Fact]
    public void IpXactResetMaskReportsTheSourceTokenForBothInstances()
    {
        using var unmasked = new MemoryStream(Encoding.UTF8.GetBytes(Example("nested.ipxact.xml")));
        var clean = TranslationRegistry.Standard().Translate(unmasked, "ipxact", "exchange", new(Source));
        Assert.True(clean.Success, clean.Error);
        Assert.Empty(clean.Losses);
        string xml = Example("nested.ipxact.xml").Replace("</value>", "</value>\n              <mask>0</mask>",
            StringComparison.Ordinal);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var result = TranslationRegistry.Standard().Translate(input, "ipxact", "exchange", new(Source));
        Assert.Null(result.Output);
        Assert.Equal(new[] { "TIMER_CHANNEL_0_STATUS.PENDING", "TIMER_CHANNEL_1_STATUS.PENDING" },
            result.Losses.Select(x => x.Path));
        Assert.All(result.Losses, loss => Assert.Equal(new SourceSpan(Source, 28, 16), loss.Location));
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
        Assert.Equal(6, rejected.Losses.Count(item => item.Property is "offset" or "size" or "usage"));
        var protection = rejected.Losses.Where(item => item.Property == "protection").ToArray();
        Assert.Equal(new[]
        {
            "timers", "timers.TIMER", "timers.TIMER.addressBlock@0", "timers.TIMER.addressBlock@128",
            "timers.TIMER.BANK_%s", "timers.TIMER.BANK_%s.CHANNEL_%s", "timers.TIMER.BANK_%s.CHANNEL_%s.STATUS"
        }, protection.Select(item => item.Path));
        Assert.All(protection, item =>
        {
            Assert.Equal("protection", item.Property);
            Assert.Equal("omitted", item.Replacement);
            Assert.NotNull(item.Location);
        });
    }

    [Fact]
    public void DeviceDeclarationsUseTheirOwnLocationsAndSurviveLossReview()
    {
        var xml = Example("device.svd");
        var result = Translate(xml);
        Assert.Null(result.Output);
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(20, result.Losses.Count);
        void Check(string path, string property, string value, int line, int column)
        {
            var item = Assert.Single(result.Losses, x => x.Path == "router." + path && x.Property == property);
            Assert.Equal(value, item.Original);
            Assert.Equal("omitted", item.Replacement);
            Assert.Equal(new SourceSpan(Source, line, column), item.Location);
        }
        Check("cpu", "endian", "big", 8, 6);
        Check("cpu.sauRegionsConfig", "@enabled", "true", 11, 23);
        Check("cpu.sauRegionsConfig.region[0]", "@name", "LINK", 12, 15);
        Check("cpu.sauRegionsConfig.region[0]", "access", "n", 15, 10);
        Check("LINK.addressBlock@0", "size", "16", 30, 10);
        Check("LINK.addressBlock@16", "usage", "reserved", 36, 10);
        Check("LINK.addressBlock@16", "protection", "s", 37, 10);
        Check("LINK.interrupt.RX", "value", "7", 41, 10);
        var approved = Translate(xml, approve: true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(result.Losses.ToArray(), approved.Losses.ToArray());
    }

    [Theory]
    [InlineData("little")]
    [InlineData("big")]
    [InlineData("selectable")]
    [InlineData("other")]
    public void CpuEndianNeverMovesTheEnableBit(string order)
    {
        string xml = Example("device.svd").Replace(">big<", $">{order}<", StringComparison.Ordinal);
        var result = Translate(xml, approve: true);
        Assert.True(result.Success, result.Error);
        Assert.Equal(order, Assert.Single(result.Losses, x => x.Property == "endian").Original);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
        var register = Assert.Single(TranslationRegistry.Standard().Read("exchange", input, new()).Block.Registers);
        Assert.Equal(0x100UL, register.Offset);
        Assert.Equal(1UL, Assert.Single(register.Fields).Mask);
    }

    [Fact]
    public void RepeatedRegionAndInterruptDeclarationsRemainDistinct()
    {
        string xml = Example("device.svd")
            .Replace("</sauRegionsConfig>", """
                <region><base>0x200</base><limit>0x21F</limit><access>c</access></region>
                </sauRegionsConfig>
                """, StringComparison.Ordinal)
            .Replace("</interrupt>", """
                </interrupt><interrupt><name>TX</name><value>8</value></interrupt>
                """, StringComparison.Ordinal);
        var rejected = Translate(xml);
        Assert.Null(rejected.Output);
        Assert.Contains(rejected.Losses, x => x.Path == "router.cpu.sauRegionsConfig.region[1]" &&
            x.Property == "access" && x.Original == "c");
        Assert.Contains(rejected.Losses, x => x.Path == "router.LINK.interrupt.TX" &&
            x.Property == "value" && x.Original == "8");
        Assert.Null(Translate(xml.Replace("<name>RX</name>", "", StringComparison.Ordinal), approve: true).Output);
    }

    [InteropTool("REGFORGE_SVD_XSD")]
    public void DeviceExampleIsSchemaValidBeforeLossRejection()
    {
        var result = Translate(Example("device.svd"), schema: Environment.GetEnvironmentVariable("REGFORGE_SVD_XSD"));
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(20, result.Losses.Count);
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
