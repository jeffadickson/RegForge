using RegForge.Core.Generators.Docs;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Generators.Software;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Validation;

namespace RegForge.Core;

[Flags]
public enum EmitTargets : ulong
{
    None           = 0,
    Verilog        = 1UL << 0,
    Vhdl           = 1UL << 29,
    Chisel         = 1UL << 32,
    SpinalHdl      = 1UL << 33,
    Amaranth       = 1UL << 34,
    Clash          = 1UL << 35,
    CameoEmbed     = 1UL << 36,
    Axi4Lite       = 1UL << 1,
    Axi4Full       = 1UL << 30,
    TileLinkUl     = 1UL << 31,
    Apb4           = 1UL << 2,
    Uart           = 1UL << 3,
    Constraints    = 1UL << 4,
    Testbench      = 1UL << 5,
    Cocotb         = 1UL << 6,
    SharpTestBench = 1UL << 20,
    CdcBridge      = 1UL << 21,
    Risc           = 1UL << 22,
    Wishbone       = 1UL << 23,
    SpiSlave       = 1UL << 24,
    ExtChip        = 1UL << 25,
    CmsisSvd       = 1UL << 26,
    UvmRal         = 1UL << 27,
    Rust           = 1UL << 28,
    Formal         = 1UL << 7,
    Cpp            = 1UL << 8,
    CHeader        = 1UL << 9,
    /// <summary>Ordered C# and Python software callbacks for logical words and groups.</summary>
    Sequences      = 1UL << 37,
    RegMapJson     = 1UL << 10,
    Html           = 1UL << 11,
    Markdown       = 1UL << 12,
    AsciiDoc       = 1UL << 13,
    Rst            = 1UL << 14,
    Latex          = 1UL << 15,
    Csv            = 1UL << 16,
    WaveDrom       = 1UL << 17,
    IpXact         = 1UL << 18,
    Svg            = 1UL << 19,
    AllDocs        = Html | Markdown | AsciiDoc | Rst | Latex | Csv | WaveDrom | IpXact | CmsisSvd | Svg,
    All            = Verilog | Vhdl | Chisel | SpinalHdl | Amaranth | Clash | CameoEmbed | Axi4Lite | Axi4Full | TileLinkUl | Apb4 | Risc | Wishbone | Uart | SpiSlave | ExtChip | CdcBridge | Constraints | Testbench | Cocotb | SharpTestBench | Formal | UvmRal | Cpp | CHeader | Rust | RegMapJson | Sequences | AllDocs
}

public sealed record GeneratedFile(string RelativePath, string Content, string Category);

public sealed record PipelineResult(
    RegisterBlock Block,
    List<Diagnostic> Diagnostics,
    List<GeneratedFile> Files)
{
    /// <summary>Deep audit evidence, or null when compilation stopped before generation.</summary>
    public AuditReport? Audit => (Files as AuditedBatch)?.Report;

    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}

public static class RegForgePipeline
{
    public static PipelineResult RunFromFile(
        string inputPath,
        EmitTargets targets = EmitTargets.All,
        BitPackingMode? bitPackingOverride = null,
        Action<BannerConfig>? configureBanner = null,
        Dictionary<string, ulong>? paramOverrides = null, Packing.PackingSession? packing = null)
    {
        var (block, diags) = SpecImporters.LoadAuto(inputPath, paramOverrides, packing);
        if (bitPackingOverride is { } bp) block.BitPacking = bp;
        configureBanner?.Invoke(block.Banner);
        return ElaborateAndGenerate(block, diags, targets);
    }

    public static PipelineResult RunFromSource(
        string cameoRegSource,
        string fileName = "<input>",
        EmitTargets targets = EmitTargets.All,
        Dictionary<string, ulong>? paramOverrides = null, Packing.PackingSession? packing = null)
    {
        var (block, diags) = Dsl.CameoRegParser.Parse(cameoRegSource, fileName, paramOverrides, packing: packing);
        return ElaborateAndGenerate(block, diags, targets);
    }

