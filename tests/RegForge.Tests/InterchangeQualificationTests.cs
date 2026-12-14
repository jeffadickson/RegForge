using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Independent address arithmetic, effects and negative controls for G53–G67.</summary>
public sealed class InterchangeQualificationTests
{
    private static string Example(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", file));

    private static TranslationResult Translate(string from, string to, string text, TranslationOptions? options = null)
    {
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(bytes, from, to, options ?? new("board." + from));
    }

    private static ExchangeMap Read(string format, string text)
    {
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Read(format, bytes, new("board." + format));
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void RegisterProtectionUsesDeclaredRegisterProperties()
    {
        var tool = Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON");
        foreach (var (file, name) in new[] { ("../04_sensor_hub.rdl", "sensor_hub"), ("../translators/peakrdl_spi.rdl", "peakrdl_spi") })
        {
            var options = new TranslationOptions(file, Tool: tool, Top: name);
            string original = Example(file);
            var compiled = Translate("systemrdl2", "exchange", original, options);
            Assert.True(compiled.Success, compiled.Error);
            Assert.Equal("parity_even", Read("exchange", compiled.Output!).Properties[name + ".CTRL"]["rf_hardening"].GetString());
            var broken = original.Replace("rf_hardening = \"parity_even\";", "paritycheck = true;");
            Assert.Null(Translate("systemrdl2", "exchange", broken, options).Output);
        }

        var block = Read("rdl", Example("../translators/peakrdl_spi.rdl")).Block;
        block.Registers[0].Hardening = HardeningKind.ParityOdd;
        string emitted = UtilityTranslators.EmitSystemRdl(block);
        var result = Translate("systemrdl2", "exchange", emitted, new("export.rdl", Tool: tool));
        Assert.True(result.Success, result.Error);
        Assert.Equal("parity_odd", Read("exchange", result.Output!).Properties["peakrdl_spi.CTRL"]["rf_hardening"].GetString());
    }

    [Fact]
    public void NativeRegisterProtectionRoundTripsAndRejectsUnknownModes()
    {
        var block = Read("rdl", Example("../translators/peakrdl_spi.rdl")).Block;
        foreach (var mode in Enum.GetValues<HardeningKind>())
        {
            block.Registers[0].Hardening = mode;
            string emitted = UtilityTranslators.EmitSystemRdl(block);
            Assert.Equal(mode, Read("rdl", emitted).Block.Registers[0].Hardening);
        }
        string source = Example("../translators/peakrdl_spi.rdl");
        Assert.Null(Translate("rdl", "exchange", source.Replace("parity_even", "unknown")).Output);
        Assert.Null(Translate("rdl", "exchange", source.Replace("component = reg", "component = field")).Output);
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void ElaboratedTypesDefaultsAndOverridesMatchIndependentGrid()
    {
        var options = new TranslationOptions("hierarchy.rdl", Tool: Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"), Top: "fabric");
        string source = Example("hierarchy.rdl");
        var export = Translate("systemrdl2", "exchange", source, options);
        Assert.True(export.Success, export.Error);
        var model = Read("exchange", export.Output!);
        Assert.Equal(4, model.Block.Registers.Count);
        for (int tile = 0; tile < 2; ++tile)
        for (int port = 0; port < 2; ++port)
        {
            var register = model.Block.Registers.Single(r => r.Name == $"TILE_{tile}_PORT_{port}_CTRL");
            Assert.Equal((ulong)(0x124 + 0x100 * tile + 0x10 * port), register.Offset);
            Assert.Equal(0x107UL, register.ResetValue);
            string path = $"fabric.TILE[{tile}].PORT[{port}].CTRL";
            Assert.Equal(2, model.Properties[path]["channel_count"].GetInt32());
            Assert.Equal("firmware", model.Properties[path + ".RATE"]["owner"].GetString());
            Assert.Equal("logic", model.Properties[path + ".MODE"]["owner"].GetString());
        }
        foreach (string broken in new[]
        {
            source.Replace("channel_count;", "channel_count = \"bad\";"),
            source.Replace("component = field;", "component = reg;"),
            source.Replace("owner = \"logic\";", "unknown_property = \"logic\";"),
            source.Replace(" += 0x100", " += 0x4")
        })
        {
            var failure = Translate("systemrdl2", "exchange", broken, options);
            Assert.NotNull(failure.Error);
            Assert.Null(failure.Output);
        }
    }

    [Fact]
    public void InheritedBlocksAndNestedArraysHaveLocalAndEffectiveByteAddresses()
    {
        string svd = Example("inherited.svd");
        var xml = Translate("svd", "ipxact", svd);
        Assert.True(xml.Success, xml.Error);
        VerifyComponent(xml.Output!);
        var reverse = Translate("ipxact", "svd", xml.Output!);
        Assert.True(reverse.Success, reverse.Error);
        foreach (var map in new[] { Read("svd", svd), Read("ipxact", xml.Output!), Read("svd", reverse.Output!) })
        {
            Assert.Equal(8, map.Block.Registers.Count);
            for (int peripheral = 0; peripheral < 2; peripheral++)
            for (int bank = 0; bank < 2; bank++)
            for (int port = 0; port < 2; port++)
            {
                string alias = peripheral == 0 ? "TIMER" : "MIRROR";
                var r = map.Block.Registers.Single(r => r.Name == $"{alias}_BANK_{bank}_CHANNEL_{port}_STATUS");
                ulong start = (ulong)(0x100 + 512 * peripheral);
                ulong local = (ulong)(16 + 64 * bank);
                Assert.Equal(start + local + (ulong)(8 + 16 * port), r.Offset);
                Assert.Equal(new[] { alias, $"BANK_{bank}", $"CHANNEL_{port}" }, map.PathOf(r).Parents.Select(p => p.Name));
                var field = Assert.Single(r.Fields);
                Assert.Equal(FieldAccess.W1c, field.Access);
                Assert.Equal(1UL, field.ResetValue);
            }
        }
        foreach (string bad in new[] { "MIRROR", "MISSING" })
            Assert.Null(Translate("svd", "ipxact", svd.Replace("derivedFrom=\"TIMER\"", $"derivedFrom=\"{bad}\"")).Output);
        Assert.Null(Translate("ipxact", "exchange", xml.Output!.Replace(">0x300<", ">0x100<")).Output);
        Assert.Null(Translate("ipxact", "exchange", xml.Output!.Replace(">0x6C<", ">0x4<")).Output);
    }

    // Deliberately consume XML directly, without using RegisterXml or its address calculator.
    private static void VerifyComponent(string xml)
    {
        XNamespace ns = "http://www.accellera.org/XMLSchema/IPXACT/1685-2014";
        var blocks = XDocument.Parse(xml).Descendants(ns + "addressBlock").ToArray();
        Assert.Equal(new[] { "TIMER", "MIRROR" }, blocks.Select(b => b.Element(ns + "name")!.Value));
        ulong Hex(XElement e, string key) => ulong.Parse(e.Element(ns + key)!.Value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        foreach (var block in blocks)
        {
            Assert.Equal(block == blocks[0] ? 0x100UL : 0x300UL, Hex(block, "baseAddress"));
            Assert.Equal(0x6CUL, Hex(block, "range"));
            var banks = block.Elements(ns + "registerFile").ToArray();
            Assert.Equal(new ulong[] { 16, 80 }, banks.Select(b => Hex(b, "addressOffset")));
            foreach (var bank in banks)
            {
                var channels = bank.Elements(ns + "registerFile").ToArray();
                Assert.Equal(new ulong[] { 4, 20 }, channels.Select(c => Hex(c, "addressOffset")));
                foreach (var channel in channels)
                {
                    var word = Assert.Single(channel.Elements(ns + "register"));
                    Assert.Equal(4UL, Hex(word, "addressOffset"));
                    var field = Assert.Single(word.Elements(ns + "field"));
                    Assert.Equal("PENDING", field.Element(ns + "name")!.Value);
                    Assert.Equal("oneToClear", field.Element(ns + "modifiedWriteValue")!.Value);
                    Assert.Equal(1UL, Hex(field.Descendants(ns + "reset").Single(), "value"));
                }
            }
        }
    }

    [InteropTool("REGFORGE_SVD_XSD", "REGFORGE_IPXACT_XSD")]
    public void TwoBlocksPassBothSchemasAndRejectBadRegisterSizes()
    {
        string? svd = Environment.GetEnvironmentVariable("REGFORGE_SVD_XSD");
        string? ip = Environment.GetEnvironmentVariable("REGFORGE_IPXACT_XSD");
        var xml = Translate("svd", "ipxact", Example("inherited.svd"), new(InputSchema: svd, Schema: ip));
        Assert.True(xml.Success, xml.Error);
        VerifyComponent(xml.Output!);
        var back = Translate("ipxact", "svd", xml.Output!, new(InputSchema: ip, Schema: svd));
        Assert.True(back.Success, back.Error);
        var doc = XDocument.Parse(xml.Output!);
        doc.Descendants().First(x => x.Name.LocalName == "width").Remove();
        Assert.ThrowsAny<System.Xml.Schema.XmlSchemaException>(() => MapSchema.Validate(doc, ip!));
    }

    [Theory]
    [InlineData("sv", "logic a, b; // @regforge rw")]
    [InlineData("vhd", "signal a, b : std_logic; -- @regforge rw")]
    public void AmbiguousHdlNamesHaveExactDeclarationLocations(string format, string ambiguous)
    {
        var map = Read(format, Example("channels." + format));
        Assert.Equal(new ulong[] { 0x10, 0x14 }, map.Block.Registers.Select(r => r.Offset));
        Assert.Equal(4UL, map.Block.Registers[0].ResetValue);
        Assert.Equal(FieldAccess.Ro, Assert.Single(map.Block.Registers[1].Fields).Access);
        var diag = Assert.Single(SpecImporters.ParseHdlAnnotations("\n\n  " + ambiguous, "board." + format).Diagnostics);
        Assert.Equal(new SourceSpan("board." + format, 3, 3), diag.Span);
        Assert.Null(Translate(format, "csv", "\n\n  " + ambiguous).Output);
    }

    [Fact]
    public void ClearOnWriteAndQuotedDescriptionsRoundTripAndBrokenColumnsFail()
    {
        const string columns = "RegOffset,Register,Field,MSB,LSB,SWAccess,FieldReset,Description";
        const string row = "0,CTRL,IRQ,0,0,W1c,1,\"edge, \"\"pending\"\"\"";
        string csv = columns + "\n" + row;
        var result = Translate("csv", "csv", csv);
        Assert.True(result.Success, result.Error);
        var field = Assert.Single(Assert.Single(Read("csv", result.Output!).Block.Registers).Fields);
        Assert.Equal("edge, \"pending\"", field.Description);
        Assert.Equal(FieldAccess.W1c, field.Access);
        Assert.Equal(1UL, field.ResetValue);
        foreach (var broken in new[] { csv[..^1], csv.Replace(",MSB", ""), csv.Replace("FieldReset", "Unknown"), csv.Replace("W1c", "invalid") })
            Assert.Null(Translate("csv", "csv", broken).Output);
        var copy = Read("csv", Example("typed.csv")).Block.Registers;
        Assert.Equal(2, copy.Count);
        Assert.Equal(0x120UL, copy[1].ResetValue);
        Assert.NotSame(copy[0].Fields[0], copy[1].Fields[0]);
    }

    [Fact]
    public void XmlLossLedgerLocatesEachUnsupportedPropertyBeforeOutput()
    {
        string source = Example("nested.svd").ReplaceLineEndings("\n").Replace("</device>",
            "  <vendorExtensions>first</vendorExtensions>\n  <volatile>true</volatile>\n</device>");
        int line = Array.FindIndex(source.Split('\n'), l => l.Contains("<vendorExtensions>")) + 1;
        var result = Translate("svd", "exchange", source);
        Assert.Null(result.Output);
        Assert.Equal(new[] { "vendorExtensions", "volatile" }, result.Losses.Select(l => l.Property));
        Assert.Equal(new[] { line, line + 1 }, result.Losses.Select(l => l.Location!.Value.Line));
        Assert.All(result.Losses, l => Assert.Equal("board.svd", l.Location!.Value.File));
    }

    [Fact]
    public void AllBidirectionalProfilesPreserveEffectsOrBlockUnapprovedLoss()
    {
        var registry = TranslationRegistry.Standard();
        var targets = registry.Inputs.Intersect(registry.Outputs).ToArray();
        Assert.Contains("rdl", targets);
        Assert.Contains("csv", targets);
        const string spec = """
            @regblock(name = "board", data_width = 32, auto_health = false)
            block board {
                @reg(offset = 0)
                reg CTRL { field MODE [1:0] : rw = 2, hw = r }
            }
            """;
        foreach (string target in targets)
        {
            var written = Translate("rfg", target, spec);
            Assert.True(written.Success, target + " " + written.Error + " " + string.Join("|", written.Losses));
            var returned = Translate(target, "exchange", written.Output!);
            Assert.True(returned.Success, target + " " + returned.Error);
            var reg = Assert.Single(Read("exchange", returned.Output!).Block.Registers);
            Assert.Equal(0UL, reg.Offset);
            var f = Assert.Single(reg.Fields);
            Assert.Equal((FieldAccess.Rw, 2UL, 3UL), (f.Access, f.ResetValue, f.Mask));
            Assert.Null(Translate(target, "exchange", "").Output);

            // A nonzero offset and a write-one-to-clear status bit exercise both
            // address preservation and a side effect absent from a plain RW field.
            var status = spec.Replace("offset = 0", "offset = 4").Replace("rw = 2, hw = r", "w1c = 1, hw = set");
            var effect = Translate("rfg", target, status);
            if (effect.Success)
            {
                var decoded = Assert.Single(Read(target, effect.Output!).Block.Registers);
                Assert.Equal(4UL, decoded.Offset);
                var bit = Assert.Single(decoded.Fields);
                Assert.Equal((FieldAccess.W1c, HwAccess.Set, 1UL), (bit.Access, bit.HwAccess, bit.ResetValue));
            }
            else
            {
                Assert.Null(effect.Output);
                Assert.NotEmpty(effect.Losses);
                Assert.All(effect.Losses, loss =>
                {
                    Assert.Contains(loss.Property, new[] { "offset", "access", "hw", "sw" });
                    Assert.Equal("board.rfg", loss.Location?.File);
                });
            }
        }
    }

    [Fact]
    public void DeviceTreeReferencesBoardProvidersAndRejectsUnboundInterrupts()
    {
        var project = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "interchange", "board.soc.rfg");
        var (layout, _) = RegForge.Core.Analysis.SocPlanner.Plan(project, RegForge.Cameo.SocProject.Read,
            (path, values) => RegForge.Cameo.CameoRegScriptHost.RunFromFile(path, RegForge.Core.EmitTargets.None,
                paramOverrides: values), 1);
        Assert.Equal(new ulong[] { 0x1_0000_0000, 0x1_0000_2000 },
            layout.Windows.Where(w => w.Kind == "leaf").Select(w => w.Base));
        var table = JsonSerializer.Deserialize<Dictionary<string, PlatformExports.Binding>>(Example("board.bindings.json"), JsonSerializerOptions.Web)!;
        string text = PlatformExports.DeviceTreeWithBindings(layout, table);
        Assert.Contains("reg = <0x1 0x2000 0x0 0x100>;", text);
        Assert.Contains("clocks = <&sys_clk>;", text);
        Assert.Contains("interrupts-extended = <&intc 0x8 0x1>;", text);
        table["TILE.UART"] = new("acme,uart", Interrupt: new("intc", []));
        Assert.Throws<InvalidDataException>(() => PlatformExports.DeviceTreeWithBindings(layout, table));
        table.Remove("TILE.TIMER");
        Assert.Throws<InvalidDataException>(() => PlatformExports.DeviceTreeWithBindings(layout, table));
    }
}
