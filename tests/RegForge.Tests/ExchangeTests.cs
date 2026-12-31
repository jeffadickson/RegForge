using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using System.Xml.Schema;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Independent examples, round trips and deliberate faults for G53 through G68.</summary>
public sealed class ExchangeTests
{
    private static string Example(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", name));
    private static MemoryStream Source(string text) => new(Encoding.UTF8.GetBytes(text));
    private static ExchangeMap Read(string format, string text)
    {
        using var stream = Source(text);
        return TranslationRegistry.Standard().Read(format, stream, new());
    }
    private static TranslationResult ConvertMap(string from, string to, string text, TranslationOptions? options = null)
    {
        using var stream = Source(text);
        return TranslationRegistry.Standard().Translate(stream, from, to, options);
    }

    [Fact]
    public void IndependentlyWrittenSvdAndIpXactAgreeOnArrayStrideAndSideEffects()
    {
        var svd = Read("svd", Example("nested.svd"));
        var ip = Read("ipxact", Example("nested.ipxact.xml"));
        foreach (var map in new[] { svd, ip })
        {
            Assert.Empty(map.Losses);
            Assert.Equal(new ulong[] { 0x108, 0x118 }, map.Block.Registers.Select(r => r.Offset));
            Assert.Equal(new[] { "TIMER_CHANNEL_0_STATUS", "TIMER_CHANNEL_1_STATUS" }, map.Block.Registers.Select(r => r.Name));
            Assert.All(map.Block.Registers, r =>
            {
                Assert.Equal(2, map.PathOf(r).Parents.Length);
                Assert.Equal(FieldAccess.W1c, Assert.Single(r.Fields).Access);
                Assert.Equal(1UL, r.ResetValue);
            });
        }
        Assert.Empty(SemanticRegisterCheck.Compare(svd, ip));
    }

    [Fact]
    public void SvdKeepsWordsButDropsDeclaredIpXactApertures()
    {
        string xml = Example("nested.ipxact.xml");
        var strict = ConvertMap("ipxact", "svd", xml, new("timer.xml"));
        Assert.Null(strict.Output);
        Assert.StartsWith("TR201", strict.Error);
        Assert.Equal(3, strict.Losses.Count);
        var region = Assert.Single(strict.Losses, l => l.Path == "TIMER");
        Assert.Equal(new TranslationLoss("TIMER", "range", "64", "<missing>")
            { Location = new("timer.xml", 13, 10) }, region);
        foreach (string path in new[] { "TIMER.CHANNEL_0", "TIMER.CHANNEL_1" })
            Assert.Equal(new SourceSpan("timer.xml", 19, 12), strict.Losses.Single(l => l.Path == path).Location);
        var accepted = ConvertMap("ipxact", "svd", xml, new("timer.xml", AllowLoss: true));
        Assert.True(accepted.Success, accepted.Error);
        Assert.Equal(strict.Losses, accepted.Losses);
        Assert.Equal(new ulong[] { 0x108, 0x118 }, Read("svd", accepted.Output!).Block.Registers.Select(r => r.Offset));
        var exchange = ConvertMap("ipxact", "exchange", xml);
        var replay = ConvertMap("exchange", "svd", exchange.Output!, new("timer.json"));
        Assert.Null(replay.Output);
        Assert.Equal(3, replay.Losses.Count);
        Assert.All(replay.Losses, loss => Assert.Equal("timer.json", loss.Location?.File));
    }

    [Theory]
    [InlineData("svd", "ipxact", "nested.svd")]
    [InlineData("ipxact", "exchange", "nested.ipxact.xml")]
    [InlineData("csv", "ipxact", "channels.csv")]
    [InlineData("csv", "csv", "channels.csv")]
    [InlineData("reggen-json", "exchange", "channels.reggen.json")]
    [InlineData("sv", "csv", "channels.sv")]
    public void UnderstoodProfilesPassStrictRoundTrip(string source, string destination, string file)
    {
        var output = ConvertMap(source, destination, Example(file));
        Assert.True(output.Success, output.Error + " " + string.Join("|", output.Losses));
        Assert.Empty(output.Losses);
        if (source == "svd") Assert.Contains("registerFile", output.Output!);
    }

    [Fact]
    public void FlatTargetReportsEveryChangedPathBeforePublishing()
    {
        string original = Example("nested.svd");
        var result = ConvertMap("svd", "csv", original);
        Assert.False(result.Success);
        Assert.Null(result.Output);
        Assert.Equal(2, result.Losses.Count(d => d.Property == "path"));
        var accepted = ConvertMap("svd", "csv", original, new(AllowLoss: true));
        Assert.True(accepted.Success);
        Assert.Contains("TIMER_CHANNEL_1_STATUS", accepted.Output!);
        Assert.Equal(result.Losses, accepted.Losses);
    }

    [Fact]
    public void DynamicPropertyMetadataSurvivesExchangeAndCannotDisappearSilently()
    {
        const string text = """
            {"version":1,"name":"dev","width":32,"big":false,
             "properties":{"dev.a.ctrl.div":{"owner":"firmware","tag":7,"safe":true}},
             "registers":[{"name":"ctrl","offset":260,"width":32,
               "parents":[{"name":"a","base":256,"range":16}],
               "fields":[{"name":"div","lsb":0,"msb":7,"reset":7,"rdl":{"sw":"rw","hw":"r"}}]}]}
            """;
        var output = ConvertMap("exchange", "exchange", text);
        Assert.True(output.Success, output.Error);
        var attrs = Read("exchange", output.Output!).Properties["dev.a.ctrl.div"];
        Assert.Equal("firmware", attrs["owner"].GetString());
        Assert.Equal(7, attrs["tag"].GetInt32());
        Assert.True(attrs["safe"].GetBoolean());
        var dropped = ConvertMap("exchange", "ipxact", text);
        Assert.False(dropped.Success);
        Assert.Null(dropped.Output);
        Assert.Contains(dropped.Losses, x => x.Property == "owner" && x.Path == "dev.a.ctrl.div");
        Assert.False(ConvertMap("systemrdl2", "exchange", Example("channels.rdl")).Success);
    }

    [Theory]
    [InlineData("svd", "nested.svd", "<dim>2", "<dim>0")]
    [InlineData("svd", "nested.svd", "<dim>2", "<dim>999999")]
    [InlineData("svd", "nested.svd", "dimIncrement>16", "dimIncrement>0")]
    [InlineData("svd", "nested.svd", "oneToClear", "arbitrary")]
    [InlineData("svd", "nested.svd", "0xFFFFFFFF", "0")]
    [InlineData("svd", "nested.svd", "<register>", "<register derivedFrom=\"STATUS\">")]
    [InlineData("ipxact", "nested.ipxact.xml", "1685-2014", "1685-2022")]
    [InlineData("ipxact", "nested.ipxact.xml", "<range>0x40", "<range>4")]
    [InlineData("ipxact", "nested.ipxact.xml", "<bitWidth>1", "<bitWidth>0")]
    [InlineData("csv", "channels.csv", "LSB", "MSB")]
    [InlineData("csv", "channels.csv", "15,8", "32,8")]
    [InlineData("csv", "channels.csv", "Read,4", "Read,256")]
    [InlineData("reggen-json", "channels.reggen.json", "0x10", "0x1")]
    [InlineData("reggen-json", "channels.reggen.json", "\"compact\": false", "\"compact\": true, \"regwen_multi\": true")]
    [InlineData("reggen-json", "channels.reggen.json", "\"resval\": 4", "\"resval\": \"xx\"")]
    public void InvalidInputCannotProducePartialOutput(string format, string file, string before, string after)
    {
        string original = Example(file);
        Assert.Contains(before, original);
        var result = ConvertMap(format, "exchange", original.Replace(before, after));
        Assert.False(result.Success, result.Output);
        Assert.Null(result.Output);
    }

    [Fact]
    public void SemanticOracleDetectsMutatedAccessAddressResetAndMissingWord()
    {
        var baseline = Read("csv", Example("channels.csv"));
        var mutation = Read("csv", Example("channels.csv"));
        mutation.Block.Registers[0].Fields[0].Access = FieldAccess.Ro;
        mutation.Block.Registers[0].Fields[1].ResetValue ^= 1;
        mutation.Block.Registers[0].Offset += 8;
        mutation.Block.Registers.RemoveAt(1);
        var differences = SemanticRegisterCheck.Compare(baseline, mutation);
        foreach (var key in new[] { "sw", "reset", "offset", "register" })
            Assert.Contains(differences, d => d.Property == key);
    }

    [Fact]
    public void HdlParserOnlyRecognizesActualLineComments()
    {
        const string hdl = """
            // @regforge_block name="unit"
            string s = "logic invented; // @regforge rw";
            /* logic ignored; // @regforge rw
            logic ignored2; // @regforge rw */
            logic [6:0] live; // @regforge rw reset=7
            """;
        var (map, diags) = SpecImporters.ParseHdlAnnotations(hdl);
        Assert.Empty(diags);
        var signal = Assert.Single(map.Registers);
        Assert.Equal("LIVE", signal.Name);
        Assert.Equal(7UL, signal.ResetValue);
        Assert.Equal(5, signal.Span!.Value.Line);
        foreach (string suffix in new[] { "// @regforge ro", "logic x; // @regforge rw offset=0xG",
            "logic [4294967295:0] x; // @regforge rw", "logic x; // @regforge bad" })
            Assert.Contains(SpecImporters.ParseHdlAnnotations(hdl + "\n" + suffix).Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void WorkbookUsesCellReferencesAndRejectsFormulaCaches()
    {
        using var book = Workbook(false);
        var map = TranslationRegistry.Standard().Read("xlsx", book, new());
        Assert.True(book.CanRead);
        Assert.Equal(0x8000000000000001UL, map.Block.Registers.Single().ResetValue);
        using var formula = Workbook(true);
        var failed = TranslationRegistry.Standard().Translate(formula, "xlsx", "csv");
        Assert.False(failed.Success);
        Assert.Contains("formula cell", failed.Error!);
    }

    [Theory]
    [InlineData("CTRL", "0x8000000000000001", null)]
    [InlineData("MISSING", "0x8000000000000001", "Map!I9")]
    [InlineData("CTRL", "NaN", "Map!H2")]
    public void SpreadsheetCopiesInheritTypedFieldsAndRetainCellReferences(string template, string reset, string? badCell)
    {
        using var book = Workbook(false);
        using (var zip = new ZipArchive(book, ZipArchiveMode.Update, true))
        {
            var entry = zip.GetEntry("xl/worksheets/sheet1.xml")!;
            XDocument doc;
            using (var input = entry.Open()) doc = XDocument.Load(input);
            var worksheet = doc.Root!;
            XNamespace ns = worksheet.Name.Namespace;
            XElement Cell(string id, string text, string type = "str") =>
                new(ns + "c", new XAttribute("r", id), new XAttribute("t", type), new XElement(ns + "v", text));
            var rows = worksheet.Element(ns + "sheetData")!;
            rows.Elements().First().Add(Cell("I1", "CopyOf"));
            rows.Descendants(ns + "c").Single(c => (string?)c.Attribute("r") == "H2").Element(ns + "v")!.Value = reset;
            rows.Add(new XElement(ns + "row", new XAttribute("r", 9),
                Cell("A9", "64", "n"), Cell("B9", "8", "n"), Cell("C9", "SECOND"), Cell("I9", template)));
            using var output = entry.Open();
            output.SetLength(0);
            doc.Save(output);
        }
        book.Position = 0;
        var result = TranslationRegistry.Standard().Translate(book, "xlsx", "exchange", new("typed.xlsx"));
        if (badCell != null)
        {
            Assert.Null(result.Output);
            Assert.Contains(badCell, result.Error!);
            return;
        }
        Assert.True(result.Success, result.Error);
        var regs = Read("exchange", result.Output!).Block.Registers;
        Assert.Equal(new ulong[] { 0, 8 }, regs.Select(r => r.Offset));
        Assert.All(regs, r => Assert.Equal(0x8000000000000001UL, r.ResetValue));
        Assert.Equal("SECOND", regs[1].Name);
    }

    internal static MemoryStream Workbook(bool formula)
    {
        // Minimal hand-authored OPC parts. The first row names columns, one shared string
        // supplies the register name and the high-bit reset is intentionally a text cell.
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            void Entry(string path, string content)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write(content);
            }
            const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            Entry("xl/workbook.xml", $"<workbook xmlns=\"{ns}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Map\" r:id=\"rId1\"/></sheets></workbook>");
            Entry("xl/_rels/workbook.xml.rels", "<Relationships><Relationship Id=\"rId1\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Entry("xl/sharedStrings.xml", $"<sst xmlns=\"{ns}\"><si><t>CTRL</t></si></sst>");
            string[] columns = ["DataWidth", "RegOffset", "Register", "Field", "MSB", "LSB", "SWAccess", "FieldReset"];
            string header = string.Concat(columns.Select((name, i) => $"<c r=\"{(char)('A' + i)}1\" t=\"inlineStr\"><is><t>{name}</t></is></c>"));
            string expression = formula ? "<f>42</f>" : "";
            Entry("xl/worksheets/sheet1.xml", $$"""
                <worksheet xmlns="{{ns}}"><sheetData>
                    <row r="1">{{header}}</row>
                    <row r="2"><c r="A2"><v>64</v></c><c r="B2"><v>0</v></c>
                    <c r="C2" t="s"><v>0</v></c><c r="D2" t="str"><v>DATA</v></c>
                    <c r="E2"><v>63</v></c><c r="F2"><v>0</v></c>
                    <c r="G2" t="str"><v>Rw</v></c><c r="H2" t="str">{{expression}}<v>0x8000000000000001</v></c></row>
                </sheetData></worksheet>
                """);
        }
        stream.Position = 0;
        return stream;
    }

    [Fact]
    public void SuppliedSchemaIsEnforcedEvenWhenInstanceSuggestsOtherwise()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xsd");
        try
        {
            File.WriteAllText(path, """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="test" type="xs:unsignedInt"/>
                </xs:schema>
                """);
            MapSchema.Validate(XDocument.Parse("<test>17</test>"), path);
            Assert.Throws<XmlSchemaException>(() => MapSchema.Validate(XDocument.Parse("<test>-1</test>"), path));
            var failed = ConvertMap("csv", "svd", Example("channels.csv"), new(Schema: path));
            Assert.False(failed.Success);
            Assert.Null(failed.Output);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void DeviceTreeUsesTwoCellsForBothValuesAndRejectsOverlap()
    {
        PlatformExports.Device timer = new("tile.timer", "acme,timer", 0x123456780UL, 0x1000);
        string result = PlatformExports.DeviceTree([timer]);
        Assert.Contains("timer@123456780", result);
        Assert.Contains("<0x1 0x23456780 0x0 0x1000>", result);
        Assert.Throws<InvalidDataException>(() => PlatformExports.DeviceTree([timer, timer with { Name = "other" }]));
        Assert.Throws<InvalidDataException>(() => PlatformExports.DeviceTree([timer with { Compatible = "missing-vendor" }]));
    }

    [Theory]
    [InlineData("vivado", "ipx::check_integrity", "channels_axi4_lite.sv")]
    [InlineData("platform-designer", "add_interface s_axi axi4lite end", "s_axi_wdata wdata Input 32")]
    public void VendorRecipesReferToAuditedAxiWrapper(string format, string expected, string signal)
    {
        var output = ConvertMap("rfg", format, Example("channels.rfg"));
        Assert.True(output.Success, output.Error);
        Assert.Contains(expected, output.Output!);
        Assert.Contains(signal, output.Output!);
        Assert.Contains("channels_regblock.sv", output.Output!);
        if (format == "vivado")
        {
            Assert.DoesNotContain("-in_memory", output.Output!);
            Assert.Contains("create_project rf_package $work", output.Output!);
            Assert.Contains("module channels_axi4_lite_ip (", output.Output!);
            Assert.Contains("output wire [31:0] s_axi_rdata", output.Output!);
            Assert.Contains(".state_busy_i(state_busy_i)", output.Output!);
            Assert.Contains("ipx::get_ports -of_objects $core]] != 28", output.Output!);
        }
    }

    [Theory]
    [InlineData(531)]
    [InlineData(654)]
    [InlineData(912)]
    public void ShuffledRowsKeepAddressesAndResetBitsAcrossXml(int seed)
    {
        var rng = new Random(seed);
        var rows = Enumerable.Range(0, 48).Select(i => (index: i, value: (uint)rng.NextInt64(1L << 32))).ToArray();
        rng.Shuffle(rows.AsSpan());
        var text = new StringBuilder("RegOffset,Register,Field,LSB,MSB,SWAccess,FieldReset\n");
        foreach (var row in rows)
            text.AppendLine($"0x{4 * row.index:X},R{row.index},VALUE,0,31,rw,0x{row.value:X}");
        foreach (var target in new[] { "svd", "ipxact" })
        {
            var result = ConvertMap("csv", target, text.ToString());
            Assert.True(result.Success, result.Error);
            var actual = Read(target, result.Output!).Block.Registers.ToDictionary(r => r.Name);
            foreach (var row in rows)
            {
                var found = actual["R" + row.index];
                Assert.Equal((ulong)row.index * 4, found.Offset);
                Assert.Equal((ulong)row.value, found.ResetValue);
            }
        }
    }

    [Fact]
    public void UnsupportedXmlCannotHideASecondRegisterOrInjectContent()
    {
        string text = Example("nested.svd");
        var dtd = text.Replace("<device ", "<!DOCTYPE device [<!ENTITY test 'extra'>]><device ");
        var mixed = text.Replace("<register>", "<register xmlns=\"other\">");
        foreach (var invalid in new[] { dtd, mixed })
            Assert.False(ConvertMap("svd", "exchange", invalid, new(AllowLoss: true)).Success);
    }

    [InteropTool("REGFORGE_SVD_XSD", "REGFORGE_IPXACT_XSD")]
    public void ExternalSchemasAcceptFixturesAndBothGeneratedDirections()
    {
        string svd = Environment.GetEnvironmentVariable("REGFORGE_SVD_XSD")!;
        string ip = Environment.GetEnvironmentVariable("REGFORGE_IPXACT_XSD")!;
        var forward = ConvertMap("svd", "ipxact", Example("nested.svd"), new(InputSchema: svd, Schema: ip));
        Assert.True(forward.Success, forward.Error);
        var reverse = ConvertMap("ipxact", "svd", Example("nested.ipxact.xml"), new(InputSchema: ip, Schema: svd, AllowLoss: true));
        Assert.True(reverse.Success, reverse.Error);
        Assert.Equal(3, reverse.Losses.Count(l => l.Property == "range"));
        var bad = ConvertMap("svd", "ipxact", Example("nested.svd").Replace("1.3\"", "not-a-decimal\""), new(InputSchema: svd));
        Assert.False(bad.Success);
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void RealCompilerExpandsParameterizedArrayAndUserProperties()
    {
        var output = ConvertMap("systemrdl2", "exchange", Example("channels.rdl"),
            new(Tool: Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"), Top: "channels"));
        Assert.True(output.Success, output.Error);
        var result = Read("exchange", output.Output!);
        Assert.Equal(new ulong[] { 0x104, 0x114 }, result.Block.Registers.Select(r => r.Offset));
        Assert.All(result.Block.Registers, r => Assert.Equal(7UL, r.ResetValue));
        Assert.Equal(2, result.Properties.Values.Count(values =>
            values.TryGetValue("owner", out var owner) && owner.GetString() == "firmware"));
    }

    [Fact]
    public void WideCommitAndSnapshotMetadataArePartOfTheComparedAbi()
    {
        const string text = """
            @regblock(name = "pairs", data_width = 32, auto_health = false)
            block pairs {
                @reg(width = 64, offset = 0, commit_group = "LIMIT")
                reg TARGET { field LEVEL [63:0] : rw = 0 }
                @reg(width = 64, offset = 8, snapshot_group = "SAMPLE")
                reg TIMEBASE { field VALUE [63:0] : ro = 0, hw = w }
            }
            """;
        var exchange = ConvertMap("rfg", "exchange", text);
        Assert.True(exchange.Success, exchange.Error);
        var flatten = ConvertMap("exchange", "csv", exchange.Output!);
        Assert.False(flatten.Success);
        Assert.Contains(flatten.Losses, d => d.Property == "commit_group");
        Assert.Contains(flatten.Losses, d => d.Property == "snapshot_group");
        Assert.Contains(flatten.Losses, d => d.Property == "wide_group");
    }

    [Theory]
    [InlineData("gated", "alias", "read_when", "write_when")]
    [InlineData("indexed", "indexed_bank", "index_by", "bank_name", "bank_index")]
    public void SourceRelationshipsSurviveExchangeAndCannotDisappearInFlatRows(string example, params string[] properties)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "relationships", example + ".rfg");
        var source = File.ReadAllText(path);
        var preserved = ConvertMap("rfg", "exchange", source);
        Assert.True(preserved.Success, preserved.Error + " " + string.Join("|", preserved.Losses));
        var flattened = ConvertMap("exchange", "csv", preserved.Output!);
        Assert.False(flattened.Success);
        Assert.Null(flattened.Output);
        foreach (string property in properties)
            Assert.Contains(flattened.Losses, x => x.Property == property);
    }

    [Fact]
    public void CommandRejectsLossBeforeReplacingAnExistingOutput()
    {
        var folder = Directory.CreateTempSubdirectory("regforge-translate-");
        try
        {
            var source = Path.Combine(folder.FullName, "timer.svd");
            var output = Path.Combine(folder.FullName, "registers.csv");
            File.WriteAllText(source, Example("nested.svd"));
            File.WriteAllText(output, "reviewed image");
            string[] command = ["translate", source, "--to", "csv", "-o", output];
            Assert.NotEqual(0, Cli.Program.Main(command));
            Assert.Equal("reviewed image", File.ReadAllText(output));
            Assert.Equal(0, Cli.Program.Main([.. command, "--allow-loss"]));
            Assert.Contains("TIMER_CHANNEL_1_STATUS", File.ReadAllText(output));
            Assert.Empty(folder.GetFiles(".translate-*"));
            Assert.Equal(Example("nested.svd"), File.ReadAllText(source));
        }
        finally { folder.Delete(true); }
    }

    private sealed class Custom : IRegisterImporter, IRegisterExporter
    {
        public string Format => "test";
        public ExchangeMap Read(Stream source, TranslationOptions options) => ExchangeTests.Read("csv", Example("channels.csv"));
        public string Write(ExchangeMap model, TranslationOptions options) => model.Block.Name;
    }

    [Fact]
    public void ThirdPartyAdapterRegistersWithoutChangingBuiltins()
    {
        var registry = TranslationRegistry.Standard();
        var plugin = new Custom();
        registry.AddImporter(plugin);
        registry.AddExporter(plugin);
        Assert.Throws<ArgumentException>(() => registry.AddImporter(plugin));
        Assert.DoesNotContain(plugin.Format, TranslationRegistry.Standard().Inputs);
        using var stream = Source("");
        var result = registry.Translate(stream, "test", "test");
        Assert.True(result.Success, result.Error);
        Assert.Equal("channels", result.Output);
    }
}

/// <summary>Missing optional reference tools appear as skipped tests in the runner.</summary>
public sealed class InteropToolAttribute : FactAttribute
{
    /// <summary>Activate only after the caller explicitly supplies each required external path.</summary>
    public InteropToolAttribute(params string[] names)
    {
        foreach (var name in names)
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name))) Skip = "Supply " + name + " to enable the external reference test.";
    }
}