    public static PipelineResult ElaborateAndGenerate(RegisterBlock block, List<Diagnostic> parseDiags, EmitTargets targets)
    {
        using var pipeStage = Diagnostics.RegForgeLog.Stage("pipeline");
        var allDiags = new List<Diagnostic>(parseDiags);
        using (Diagnostics.RegForgeLog.Stage("drc"))
            allDiags.AddRange(DesignRuleChecker.ElaborateAndValidate(block));

        block.Packing.Finish(block, allDiags);
        var files = new List<GeneratedFile>();
        if (allDiags.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            Diagnostics.RegForgeLog.Error("pipeline", $"Aborted generation for '{block.Name}' with {allDiags.Count(d => d.Severity == DiagnosticSeverity.Error)} error(s)");
            return new PipelineResult(block, allDiags, files);
        }

        Diagnostics.RegForgeLog.Info("pipeline", $"Generating targets for '{block.Name}' (width={block.DataWidth}, regs={block.Registers.Count}, hash=0x{block.SchemaHash:X8})");
        string pfx = block.Name;

        if (targets.HasFlag(EmitTargets.Verilog))
        {
            if (block.HasAnyParity || block.HasAnySecded || block.HasAnyTmr || block.HasAnyShadow)
                files.Add(new GeneratedFile($"rtl/{pfx}_hardening_prims.sv", HardeningPrimitives.Generate(block), "rtl"));
            if (block.HasAnyCdc || block.CdcBridge)
                files.Add(new GeneratedFile($"rtl/{pfx}_cdc_prims.sv", CdcPrimitives.Generate(block), "rtl"));
            files.Add(new GeneratedFile($"rtl/{pfx}_regblock.sv", VerilogGenerator.GenerateRegBlock(block), "rtl"));
        }

        if (targets.HasFlag(EmitTargets.CdcBridge) && block.CdcBridge)
            files.Add(new GeneratedFile($"rtl/{pfx}_cdc_bridge.sv", VerilogGenerator.GenerateCdcBusBridgeWrapper(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Vhdl))
            files.Add(new GeneratedFile($"rtl/vhdl/{pfx}_regblock.vhd", VhdlGenerator.GenerateRegBlock(block), "vhdl"));

        if (targets.HasFlag(EmitTargets.Chisel))
            files.Add(new GeneratedFile($"rtl/chisel/{pfx}_chisel.scala", EcosystemGenerators.GenerateChiselWrapper(block), "chisel"));

        if (targets.HasFlag(EmitTargets.SpinalHdl))
            files.Add(new GeneratedFile($"rtl/spinalhdl/{pfx}_spinal.scala", EcosystemGenerators.GenerateSpinalHdlWrapper(block), "spinalhdl"));

        if (targets.HasFlag(EmitTargets.Amaranth))
            files.Add(new GeneratedFile($"rtl/amaranth/{pfx}_amaranth.py", EcosystemGenerators.GenerateAmaranthWrapper(block), "amaranth"));

        if (targets.HasFlag(EmitTargets.Clash))
            files.Add(new GeneratedFile($"rtl/clash/{ToPascalStatic(pfx)}RegBlock.hs", EcosystemGenerators.GenerateClashWrapper(block), "clash"));

        if (targets.HasFlag(EmitTargets.Axi4Lite) && block.Buses.Contains(BusProtocol.Axi4Lite))
            files.Add(new GeneratedFile($"rtl/{pfx}_axi4_lite.sv", VerilogGenerator.GenerateAxi4LiteWrapper(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Axi4Full) && block.Buses.Contains(BusProtocol.Axi4Full))
            files.Add(new GeneratedFile($"rtl/{pfx}_axi4_full.sv", BusAdaptersGenerator.GenerateAxi4Full(block), "rtl"));

        if (targets.HasFlag(EmitTargets.TileLinkUl) && block.Buses.Contains(BusProtocol.TileLinkUl))
            files.Add(new GeneratedFile($"rtl/{pfx}_tlul.sv", BusAdaptersGenerator.GenerateTileLinkUl(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Apb4) && block.Buses.Contains(BusProtocol.Apb4))
            files.Add(new GeneratedFile($"rtl/{pfx}_apb4.sv", VerilogGenerator.GenerateApb4Wrapper(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Risc) && block.Buses.Contains(BusProtocol.Risc))
            files.Add(new GeneratedFile($"rtl/{pfx}_axi_to_risc.sv", BusAdaptersGenerator.GenerateAxiToRisc(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Wishbone) && block.Buses.Contains(BusProtocol.Wishbone))
            files.Add(new GeneratedFile($"rtl/{pfx}_wishbone.sv", BusAdaptersGenerator.GenerateWishbone(block), "rtl"));

        if (targets.HasFlag(EmitTargets.SpiSlave) && block.SpiSlaveEnabled)
            files.Add(new GeneratedFile($"rtl/{pfx}_spi_slave.sv", BusAdaptersGenerator.GenerateSpiSlave(block), "rtl"));

        if (targets.HasFlag(EmitTargets.ExtChip) && block.ExtChipAdapterEnabled)
            files.Add(new GeneratedFile($"rtl/{pfx}_ext_chip_adapter.sv", BusAdaptersGenerator.GenerateExtChipAdapter(block), "rtl"));

        if (targets.HasFlag(EmitTargets.Uart) && block.UartDebug.Enabled)
        {
            files.Add(new GeneratedFile($"rtl/{pfx}_uart_bridge.sv", UartDebugGenerator.GenerateUartBridge(block), "rtl"));
            files.Add(new GeneratedFile($"rtl/{pfx}_top.sv", UartDebugGenerator.GenerateDualMasterTop(block), "rtl"));
        }

        if (targets.HasFlag(EmitTargets.Constraints))
        {
            files.Add(new GeneratedFile($"constraints/{pfx}_vivado.xdc", ConstraintsGenerator.GenerateXdc(block), "constraints"));
            files.Add(new GeneratedFile($"constraints/{pfx}_portable.sdc", ConstraintsGenerator.GenerateSdc(block), "constraints"));
        }

        if (targets.HasFlag(EmitTargets.Testbench))
            files.Add(new GeneratedFile($"tb/{pfx}_tb.sv", TestbenchGenerator.Generate(block), "testbench"));

        if (targets.HasFlag(EmitTargets.Cocotb))
            files.Add(new GeneratedFile($"tb/test_{pfx}_cocotb.py", TestbenchGenerator.GenerateCocotbTest(block), "testbench"));

        if (targets.HasFlag(EmitTargets.SharpTestBench))
        {
            files.Add(new GeneratedFile($"tb/{pfx}_SharpTestBench.cs", TestbenchGenerator.GenerateSharpTestBench(block), "testbench"));
            if (block.Registers.Any(r => r.Fields.Any(f => f.HasPhysicalConversion)))
                files.Add(new GeneratedFile($"tb/{pfx}_HseUnitTests.cs", TestbenchGenerator.GenerateCSharpHseUnitTests(block), "testbench"));
        }

        if (targets.HasFlag(EmitTargets.Formal))
        {
            files.Add(new GeneratedFile($"formal/{pfx}_regblock.vfc", FormalContractGenerator.GenerateRegBlockVfc(block), "formal"));
            files.Add(new GeneratedFile($"formal/{pfx}_regblock.cameo", FormalContractGenerator.GenerateCameoRegBlock(block), "formal"));
            if (block.Buses.Contains(BusProtocol.Axi4Lite))
            {
                files.Add(new GeneratedFile($"formal/{pfx}_axi4_lite.vfc", FormalContractGenerator.GenerateAxi4LiteVfc(block), "formal"));
                files.Add(new GeneratedFile($"formal/{pfx}_axi4_lite.cameo", FormalContractGenerator.GenerateCameoAxi4Lite(block), "formal"));
            }
            if (block.HasAnyParity || block.HasAnySecded || block.HasAnyTmr || block.HasAnyShadow)
            {
                files.Add(new GeneratedFile($"formal/{pfx}_hardening.vfc", FormalContractGenerator.GenerateHardeningVfc(block), "formal"));
                foreach (var (fname, content) in FormalContractGenerator.GenerateCameoHardeningContracts(block))
                    files.Add(new GeneratedFile($"formal/{fname}", content, "formal"));
            }
            files.Add(new GeneratedFile($"formal/{pfx}_sva_bind.sv", FormalContractGenerator.GenerateSvaBind(block), "formal"));
            files.Add(new GeneratedFile($"formal/{pfx}.sby", FormalContractGenerator.GenerateSymbiYosys(block), "formal"));
        }

        if (targets.HasFlag(EmitTargets.Cpp))
        {
            string cppHeader = CppHeaderGenerator.Generate(block);
            string cppPath = $"sw/cpp/{pfx}_regs.hpp";
            allDiags.AddRange(CppStaticAllocChecker.Verify(cppHeader, cppPath));
            files.Add(new GeneratedFile(cppPath, cppHeader, "cpp"));

            if (block.Registers.Any(r => r.Fields.Any(f => f.HasPhysicalConversion)))
            {
                string cppTest = CppHeaderGenerator.GenerateUnitTests(block);
                string cppTestPath = $"sw/cpp/{pfx}_unit_tests.cpp";
                allDiags.AddRange(CppStaticAllocChecker.Verify(cppTest, cppTestPath));
                files.Add(new GeneratedFile(cppTestPath, cppTest, "cpp"));
            }
        }

        if (targets.HasFlag(EmitTargets.CameoEmbed))
            files.Add(new GeneratedFile($"sw/cameo/{pfx}_bringup.cameo", CameoEmbedGenerator.GenerateBringupScript(block), "cameo"));

        if (targets.HasFlag(EmitTargets.CHeader))
            files.Add(new GeneratedFile($"sw/c/{pfx}_regs.h", CHeaderGenerator.Generate(block), "c"));

        if (targets.HasFlag(EmitTargets.Rust))
            files.Add(new GeneratedFile($"sw/rust/{pfx}_regs.rs", EcosystemGenerators.GenerateRustNoStd(block), "rust"));

        if (targets.HasFlag(EmitTargets.UvmRal))
            files.Add(new GeneratedFile($"uvm/{pfx}_uvm_ral.sv", EcosystemGenerators.GenerateUvmRal(block), "uvm"));

        if (targets.HasFlag(EmitTargets.CmsisSvd))
            files.Add(new GeneratedFile($"docs/{pfx}.svd", EcosystemGenerators.GenerateCmsisSvd(block), "docs"));

        if (targets.HasFlag(EmitTargets.RegMapJson))
            files.Add(new GeneratedFile($"config/{pfx}.regmap.json", RegMapJsonGenerator.Generate(block), "config"));

        if (targets.HasFlag(EmitTargets.Html))
            files.Add(new GeneratedFile($"docs/{pfx}_datasheet.html", HtmlDocGenerator.Generate(block), "docs"));

        if (targets.HasFlag(EmitTargets.Markdown))
            files.Add(new GeneratedFile($"docs/{pfx}_datasheet.md", MarkdownDocGenerator.Generate(block, targets.HasFlag(EmitTargets.Svg)), "docs"));

        if (targets.HasFlag(EmitTargets.AsciiDoc))
            files.Add(new GeneratedFile($"docs/{pfx}_datasheet.adoc", MultiFormatDocGenerators.GenerateAsciiDoc(block), "docs"));

        if (targets.HasFlag(EmitTargets.Rst))
            files.Add(new GeneratedFile($"docs/{pfx}_datasheet.rst", MultiFormatDocGenerators.GenerateRst(block), "docs"));

        if (targets.HasFlag(EmitTargets.Latex))
            files.Add(new GeneratedFile($"docs/{pfx}_datasheet.tex", MultiFormatDocGenerators.GenerateLatex(block), "docs"));

        if (targets.HasFlag(EmitTargets.Csv))
            files.Add(new GeneratedFile($"docs/{pfx}_registers.csv", MultiFormatDocGenerators.GenerateCsv(block), "docs"));

        if (targets.HasFlag(EmitTargets.WaveDrom))
            files.Add(new GeneratedFile($"docs/{pfx}_wavedrom.json", MultiFormatDocGenerators.GenerateWaveDromJson(block), "docs"));

        if (targets.HasFlag(EmitTargets.IpXact))
            files.Add(new GeneratedFile($"docs/{pfx}_ipxact.xml", MultiFormatDocGenerators.GenerateIpXactXml(block), "docs"));

        if (targets.HasFlag(EmitTargets.Svg))
        {
            files.Add(new GeneratedFile($"docs/svg/{pfx}_architecture.svg", SvgBitfieldRenderer.RenderArchitectureSvg(block), "svg"));
            files.Add(new GeneratedFile($"docs/svg/{pfx}_memory_map.svg", SvgBitfieldRenderer.RenderMemoryMapSvg(block), "svg"));
            foreach (var reg in block.Registers)
                files.Add(new GeneratedFile($"docs/svg/{reg.Name.ToLowerInvariant()}.svg", SvgBitfieldRenderer.RenderRegisterBitfield(block, reg), "svg"));
            if (block.UartDebug.Enabled)
                files.Add(new GeneratedFile($"docs/svg/{pfx}_rfgp_frame.svg", SvgBitfieldRenderer.RenderRfgpPacketSvg(), "svg"));
        }

        SequenceApi.Generate(block, targets, files);

        // Apply configurable per-file-type comment headers & footers (@banner / CLI overrides)
        var wrapped = files.Select(f =>
            f with { Content = Generators.FileBannerFormatter.Wrap(block, f.RelativePath, f.Category, f.Content) }).ToList();

        if (Diagnostics.RegForgeLog.IsEnabled(Diagnostics.LogForgeLevel.Info))
        {
            var fields = block.Registers.SelectMany(r => r.Fields).Where(f => f.HasPhysicalConversion).ToArray();
            Diagnostics.RegForgeLog.Info("generation", $"Compiled register map",
                ("schema", block.SchemaHash.ToString("X8")), ("registers", block.Registers.Count),
                ("calibrated", fields.Length), ("decreasing", fields.Count(f => f.Scale < 0)),
                ("tables", fields.Count(f => f.CalibrationLut.Count >= 2)), ("files", wrapped.Count));
        }
        var report = DeepAudit.Inspect(block, wrapped, targets, allDiags);
        return new PipelineResult(block, allDiags, new AuditedBatch(report, wrapped));
    }

    public static void WriteFiles(string outputDir, IEnumerable<GeneratedFile> files, Dictionary<string, string>? categoryOutDirs = null)
    {
        AuditPublisher.Publish(outputDir, files, categoryOutDirs, null, null, null);
    }

    /// <summary>Publish a verified generation and its optional lock in the same rollback transaction.</summary>
    public static void Publish(string outputDir, PipelineResult result, Dictionary<string, string>? categoryOutDirs,
        string? freeze, string? locked)
    {
        if (result.HasErrors) throw new InvalidDataException("Cannot publish a failed generation.");
        AuditPublisher.Publish(outputDir, result.Files, categoryOutDirs, freeze,
            freeze == null ? null : result.Block.Packing.Export(), locked);
    }

    /// <summary>Create a new external proposal and its evidence, without replacing earlier outputs.</summary>
    public static void WriteProposal(string output, Packing.PackingResult plan)
    {
        if (!plan.Success || plan.Audit is not { Passed: true } audit ||
            audit.Sha256["proposal.rfg"] != Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(plan.Source!)))) throw new InvalidDataException("Unaudited proposal.");
        AuditPublisher.Commit([(output, plan.Source!, false), (output + ".audit.json", audit.ToJson(), false)], null);
    }

    /// <summary>Resolve exactly the destination used by WriteFiles, including flattened category overrides.</summary>
    public static string OutputPath(string directory, GeneratedFile file, Dictionary<string, string>? overrides) =>
        overrides != null && overrides.TryGetValue(file.Category, out var root)
            ? Path.Combine(root, Path.GetFileName(file.RelativePath))
            : Path.Combine(directory, file.RelativePath);

    public static EmitTargets ParseTargets(string spec)
    {
        if (string.IsNullOrWhiteSpace(spec) || spec.Equals("all", StringComparison.OrdinalIgnoreCase))
            return EmitTargets.All;

        var res = EmitTargets.None;
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            res |= part.ToLowerInvariant() switch
            {
                "all" => EmitTargets.All,
                "rtl" or "verilog" or "sv" => EmitTargets.Verilog,
                "vhdl" or "vhd" => EmitTargets.Vhdl,
                "chisel" or "scala" => EmitTargets.Chisel,
                "spinal" or "spinalhdl" => EmitTargets.SpinalHdl,
                "amaranth" or "nmigen" => EmitTargets.Amaranth,
                "clash" or "haskell" => EmitTargets.Clash,
                "cameo" or "cameo_embed" or "bringup" => EmitTargets.CameoEmbed,
                "axi" or "axi4_lite" or "axi4-lite" => EmitTargets.Axi4Lite,
                "axi4" or "axi4_full" or "axi4-full" => EmitTargets.Axi4Full,
                "tlul" or "tilelink" => EmitTargets.TileLinkUl,
                "apb" or "apb4" => EmitTargets.Apb4,
                "risc" or "obi" or "axi_to_risc" => EmitTargets.Risc,
                "wishbone" or "wb" => EmitTargets.Wishbone,
                "spi" or "spi_slave" => EmitTargets.SpiSlave,
                "ext_chip" or "ext-chip" => EmitTargets.ExtChip,
                "uart" or "debug_uart" => EmitTargets.Uart,
                "cdc_bridge" or "cdc-bridge" => EmitTargets.CdcBridge,
                "constraints" or "xdc" or "sdc" => EmitTargets.Constraints,
                "tb" or "testbench" => EmitTargets.Testbench,
                "cocotb" => EmitTargets.Cocotb,
                "stb" or "sharptestbench" => EmitTargets.SharpTestBench,
                "formal" or "vfc" or "sva" => EmitTargets.Formal,
                "uvm" or "ral" => EmitTargets.UvmRal,
                "cpp" or "c++" or "hpp" => EmitTargets.Cpp,
                "c" or "c99" or "h" => EmitTargets.CHeader,
                "rust" or "rs" => EmitTargets.Rust,
                "svd" or "cmsis-svd" => EmitTargets.CmsisSvd,
                "sequences" => EmitTargets.Sequences,
                "json" or "config" or "regmap" => EmitTargets.RegMapJson,
                "html" => EmitTargets.Html,
                "md" or "markdown" => EmitTargets.Markdown,
                "adoc" or "asciidoc" => EmitTargets.AsciiDoc,
                "rst" or "sphinx" => EmitTargets.Rst,
                "tex" or "latex" => EmitTargets.Latex,
                "csv" => EmitTargets.Csv,
                "wavedrom" => EmitTargets.WaveDrom,
                "ipxact" or "ip-xact" or "xml" => EmitTargets.IpXact,
                "svg" => EmitTargets.Svg,
                "docs" => EmitTargets.AllDocs,
                _ => throw new ArgumentException($"Unknown emit target '{part}'.")
            };
        }
        return res;
    }

    private static string ToPascalStatic(string raw)
    {
        var sb = new System.Text.StringBuilder();
        bool cap = true;
        foreach (char c in raw)
        {
            if (c is '_' or '-') { cap = true; continue; }
            sb.Append(cap ? char.ToUpperInvariant(c) : c);
            cap = false;
        }
        return sb.Length == 0 ? "RegBlock" : sb.ToString();
    }
}
