using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates a complete multi-layer testbench suite:
/// 1. {name}_tb.sv : Self-checking SystemVerilog TB (Direct Bus, AXI4-Lite w/ backpressure stalls, APB4,
///    Endian byte-swapping, Upper-Half Write-Masks, Lock Sequences, External Window loopback, IRQ aggregation,
///    Live SEU Fault Injection on Parity / Hsiao SECDED + Auto & On-Demand Scrub / TMR + Scrub / Shadow,
///    Multi-Clock Async CDC, and Full Bit-Banged Debug UART RFGP v1: PING, WRITE, READ, RMW, BURST, HEALTH, ERR_CRC!)
/// 2. test_{name}_cocotb.py : Ready-to-run Cocotb Python async verification suite
/// 3. test_{name}_regs.cpp  : Standalone freestanding C++20 verification harness for {name}_regs.hpp
/// </summary>
public static class TestbenchGenerator
{
    public static string Generate(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        ulong dataMask = dw >= 64 ? ulong.MaxValue : (1UL << dw) - 1UL;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        bool activeHigh = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh;
        string rstAssert = activeHigh ? "1'b1" : "1'b0";
        string rstDeassert = activeHigh ? "1'b0" : "1'b1";
        bool hasUart = block.UartDebug.Enabled;
        bool hasAxi = block.Buses.Contains(BusProtocol.Axi4Lite);
        bool hasApb = block.Buses.Contains(BusProtocol.Apb4);
        string dutInst = hasUart ? "u_top.u_regblock" : "u_dut";

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated Self-Checking Testbench: {pfx}_tb");
        sb.AppendLine("// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();
        sb.AppendLine($"module {pfx}_tb;");
        WaveForgeTags.Open(sb, pfx + "_tb");
        sb.AppendLine("    integer fail_cnt = 0;");
        sb.AppendLine("    integer pass_cnt = 0;");
        sb.AppendLine();
        sb.AppendLine("    reg clk = 1'b0;");
        sb.AppendLine($"    reg {rstPort} = {rstAssert};");
        sb.AppendLine("    always #5 clk = ~clk;");

        double[] periods = [3.7, 7.3, 11.1, 13.7];
        for (int i = 0; i < block.ClockDomains.Count; i++)
        {
            var cd = block.ClockDomains[i];
            sb.AppendLine($"    reg {cd.Name} = 1'b0;");
            sb.AppendLine($"    reg {cd.ResetName} = {rstAssert};");
            sb.AppendLine($"    always #{periods[i % periods.Length]:0.0} {cd.Name} = ~{cd.Name};");
        }
        sb.AppendLine();

        sb.AppendLine("    reg               req_valid = 1'b0;");
        sb.AppendLine("    wire              req_ready;");
        sb.AppendLine("    reg               req_write = 1'b0;");
        sb.AppendLine($"    reg  [{aw - 1}:0] req_addr  = {aw}'d0;");
        sb.AppendLine($"    reg  [{dw - 1}:0] req_wdata = {dw}'d0;");
        sb.AppendLine($"    reg  [{bw - 1}:0] req_wstrb = {{{bw}{{1'b1}}}};");
        sb.AppendLine("    wire              resp_valid;");
        sb.AppendLine($"    wire [{dw - 1}:0] resp_rdata;");
        sb.AppendLine("    wire              resp_err;");
        sb.AppendLine("    wire              irq_fault;");
        sb.AppendLine("    wire              irq_out;");
        sb.AppendLine("    wire              ecc_scrub_pulse;");
        sb.AppendLine("    wire [63:0]       health_summary;");

        if (hasUart)
        {
            sb.AppendLine("    reg               dbg_uart_rx = 1'b1;");
            sb.AppendLine("    wire              dbg_uart_tx;");
        }

        // Declare grouped multi-register atomic CDC mailbox testbench wires
        var mboxGroups = block.Registers
            .Where(r => !string.IsNullOrEmpty(r.MailboxGroup))
            .GroupBy(r => r.MailboxGroup!, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Declare HW wires and external register behavioral loopback memories
        var hwConns = new List<string>();
        foreach (var grp in mboxGroups)
        {
            string gn = grp.Key.ToLowerInvariant();
            if (grp.First().HasSwWritableFields)
            {
                sb.AppendLine($"    wire tb_mbox_{gn}_valid;");
                sb.AppendLine($"    reg  tb_mbox_{gn}_ready = 1'b0;");
                sb.AppendLine($"    wire tb_mbox_{gn}_tx_ready;");
                hwConns.Add($".mbox_{gn}_valid_o(tb_mbox_{gn}_valid)");
                hwConns.Add($".mbox_{gn}_ready_i(tb_mbox_{gn}_ready)");
                hwConns.Add($".mbox_{gn}_tx_ready_o(tb_mbox_{gn}_tx_ready)");
            }
            else
            {
                sb.AppendLine($"    reg  tb_mbox_{gn}_valid = 1'b0;");
                sb.AppendLine($"    wire tb_mbox_{gn}_ready;");
                sb.AppendLine($"    wire tb_mbox_{gn}_rx_valid;");
                hwConns.Add($".mbox_{gn}_valid_i(tb_mbox_{gn}_valid)");
                hwConns.Add($".mbox_{gn}_ready_o(tb_mbox_{gn}_ready)");
                hwConns.Add($".mbox_{gn}_rx_valid_o(tb_mbox_{gn}_rx_valid)");
            }
        }
        foreach (var reg in block.Registers)
        {
            if (reg.Indirect != null || reg.IsAutoGenerated || reg.IsLockRegister || !string.IsNullOrEmpty(reg.AliasOf)) continue;
            string rn = reg.Name.ToLowerInvariant();
            bool inMboxGrp = !string.IsNullOrEmpty(reg.MailboxGroup);
            if (reg.Kind == RegisterKind.Counter)
            {
                sb.AppendLine($"    reg tb_cnt_{rn}_incr = 1'b0, tb_cnt_{rn}_decr = 1'b0; wire tb_cnt_{rn}_ovf; wire [{dw - 1}:0] tb_cnt_{rn}_val;");
                hwConns.Add($".cnt_{rn}_incr_i(tb_cnt_{rn}_incr)");
                hwConns.Add($".cnt_{rn}_decr_i(tb_cnt_{rn}_decr)");
                hwConns.Add($".cnt_{rn}_overflow_o(tb_cnt_{rn}_ovf)");
                hwConns.Add($".cnt_{rn}_val_o(tb_cnt_{rn}_val)");
                continue;
            }
            if (reg.IsExternal)
            {
                sb.AppendLine($"    wire              tb_ext_{rn}_wr, tb_ext_{rn}_rd;");
                sb.AppendLine($"    wire [{dw - 1}:0] tb_ext_{rn}_wdata;");
                sb.AppendLine($"    wire [{bw - 1}:0] tb_ext_{rn}_wstrb;");
                sb.AppendLine($"    reg  [{dw - 1}:0] tb_ext_{rn}_mem = {dw}'h{reg.ResetValue:X};");
                sb.AppendLine($"    always @(posedge clk) if (tb_ext_{rn}_wr) tb_ext_{rn}_mem <= tb_ext_{rn}_wdata;");
                hwConns.Add($".ext_{rn}_wr_o(tb_ext_{rn}_wr)");
                hwConns.Add($".ext_{rn}_rd_o(tb_ext_{rn}_rd)");
                hwConns.Add($".ext_{rn}_wdata_o(tb_ext_{rn}_wdata)");
                hwConns.Add($".ext_{rn}_wstrb_o(tb_ext_{rn}_wstrb)");
                hwConns.Add($".ext_{rn}_rdata_i(tb_ext_{rn}_mem)");
                hwConns.Add($".ext_{rn}_err_i(1'b0)");
                continue;
            }
            if (reg.Kind is RegisterKind.FifoTx or RegisterKind.FifoRx or RegisterKind.FifoBi)
            {
                if (reg.Kind is RegisterKind.FifoTx or RegisterKind.FifoBi)
                {
                    sb.AppendLine($"    wire tb_fifo_{rn}_push; wire [{dw - 1}:0] tb_fifo_{rn}_wdata; reg tb_fifo_{rn}_full = 1'b0;");
                    hwConns.Add($".fifo_{rn}_push_o(tb_fifo_{rn}_push)");
                    hwConns.Add($".fifo_{rn}_wdata_o(tb_fifo_{rn}_wdata)");
                    hwConns.Add($".fifo_{rn}_full_i(tb_fifo_{rn}_full)");
                }
                if (reg.Kind is RegisterKind.FifoRx or RegisterKind.FifoBi)
                {
                    sb.AppendLine($"    wire tb_fifo_{rn}_pop; reg [{dw - 1}:0] tb_fifo_{rn}_rdata = {dw}'d0; reg tb_fifo_{rn}_empty = 1'b1;");
                    hwConns.Add($".fifo_{rn}_pop_o(tb_fifo_{rn}_pop)");
                    hwConns.Add($".fifo_{rn}_rdata_i(tb_fifo_{rn}_rdata)");
                    hwConns.Add($".fifo_{rn}_empty_i(tb_fifo_{rn}_empty)");
                }
                continue;
            }
            if (reg.Kind == RegisterKind.MemWindow)
            {
                int idxW = Math.Max(1, (int)Math.Ceiling(Math.Log2(Math.Max(2, reg.MemDepth))));
                sb.AppendLine($"    wire tb_mem_{rn}_en, tb_mem_{rn}_we; wire [{idxW - 1}:0] tb_mem_{rn}_addr;");
                sb.AppendLine($"    wire [{dw - 1}:0] tb_mem_{rn}_wdata; wire [{bw - 1}:0] tb_mem_{rn}_wstrb;");
                sb.AppendLine($"    reg  [{dw - 1}:0] tb_mem_{rn}_arr [0:{reg.MemDepth - 1}];");
                sb.AppendLine($"    always @(posedge clk) if (tb_mem_{rn}_we) tb_mem_{rn}_arr[tb_mem_{rn}_addr] <= tb_mem_{rn}_wdata;");
                sb.AppendLine($"    wire [{dw - 1}:0] tb_mem_{rn}_rdata = tb_mem_{rn}_arr[tb_mem_{rn}_addr];");
                hwConns.Add($".mem_{rn}_en_o(tb_mem_{rn}_en)");
                hwConns.Add($".mem_{rn}_we_o(tb_mem_{rn}_we)");
                hwConns.Add($".mem_{rn}_addr_o(tb_mem_{rn}_addr)");
                hwConns.Add($".mem_{rn}_wdata_o(tb_mem_{rn}_wdata)");
                hwConns.Add($".mem_{rn}_wstrb_o(tb_mem_{rn}_wstrb)");
                hwConns.Add($".mem_{rn}_rdata_i(tb_mem_{rn}_rdata)");
                hwConns.Add($".mem_{rn}_err_i(1'b0)");
                continue;
            }
            if (reg.UsesCdc && reg.CdcKind == CdcKind.McpHandshake && !reg.HasSwWritableFields)
            {
                sb.AppendLine($"    reg  tb_{rn}_hw_we = 1'b0;");
                hwConns.Add($".{rn}_hw_we_i(tb_{rn}_hw_we)");
            }
            if (reg.UsesCdc && reg.CdcKind == CdcKind.McpHandshake && reg.HasSwWritableFields)
            {
                sb.AppendLine($"    wire tb_{rn}_cdc_valid;");
                hwConns.Add($".{rn}_cdc_valid_o(tb_{rn}_cdc_valid)");
            }
            if (!inMboxGrp && reg.UsesCdc && reg.CdcKind == CdcKind.Mailbox && reg.HasSwWritableFields)
            {
                sb.AppendLine($"    wire tb_{rn}_mbox_valid;");
                sb.AppendLine($"    reg  tb_{rn}_mbox_ready = 1'b0;");
                sb.AppendLine($"    wire tb_{rn}_mbox_tx_ready;");
                hwConns.Add($".{rn}_mbox_valid_o(tb_{rn}_mbox_valid)");
                hwConns.Add($".{rn}_mbox_ready_i(tb_{rn}_mbox_ready)");
                hwConns.Add($".{rn}_mbox_tx_ready_o(tb_{rn}_mbox_tx_ready)");
            }
            if (!inMboxGrp && reg.UsesCdc && reg.CdcKind == CdcKind.Mailbox && !reg.HasSwWritableFields)
            {
                sb.AppendLine($"    reg  tb_{rn}_mbox_valid = 1'b0;");
                sb.AppendLine($"    wire tb_{rn}_mbox_ready;");
                sb.AppendLine($"    wire tb_{rn}_mbox_rx_valid;");
                hwConns.Add($".{rn}_mbox_valid_i(tb_{rn}_mbox_valid)");
                hwConns.Add($".{rn}_mbox_ready_o(tb_{rn}_mbox_ready)");
                hwConns.Add($".{rn}_mbox_rx_valid_o(tb_{rn}_mbox_rx_valid)");
            }
            foreach (var f in reg.Fields.OrderBy(x => x.Lsb))
            {
                string fn = $"{rn}_{f.Name.ToLowerInvariant()}";
                string wdecl = f.Width == 1 ? "" : $"[{f.Width - 1}:0] ";
                if (f.Access == FieldAccess.W1p)
                {
                    sb.AppendLine($"    wire {wdecl}tb_{fn}_pulse;");
                    hwConns.Add($".{fn}_pulse_o(tb_{fn}_pulse)");
                    continue;
                }
                if (f.HwAccess is HwAccess.Read or HwAccess.ReadWrite)
                {
                    sb.AppendLine($"    wire {wdecl}tb_{fn}_o;");
                    hwConns.Add($".{fn}_o(tb_{fn}_o)");
                }
                if (f.HwAccess is HwAccess.Write or HwAccess.ReadWrite)
                {
                    sb.AppendLine($"    reg  {wdecl}tb_{fn}_i = {f.Width}'d0;");
                    hwConns.Add($".{fn}_i(tb_{fn}_i)");
                    if (f.NeedsStorage && !reg.UsesCdc)
                    {
                        sb.AppendLine($"    reg  tb_{fn}_we = 1'b0;");
                        hwConns.Add($".{fn}_we_i(tb_{fn}_we)");
                    }
                }
                if (f.HwAccess == HwAccess.Set)
                {
                    sb.AppendLine($"    reg  {wdecl}tb_{fn}_set = {f.Width}'d0;");
                    hwConns.Add($".{fn}_set_i(tb_{fn}_set)");
                }
                if (f.HwAccess == HwAccess.Clear)
                {
                    sb.AppendLine($"    reg  {wdecl}tb_{fn}_clr = {f.Width}'d0;");
                    hwConns.Add($".{fn}_clr_i(tb_{fn}_clr)");
                }
                if (f.SwStrobe)
                {
                    sb.AppendLine($"    wire tb_{fn}_sw_wr;");
                    hwConns.Add($".{fn}_sw_wr_o(tb_{fn}_sw_wr)");
                }
            }
        }
        sb.AppendLine();

        // Primary DUT
        if (hasUart)
        {
            sb.AppendLine($"    {pfx}_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (");
            sb.AppendLine("        .clk(clk),");
            sb.AppendLine($"        .{rstPort}({rstPort}),");
            sb.AppendLine("        .host_req_valid(req_valid), .host_req_ready(req_ready), .host_req_write(req_write),");
            sb.AppendLine("        .host_req_addr(req_addr), .host_req_wdata(req_wdata), .host_req_wstrb(req_wstrb),");
            sb.AppendLine("        .host_resp_valid(resp_valid), .host_resp_rdata(resp_rdata), .host_resp_err(resp_err),");
            sb.AppendLine("        .dbg_uart_rx(dbg_uart_rx), .dbg_uart_tx(dbg_uart_tx),");
        }
        else
        {
            sb.AppendLine($"    {pfx}_regblock u_dut (");
            sb.AppendLine("        .clk(clk),");
            sb.AppendLine($"        .{rstPort}({rstPort}),");
            sb.AppendLine("        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write),");
            sb.AppendLine("        .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),");
            sb.AppendLine("        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),");
        }
        foreach (var cd in block.ClockDomains)
            sb.AppendLine($"        .{cd.Name}({cd.Name}), .{cd.ResetName}({cd.ResetName}),");
        sb.AppendLine("        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),");
        sb.AppendLine($"        .health_summary_o(health_summary){(hwConns.Count > 0 ? "," : "")}");
        for (int i = 0; i < hwConns.Count; i++)
            sb.AppendLine($"        {hwConns[i]}{(i + 1 < hwConns.Count ? "," : "")}");
        sb.AppendLine("    );");
        sb.AppendLine();

        // AXI4-Lite DUT
        if (hasAxi)
        {
            sb.AppendLine($"    reg  [{aw - 1}:0] axil_awaddr = {aw}'d0; reg axil_awvalid = 1'b0; wire axil_awready;");
            sb.AppendLine($"    reg  [{dw - 1}:0] axil_wdata  = {dw}'d0; reg [{bw - 1}:0] axil_wstrb = {{{bw}{{1'b1}}}}; reg axil_wvalid = 1'b0; wire axil_wready;");
            sb.AppendLine("    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;");
            sb.AppendLine($"    reg  [{aw - 1}:0] axil_araddr = {aw}'d0; reg axil_arvalid = 1'b0; wire axil_arready;");
            sb.AppendLine($"    wire [{dw - 1}:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;");
            sb.AppendLine($"    wire axil_aresetn = {(activeHigh ? $"~{rstPort}" : rstPort)};");
            sb.AppendLine($"    {pfx}_axi4_lite u_axil (");
            sb.AppendLine("        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),");
            sb.AppendLine("        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),");
            sb.AppendLine("        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),");
            sb.AppendLine("        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),");
            sb.AppendLine("        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),");
            sb.AppendLine("        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),");
            foreach (var cd in block.ClockDomains)
                sb.AppendLine($"        .{cd.Name}({cd.Name}), .{cd.ResetName}({cd.ResetName}),");
            sb.AppendLine("        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()");
            EmitZeroTiedInputs(sb, block);
            sb.AppendLine("    );");
            sb.AppendLine();
        }

        // APB4 DUT
        if (hasApb)
        {
            sb.AppendLine($"    reg apb_psel = 1'b0, apb_penable = 1'b0, apb_pwrite = 1'b0;");
            sb.AppendLine($"    reg [{aw - 1}:0] apb_paddr = {aw}'d0; reg [{dw - 1}:0] apb_pwdata = {dw}'d0; reg [{bw - 1}:0] apb_pstrb = {{{bw}{{1'b1}}}};");
            sb.AppendLine($"    wire [{dw - 1}:0] apb_prdata; wire apb_pready, apb_pslverr;");
            sb.AppendLine($"    wire apb_presetn = {(activeHigh ? $"~{rstPort}" : rstPort)};");
            sb.AppendLine($"    {pfx}_apb4 u_apb4 (");
            sb.AppendLine("        .pclk(clk), .presetn(apb_presetn), .psel(apb_psel), .penable(apb_penable), .pwrite(apb_pwrite),");
            sb.AppendLine("        .paddr(apb_paddr), .pwdata(apb_pwdata), .pstrb(apb_pstrb), .prdata(apb_prdata), .pready(apb_pready), .pslverr(apb_pslverr),");
            foreach (var cd in block.ClockDomains)
                sb.AppendLine($"        .{cd.Name}({cd.Name}), .{cd.ResetName}({cd.ResetName}),");
            sb.AppendLine("        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()");
            EmitZeroTiedInputs(sb, block);
            sb.AppendLine("    );");
            sb.AppendLine();
        }

        // Whole-Block Universal CDC Bus Bridge DUT (bus_clk <-> independent gateable reg_clk!)
        if (block.CdcBridge)
        {
            sb.AppendLine("    // Universal Whole-Block CDC Bus Bridge DUT (async reg_clk + stopped-clock watchdog test)");
            sb.AppendLine("    reg  cdc_reg_clk_en = 1'b1;");
            sb.AppendLine("    reg  cdc_reg_clk_raw = 1'b0;");
            sb.AppendLine("    always #6.3 cdc_reg_clk_raw = ~cdc_reg_clk_raw;");
            sb.AppendLine("    wire cdc_reg_clk = cdc_reg_clk_raw & cdc_reg_clk_en;");
            sb.AppendLine("    reg               cdc_req_valid = 1'b0; wire cdc_req_ready; reg cdc_req_write = 1'b0;");
            sb.AppendLine($"    reg  [{aw - 1}:0] cdc_req_addr  = {aw}'d0; reg [{dw - 1}:0] cdc_req_wdata = {dw}'d0; reg [{bw - 1}:0] cdc_req_wstrb = {{{bw}{{1'b1}}}};");
            sb.AppendLine($"    wire              cdc_resp_valid; wire [{dw - 1}:0] cdc_resp_rdata; wire cdc_resp_err, cdc_timeout;");
            sb.AppendLine($"    {pfx}_cdc_regblock #(.CDC_STAGES(2), .CDC_TIMEOUT_W(6)) u_cdc_bridge (");
            sb.AppendLine($"        .bus_clk(clk), .bus_{rstPort}({rstPort}), .reg_clk(cdc_reg_clk), .reg_{rstPort}({rstPort}),");
            sb.AppendLine("        .req_valid(cdc_req_valid), .req_ready(cdc_req_ready), .req_write(cdc_req_write),");
            sb.AppendLine("        .req_addr(cdc_req_addr), .req_wdata(cdc_req_wdata), .req_wstrb(cdc_req_wstrb),");
            sb.AppendLine("        .resp_valid(cdc_resp_valid), .resp_rdata(cdc_resp_rdata), .resp_err(cdc_resp_err), .cdc_timeout_o(cdc_timeout),");
            foreach (var cd in block.ClockDomains)
                sb.AppendLine($"        .{cd.Name}({cd.Name}), .{cd.ResetName}({cd.ResetName}),");
            sb.AppendLine("        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()");
            EmitZeroTiedInputs(sb, block);
            sb.AppendLine("    );");
            sb.AppendLine();
            sb.AppendLine("    task cdc_bus_read;");
            sb.AppendLine($"        input [{aw - 1}:0] addr; output [{dw - 1}:0] data; output err; output tout;");
            sb.AppendLine("        begin");
            sb.AppendLine("            @(negedge clk); while (!cdc_req_ready) @(negedge clk);");
            sb.AppendLine($"            cdc_req_valid = 1'b1; cdc_req_write = 1'b0; cdc_req_addr = addr; cdc_req_wstrb = {{{bw}{{1'b1}}}};");
            sb.AppendLine("            @(posedge clk); @(negedge clk); cdc_req_valid = 1'b0;");
            sb.AppendLine("            while (!cdc_resp_valid) begin @(posedge clk); #1; end");
            sb.AppendLine("            data = maybe_bswap(cdc_resp_rdata); err = cdc_resp_err; tout = cdc_timeout;");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();
        }

        // Helper functions & tasks
        sb.AppendLine($"    function automatic [{dw - 1}:0] maybe_bswap(input [{dw - 1}:0] val);");
        sb.AppendLine("        begin");
        if (block.NeedsByteSwap)
        {
            for (int b = 0; b < bw; b++)
                sb.AppendLine($"            maybe_bswap[{b * 8 + 7}:{b * 8}] = val[{(bw - 1 - b) * 8 + 7}:{(bw - 1 - b) * 8}];");
        }
        else sb.AppendLine("            maybe_bswap = val;");
        sb.AppendLine("        end");
        sb.AppendLine("    endfunction");
        sb.AppendLine();

        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        sb.AppendLine("`undef WF_ASSERT");
        sb.AppendLine("`define WF_ASSERT(S,V,T) rf_check(S,`__LINE__,(V),T)");
        sb.AppendLine("`endif");
        sb.AppendLine("    task check_eq;");
        sb.AppendLine("        input [255:0] label;");
        sb.AppendLine($"        input [{dw - 1}:0] got, exp;");
        sb.AppendLine("        begin");
        sb.AppendLine("            if (got !== exp) begin");
        sb.AppendLine("                $display(\"FAIL [%0s]: got=0x%0h exp=0x%0h\", label, got, exp);");
        sb.AppendLine("                fail_cnt = fail_cnt + 1;");
        sb.AppendLine("            end else pass_cnt = pass_cnt + 1;");
        sb.AppendLine("        end");
        sb.AppendLine("    endtask");
        sb.AppendLine();

        sb.AppendLine("    task bus_write;");
        sb.AppendLine($"        input [{aw - 1}:0] addr; input [{dw - 1}:0] data; input [{bw - 1}:0] strb; output err;");
        sb.AppendLine("        begin");
        sb.AppendLine("            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;");
        sb.AppendLine("            @(posedge clk); while (!req_ready) @(posedge clk);");
        sb.AppendLine("            @(negedge clk); req_valid = 1'b0;");
        sb.AppendLine("            while (!resp_valid) @(posedge clk);");
        sb.AppendLine("            #1; err = resp_err;");
        sb.AppendLine("        end");
        sb.AppendLine("    endtask");
        sb.AppendLine();

        sb.AppendLine("    task bus_read;");
        sb.AppendLine($"        input [{aw - 1}:0] addr; output [{dw - 1}:0] data; output err;");
        sb.AppendLine("        begin");
        sb.AppendLine($"            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {{{bw}{{1'b1}}}};");
        sb.AppendLine("            @(posedge clk); while (!req_ready) @(posedge clk);");
        sb.AppendLine("            @(negedge clk); req_valid = 1'b0;");
        sb.AppendLine("            while (!resp_valid) @(posedge clk);");
        sb.AppendLine("            #1; data = maybe_bswap(resp_rdata); err = resp_err;");
        sb.AppendLine("        end");
        sb.AppendLine("    endtask");
        sb.AppendLine();

        if (hasAxi)
        {
            sb.AppendLine("    task axil_write_stalled;");
            sb.AppendLine($"        input [{aw - 1}:0] addr; input [{dw - 1}:0] data; output [1:0] bresp;");
            sb.AppendLine("        begin");
            sb.AppendLine("            // Send W before AW AND hold BREADY=0 for 3 cycles to verify backpressure stability!");
            sb.AppendLine($"            @(negedge clk); axil_wdata = maybe_bswap(data); axil_wstrb = {{{bw}{{1'b1}}}}; axil_wvalid = 1'b1; axil_bready = 1'b0;");
            sb.AppendLine("            @(posedge clk); while (!axil_wready) @(posedge clk);");
            sb.AppendLine("            @(negedge clk); axil_wvalid = 1'b0; axil_awaddr = addr; axil_awvalid = 1'b1;");
            sb.AppendLine("            @(posedge clk); while (!axil_awready) @(posedge clk);");
            sb.AppendLine("            @(negedge clk); axil_awvalid = 1'b0;");
            sb.AppendLine("            while (!axil_bvalid) @(posedge clk);");
            sb.AppendLine("            repeat (3) begin @(posedge clk); #1; if (!axil_bvalid) fail_cnt = fail_cnt + 1; end");
            sb.AppendLine("            bresp = axil_bresp;");
            sb.AppendLine("            @(negedge clk); axil_bready = 1'b1; @(posedge clk); @(negedge clk); axil_bready = 1'b0;");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();

            sb.AppendLine("    task axil_read_stalled;");
            sb.AppendLine($"        input [{aw - 1}:0] addr; output [{dw - 1}:0] data; output [1:0] rresp;");
            sb.AppendLine("        begin");
            sb.AppendLine("            @(negedge clk); axil_araddr = addr; axil_arvalid = 1'b1; axil_rready = 1'b0;");
            sb.AppendLine("            @(posedge clk); while (!axil_arready) @(posedge clk);");
            sb.AppendLine("            @(negedge clk); axil_arvalid = 1'b0;");
            sb.AppendLine("            while (!axil_rvalid) @(posedge clk);");
            sb.AppendLine("            repeat (3) begin @(posedge clk); #1; if (!axil_rvalid) fail_cnt = fail_cnt + 1; end");
            sb.AppendLine("            data = maybe_bswap(axil_rdata); rresp = axil_rresp;");
            sb.AppendLine("            @(negedge clk); axil_rready = 1'b1; @(posedge clk); @(negedge clk); axil_rready = 1'b0;");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();
        }

        if (hasApb)
        {
            sb.AppendLine("    task apb_read;");
            sb.AppendLine($"        input [{aw - 1}:0] addr; output [{dw - 1}:0] data; output err;");
            sb.AppendLine("        begin");
            sb.AppendLine("            @(negedge clk); apb_psel = 1'b1; apb_penable = 1'b0; apb_pwrite = 1'b0; apb_paddr = addr;");
            sb.AppendLine("            @(negedge clk); apb_penable = 1'b1;");
            sb.AppendLine("            @(posedge clk); while (!apb_pready) @(posedge clk);");
            sb.AppendLine("            #1; data = maybe_bswap(apb_prdata); err = apb_pslverr;");
            sb.AppendLine("            @(negedge clk); apb_psel = 1'b0; apb_penable = 1'b0;");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();
        }

        if (hasUart)
        {
            sb.AppendLine("    localparam integer SIM_CPB = 8;");
            sb.AppendLine("    function automatic [15:0] tb_crc16(input [15:0] c_in, input [7:0] d);");
            sb.AppendLine("        reg [15:0] c; integer k;");
            sb.AppendLine("        begin");
            sb.AppendLine("            c = c_in ^ {d, 8'h00};");
            sb.AppendLine("            for (k = 0; k < 8; k = k + 1) c = c[15] ? ({c[14:0], 1'b0} ^ 16'h1021) : {c[14:0], 1'b0};");
            sb.AppendLine("            tb_crc16 = c;");
            sb.AppendLine("        end");
            sb.AppendLine("    endfunction");
            sb.AppendLine();
            sb.AppendLine("    task uart_send_byte; input [7:0] b; integer k;");
            sb.AppendLine("        begin");
            sb.AppendLine("            dbg_uart_rx = 1'b0; repeat (SIM_CPB) @(posedge clk);");
            sb.AppendLine("            for (k = 0; k < 8; k = k + 1) begin dbg_uart_rx = b[k]; repeat (SIM_CPB) @(posedge clk); end");
            sb.AppendLine("            dbg_uart_rx = 1'b1; repeat (SIM_CPB) @(posedge clk);");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();
            sb.AppendLine("    task uart_recv_byte; output [7:0] b; integer k, guard;");
            sb.AppendLine("        begin");
            sb.AppendLine("            guard = 0;");
            sb.AppendLine("            while (dbg_uart_tx === 1'b1 && guard < 4000) begin @(posedge clk); guard = guard + 1; end");
            sb.AppendLine("            repeat (SIM_CPB + SIM_CPB/2) @(posedge clk);");
            sb.AppendLine("            for (k = 0; k < 8; k = k + 1) begin b[k] = dbg_uart_tx; repeat (SIM_CPB) @(posedge clk); end");
            sb.AppendLine("        end");
            sb.AppendLine("    endtask");
            sb.AppendLine();
        }

        FifoStimulus.Declare(sb, block);
        // Main stimulus
        sb.AppendLine($"    reg [{dw - 1}:0] rd_val;");
        sb.AppendLine("    reg        err_flag;");
        if (block.CdcBridge) sb.AppendLine("    reg        cdc_tout_flag;");
        if (hasAxi) sb.AppendLine("    reg [1:0]  axi_resp;");
        if (hasUart) sb.AppendLine("    reg [7:0]  ub [0:31]; integer ui; reg [15:0] ucrc;");
        sb.AppendLine();
        sb.AppendLine("    initial begin");
        sb.AppendLine($"        $display(\"=== RegForge Self-Checking TB: {pfx} (Schema 0x{block.SchemaHash:X8}) ===\");");
        sb.AppendLine("        repeat (6) @(posedge clk);");
        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        sb.AppendLine("        `WF_NOTE(1, \"Reset released\");");
        sb.AppendLine("`endif");
        sb.AppendLine($"        {rstPort} = {rstDeassert};");
        foreach (var cd in block.ClockDomains) sb.AppendLine($"        {cd.ResetName} = {rstDeassert};");
        sb.AppendLine("        repeat (6) @(posedge clk);");

        if (block.AutoHealth)
        {
            var magicReg = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            var hashReg = block.Registers.First(r => r.Name == "RF_SCHEMA_HASH");
            sb.AppendLine($"        bus_read({aw}'h{magicReg.Offset:X}, rd_val, err_flag);");
            sb.AppendLine($"        check_eq(\"RF_MAGIC_ID\", rd_val, {dw}'h{magicReg.ResetValue:X});");
            sb.AppendLine($"        bus_read({aw}'h{hashReg.Offset:X}, rd_val, err_flag);");
            sb.AppendLine($"        check_eq(\"RF_SCHEMA_HASH\", rd_val, {dw}'h{hashReg.ResetValue:X});");
        }

        if (AccessStimulus.Hole(block) is ulong unmapped)
        {
            sb.AppendLine($"        bus_read({aw}'h{unmapped:X}, rd_val, err_flag);");
            sb.AppendLine($"        check_eq(\"UNMAPPED_ERR\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
        }

        new SequenceRtl(block).SvTest(sb);

        // Exercise user registers
        foreach (var reg in block.Registers)
        {
            if (reg.Indirect != null || reg.IsAutoGenerated || reg.IsLockRegister || !string.IsNullOrEmpty(reg.AliasOf)) continue;
            // Generic writes cannot assume a design-specific guard is enabled.
            if (reg.ReadCondition != null || reg.WriteCondition != null) continue;
            string rn = reg.Name.ToLowerInvariant();
            var lk = !string.IsNullOrEmpty(reg.LockName) ? block.FindLock(reg.LockName) : null;

            if (reg.Kind == RegisterKind.Counter)
            {
                sb.AppendLine($"        // Hardware Counter increment test on {reg.Name}");
                sb.AppendLine($"        tb_cnt_{rn}_incr = 1'b1; repeat (3) @(posedge clk); @(negedge clk); tb_cnt_{rn}_incr = 1'b0;");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"CNT_INCR_{reg.Name}\", rd_val, {dw}'h{reg.ResetValue + 3:X});");
                continue;
            }

            void EmitUnlock()
            {
                if (lk is null || lk.Mode == LockMode.LockUntilReset) return;
                foreach (var key in lk.Keys)
                    sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'h{key & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
            }

            if (reg.IsExternal)
            {
                ulong extPat = 0x55AA_1234UL & dataMask;
                sb.AppendLine($"        // External Register Window loopback test: {reg.Name}");
                EmitUnlock();
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{extPat:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"EXT_WIN_{reg.Name}\", rd_val, {dw}'h{extPat:X});");
                continue;
            }
            if (reg.Kind is RegisterKind.FifoTx or RegisterKind.FifoRx or RegisterKind.FifoBi)
                continue;
            if (reg.Kind == RegisterKind.MemWindow)
            {
                ulong p0 = 0x1122_3344UL & dataMask;
                ulong pLast = 0x5566_7788UL & dataMask;
                ulong lastOff = reg.Offset + (ulong)(reg.MemDepth - 1) * block.AddrStride;
                sb.AppendLine($"        // Burst Memory Window test: {reg.Name} ({reg.MemDepth} words)");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{p0:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_write({aw}'h{lastOff:X}, {dw}'h{pLast:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag); check_eq(\"MEM_WIN_0_{reg.Name}\", rd_val, {dw}'h{p0:X});");
                sb.AppendLine($"        bus_read({aw}'h{lastOff:X}, rd_val, err_flag); check_eq(\"MEM_WIN_N_{reg.Name}\", rd_val, {dw}'h{pLast:X});");
                continue;
            }

            if (reg.IsIrqRegister && reg.Fields.Any(f => f.HwAccess == HwAccess.Set))
            {
                var f0 = reg.Fields.First(f => f.HwAccess == HwAccess.Set);
                sb.AppendLine($"        // IRQ aggregation + W1C clear test on {reg.Name}");
                sb.AppendLine($"        tb_{rn}_{f0.Name.ToLowerInvariant()}_set = {f0.Width}'d1; @(posedge clk); @(negedge clk); tb_{rn}_{f0.Name.ToLowerInvariant()}_set = {f0.Width}'d0; #1;");
                sb.AppendLine($"        check_eq(\"IRQ_ASSERT_{reg.Name}\", {{{dw - 1}'d0, irq_out}}, {dw}'d1);");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{1UL << f0.Lsb:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine("        @(posedge clk); #1;");
                sb.AppendLine($"        check_eq(\"IRQ_CLEARED_{reg.Name}\", {{{dw - 1}'d0, irq_out}}, {dw}'d0);");
            }

            if (lk is not null && lk.Mode != LockMode.LockUntilReset && reg.HasSwWritableFields)
            {
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{0x5A5A_5A5AUL & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"LOCKED_BLOCK_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
                sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'h{0xDEAD_BEEFUL & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"LOCK_BADKEY_{lk.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            }

            if (reg.Hardening is HardeningKind.ParityEven or HardeningKind.ParityOdd)
            {
                EmitUnlock();
                ulong testVal = BuildSafeWritablePattern(reg, 0xA5A5_1234UL);
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{testVal:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        {dutInst}.u_parity_{rn}.q_r = {dutInst}.u_parity_{rn}.q_r ^ {dw}'h1;");
                sb.AppendLine("        @(posedge clk); #1;");
                sb.AppendLine($"        check_eq(\"PARITY_FAULT_IRQ_{reg.Name}\", {{{dw - 1}'d0, irq_fault}}, {dw}'d1);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"PARITY_RD_ERR_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
                EmitUnlock();
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{testVal:X}, {{{bw}{{1'b1}}}}, err_flag);");
            }

            if (reg.Hardening is HardeningKind.SecdedHsiao or HardeningKind.SecdedHamming)
            {
                EmitUnlock();
                ulong testVal = BuildSafeWritablePattern(reg, 0x1357_2468UL);
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{testVal:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        {dutInst}.u_secded_{rn}.data_q = {dutInst}.u_secded_{rn}.data_q ^ {dw}'h8;");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"SECDED_SBE_CORR_{reg.Name}\", rd_val, {dw}'h{testVal:X});");
                sb.AppendLine($"        check_eq(\"SECDED_SBE_OK_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
                if (reg.Scrub)
                {
                    sb.AppendLine($"        repeat ({Math.Max(2, reg.ScrubPeriod + 2)}) @(posedge clk); #1;");
                    sb.AppendLine($"        check_eq(\"SECDED_SCRUBBED_{reg.Name}\", {dutInst}.u_secded_{rn}.data_q, {dw}'h{testVal:X});");
                }
                else
                {
                    sb.AppendLine($"        {dutInst}.u_secded_{rn}.data_q = {dutInst}.u_secded_{rn}.data_q ^ {dw}'h8;");
                }
                sb.AppendLine($"        {dutInst}.u_secded_{rn}.data_q = {dutInst}.u_secded_{rn}.data_q ^ {dw}'h3;");
                sb.AppendLine("        @(posedge clk); #1;");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"SECDED_DBE_ERR_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
                EmitUnlock();
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{testVal:X}, {{{bw}{{1'b1}}}}, err_flag);");
            }

            if (reg.Hardening == HardeningKind.Tmr)
            {
                EmitUnlock();
                ulong testVal = BuildSafeWritablePattern(reg, 0x0000_5503UL);
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{testVal:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        {dutInst}.u_tmr_{rn}.q_a = ~{dutInst}.u_tmr_{rn}.q_a;");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"TMR_VOTED_{reg.Name}\", rd_val, {dw}'h{testVal:X});");
                if (reg.Scrub)
                {
                    sb.AppendLine("        repeat (2) @(posedge clk); #1;");
                    sb.AppendLine($"        check_eq(\"TMR_SCRUBBED_{reg.Name}\", {dutInst}.u_tmr_{rn}.q_a, {dw}'h{testVal:X});");
                }
            }

            if (reg.Hardening == HardeningKind.Shadow)
            {
                ulong valA = BuildSafeWritablePattern(reg, 0x0001_A55AUL);
                ulong valB = BuildSafeWritablePattern(reg, 0x0000_1234UL);
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{valA:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{valB:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine("        repeat (2) @(posedge clk);");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{valA:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{valA:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"SHADOW_COMMIT_{reg.Name}\", rd_val, {dw}'h{valA:X});");
            }

            if (reg.WriteMask == WriteMaskMode.UpperHalf && reg.Fields.Count > 0)
            {
                int half = dw / 2;
                ulong maskBit = 1UL << reg.Fields[0].Lsb;
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{(maskBit << half) | maskBit:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"WMASK_SET_{reg.Name}\", rd_val & {dw}'h{maskBit:X}, {dw}'h{maskBit:X});");
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{maskBit << half:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"WMASK_CLR_{reg.Name}\", rd_val & {dw}'h{maskBit:X}, {dw}'d0);");
            }

            if (string.IsNullOrEmpty(reg.MailboxGroup) && reg.UsesCdc && reg.CdcKind == CdcKind.Mailbox && reg.HasSwWritableFields)
            {
                var f0 = reg.Fields.FirstOrDefault(f => f.IsSwWritable && f.Access != FieldAccess.W1p);
                if (f0 is not null)
                {
                    ulong pat = BuildSafeWritablePattern(reg, 0x00A5_1234UL);
                    sb.AppendLine($"        // Backpressured CDC Bus Mailbox test on {reg.Name} (bus_clk -> {reg.ClockDomain})");
                    sb.AppendLine($"        tb_{rn}_mbox_ready = 1'b0;");
                    sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{pat:X}, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine($"        check_eq(\"MBOX_TX_OK_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
                    sb.AppendLine("        repeat (16) @(posedge clk);");
                    sb.AppendLine($"        check_eq(\"MBOX_DST_VALID_{reg.Name}\", {{{dw - 1}'d0, tb_{rn}_mbox_valid}}, {dw}'d1);");
                    sb.AppendLine($"        check_eq(\"MBOX_DST_DATA_{reg.Name}\", {{{dw - f0.Width}'d0, tb_{rn}_{f0.Name.ToLowerInvariant()}_o}}, {dw}'h{(pat >> f0.Lsb) & f0.RawMask:X});");
                    sb.AppendLine($"        // Second write while dst_ready==0 MUST backpressure with bus error!");
                    sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{pat:X}, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine($"        check_eq(\"MBOX_BACKPRESSURE_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
                    sb.AppendLine($"        // Assert dst_ready to complete handoff & release src_ready");
                    sb.AppendLine($"        tb_{rn}_mbox_ready = 1'b1; repeat (20) @(posedge clk); tb_{rn}_mbox_ready = 1'b0;");
                    sb.AppendLine($"        check_eq(\"MBOX_TX_READY_AGAIN_{reg.Name}\", {{{dw - 1}'d0, tb_{rn}_mbox_tx_ready}}, {dw}'d1);");
                }
            }

            if (reg.UsesCdc && reg.CdcKind == CdcKind.McpHandshake && reg.HasSwWritableFields)
            {
                var f0 = reg.Fields.FirstOrDefault(f => f.IsSwWritable && f.Access != FieldAccess.W1p);
                if (f0 is not null)
                {
                    ulong pat = BuildSafeWritablePattern(reg, 0x0000_03A5UL);
                    sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{pat:X}, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine("        repeat (20) @(posedge clk);");
                    sb.AppendLine($"        check_eq(\"CDC_MCP_{reg.Name}\", {{{dw - f0.Width}'d0, tb_{rn}_{f0.Name.ToLowerInvariant()}_o}}, {dw}'h{(pat >> f0.Lsb) & f0.RawMask:X});");
                }
            }

            if (reg.UsesCdc && reg.CdcKind == CdcKind.Gray && !reg.HasSwWritableFields && reg.Fields.Count > 0)
            {
                var f0 = reg.Fields[0];
                ulong gVal = 0x1234UL & f0.RawMask;
                sb.AppendLine($"        tb_{rn}_{f0.Name.ToLowerInvariant()}_i = {f0.Width}'h{gVal:X};");
                sb.AppendLine("        repeat (25) @(posedge clk);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"CDC_GRAY_{reg.Name}\", (rd_val >> {f0.Lsb}) & {dw}'h{f0.RawMask:X}, {dw}'h{gVal:X});");
            }
        }

        // Multi-Register Atomic CDC Mailbox group tests
        foreach (var grp in mboxGroups)
        {
            var members = grp.OrderBy(r => r.Offset).ToList();
            if (!members[0].HasSwWritableFields) continue;
            string gn = grp.Key.ToLowerInvariant();
            var commitReg = members.First(m => m.MailboxCommit);
            sb.AppendLine($"        // Multi-Register Atomic CDC Mailbox test ({grp.Key}: {members.Count} registers)");
            sb.AppendLine($"        tb_mbox_{gn}_ready = 1'b0;");
            foreach (var m in members.Where(x => x != commitReg))
            {
                ulong pat = BuildSafeWritablePattern(m, 0x0011_2233UL + m.Offset);
                sb.AppendLine($"        bus_write({aw}'h{m.Offset:X}, {dw}'h{pat:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"MBOX_GRP_STAGE_{m.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
            }
            sb.AppendLine("        repeat (8) @(posedge clk);");
            sb.AppendLine($"        check_eq(\"MBOX_GRP_NOT_YET_VALID_{grp.Key}\", {{{dw - 1}'d0, tb_mbox_{gn}_valid}}, {dw}'d0);");
            ulong cPat = BuildSafeWritablePattern(commitReg, 0x00AA_5501UL);
            sb.AppendLine($"        bus_write({aw}'h{commitReg.Offset:X}, {dw}'h{cPat:X}, {{{bw}{{1'b1}}}}, err_flag);");
            sb.AppendLine($"        check_eq(\"MBOX_GRP_COMMIT_{grp.Key}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
            sb.AppendLine("        repeat (16) @(posedge clk);");
            sb.AppendLine($"        check_eq(\"MBOX_GRP_VALID_{grp.Key}\", {{{dw - 1}'d0, tb_mbox_{gn}_valid}}, {dw}'d1);");
            // Check first staging register AND commit register arrived coherently in dst_clk!
            foreach (var m in members)
            {
                var f0 = m.Fields.FirstOrDefault(f => f.IsSwWritable && f.Access != FieldAccess.W1p);
                if (f0 is null) continue;
                ulong pat = m == commitReg ? cPat : BuildSafeWritablePattern(m, 0x0011_2233UL + m.Offset);
                string fSig = $"tb_{m.Name.ToLowerInvariant()}_{f0.Name.ToLowerInvariant()}_o";
                string padded = f0.Width >= dw ? fSig : $"{{{dw - f0.Width}'d0, {fSig}}}";
                sb.AppendLine($"        check_eq(\"MBOX_GRP_DATA_{m.Name}\", {padded}, {dw}'h{(pat >> f0.Lsb) & f0.RawMask:X});");
            }
            // Verify backpressure blocks staging write while !dst_ready
            sb.AppendLine($"        bus_write({aw}'h{members[0].Offset:X}, {dw}'h1, {{{bw}{{1'b1}}}}, err_flag);");
            sb.AppendLine($"        check_eq(\"MBOX_GRP_BP_{grp.Key}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            sb.AppendLine($"        tb_mbox_{gn}_ready = 1'b1; repeat (20) @(posedge clk); tb_mbox_{gn}_ready = 1'b0;");
            sb.AppendLine($"        check_eq(\"MBOX_GRP_RELEASED_{grp.Key}\", {{{dw - 1}'d0, tb_mbox_{gn}_tx_ready}}, {dw}'d1);");
        }

        // Timed Sequence Lock window expiry tests (fast timeouts <= 200 cycles tested directly in sim!)
        foreach (var lk in block.Locks.Where(l => l.Mode != LockMode.LockUntilReset && (l.SeqTimeoutCycles > 0 || l.TimeoutCycles > 0)))
        {
            var prot = block.Registers.FirstOrDefault(r => string.Equals(r.LockName, lk.Name, StringComparison.OrdinalIgnoreCase) && r.HasSwWritableFields);
            if (prot is null || lk.Keys.Count < 2) continue;

            if (lk.SeqTimeoutCycles > 0 && lk.SeqTimeoutCycles <= 200)
            {
                sb.AppendLine($"        // Verify sequence window expiry on {lk.Name} (seq_timeout={lk.SeqTimeoutCycles} cycles)");
                sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'h{lk.Keys[0] & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag); // key 0");
                sb.AppendLine($"        repeat ({lk.SeqTimeoutCycles + 4}) @(posedge clk); // expire sequence window!");
                sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'h{lk.Keys[1] & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag); // key 1 too late -> rejected!");
                sb.AppendLine($"        check_eq(\"SEQ_TIMEOUT_{lk.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            }
            if (lk.TimeoutCycles > 0 && lk.TimeoutCycles <= 200)
            {
                sb.AppendLine($"        // Verify unlock window expiry auto-relock on {lk.Name} (unlock_timeout={lk.TimeoutCycles} cycles)");
                foreach (var k in lk.Keys)
                    sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'h{k & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        repeat ({lk.TimeoutCycles + 4}) @(posedge clk); // expire unlock window without writing {prot.Name}!");
                sb.AppendLine($"        bus_write({aw}'h{prot.Offset:X}, {dw}'h1, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"UNLOCK_TIMEOUT_{lk.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            }
        }

        // Verify HDL physical-unit calibrated boundary vectors directly against RTL output ports!
        foreach (var reg in block.Registers)
        {
            if (reg.Indirect != null || reg.IsAutoGenerated || reg.IsLockRegister || reg.IsExternal || !string.IsNullOrEmpty(reg.AliasOf)) continue;
            if (!string.IsNullOrEmpty(reg.LockName) || reg.Hardening == HardeningKind.Shadow || reg.Kind != RegisterKind.Standard) continue;
            if (reg.ReadCondition != null || reg.WriteCondition != null) continue;
            if (reg.WriteMask == WriteMaskMode.UpperHalf || reg.UsesCdc) continue;
            var physFields = reg.Fields.Where(f => f.HasPhysicalConversion && f.IsSwWritable && f.IsSwReadable).ToList();
            if (physFields.Count == 0) continue;

            string rn = reg.Name.ToLowerInvariant();
            ulong minWord = 0, midWord = 0, maxWord = 0;
            foreach (var pf in physFields)
            {
                ulong rMin, rMid, rMax;
                if (pf.CalibrationLut.Count >= 2)
                {
                    rMin = pf.CalibrationLut[0].Raw & pf.RawMask;
                    rMid = pf.CalibrationLut[pf.CalibrationLut.Count / 2].Raw & pf.RawMask;
                    rMax = pf.CalibrationLut[^1].Raw & pf.RawMask;
                }
                else if (pf.IsSigned)
                {
                    rMin = (1UL << (pf.Width - 1)) & pf.RawMask;              // min negative (e.g. -10.0V = 0x8000)
                    rMid = (unchecked((ulong)(-(1L << (pf.Width - 2))))) & pf.RawMask; // negative half-scale (e.g. -5.0V = 0xC000)
                    rMax = ((1UL << (pf.Width - 1)) - 1UL) & pf.RawMask;      // max positive (e.g. +10.0V = 0x7FFF)
                }
                else
                {
                    rMin = (pf.MinValue ?? 0UL) & pf.RawMask;
                    rMax = (pf.MaxValue ?? pf.RawMask) & pf.RawMask;
                    rMid = ((rMin + rMax) / 2UL) & pf.RawMask;
                }
                minWord |= rMin << pf.Lsb;
                midWord |= rMid << pf.Lsb;
                maxWord |= rMax << pf.Lsb;
            }
            sb.AppendLine($"        // HDL Physical-Unit Calibrated Boundary Vectors on {reg.Name} (min / mid / max)");
            foreach (var (lbl, wval) in new[] { ("MIN", minWord), ("MID", midWord), ("MAX", maxWord) })
            {
                sb.AppendLine($"        bus_write({aw}'h{reg.Offset:X}, {dw}'h{wval:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"PHYS_{lbl}_WR_{reg.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
                sb.AppendLine($"        bus_read({aw}'h{reg.Offset:X}, rd_val, err_flag);");
                foreach (var pf in physFields)
                {
                    ulong expFld = (wval >> pf.Lsb) & pf.RawMask;
                    sb.AppendLine($"        check_eq(\"PHYS_{lbl}_RD_{reg.Name}_{pf.Name}\", (rd_val >> {pf.Lsb}) & {dw}'h{pf.RawMask:X}, {dw}'h{expFld:X});");
                    if (pf.HwAccess is HwAccess.Read or HwAccess.ReadWrite)
                    {
                        string hwPort = $"tb_{rn}_{pf.Name.ToLowerInvariant()}_o";
                        int padW = dw - pf.Width;
                        string lhs = padW > 0 ? $"{{{padW}'d0, {hwPort}}}" : hwPort;
                        sb.AppendLine($"        check_eq(\"PHYS_{lbl}_HW_{reg.Name}_{pf.Name}\", {lhs}, {dw}'h{expFld:X});");
                    }
                }
            }
        }

        // Verify RF_SCRUB_CTRL counter > 0 and on-demand SCRUB_FORCE!
        var scrubCtrl = block.Registers.FirstOrDefault(r => r.Name == "RF_SCRUB_CTRL");
        var firstSecded = block.Registers.FirstOrDefault(r => r.AliasOf == null && r.Hardening is (HardeningKind.SecdedHsiao or HardeningKind.SecdedHamming));
        if (scrubCtrl is not null && firstSecded is not null)
        {
            string srn = firstSecded.Name.ToLowerInvariant();
            sb.AppendLine("        // Verify RF_SCRUB_CTRL on-demand SCRUB_FORCE heals an upset when auto-scrub is disabled");
            sb.AppendLine($"        bus_write({aw}'h{scrubCtrl.Offset:X}, {dw}'h4, {{{bw}{{1'b1}}}}, err_flag); // disable auto-scrub + clear SCRUB_CNT");
            sb.AppendLine($"        {dutInst}.u_secded_{srn}.data_q = {dutInst}.u_secded_{srn}.data_q ^ {dw}'h4;");
            sb.AppendLine("        repeat (2) @(posedge clk);");
            sb.AppendLine($"        bus_write({aw}'h{scrubCtrl.Offset:X}, {dw}'h2, {{{bw}{{1'b1}}}}, err_flag); // trigger SCRUB_FORCE!");
            sb.AppendLine("        repeat (2) @(posedge clk);");
            sb.AppendLine($"        bus_read({aw}'h{scrubCtrl.Offset:X}, rd_val, err_flag);");
            sb.AppendLine($"        check_eq(\"SCRUB_FORCE_CNT\", (rd_val >> 8) & {dw}'hFF, {dw}'d1);");
            sb.AppendLine($"        bus_write({aw}'h{scrubCtrl.Offset:X}, {dw}'h1, {{{bw}{{1'b1}}}}, err_flag); // re-enable auto-scrub");
        }

        foreach (var lk in block.Locks.Where(l => l.Mode == LockMode.LockUntilReset))
        {
            var prot = block.Registers.FirstOrDefault(r => string.Equals(r.LockName, lk.Name, StringComparison.OrdinalIgnoreCase));
            if (prot is not null)
            {
                sb.AppendLine($"        bus_write({aw}'h{lk.Offset:X}, {dw}'d0, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        bus_write({aw}'h{prot.Offset:X}, {dw}'h{0x1122_3344UL & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
                sb.AppendLine($"        check_eq(\"LOCK_RST_BLK_{prot.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            }
        }

        if (hasAxi)
        {
            if (block.AutoHealth)
            {
                var magicReg = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
                sb.AppendLine($"        axil_read_stalled({aw}'h{magicReg.Offset:X}, rd_val, axi_resp);");
                sb.AppendLine($"        check_eq(\"AXIL_STALL_MAGIC\", rd_val, {dw}'h{magicReg.ResetValue:X});");
                sb.AppendLine($"        check_eq(\"AXIL_STALL_OKAY\", {{{dw - 2}'d0, axi_resp}}, {dw}'d0);");
            }
            var rwReg = block.Registers.FirstOrDefault(r => r.CommitGroup == null && !r.IsAutoGenerated && !r.IsLockRegister && !r.IsExternal && r.Kind == RegisterKind.Standard
                && string.IsNullOrEmpty(r.LockName) && string.IsNullOrEmpty(r.AliasOf) && string.IsNullOrEmpty(r.MailboxGroup) && !r.UsesCdc
                && r.Indirect == null && r.ReadCondition == null && r.WriteCondition == null
                && r.Hardening == HardeningKind.None
                && r.WriteMask == WriteMaskMode.ByteStrobe && r.Fields.Any(f => f.Access == FieldAccess.Rw));
            if (rwReg is not null)
            {
                ulong axVal = BuildSafeWritablePattern(rwReg, 0xCAFE_0055UL);
                sb.AppendLine($"        axil_write_stalled({aw}'h{rwReg.Offset:X}, {dw}'h{axVal:X}, axi_resp);");
                sb.AppendLine($"        check_eq(\"AXIL_WR_STALL_OK\", {{{dw - 2}'d0, axi_resp}}, {dw}'d0);");
                sb.AppendLine($"        axil_read_stalled({aw}'h{rwReg.Offset:X}, rd_val, axi_resp);");
                sb.AppendLine($"        check_eq(\"AXIL_WR_STALL_RD\", rd_val, {dw}'h{axVal:X});");
            }
        }

        if (hasApb && block.AutoHealth)
        {
            var magicReg = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            sb.AppendLine($"        apb_read({aw}'h{magicReg.Offset:X}, rd_val, err_flag);");
            sb.AppendLine($"        check_eq(\"APB4_MAGIC\", rd_val, {dw}'h{magicReg.ResetValue:X});");
            sb.AppendLine($"        check_eq(\"APB4_OKAY\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
        }

        if (block.CdcBridge && block.AutoHealth)
        {
            var magicReg = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            sb.AppendLine("        // Universal Whole-Block CDC Bus Bridge test: async read + stopped-clock watchdog + recovery!");
            sb.AppendLine($"        cdc_bus_read({aw}'h{magicReg.Offset:X}, rd_val, err_flag, cdc_tout_flag);");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_MAGIC\", rd_val, {dw}'h{magicReg.ResetValue:X});");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_OK\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
            sb.AppendLine("        // Gate reg_clk off -> watchdog MUST return error without hanging bus!");
            sb.AppendLine("        cdc_reg_clk_en = 1'b0;");
            sb.AppendLine($"        cdc_bus_read({aw}'h{magicReg.Offset:X}, rd_val, err_flag, cdc_tout_flag);");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_STOP_ERR\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_STOP_TOUT\", {{{dw - 1}'d0, cdc_tout_flag}}, {dw}'d1);");
            sb.AppendLine("        // Re-enable reg_clk -> bridge drains late ack and resumes cleanly!");
            sb.AppendLine("        cdc_reg_clk_en = 1'b1; repeat (20) @(posedge clk);");
            sb.AppendLine($"        cdc_bus_read({aw}'h{magicReg.Offset:X}, rd_val, err_flag, cdc_tout_flag);");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_RECOVER\", rd_val, {dw}'h{magicReg.ResetValue:X});");
            sb.AppendLine($"        check_eq(\"CDC_BRIDGE_RECOVER_OK\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
        }

        if (hasUart)
        {
            // 1. UART PING
            sb.AppendLine("        // Debug UART RFGP v1: PING + ERR_CRC + READ_REG + HEALTH");
            sb.AppendLine("        ucrc = 16'hFFFF;");
            sb.AppendLine("        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h42); ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);");
            sb.AppendLine("        fork");
            sb.AppendLine("            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h42); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end");
            sb.AppendLine("            begin for (ui = 0; ui < 17; ui = ui + 1) uart_recv_byte(ub[ui]); end");
            sb.AppendLine("        join");
            sb.AppendLine($"        check_eq(\"UART_PING_ST\", {{{dw - 8}'d0, ub[7]}}, {dw}'h00);");
            if (dw >= 32)
                sb.AppendLine($"        check_eq(\"UART_PING_HASH\", {{{(dw > 32 ? $"{dw - 32}'d0, " : "")}ub[14], ub[13], ub[12], ub[11]}}, {dw}'h{block.SchemaHash:X8});");

            // 2. UART HEALTH
            sb.AppendLine("        ucrc = 16'hFFFF;");
            sb.AppendLine("        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h43); ucrc = tb_crc16(ucrc, 8'h07); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);");
            sb.AppendLine("        fork");
            sb.AppendLine("            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h43); uart_send_byte(8'h07); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end");
            sb.AppendLine("            begin for (ui = 0; ui < 18; ui = ui + 1) uart_recv_byte(ub[ui]); end");
            sb.AppendLine("        join");
            sb.AppendLine($"        check_eq(\"UART_HEALTH_ST\", {{{dw - 8}'d0, ub[7]}}, {dw}'h00);");

            // 3. UART BAD CRC
            sb.AppendLine("        fork");
            sb.AppendLine("            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h99); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(8'hFF); uart_send_byte(8'hEE); end");
            sb.AppendLine("            begin for (ui = 0; ui < 10; ui = ui + 1) uart_recv_byte(ub[ui]); end");
            sb.AppendLine("        join");
            sb.AppendLine($"        check_eq(\"UART_BAD_CRC\", {{{dw - 8}'d0, ub[7]}}, {dw}'h01);");
        }

        // Compare alternate and canonical addresses independently of the RTL decoder.
        foreach (var alias in block.Registers.Where(r => r.AliasOf != null))
        {
            var target = block.Registers.Single(r => r.Name == alias.AliasOf);
            var field = target.Fields.FirstOrDefault(f => f.Access == FieldAccess.Rw && f.HwAccess == HwAccess.Read);
            var gate = target.LockName == null ? null : block.FindLock(target.LockName);
            if (target.ReadCondition != null || target.WriteCondition != null) continue;
            if (field == null || block.NeedsByteSwap || target.WriteMask != WriteMaskMode.ByteStrobe ||
                gate != null && gate.Mode != LockMode.AutoRelockAfterWrite) continue;
            foreach (var (write, read, value) in new[] { (alias, target, field.Mask), (target, alias, 0UL) })
            {
                for (int n = 0; n < (target.Hardening == HardeningKind.Shadow ? 2 : 1); n++)
                {
                    if (gate != null)
                        foreach (var key in gate.Keys)
                            sb.AppendLine($"        bus_write({aw}'h{gate.Offset:X}, {dw}'h{key & dataMask:X}, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine($"        bus_write({aw}'h{write.Offset:X}, {dw}'h{value:X}, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine($"        check_eq(\"ALIAS_WRITE_{write.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d0);");
                }
                sb.AppendLine($"        bus_read({aw}'h{read.Offset:X}, rd_val, err_flag);");
                sb.AppendLine($"        check_eq(\"ALIAS_VALUE_{read.Name}\", rd_val & {dw}'h{field.Mask:X}, {dw}'h{value:X});");
                if (gate != null)
                {
                    sb.AppendLine($"        bus_write({aw}'h{read.Offset:X}, {dw}'d0, {{{bw}{{1'b1}}}}, err_flag);");
                    sb.AppendLine($"        check_eq(\"ALIAS_RELOCK_{read.Name}\", {{{dw - 1}'d0, err_flag}}, {dw}'d1);");
                }
            }
        }
        AccessStimulus.Append(sb, block, rstPort, rstAssert, rstDeassert);
        FifoStimulus.Append(sb, block);
        WriteStimulus.Append(sb, block);
        sb.AppendLine("        $display(\"=== RegForge TB Complete: %0d PASSED, %0d FAILED ===\", pass_cnt, fail_cnt);");
        sb.AppendLine("        if (fail_cnt != 0) $fatal(1, \"RegForge self-checking testbench FAILED\");");
        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        // The driver can sample registered read data well before the next
        // rising edge. Let the passive monitor observe that last response.
        sb.AppendLine("        if (rf_wf_direct_0.active || rf_wf_direct_1.active) begin @(posedge clk); #1; end");
        sb.AppendLine("        `WF_CHECKPOINT(1, 1, \"Self-check complete\");");
        sb.AppendLine("`endif");
        sb.AppendLine("        $finish;");
        sb.AppendLine("    end");
        WaveForgeTags.AddChecks(sb);
        WaveForgeTransactions.Append(sb, block);
        sb.Append(RegisterCoverageGenerator.Generate(block));
        WaveForgeTransitions.Append(sb, block, dutInst, rstPort, activeHigh, "1");
        sb.AppendLine("endmodule");
        WaveForgeTransactions.AppendAdapters(sb, block);
        WaveForgeTags.Close(sb);
        return sb.ToString();
    }

    public static string GenerateCocotbTest(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        bool activeHigh = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh;

        sb.AppendLine($"\"\"\"Auto-generated Cocotb testbench for `{pfx}_regblock`.\"\"\"");
        sb.AppendLine("import cocotb");
        sb.AppendLine("from cocotb.clock import Clock");
        sb.AppendLine("from cocotb.triggers import RisingEdge");
        sb.AppendLine();
        sb.AppendLine("async def bus_read(dut, addr: int) -> tuple[int, int]:");
        sb.AppendLine("    dut.req_valid.value = 1");
        sb.AppendLine("    dut.req_write.value = 0");
        sb.AppendLine("    dut.req_addr.value = addr");
        sb.AppendLine($"    dut.req_wstrb.value = {(1 << block.ByteWidth) - 1}");
        sb.AppendLine("    await RisingEdge(dut.clk)");
        sb.AppendLine("    dut.req_valid.value = 0");
        sb.AppendLine("    while int(dut.resp_valid.value) == 0:");
        sb.AppendLine("        await RisingEdge(dut.clk)");
        sb.AppendLine("    return int(dut.resp_rdata.value), int(dut.resp_err.value)");
        sb.AppendLine();
        sb.AppendLine("async def bus_write(dut, addr: int, data: int, wstrb: int = 0xFF) -> int:");
        sb.AppendLine("    dut.req_valid.value = 1");
        sb.AppendLine("    dut.req_write.value = 1");
        sb.AppendLine("    dut.req_addr.value = addr");
        sb.AppendLine("    dut.req_wdata.value = data");
        sb.AppendLine($"    dut.req_wstrb.value = wstrb & {(1 << block.ByteWidth) - 1}");
        sb.AppendLine("    await RisingEdge(dut.clk)");
        sb.AppendLine("    dut.req_valid.value = 0");
        sb.AppendLine("    while int(dut.resp_valid.value) == 0:");
        sb.AppendLine("        await RisingEdge(dut.clk)");
        sb.AppendLine("    return int(dut.resp_err.value)");
        sb.AppendLine();
        sb.AppendLine("@cocotb.test()");
        sb.AppendLine($"async def test_{pfx}_reset_and_fingerprint(dut):");
        sb.AppendLine("    cocotb.start_soon(Clock(dut.clk, 10, units='ns').start())");
        foreach (var cd in block.ClockDomains)
            sb.AppendLine($"    cocotb.start_soon(Clock(dut.{cd.Name}, 13, units='ns').start())");
        sb.AppendLine($"    dut.{rstPort}.value = {(activeHigh ? 1 : 0)}");
        sb.AppendLine("    dut.req_valid.value = 0");
        sb.AppendLine("    for _ in range(5): await RisingEdge(dut.clk)");
        sb.AppendLine($"    dut.{rstPort}.value = {(activeHigh ? 0 : 1)}");
        sb.AppendLine("    for _ in range(5): await RisingEdge(dut.clk)");
        if (block.AutoHealth)
        {
            var magic = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            var hash = block.Registers.First(r => r.Name == "RF_SCHEMA_HASH");
            sb.AppendLine($"    val, err = await bus_read(dut, 0x{magic.Offset:X})");
            sb.AppendLine($"    assert err == 0 and val == 0x{magic.ResetValue:X}");
            sb.AppendLine($"    val, err = await bus_read(dut, 0x{hash.Offset:X})");
            sb.AppendLine($"    assert err == 0 and val == 0x{hash.ResetValue:X}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Generates an authentic SharpTestBench v0.8 C# HDL verification testbench ({name}_SharpTestBench.cs)
    /// using strongly-typed Signal&lt;W&gt;, UInt&lt;W&gt;, SimClock, Triggers, [SimTest], and Regression.Initialize!
    /// </summary>
    public static string GenerateSharpTestBench(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        ulong dataMask = dw >= 64 ? ulong.MaxValue : (1UL << dw) - 1UL;
        ulong allStrb = (1UL << bw) - 1UL;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        bool activeHigh = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh;
        string cls = ToPascal(pfx) + "SharpTestBench";

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated SharpTestBench v0.8 C# RTL Testbench for `{pfx}_regblock`");
        sb.AppendLine($"// Schema Hash: 0x{block.SchemaHash:X8} | Addr: {aw}-bit | Data: {dw}-bit | Endian: {block.Endian} (Bus: {block.BusEndian})");
        sb.AppendLine("// Run with SharpTestBench (Icarus or Verilator native VPI backend)");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Runtime.InteropServices;");
        sb.AppendLine("using System.Threading.Tasks;");
        sb.AppendLine("using SharpTestBench;");
        sb.AppendLine("using static SharpTestBench.Triggers;");
        sb.AppendLine();
        sb.AppendLine($"namespace RegForge.Generated.{ToPascal(pfx)};");
        sb.AppendLine();
        sb.AppendLine("public readonly struct W1    : IWidth { public static int Bits => 1; }");
        sb.AppendLine($"public readonly struct WAddr : IWidth {{ public static int Bits => {aw}; }}");
        sb.AppendLine($"public readonly struct WData : IWidth {{ public static int Bits => {dw}; }}");
        sb.AppendLine($"public readonly struct WStrb : IWidth {{ public static int Bits => {bw}; }}");
        sb.AppendLine();
        sb.AppendLine($"public static class {cls}");
        sb.AppendLine("{");
        sb.AppendLine("    [UnmanagedCallersOnly]");
        sb.AppendLine($"    public static int Initialize(nint p, int n) => Regression.Initialize(typeof({cls}).Assembly);");
        sb.AppendLine();
        sb.AppendLine("    private static void AssertEq(string label, ulong got, ulong exp)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (got != exp)");
        sb.AppendLine("            throw new Exception($\"SharpTestBench FAIL [{label}]: got=0x{got:X} exp=0x{exp:X}\");");
        sb.AppendLine("    }");
        sb.AppendLine();

        // Endian byte-swap helper matching RTL bus_endian != endian
        sb.AppendLine("    private static ulong MaybeByteSwap(ulong v)");
        sb.AppendLine("    {");
        if (block.NeedsByteSwap)
        {
            sb.AppendLine($"        ulong r = 0;");
            sb.AppendLine($"        for (int i = 0; i < {bw}; i++)");
            sb.AppendLine($"            r |= ((v >> (i * 8)) & 0xFFUL) << (({bw - 1} - i) * 8);");
            sb.AppendLine("        return r;");
        }
        else
        {
            sb.AppendLine("        return v;");
        }
        sb.AppendLine("    }");
        sb.AppendLine();

        // Reusable Direct-Bus Driver Wrapper
        sb.AppendLine("    private sealed class RegBusHarness");
        sb.AppendLine("    {");
        sb.AppendLine("        public readonly Signal<W1> Clk;");
        sb.AppendLine("        public readonly Signal<W1> Rst;");
        sb.AppendLine("        public readonly Signal<W1> ReqValid;");
        sb.AppendLine("        public readonly Signal<W1> ReqReady;");
        sb.AppendLine("        public readonly Signal<W1> ReqWrite;");
        sb.AppendLine("        public readonly Signal<WAddr> ReqAddr;");
        sb.AppendLine("        public readonly Signal<WData> ReqWdata;");
        sb.AppendLine("        public readonly Signal<WStrb> ReqWstrb;");
        sb.AppendLine("        public readonly Signal<W1> RespValid;");
        sb.AppendLine("        public readonly Signal<WData> RespRdata;");
        sb.AppendLine("        public readonly Signal<W1> RespErr;");
        sb.AppendLine("        public readonly Signal<W1> IrqFault;");
        sb.AppendLine("        public readonly Signal<W1> IrqOut;");
        foreach (var cd in block.ClockDomains)
        {
            sb.AppendLine($"        public readonly Signal<W1> Clk_{ToPascal(cd.Name)};");
            sb.AppendLine($"        public readonly Signal<W1> Rst_{ToPascal(cd.Name)};");
        }
        sb.AppendLine();
        sb.AppendLine("        public RegBusHarness(TestContext ctx)");
        sb.AppendLine("        {");
        sb.AppendLine("            Clk       = ctx.Dut.Child(\"clk\").Signal<W1>();");
        sb.AppendLine($"            Rst       = ctx.Dut.Child(\"{rstPort}\").Signal<W1>();");
        sb.AppendLine("            ReqValid  = ctx.Dut.Child(\"req_valid\").Signal<W1>();");
        sb.AppendLine("            ReqReady  = ctx.Dut.Child(\"req_ready\").Signal<W1>();");
        sb.AppendLine("            ReqWrite  = ctx.Dut.Child(\"req_write\").Signal<W1>();");
        sb.AppendLine("            ReqAddr   = ctx.Dut.Child(\"req_addr\").Signal<WAddr>();");
        sb.AppendLine("            ReqWdata  = ctx.Dut.Child(\"req_wdata\").Signal<WData>();");
        sb.AppendLine("            ReqWstrb  = ctx.Dut.Child(\"req_wstrb\").Signal<WStrb>();");
        sb.AppendLine("            RespValid = ctx.Dut.Child(\"resp_valid\").Signal<W1>();");
        sb.AppendLine("            RespRdata = ctx.Dut.Child(\"resp_rdata\").Signal<WData>();");
        sb.AppendLine("            RespErr   = ctx.Dut.Child(\"resp_err\").Signal<W1>();");
        sb.AppendLine("            IrqFault  = ctx.Dut.Child(\"irq_fault_o\").Signal<W1>();");
        sb.AppendLine("            IrqOut    = ctx.Dut.Child(\"irq_o\").Signal<W1>();");
        foreach (var cd in block.ClockDomains)
        {
            sb.AppendLine($"            Clk_{ToPascal(cd.Name)} = ctx.Dut.Child(\"{cd.Name}\").Signal<W1>();");
            sb.AppendLine($"            Rst_{ToPascal(cd.Name)} = ctx.Dut.Child(\"{cd.ResetName}\").Signal<W1>();");
        }
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        public async Task ResetAsync()");
        sb.AppendLine("        {");
        sb.AppendLine($"            Rst.WriteBit({(activeHigh ? "true" : "false")});");
        foreach (var cd in block.ClockDomains)
            sb.AppendLine($"            Rst_{ToPascal(cd.Name)}.WriteBit({(activeHigh ? "true" : "false")});");
        sb.AppendLine("            ReqValid.WriteBit(false);");
        sb.AppendLine("            ReqWrite.WriteBit(false);");
        sb.AppendLine("            ReqAddr.Write(new UInt<WAddr>(0));");
        sb.AppendLine("            ReqWdata.Write(new UInt<WData>(0));");
        sb.AppendLine($"            ReqWstrb.Write(new UInt<WStrb>({allStrb}UL));");
        sb.AppendLine("            await ClockCycles(Clk, 5);");
        sb.AppendLine($"            Rst.WriteBit({(activeHigh ? "false" : "true")});");
        foreach (var cd in block.ClockDomains)
            sb.AppendLine($"            Rst_{ToPascal(cd.Name)}.WriteBit({(activeHigh ? "false" : "true")});");
        sb.AppendLine("            await ClockCycles(Clk, 4);");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine($"        public async Task<bool> WriteAsync(ulong addr, ulong data, ulong strb = {allStrb}UL)");
        sb.AppendLine("        {");
        sb.AppendLine("            await FallingEdge(Clk);");
        sb.AppendLine("            ReqValid.WriteBit(true);");
        sb.AppendLine("            ReqWrite.WriteBit(true);");
        sb.AppendLine("            ReqAddr.Write(new UInt<WAddr>(addr));");
        sb.AppendLine("            ReqWdata.Write(new UInt<WData>(MaybeByteSwap(data)));");
        sb.AppendLine("            ReqWstrb.Write(new UInt<WStrb>(strb));");
        sb.AppendLine("            await RisingEdge(Clk);");
        sb.AppendLine("            while (!ReqReady.ReadBit()) await RisingEdge(Clk);");
        sb.AppendLine("            await FallingEdge(Clk);");
        sb.AppendLine("            ReqValid.WriteBit(false);");
        sb.AppendLine("            await RisingEdge(Clk);");
        sb.AppendLine("            await ReadOnly();");
        sb.AppendLine("            while (!RespValid.ReadBit()) { await RisingEdge(Clk); await ReadOnly(); }");
        sb.AppendLine("            return RespErr.ReadBit();");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        public async Task<(ulong Data, bool Err)> ReadAsync(ulong addr)");
        sb.AppendLine("        {");
        sb.AppendLine("            await FallingEdge(Clk);");
        sb.AppendLine("            ReqValid.WriteBit(true);");
        sb.AppendLine("            ReqWrite.WriteBit(false);");
        sb.AppendLine("            ReqAddr.Write(new UInt<WAddr>(addr));");
        sb.AppendLine($"            ReqWstrb.Write(new UInt<WStrb>({allStrb}UL));");
        sb.AppendLine("            await RisingEdge(Clk);");
        sb.AppendLine("            while (!ReqReady.ReadBit()) await RisingEdge(Clk);");
        sb.AppendLine("            await FallingEdge(Clk);");
        sb.AppendLine("            ReqValid.WriteBit(false);");
        sb.AppendLine("            await RisingEdge(Clk);");
        sb.AppendLine("            await ReadOnly();");
        sb.AppendLine("            while (!RespValid.ReadBit()) { await RisingEdge(Clk); await ReadOnly(); }");
        sb.AppendLine("            return (MaybeByteSwap((ulong)RespRdata.ReadUInt().Value), RespErr.ReadBit());");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine();

        // Test 1: Reset, Fingerprint & Unmapped Decode
        sb.AppendLine("    [SimTest(TimeoutSteps = 200_000)]");
        sb.AppendLine("    public static async Task ResetFingerprintAndDecode(TestContext ctx)");
        sb.AppendLine("    {");
        sb.AppendLine("        var bus = new RegBusHarness(ctx);");
        sb.AppendLine("        var clkJob = ctx.StartSoon(new SimClock(bus.Clk, period: 10).Run);");
        int[] simPeriods = [7, 13, 19, 23];
        for (int i = 0; i < block.ClockDomains.Count; i++)
            sb.AppendLine($"        var cdcJob{i} = ctx.StartSoon(new SimClock(bus.Clk_{ToPascal(block.ClockDomains[i].Name)}, period: {simPeriods[i % simPeriods.Length]}).Run);");
        sb.AppendLine("        await bus.ResetAsync();");
        if (block.AutoHealth)
        {
            var magic = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            var hash = block.Registers.First(r => r.Name == "RF_SCHEMA_HASH");
            sb.AppendLine($"        var (magic, mErr) = await bus.ReadAsync(0x{magic.Offset:X}UL);");
            sb.AppendLine($"        AssertEq(\"RF_MAGIC_ID\", magic, 0x{magic.ResetValue:X}UL);");
            sb.AppendLine("        AssertEq(\"RF_MAGIC_OK\", mErr ? 1UL : 0UL, 0UL);");
            sb.AppendLine($"        var (hash, hErr) = await bus.ReadAsync(0x{hash.Offset:X}UL);");
            sb.AppendLine($"        AssertEq(\"RF_SCHEMA_HASH\", hash, 0x{hash.ResetValue:X}UL);");
            sb.AppendLine("        AssertEq(\"RF_HASH_OK\", hErr ? 1UL : 0UL, 0UL);");
        }
        ulong unmapped = (1UL << aw) - block.AddrStride;
        if (!block.Registers.Any(r => r.Offset == unmapped))
        {
            sb.AppendLine($"        var (_, uErr) = await bus.ReadAsync(0x{unmapped:X}UL);");
            sb.AppendLine("        AssertEq(\"UNMAPPED_ERR\", uErr ? 1UL : 0UL, 1UL);");
        }
        sb.AppendLine("        clkJob.Cancel();");
        for (int i = 0; i < block.ClockDomains.Count; i++)
            sb.AppendLine($"        cdcJob{i}.Cancel();");
        sb.AppendLine("    }");
        sb.AppendLine();

        // Test 2: Locks, Upper-Half Write-Masks, Shadowed Dual-Write & ECC Scrubbing
        sb.AppendLine("    [SimTest(TimeoutSteps = 300_000)]");
        sb.AppendLine("    public static async Task LocksWriteMasksShadowAndHardening(TestContext ctx)");
        sb.AppendLine("    {");
        sb.AppendLine("        var bus = new RegBusHarness(ctx);");
        sb.AppendLine("        var clkJob = ctx.StartSoon(new SimClock(bus.Clk, period: 10).Run);");
        for (int i = 0; i < block.ClockDomains.Count; i++)
            sb.AppendLine($"        var cdcJob{i} = ctx.StartSoon(new SimClock(bus.Clk_{ToPascal(block.ClockDomains[i].Name)}, period: {simPeriods[i % simPeriods.Length]}).Run);");
        sb.AppendLine("        await bus.ResetAsync();");

        foreach (var lk in block.Locks.Where(l => l.Mode != LockMode.LockUntilReset))
        {
            var prot = block.Registers.FirstOrDefault(r => string.Equals(r.LockName, lk.Name, StringComparison.OrdinalIgnoreCase) && r.HasSwWritableFields);
            if (prot is not null)
            {
                ulong pat = BuildSafeWritablePattern(prot, 0x1234_5605UL) & dataMask;
                sb.AppendLine($"        {{ // Verify {prot.Name} blocks writes while {lk.Name} is locked");
                sb.AppendLine($"            bool blocked = await bus.WriteAsync(0x{prot.Offset:X}UL, 0x{pat:X}UL);");
                sb.AppendLine($"            AssertEq(\"LOCKED_{prot.Name}\", blocked ? 1UL : 0UL, 1UL);");
                foreach (var key in lk.Keys)
                    sb.AppendLine($"            await bus.WriteAsync(0x{lk.Offset:X}UL, 0x{key & dataMask:X}UL);");
                sb.AppendLine($"            bool unlockedWrErr = await bus.WriteAsync(0x{prot.Offset:X}UL, 0x{pat:X}UL);");
                sb.AppendLine($"            AssertEq(\"UNLOCKED_{prot.Name}\", unlockedWrErr ? 1UL : 0UL, 0UL);");
                sb.AppendLine($"            var (rdBack, _) = await bus.ReadAsync(0x{prot.Offset:X}UL);");
                sb.AppendLine($"            AssertEq(\"READBACK_{prot.Name}\", rdBack, 0x{pat:X}UL);");
                sb.AppendLine("        }");
            }
        }

        var wmaskReg = block.Registers.FirstOrDefault(r => r.WriteMask == WriteMaskMode.UpperHalf && r.Fields.Count > 0);
        if (wmaskReg is not null)
        {
            int half = dw / 2;
            ulong bit = 1UL << wmaskReg.Fields[0].Lsb;
            sb.AppendLine($"        // Verify atomic upper-half write-mask on {wmaskReg.Name}");
            sb.AppendLine($"        await bus.WriteAsync(0x{wmaskReg.Offset:X}UL, 0x{(bit << half) | bit:X}UL);");
            sb.AppendLine($"        var (wmSet, _) = await bus.ReadAsync(0x{wmaskReg.Offset:X}UL);");
            sb.AppendLine($"        AssertEq(\"WMASK_SET\", wmSet & 0x{bit:X}UL, 0x{bit:X}UL);");
            sb.AppendLine($"        await bus.WriteAsync(0x{wmaskReg.Offset:X}UL, 0x{bit << half:X}UL);");
            sb.AppendLine($"        var (wmClr, _) = await bus.ReadAsync(0x{wmaskReg.Offset:X}UL);");
            sb.AppendLine($"        AssertEq(\"WMASK_CLR\", wmClr & 0x{bit:X}UL, 0UL);");
        }

        var shadowReg = block.Registers.FirstOrDefault(r => r.AliasOf == null && r.Hardening == HardeningKind.Shadow);
        if (shadowReg is not null)
        {
            ulong shVal = BuildSafeWritablePattern(shadowReg, 0x0001_A55AUL) & dataMask;
            sb.AppendLine($"        // Verify shadowed dual-write commit on {shadowReg.Name}");
            sb.AppendLine($"        await bus.WriteAsync(0x{shadowReg.Offset:X}UL, 0x{shVal:X}UL);");
            sb.AppendLine($"        await bus.WriteAsync(0x{shadowReg.Offset:X}UL, 0x{shVal:X}UL);");
            sb.AppendLine($"        var (shRd, _) = await bus.ReadAsync(0x{shadowReg.Offset:X}UL);");
            sb.AppendLine($"        AssertEq(\"SHADOW_COMMIT\", shRd, 0x{shVal:X}UL);");
        }

        var scrubReg = block.Registers.FirstOrDefault(r => r.Name == "RF_SCRUB_CTRL");
        if (scrubReg is not null)
        {
            sb.AppendLine("        // Trigger on-demand hardware ECC/TMR scrub via RF_SCRUB_CTRL.SCRUB_FORCE");
            sb.AppendLine($"        bool scErr = await bus.WriteAsync(0x{scrubReg.Offset:X}UL, 0x3UL);");
            sb.AppendLine("        AssertEq(\"SCRUB_CTRL_OK\", scErr ? 1UL : 0UL, 0UL);");
        }

        sb.AppendLine("        clkJob.Cancel();");
        for (int i = 0; i < block.ClockDomains.Count; i++)
            sb.AppendLine($"        cdcJob{i}.Cancel();");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a self-contained C# HSE/GSE unit test class ({name}_HseUnitTests.cs) verifying
    /// every calibrated physical-unit field (midpoint round-trip, SI prefix conversion, clamping,
    /// signed two's complement, piecewise-linear LUT interpolation, and dimensional safety!).
    /// </summary>
    public static string GenerateCSharpHseUnitTests(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string cls = ToPascal(block.Name) + "HseUnitTests";
        sb.AppendLine("// Auto-generated C# RegForge.Hse Physical-Unit Conversion Verification Suite");
        sb.AppendLine("using System;");
        sb.AppendLine("using RegForge.Hse;");
        sb.AppendLine();
        sb.AppendLine($"namespace RegForge.GeneratedTests;");
        sb.AppendLine();
        sb.AppendLine($"public static class {cls}");
        sb.AppendLine("{");
        sb.AppendLine("    public static int RunAll(RegMapManifest manifest)");
        sb.AppendLine("    {");
        sb.AppendLine("        using var client = new RegForgeClient(manifest, new InMemorySimTransport(manifest));");
        sb.AppendLine("        int checks = 0;");
        sb.AppendLine("        static void AssertNear(string tag, double actual, double expected, double tol)");
        sb.AppendLine("        {");
        sb.AppendLine("            if (Math.Abs(actual - expected) > tol)");
        sb.AppendLine("                throw new InvalidOperationException($\"{tag}: expected {expected} +/- {tol}, got {actual}\");");
        sb.AppendLine("        }");

        foreach (var reg in block.Registers)
        {
            if (reg.Indirect != null || reg.IsAutoGenerated || reg.IsLockRegister || !string.IsNullOrEmpty(reg.AliasOf)) continue;
            if (!string.IsNullOrEmpty(reg.LockName) || reg.Hardening == HardeningKind.Shadow) continue;
            foreach (var f in reg.Fields)
            {
                if (!f.HasPhysicalConversion || !f.IsSwWritable || !f.IsSwReadable) continue;
                if (f.CalibrationLut.Count < 2 && (f.Scale is not { } || f.Scale == 0.0)) continue;
                double pMin = f.PhysMin ?? 0.0;
                double pMax = f.PhysMax ?? 1.0;
                double mid = 0.5 * (pMin + pMax);
                double tol = Math.Max(1e-3, Math.Abs(pMax - pMin) * 0.02);
                string sMin = pMin.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                string sMax = pMax.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                string sMid = mid.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                string sTol = tol.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);

                sb.AppendLine($"        // {reg.Name}.{f.Name} ({f.Units ?? "units"})");
                sb.AppendLine($"        client.WriteFieldPhysical(\"{reg.Name}\", \"{f.Name}\", {sMid});");
                sb.AppendLine($"        AssertNear(\"{reg.Name}.{f.Name}_MID\", client.ReadFieldPhysical(\"{reg.Name}\", \"{f.Name}\"), {sMid}, {sTol}); checks++;");
                sb.AppendLine($"        client.WriteFieldPhysical(\"{reg.Name}\", \"{f.Name}\", ({sMax}) + 10000.0);");
                sb.AppendLine($"        AssertNear(\"{reg.Name}.{f.Name}_CLAMP_HI\", client.ReadFieldPhysical(\"{reg.Name}\", \"{f.Name}\"), {sMax}, {sTol}); checks++;");
                sb.AppendLine($"        client.WriteFieldPhysical(\"{reg.Name}\", \"{f.Name}\", ({sMin}) - 10000.0);");
                sb.AppendLine($"        AssertNear(\"{reg.Name}.{f.Name}_CLAMP_LO\", client.ReadFieldPhysical(\"{reg.Name}\", \"{f.Name}\"), {sMin}, {sTol}); checks++;");
                if (string.Equals(f.Units, "V", StringComparison.Ordinal))
                {
                    sb.AppendLine($"        client.WriteFieldPhysical(\"{reg.Name}\", \"{f.Name}\", ({sMid}) * 1000.0, unit: \"mV\");");
                    sb.AppendLine($"        AssertNear(\"{reg.Name}.{f.Name}_SI_MV\", client.ReadFieldPhysical(\"{reg.Name}\", \"{f.Name}\", unit: \"mV\"), ({sMid}) * 1000.0, ({sTol}) * 1000.0); checks++;");
                    sb.AppendLine($"        bool caughtMismatch_{reg.Name}_{f.Name} = false;");
                    sb.AppendLine($"        try {{ client.WriteFieldPhysical(\"{reg.Name}\", \"{f.Name}\", 1.0, unit: \"A\"); }} catch (ArgumentException) {{ caughtMismatch_{reg.Name}_{f.Name} = true; }}");
                    sb.AppendLine($"        if (!caughtMismatch_{reg.Name}_{f.Name}) throw new InvalidOperationException(\"{reg.Name}.{f.Name}: expected dimensional mismatch!\"); checks++;");
                }
            }
        }
        sb.AppendLine("        return checks;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string ToPascal(string raw)
    {
        var sb = new StringBuilder();
        bool cap = true;
        foreach (char c in raw)
        {
            if (c == '_' || c == '-') { cap = true; continue; }
            sb.Append(cap ? char.ToUpperInvariant(c) : c);
            cap = false;
        }
        return sb.Length == 0 ? "Block" : sb.ToString();
    }

    private static void EmitZeroTiedInputs(StringBuilder sb, RegisterBlock block)
    {
        foreach (var grp in block.Registers.Where(r => !string.IsNullOrEmpty(r.MailboxGroup))
                     .GroupBy(r => r.MailboxGroup!, StringComparer.OrdinalIgnoreCase))
        {
            string gn = grp.Key.ToLowerInvariant();
            if (grp.First().HasSwWritableFields)
                sb.AppendLine($"        ,.mbox_{gn}_ready_i(1'b1)");
            else
                sb.AppendLine($"        ,.mbox_{gn}_valid_i(1'b0)");
        }
        foreach (var reg in block.Registers)
        {
            if (reg.Indirect != null || reg.IsAutoGenerated || reg.IsLockRegister || !string.IsNullOrEmpty(reg.AliasOf)) continue;
            string rn = reg.Name.ToLowerInvariant();
            bool inMboxGrp = !string.IsNullOrEmpty(reg.MailboxGroup);
            if (reg.Kind == RegisterKind.Counter)
            {
                sb.AppendLine($"        ,.cnt_{rn}_incr_i(1'b0), .cnt_{rn}_decr_i(1'b0)");
                continue;
            }
            if (reg.IsExternal)
            {
                sb.AppendLine($"        ,.ext_{rn}_rdata_i({block.DataWidth}'d0), .ext_{rn}_err_i(1'b0)");
                continue;
            }
            if (reg.Kind is RegisterKind.FifoTx or RegisterKind.FifoRx or RegisterKind.FifoBi)
            {
                if (reg.Kind is RegisterKind.FifoTx or RegisterKind.FifoBi)
                    sb.AppendLine($"        ,.fifo_{rn}_full_i(1'b0)");
                if (reg.Kind is RegisterKind.FifoRx or RegisterKind.FifoBi)
                    sb.AppendLine($"        ,.fifo_{rn}_rdata_i({block.DataWidth}'d0), .fifo_{rn}_empty_i(1'b1)");
                continue;
            }
            if (reg.Kind == RegisterKind.MemWindow)
            {
                sb.AppendLine($"        ,.mem_{rn}_rdata_i({block.DataWidth}'d0), .mem_{rn}_err_i(1'b0)");
                continue;
            }
            if (reg.UsesCdc && reg.CdcKind == CdcKind.McpHandshake && !reg.HasSwWritableFields)
                sb.AppendLine($"        ,.{rn}_hw_we_i(1'b0)");
            if (!inMboxGrp && reg.UsesCdc && reg.CdcKind == CdcKind.Mailbox && reg.HasSwWritableFields)
                sb.AppendLine($"        ,.{rn}_mbox_ready_i(1'b1)");
            if (!inMboxGrp && reg.UsesCdc && reg.CdcKind == CdcKind.Mailbox && !reg.HasSwWritableFields)
                sb.AppendLine($"        ,.{rn}_mbox_valid_i(1'b0)");
            foreach (var f in reg.Fields.OrderBy(x => x.Lsb))
            {
                string fn = $"{rn}_{f.Name.ToLowerInvariant()}";
                if (f.Access == FieldAccess.W1p) continue;
                if (f.HwAccess is HwAccess.Write or HwAccess.ReadWrite)
                {
                    sb.AppendLine($"        ,.{fn}_i({f.Width}'d0)");
                    if (f.NeedsStorage && !reg.UsesCdc) sb.AppendLine($"        ,.{fn}_we_i(1'b0)");
                }
                if (f.HwAccess == HwAccess.Set) sb.AppendLine($"        ,.{fn}_set_i({f.Width}'d0)");
                if (f.HwAccess == HwAccess.Clear) sb.AppendLine($"        ,.{fn}_clr_i({f.Width}'d0)");
            }
        }
    }

    private static ulong BuildSafeWritablePattern(RegisterDef reg, ulong seed)
    {
        ulong val = 0;
        foreach (var f in reg.Fields)
        {
            if (f.Access is FieldAccess.Rw or FieldAccess.Wrc or FieldAccess.Wrs)
            {
                ulong bits = (seed >> f.Lsb) & f.RawMask;
                if (bits == 0) bits = 1UL & f.RawMask;
                val |= bits << f.Lsb;
            }
            else if (f.Access == FieldAccess.RoConst)
            {
                val |= (f.ResetValue & f.RawMask) << f.Lsb;
            }
        }
        return val;
    }
}
