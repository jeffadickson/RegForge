using System.Text.RegularExpressions;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>G84. Validate every selected output family against the elaborated model at AUD103.</summary>
internal static partial class ArtifactChecks
{
    private static void Families(RegisterBlock b, Dictionary<string,string> paths, EmitTargets targets, List<string> kinds, HashSet<string> verified)
    {
        string n = b.Name;
        var seen = new HashSet<string>();
        void Check(EmitTargets flag, string path, Action<string> verify)
        {
            if (!paths.TryGetValue(path, out var value))
            {
                Require(!targets.HasFlag(flag), $"Missing artifact {path}.");
                return;
            }
            verify(value);
            verified.Add(path);
            if (seen.Add(flag.ToString())) kinds.Add(flag.ToString());
        }

        Check(EmitTargets.CmsisSvd, $"docs/{n}.svd", t => Exchange(b, t, false));
        Check(EmitTargets.IpXact, $"docs/{n}_ipxact.xml", t => Exchange(b, t, true));
        Check(EmitTargets.WaveDrom, $"docs/{n}_wavedrom.json", t => Wave(b, t));
        Check(EmitTargets.AsciiDoc, $"docs/{n}_datasheet.adoc", t => Manual(b, t, "adoc"));
        Check(EmitTargets.Rst, $"docs/{n}_datasheet.rst", t => Manual(b, t, "rst"));
        Check(EmitTargets.Latex, $"docs/{n}_datasheet.tex", t => Manual(b, t, "tex"));
        Check(EmitTargets.Svg, $"docs/svg/{n}_memory_map.svg", t => MemoryLabels(b, t));
        Check(EmitTargets.Svg, $"docs/svg/{n}_architecture.svg", t =>
        {
            var labels = Labels(t);
            Require(labels.Contains($"{n}_regblock ({b.DataWidth}-bit)") &&
                labels.Contains($"Endian: {b.Endian} (Bus {b.BusEndian}) | BitOrder: {b.BitOrder}"), "Architecture SVG mismatch.");
        });
        if (b.UartDebug.Enabled)
            Check(EmitTargets.Svg, $"docs/svg/{n}_rfgp_frame.svg", t =>
                Require(Labels(t).Any(label => label.Contains("RFGP v1 Checked Debug UART Packet Frame (CRC-16/CCITT-FALSE)", StringComparison.Ordinal)),
                    "Incorrect RFGP packet description."));
        foreach (var r in b.Registers)
            Check(EmitTargets.Svg, $"docs/svg/{Lower(r.Name)}.svg", t =>
                Require(Labels(t).Contains($"{r.Name} @ 0x{r.Offset:X} ({r.Width}-bit, Reset 0x{r.ResetValue:X})"),
                    $"Incorrect register bitfield label {r.Name}."));

        Check(EmitTargets.Rust, $"sw/rust/{n}_regs.rs", t => Rust(b, t));
        Check(EmitTargets.UvmRal, $"uvm/{n}_uvm_ral.sv", t => Uvm(b, t));
        Check(EmitTargets.CameoEmbed, $"sw/cameo/{n}_bringup.cameo", t =>
        {
            Has(t, $"let EXPECTED_HASH: integer  = 0x{b.SchemaHash:X8}", n);
            Has(t, $"let EXPECTED_MAGIC: integer = 0x{DesignRuleChecker.MagicId:X8}", n);
        });
        Check(EmitTargets.Chisel, $"rtl/chisel/{n}_chisel.scala", t => ForeignBus(b, t, "chisel"));
        Check(EmitTargets.SpinalHdl, $"rtl/spinalhdl/{n}_spinal.scala", t => ForeignBus(b, t, "spinal"));
        Check(EmitTargets.Amaranth, $"rtl/amaranth/{n}_amaranth.py", t => ForeignBus(b, t, "amaranth"));
        string pascal = string.Concat(n.Split(['_', '-'], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
        Check(EmitTargets.Clash, $"rtl/clash/{(pascal == "" ? "RegBlock" : pascal)}RegBlock.hs", t => ForeignBus(b, t, "clash"));
        Check(EmitTargets.Constraints, $"constraints/{n}_vivado.xdc", t => Timing(b, t, true));
        Check(EmitTargets.Constraints, $"constraints/{n}_portable.sdc", t => Timing(b, t, false));
        Check(EmitTargets.Testbench, $"tb/{n}_tb.sv", t =>
        {
            Has(t, $"module {n}_tb;", n);
            Has(t, $"[{b.AddrWidth - 1}:0] req_addr  = {b.AddrWidth}'d0;", n);
            Has(t, $"[{b.DataWidth - 1}:0] req_wdata = {b.DataWidth}'d0;", n);
        });
        Check(EmitTargets.Cocotb, $"tb/test_{n}_cocotb.py", t =>
        {
            Has(t.ReplaceLineEndings("\n"), $"dut.req_wstrb.value = wstrb & {(1 << b.ByteWidth) - 1}\n", n);
            Has(t, "dut.req_addr.value = addr", n);
        });
        Check(EmitTargets.SharpTestBench, $"tb/{n}_SharpTestBench.cs", t =>
        {
            foreach (var (type,width) in new[] { ("WData",b.DataWidth), ("WAddr",b.AddrWidth), ("WStrb",b.ByteWidth) })
                Has(t, $"struct {type} : IWidth {{ public static int Bits => {width}; }}", n);
        });
        if (b.Registers.SelectMany(r => r.Fields).Any(f => f.HasPhysicalConversion))
        {
            Check(EmitTargets.SharpTestBench, $"tb/{n}_HseUnitTests.cs", t => Has(t, "new RegForgeClient(manifest, new InMemorySimTransport(manifest))", n));
            Check(EmitTargets.Cpp, $"sw/cpp/{n}_unit_tests.cpp", t => Has(t, $"#include \"{n}_regs.hpp\"", n));
        }

        string reset = b.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? "rst" : "!rst_n";
        void Contract(string module, string clock, string condition, bool vfc)
        {
            if (vfc)
                Check(EmitTargets.Formal, $"formal/{module}.vfc", t =>
                {
                    Has(t, $" for {module} {{", module);
                    Has(t, $"clock posedge {clock};", module);
                    Has(t, $"reset when {condition};", module);
                    if (module == n + "_regblock") Has(t, "ensure responds_next_cycle after 1 cycles:", module);
                });
            Check(EmitTargets.Formal, $"formal/{module}.cameo", t =>
            {
                Has(t, $"@contract(module = \"{module}\", clock = \"posedge {clock}\", reset = \"{condition}\")", module);
                if (module == n + "_regblock") Has(t, "let responds_next_cycle = resp_valid == 1'b1", module);
            });
        }
        Contract(n + "_regblock", "clk", reset, true);
        if (b.Buses.Contains(BusProtocol.Axi4Lite)) Contract(n + "_axi4_lite", "s_axi_aclk", "!s_axi_aresetn", true);
        Check(EmitTargets.Formal, $"formal/{n}_sva_bind.sv", t =>
        {
            Has(t, $"bind {n}_regblock {n}_sva_checker u_sva_chk (.*);", n);
            Has(t, $"disable iff ({reset}) req_valid |=> resp_valid", n);
        });
        Check(EmitTargets.Formal, $"formal/{n}.sby", t =>
        {
            Has(t, $"prep -top {n}_regblock", n);
            Has(t, "prove: depth 12", n);
        });
        var hard = new List<string>();
        if (b.HasAnyParity) hard.Add("parity");
        if (b.HasAnySecded) hard.Add("secded");
        if (b.HasAnyTmr) hard.Add("tmr");
        if (b.HasAnyShadow) hard.Add("shadow");
        if (hard.Count > 0)
        {
            foreach (var kind in hard) Contract($"{n}_{kind}_reg", "clk", reset, false);
            Check(EmitTargets.Formal, $"formal/{n}_hardening.vfc", t =>
            {
                foreach (var kind in hard) Has(t, $" for {n}_{kind}_reg {{", n);
            });
            Check(EmitTargets.Verilog, $"rtl/{n}_hardening_prims.sv", t =>
            {
                foreach (var kind in hard) Has(t, $"module {n}_{kind}_reg ", n);
            });
        }
        if (b.HasAnyCdc || b.CdcBridge)
            Check(EmitTargets.Verilog, $"rtl/{n}_cdc_prims.sv", t => Has(t, $"module {n}_req_resp_cdc ", n));

        // Check concrete vector declarations, excluding comments. Wrapper units map a
        // protocol-specific address and data port to the same byte-addressed interface.
        void Bus(EmitTargets flag, string suffix, string address, string data, bool active, string? module = null, bool outbound = false)
        {
            if (!active) return;
            Check(flag, $"rtl/{n}_{suffix}.sv", t =>
            {
                string decl = Normalized(t);
                Has(decl, $"module {n}_{module ?? suffix} ", suffix);
                string direction = outbound ? "output reg" : "input wire";
                Has(decl, $"{direction} [{b.AddrWidth - 1}:0] {address},", suffix);
                Has(decl, $"{direction} [{b.DataWidth - 1}:0] {data},", suffix);
            });
        }
        Bus(EmitTargets.Verilog, "regblock", "req_addr", "req_wdata", true);
        Bus(EmitTargets.Axi4Lite, "axi4_lite", "s_axi_awaddr", "s_axi_wdata", b.Buses.Contains(BusProtocol.Axi4Lite));
        Bus(EmitTargets.Axi4Full, "axi4_full", "s_axi_awaddr", "s_axi_wdata", b.Buses.Contains(BusProtocol.Axi4Full));
        Bus(EmitTargets.Apb4, "apb4", "paddr", "pwdata", b.Buses.Contains(BusProtocol.Apb4));
        Bus(EmitTargets.TileLinkUl, "tlul", "tl_a_address", "tl_a_data", b.Buses.Contains(BusProtocol.TileLinkUl));
        Bus(EmitTargets.Risc, "axi_to_risc", "s_axi_awaddr", "s_axi_wdata", b.Buses.Contains(BusProtocol.Risc));
        Bus(EmitTargets.Wishbone, "wishbone", "wb_adr_i", "wb_dat_i", b.Buses.Contains(BusProtocol.Wishbone));
        Bus(EmitTargets.Uart, "top", "host_req_addr", "host_req_wdata", b.UartDebug.Enabled);
        Bus(EmitTargets.Uart, "uart_bridge", "req_addr", "req_wdata", b.UartDebug.Enabled, outbound: true);
        Bus(EmitTargets.SpiSlave, "spi_slave", "req_addr", "req_wdata", b.SpiSlaveEnabled, outbound: true);
        Bus(EmitTargets.ExtChip, "ext_chip_adapter", "req_addr", "req_wdata", b.ExtChipAdapterEnabled);
        Bus(EmitTargets.CdcBridge, "cdc_bridge", "req_addr", "req_wdata", b.CdcBridge, "cdc_regblock");
    }
}
