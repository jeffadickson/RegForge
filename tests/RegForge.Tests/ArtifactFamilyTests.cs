using RegForge.Core;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using RegForge.Core.Validation;
using Xunit;

namespace RegForge.Tests;

/// <summary>G84. Inject semantic faults before digest calculation, without re-running the emitting backend.</summary>
public sealed class ArtifactFamilyTests
{
    private static string Example(string name) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../examples", name));

    [Fact]
    public void RejectsChangedConsumerSemanticsAndMissingFamilies()
    {
        const EmitTargets targets = EmitTargets.AllDocs | EmitTargets.CameoEmbed | EmitTargets.Rust | EmitTargets.UvmRal |
            EmitTargets.Chisel | EmitTargets.SpinalHdl | EmitTargets.Amaranth | EmitTargets.Clash | EmitTargets.Vhdl |
            EmitTargets.Constraints | EmitTargets.Formal | EmitTargets.Testbench | EmitTargets.Cocotb | EmitTargets.SharpTestBench;
        var result = RegForgePipeline.RunFromFile(Example("03_minimal_direct.rfg"), targets);
        Assert.True(result.Audit?.Passed, string.Join(" ", result.Diagnostics));
        ArtifactChecks.Compare(result.Block, result.Files, targets);
        var faults = new (string Path, string Before, string After)[]
        {
            (".svd", "<bitWidth>16</bitWidth>", "<bitWidth>15</bitWidth>"),
            ("_ipxact.xml", "<ipxact:addressOffset>0x4", "<ipxact:addressOffset>0x0"),
            ("_wavedrom.json", "\"bits\": 16", "\"bits\": 12"),
            ("_datasheet.html", "<strong>PINS</strong>", "<strong>LOST</strong>"),
            ("_datasheet.rst", "``PINS``", "``LOST``"),
            ("_datasheet.tex", @"\texttt{PINS}", @"\texttt{LOST}"),
            ("_datasheet.adoc", "| `PINS` |", "| `LOST` |"),
            ("_memory_map.svg", ">0x0004<", ">0x0005<"),
            ("_architecture.svg", "regblock (32-bit)", "regblock (16-bit)"),
            ("gpio_out.svg", "GPIO_OUT @ 0x0", "GPIO_OUT @ 0x4"),
            ("_regs.rs", "PINS_MASK: u32 = 0xFFFF;", "PINS_MASK: u32 = 0xFFFE;"),
            ("_uvm_ral.sv", "pins.configure(this, 16, 0,", "pins.configure(this, 16, 1,"),
            ("_bringup.cameo", "let EXPECTED_HASH: integer  = 0x", "let EXPECTED_HASH: integer  = 0x1"),
            ("_regblock.vhd", "resp_rdata       : out", "resp_rdata       : in"),
            ("_chisel.scala", "Input(UInt(8.W))", "Input(UInt(9.W))"),
            ("_spinal.scala", "in UInt(8 bits)", "in UInt(9 bits)"),
            ("_amaranth.py", "i_req_addr=self.req_addr,", "i_req_addr=self.req_wdata,"),
            ("RegBlock.hs", "type RegData = BitVector 32", "type RegData = BitVector 31"),
            ("_regblock.vfc", "after 1 cycles:", "after 2 cycles:"),
            ("_regblock.cameo", "clock = \"posedge clk\"", "clock = \"negedge clk\""),
            ("_sva_bind.sv", "req_valid |=> resp_valid", "req_valid |=> !resp_valid"),
            (".sby", "prove: depth 12", "prove: depth 10"),
            ("_tb.sv", "[7:0] req_addr", "[8:0] req_addr"),
            ("_cocotb.py", "wstrb & 15", "wstrb & 14"),
            ("_SharpTestBench.cs", "WAddr : IWidth { public static int Bits => 8;", "WAddr : IWidth { public static int Bits => 9;")
        };
        foreach (var (path, before, after) in faults)
        {
            var file = result.Files.Single(f => f.RelativePath.EndsWith(path, StringComparison.Ordinal));
            var bad = file with { Content = file.Content.Replace(before, after, StringComparison.Ordinal) };
            Assert.NotEqual(file, bad);
            var faulty = result.Files.Select(f => f == file ? bad : f).ToArray();
            Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(result.Block, faulty, targets));
        }
        foreach (var file in result.Files.Where(f => f.Category == "constraints"))
        {
            var extra = file with { Content = file.Content + "\nset_false_path -from [all_inputs]\n" };
            Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(result.Block,
                result.Files.Select(f => f == file ? extra : f).ToArray(), targets));
        }
        foreach (var file in result.Files)
            Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(result.Block,
                result.Files.Where(x => x != file).ToArray(), targets));
    }

    [Fact]
    public void BusWrappersCannotChangeDataWidth()
    {
        var b = RegForgePipeline.RunFromFile(Example("03_minimal_direct.rfg"), EmitTargets.None).Block;
        b.Buses.AddRange([BusProtocol.Axi4Lite, BusProtocol.Axi4Full, BusProtocol.Apb4,
            BusProtocol.TileLinkUl, BusProtocol.Risc, BusProtocol.Wishbone]);
        b.CdcBridge = b.SpiSlaveEnabled = b.ExtChipAdapterEnabled = b.UartDebug.Enabled = true;
        var units = new (string File, string Port, Func<RegisterBlock, string> Render)[]
        {
            ("regblock", "req_wdata", VerilogGenerator.GenerateRegBlock),
            ("axi4_lite", "s_axi_wdata", VerilogGenerator.GenerateAxi4LiteWrapper),
            ("axi4_full", "s_axi_wdata", BusAdaptersGenerator.GenerateAxi4Full),
            ("apb4", "pwdata", VerilogGenerator.GenerateApb4Wrapper),
            ("axi_to_risc", "s_axi_wdata", BusAdaptersGenerator.GenerateAxiToRisc),
            ("tlul", "tl_a_data", BusAdaptersGenerator.GenerateTileLinkUl),
            ("wishbone", "wb_dat_i", BusAdaptersGenerator.GenerateWishbone),
            ("uart_bridge", "req_wdata", UartDebugGenerator.GenerateUartBridge),
            ("top", "host_req_wdata", UartDebugGenerator.GenerateDualMasterTop),
            ("spi_slave", "req_wdata", BusAdaptersGenerator.GenerateSpiSlave),
            ("ext_chip_adapter", "req_wdata", BusAdaptersGenerator.GenerateExtChipAdapter),
            ("cdc_bridge", "req_wdata", VerilogGenerator.GenerateCdcBusBridgeWrapper)
        };
        foreach (var (file, port, render) in units)
        {
            var unit = new GeneratedFile($"rtl/{b.Name}_{file}.sv", render(b), "rtl");
            ArtifactChecks.Compare(b, [unit], EmitTargets.None);
            string bad = System.Text.RegularExpressions.Regex.Replace(unit.Content, @"\[31:0\](\s+" + port + ",)", "[30:0]$1");
            Assert.NotEqual(unit.Content, bad);
            Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(b, [unit with { Content = bad }], EmitTargets.None));
        }
    }

    [Fact]
    public void EachSelectableTargetPassesItsOwnAudit()
    {
        var flags = Enum.GetValues<EmitTargets>().Where(t => System.Numerics.BitOperations.IsPow2((ulong)t)).ToArray();
        Assert.Equal(38, flags.Length);
        var hub = Example("08_bus_adapters_fifo_mem.rfg");
        foreach (var flag in flags)
        {
            var result = RegForgePipeline.RunFromFile(hub, flag);
            Assert.True(result.Audit?.Passed, $"{flag}: {string.Join(" ", result.Diagnostics)}");
        }
        var all = RegForgePipeline.RunFromFile(hub, EmitTargets.All);
        Assert.True(all.Audit?.Passed, string.Join(" ", all.Diagnostics));
        Assert.Equal(69, all.Files.Count);
    }

    [Fact]
    public void SequenceTargetsAreIndependentAndCannotDisappear()
    {
        string source = Example("coherent/wide.rfg");
        var json = RegForgePipeline.RunFromFile(source, EmitTargets.RegMapJson);
        Assert.True(json.Audit?.Passed, string.Join(" ", json.Diagnostics));
        Assert.Equal("config", Assert.Single(json.Files).Category);
        var callback = RegForgePipeline.RunFromFile(source, EmitTargets.Sequences);
        Assert.True(callback.Audit?.Passed, string.Join(" ", callback.Diagnostics));
        Assert.Equal(new[] { "csharp", "python" }, callback.Files.Select(f => f.Category).Order());
        var header = RegForgePipeline.RunFromFile(source, EmitTargets.CHeader);
        Assert.True(header.Audit?.Passed, string.Join(" ", header.Diagnostics));
        Assert.Contains(header.Files, f => f.Category == "c" && f.RelativePath.EndsWith("_sequences.h"));
        foreach (var file in callback.Files)
            Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(callback.Block,
                callback.Files.Where(f => f != file).ToArray(), EmitTargets.Sequences));
        Assert.Throws<InvalidDataException>(() => ArtifactChecks.Compare(json.Block, json.Files,
            EmitTargets.RegMapJson | EmitTargets.Sequences));
    }

    [Fact]
    public void WideTransfersAndTriggerIdentityAreChecked()
    {
        const EmitTargets targets = EmitTargets.CHeader | EmitTargets.RegMapJson | EmitTargets.Sequences;
        var result = RegForgePipeline.RunFromFile(Example("coherent/wide.rfg"), targets);
        Assert.True(result.Audit?.Passed, string.Join(" ", result.Diagnostics));
        foreach (var (category, from, to) in new[] {
            ("config", "\"trigger\": \"TARGET_W3\"", "\"trigger\": \"TARGET_W1\""),
            ("c", "write_word(ctx, UINT64_C(0x4)", "write_word(ctx, UINT64_C(0x8)"),
            ("csharp", "write(0x4, w1)", "write(0x8, w1)"),
            ("python", "write(0x4, w1)", "write(0x8, w1)") })
        {
            var file = result.Files.Single(f => f.Category == category && (category != "c" || f.RelativePath.EndsWith("_sequences.h")));
            var bad = file with { Content = file.Content.Replace(from, to, StringComparison.Ordinal) };
            Assert.NotEqual(file, bad);
            var report = DeepAudit.Inspect(result.Block, result.Files.Select(f => f == file ? bad : f).ToArray(), targets);
            Assert.Contains(report.Checks, c => c.Rule == "AUD103" && !c.Passed);
        }
    }

    [Fact]
    public void SystemExportsBindAnOffsetToTheRightLeaf()
    {
        var board = RegForge.Cameo.SocProject.Build(Example("hierarchy/system.soc.rfg"), 1);
        Assert.True(board.Audit?.Passed, string.Join(" ", board.Diagnostics));
        string svd = board.Files.Single(f => f.RelativePath.EndsWith(".svd", StringComparison.Ordinal)).Content;
        string html = board.Files.Single(f => f.RelativePath.EndsWith("_soc_manual.html", StringComparison.Ordinal)).Content;
        var swapped = svd.Replace("<addressOffset>0x4</addressOffset>", "<addressOffset>0x8</addressOffset>");
        var misplaced = html.Replace("<td>GAIN</td><td>7:4</td>", "<td>GAIN</td><td>8:5</td>");
        Assert.NotEqual(svd, swapped);
        Assert.NotEqual(html, misplaced);
        Assert.Throws<InvalidDataException>(() => ArtifactChecks.SystemDocuments(board.Instances, swapped, html, true));
        Assert.Throws<InvalidDataException>(() => ArtifactChecks.SystemDocuments(board.Instances, svd, misplaced, true));
    }

    [Fact]
    public void UnclassifiedArtifactsCannotHideBehindTheDigest()
    {
        var result = RegForgePipeline.RunFromFile(Example("03_minimal_direct.rfg"), EmitTargets.Rust);
        Assert.True(result.Audit?.Passed);
        var report = DeepAudit.Inspect(result.Block,
            [.. result.Files, new("sw/rust/unclassified.rs", "pub const OFFSET: usize = 0;", "rust")], EmitTargets.Rust);
        Assert.Contains(report.Checks, c => c.Rule == "AUD103" && !c.Passed && c.Evidence.Contains("unclassified.rs"));
    }
}
