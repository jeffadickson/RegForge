using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Verify the ledger against source declarations, including approved conversions.</summary>
public sealed class LossBoundaryTests
{
    private static string Example(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", file)).ReplaceLineEndings("\n");

    private static TranslationResult Convert(string source, string from, bool approve = false)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(source));
        return TranslationRegistry.Standard().Translate(input, from, "exchange", new("sensor", AllowLoss: approve));
    }

    [Theory]
    [InlineData("rfg")]
    [InlineData("cameo")]
    public void UnusedAssignmentsRetainIndependentSourceKeys(string from)
    {
        const string source = """
            @regblock(name = "sensor", auto_health = false,
              telemetry = 77)
            block sensor {
              @reg(offset = 0, owner = "review")
              reg CTRL { field RUN [0] : rw = 0 }
            }
            """;
        var strict = Convert(source, from);
        Assert.Null(strict.Output);
        Assert.StartsWith("TR201", strict.Error);
        Assert.Equal(2, strict.Losses.Count);
        Assert.Equal(new TranslationLoss("sensor", "regblock.telemetry", "77", "omitted")
            { Location = new("sensor", 2, 3) }, strict.Losses[0]);
        Assert.Equal(new TranslationLoss("sensor", "reg.owner", "review", "omitted")
            { Location = new("sensor", 4, 20) }, strict.Losses[1]);
        var approved = Convert(source, from, true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(strict.Losses, approved.Losses);
        Assert.Empty(Convert(approved.Output!, "exchange").Losses);
        Assert.Null(Convert(source.Replace("owner =", "offset ="), from, true).Output);
    }

    [Fact]
    public void AddressingAndBusChoicesSurviveExchangeAndInvalidValuesFailClosed()
    {
        const string text = """
            @regblock(name = "sensor", auto_health = false, addr_width = 16, addr_stride = 16, bus = "direct")
            block sensor {
              @reg(offset = 0, external = true)
              reg CTRL { field RUN [0] : rw = 0 }
            }
            """;
        var written = Convert(text, "rfg");
        Assert.True(written.Success, written.Error);
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(written.Output!));
        var block = TranslationRegistry.Standard().Read("exchange", bytes, new()).Block;
        Assert.Equal(16, block.AddrWidth);
        Assert.Equal(16UL, block.AddrStride);
        Assert.Equal(BusProtocol.Direct, Assert.Single(block.Buses));
        Assert.True(Assert.Single(block.Registers).IsExternal);
        var invalid = Convert(text.Replace("external = true", "external = \"true\""), "rfg", true);
        Assert.Null(invalid.Output);
        Assert.Contains("reg.external", invalid.Error);
        Assert.Null(Convert(written.Output!.Replace("\"Direct\"", "\"Bogus\""), "exchange", true).Output);
    }

    [Fact]
    public void FlatWrapperCannotHideReservedBytesOrConflictingFieldDefinitions()
    {
        string xml = Example("nested.ipxact.xml").Replace(">TIMER<", ">timers_regs<").Replace(">0x100<", ">0<");
        var strict = Convert(xml, "ipxact");
        Assert.Null(strict.Output);
        Assert.Equal(new SourceSpan("sensor", 13, 10), Assert.Single(strict.Losses).Location);
        Assert.True(Convert(xml, "ipxact", true).Success);
        Assert.Null(Convert(xml.Replace(">0x40<", ">4<"), "ipxact", true).Output);
        Assert.Null(Convert(xml.Replace("<bitOffset>", "<bitRange>[7:7]</bitRange><bitOffset>"), "ipxact", true).Output);
        Assert.Null(Convert(xml.Replace("<modifiedWriteValue>", "<modifiedWriteValues>oneToSet</modifiedWriteValues><modifiedWriteValue>"), "ipxact", true).Output);
    }

    [Fact]
    public void RegisterAndFieldSemanticsCannotDisappearFromExchange()
    {
        string text = Example("loss-review.rfg");
        var result = Convert(text, "rfg");
        Assert.Null(result.Output);
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(new[] { "kind", "saturate", "format", "scrub", "scrub_mode", "scrub_period" },
            result.Losses.Select(l => l.Property));
        Assert.All(result.Losses, l => Assert.Equal("sensor", l.Location?.File));
        Assert.Equal(new SourceSpan("sensor", 3, 40), result.Losses.Single(l => l.Property == "saturate").Location);
        Assert.Equal(new SourceSpan("sensor", 4, 54), result.Losses.Single(l => l.Property == "format").Location);
        Assert.Equal(new SourceSpan("sensor", 5, 69), result.Losses.Single(l => l.Property == "scrub_period").Location);
        Assert.Equal("8", result.Losses.Single(l => l.Property == "scrub_period").Original);
        Assert.Equal("COUNT.VALUE", result.Losses.Single(l => l.Property == "format").Path);
        var approved = Convert(text, "rfg", true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(result.Losses, approved.Losses);
    }

    [Theory]
    [InlineData("svd", "nested.svd", "modifiedWriteValues")]
    [InlineData("ipxact", "nested.ipxact.xml", "modifiedWriteValue")]
    public void XmlPropertyAndAttributeAreReportedOnceAtTheirOriginalDefinition(string from, string file, string effect)
    {
        string xml = Example(file);
        string marker = "<" + effect + ">";
        int line = xml[..xml.IndexOf(marker, StringComparison.Ordinal)].Count(c => c == '\n') + 2;
        xml = xml.Replace(marker, "\n    <writeLatency>3</writeLatency>\n    <flag xmlns=\"urn:vendor\">yes</flag>\n" + marker)
            .Replace("<field>", "<field sticky=\"true\">");
        var result = Convert(xml, from);
        Assert.Null(result.Output);
        Assert.Equal(3, result.Losses.Count);
        Assert.Equal(new SourceSpan("sensor", line, 6), result.Losses.Single(l => l.Property == "writeLatency").Location);
        Assert.Equal(new SourceSpan("sensor", line + 1, 6), result.Losses.Single(l => l.Property == "{urn:vendor}flag").Location);
        Assert.EndsWith("STATUS.PENDING", result.Losses.Single(l => l.Property == "@sticky").Path);
        var approved = Convert(xml, from, true);
        Assert.True(approved.Success, approved.Error);
        Assert.Equal(result.Losses, approved.Losses);
    }
}
