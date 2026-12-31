using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using CsCheck;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Resolve loss paths to the editable cell, including inherited values.</summary>
public sealed class RowOriginTests
{
    private static string Example => Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", "located.csv");

    private static TranslationResult ConvertCsv(string text, string target, bool approve = false)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(input, "csv", target, new("map.csv", AllowLoss: approve));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TemplateOwnsPolicyAndUnitsAcrossMultilineRecords(bool approve)
    {
        var result = ConvertCsv(File.ReadAllText(Example), "csv", approve);
        Assert.Equal(approve, result.Output != null);
        Assert.Equal(4, result.Losses.Count);
        foreach (string word in new[] { "CTRL", "MIRROR" })
        {
            Assert.Equal(new SourceSpan("map.csv", 2, 10), result.Losses.Single(l =>
                l.Path == word && l.Property == "hardening").Location);
            Assert.Equal(new SourceSpan("map.csv", 3, 9), result.Losses.Single(l =>
                l.Path == word + ".DIV" && l.Property == "conversion").Location);
        }
    }

    [Fact]
    public void CopyOwnsAddressAndInheritsExplicitCellsOnly()
    {
        const string csv = """
            Block,Register,RegOffset,Field,LSB,MSB,FieldReset,SWAccess,HWAccess,EnumType,Units,Hardening,Scrub,WriteMask,Lock,ClockDomain,CDC,DataWidth,CopyOf
            chip,CTRL,0,MODE,0,1,0,Rw,Read,Mode,Hz,ParityEven,true,UpperHalf,GATE,fast,SyncFf,32,
            chip,NEXT,4,,,,,,,,,,,,,,,32,ctrl
            """;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var map = TranslationRegistry.Standard().Read("csv", stream, new("cells"));
        void At(string path, string property, int row, int column) =>
            Assert.Equal(new SourceSpan("cells", row, column), map.PropertyLocations[(path, property)]);
        At("chip", "data_width", 2, 18);
        foreach (var word in new[] { "CTRL", "NEXT" })
        {
            int row = word == "CTRL" ? 2 : 3;
            At(word, "offset", row, 3);
            At(word, "width", row, 18);
            At(word, "hardening", 2, 12);
            At(word, "scrub", 2, 13);
            At(word, "write_mask", 2, 14);
            At(word, "lock", 2, 15);
            At(word, "clock", 2, 16);
            At(word, "cdc", 2, 17);
            At(word + ".MODE", "mask", 2, 5);
            At(word + ".MODE", "reset", 2, 7);
            At(word + ".MODE", "sw", 2, 8);
            At(word + ".MODE", "hw", 2, 9);
            At(word + ".MODE", "enum", 2, 10);
            At(word + ".MODE", "conversion", 2, 11);
        }
        Assert.Equal(new SourceSpan("cells", 2, 2), map.Block.Registers[0].Span);
        Assert.Equal(new SourceSpan("cells", 2, 4), map.Block.Registers[0].Fields[0].Span);
    }

    [Fact]
    public void AccessFailureTracksColumnPermutations()
    {
        Gen.Int[0, 65535].Sample(n =>
        {
            string[] keys = ["Field", "RegOffset", "Register", "MSB", "LSB", "FieldReset", "swACCESS", "HWAccess"];
            bool hardware = (n & 1) != 0;
            string[] values = ["RUN", "0", "CTRL", "0", "0", "0", hardware ? "Rw" : "W1t", hardware ? "Set" : "Read"];
            var order = Enumerable.Range(0, keys.Length).ToArray();
            new Random(n).Shuffle(order);
            string Row(string[] cells) => string.Join(",", order.Select(i => cells[i]));
            var result = ConvertCsv(Row(keys) + "\r\n" + Row(values), "opentitan", true);
            Assert.Null(result.Output);
            Assert.StartsWith("TR200 RF212", result.Error);
            var loss = Assert.Single(result.Losses);
            Assert.Equal("access", loss.Property);
            Assert.Equal(new SourceSpan("map.csv", 2, Array.IndexOf(order, hardware ? 7 : 6) + 1), loss.Location);
        }, iter: 128, seed: "0N0XIzNsQ0O2", threads: 1);
    }

    [Fact]
    public void WorksheetUsesPhysicalCellEvenAfterSkippedRows()
    {
        using var book = ExchangeTests.Workbook(false);
        using (var archive = new ZipArchive(book, ZipArchiveMode.Update, true))
        {
            var entry = archive.GetEntry("xl/worksheets/sheet1.xml")!;
            XDocument doc;
            using (var stream = entry.Open()) doc = XDocument.Load(stream);
            var row = doc.Descendants().Last(x => x.Name.LocalName == "row");
            foreach (var reference in row.DescendantsAndSelf().Attributes("r"))
                reference.Value = reference.Value.Replace("2", "19");
            row.Elements().Single(c => (string?)c.Attribute("r") == "G19").Elements().Single().Value = "W1t";
            using var output = entry.Open();
            output.SetLength(0);
            doc.Save(output);
        }
        book.Position = 0;
        var result = TranslationRegistry.Standard().Translate(book, "xlsx", "opentitan", new("map.xlsx", Top: "Map"));
        Assert.Null(result.Output);
        Assert.Equal(new SourceSpan("map.xlsx", 19, 7), Assert.Single(result.Losses).Location);
    }

    [Fact]
    public void StrictRowLossLeavesExistingPublicationUntouched()
    {
        var folder = Directory.CreateTempSubdirectory("regforge-row-");
        try
        {
            string output = Path.Combine(folder.FullName, "result.csv");
            File.WriteAllText(output, "reviewed");
            Assert.NotEqual(0, Cli.Program.Main(["translate", Example, "--to", "csv", "-o", output]));
            Assert.Equal("reviewed", File.ReadAllText(output));
            Assert.Empty(folder.GetFiles(".translate-*"));
        }
        finally { folder.Delete(true); }
    }
}
