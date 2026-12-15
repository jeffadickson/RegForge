using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>Simulation-only WaveForge v1 transaction scopes for the generated leaf bench.</summary>
internal static class WaveForgeTransactions
{
    /// <summary>Append after the stimulus, inside the bench. Source 1 is the generated bench file.</summary>
    internal static void Append(StringBuilder sb, RegisterBlock block)
    {
        string reset = HardeningPrimitives.ResetCondition(block.Reset, HardeningPrimitives.ResetPortName(block.Reset));
        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        sb.AppendLine("    // WaveForge intervals start on accepted requests and end on consumed responses.");
        Channel(sb, "direct", "Direct", "clk", reset, "req_valid && req_ready", "resp_valid", "resp_err",
            "req_write", "req_addr", block.AddrWidth, pipeline: true);
        if (block.Buses.Contains(BusProtocol.Axi4Lite))
        {
            // A write can arrive W-first, AW-first or together. One write slot
            // remains occupied until BREADY, including any delayed second half.
            const string aw = "axil_awvalid && axil_awready";
            Channel(sb, "axil_write", "AXI4-Lite write", "clk", "!axil_aresetn",
                $"({aw}) || (axil_wvalid && axil_wready)", "axil_bvalid && axil_bready", "axil_bresp[1]",
                null, "axil_awaddr", block.AddrWidth, addressValid: aw);
            Channel(sb, "axil_read", "AXI4-Lite read", "clk", "!axil_aresetn",
                "axil_arvalid && axil_arready", "axil_rvalid && axil_rready", "axil_rresp[1]",
                null, "axil_araddr", block.AddrWidth);
        }
        if (block.Buses.Contains(BusProtocol.Apb4))
            Channel(sb, "apb", "APB4", "clk", "!apb_presetn", "apb_psel && !apb_penable",
                "apb_psel && apb_penable && apb_pready", "apb_pslverr", "apb_pwrite", "apb_paddr", block.AddrWidth);
        if (block.CdcBridge)
            Channel(sb, "cdc", "CDC", "clk", reset, "cdc_req_valid && cdc_req_ready",
                "cdc_resp_valid", "cdc_resp_err || cdc_timeout", "cdc_req_write", "cdc_req_addr", block.AddrWidth,
                pipeline: true);
        if (block.UartDebug.Enabled)
        {
            // PING, HEALTH and rejected frames issue no register request. Track
            // frames separately from bus beats. The final octet launch happens
            // before the bench can finish during the last UART stop bit.
            const string uart = "u_top.u_uart_bridge";
            Channel(sb, "uart_frame", "UART frame", "clk", reset,
                $"{uart}.rx_valid && {uart}.p_state == {uart}.P_CRC_LO",
                $"{uart}.tx_start && {uart}.tx_idx == {uart}.tx_total", $"{uart}.tx_buf[7] != 0",
                null, $"{uart}.pkt_seq", 8, capture: "packet_sequence");
            Channel(sb, "uart_bus", "UART bus", "clk", reset, "u_top.uart_req_valid && u_top.uart_req_ready",
                "u_top.uart_resp_valid", "u_top.uart_resp_err", "u_top.uart_req_write",
                "u_top.uart_req_addr", block.AddrWidth, pipeline: true);
        }
        sb.AppendLine("`endif");
    }

    /// <summary>Append optional passive monitor modules after the bench's endmodule, before macro cleanup.</summary>
    internal static void AppendAdapters(StringBuilder sb, RegisterBlock block)
    {
        int aw = block.AddrWidth;
        string width = $"[{aw - 1}:0]";
        void Module(string suffix, string ports, string parameters = "")
        {
            string name = $"{block.Name}_wf_{suffix}";
            sb.AppendLine($"// Instantiate {name} trace (.*); beside the adapter using its pin names.");
            if (parameters.Length != 0)
                sb.AppendLine("// Match the adapter's ID/source width parameter when overriding the default.");
            sb.AppendLine($"module {name}{parameters} (");
            sb.AppendLine(ports);
            sb.AppendLine(");");
        }

        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        if (block.SpiSlaveEnabled || block.ExtChipAdapterEnabled)
        {
            // Both SPI directions expose the same direct pins. Observe only
            // accepted register transfers, not an incomplete serial prefix.
            string resetPin = HardeningPrimitives.ResetPortName(block.Reset);
            Module("spi_bus", $$"""
                input wire clk, {{resetPin}}, req_valid, req_ready, req_write, resp_valid, resp_err,
                input wire {{width}} req_addr
                """);
            Channel(sb, "spi", "SPI bus", "clk", HardeningPrimitives.ResetCondition(block.Reset, resetPin),
                "req_valid && req_ready", "resp_valid", "resp_err", "req_write", "req_addr", aw, pipeline: true);
            sb.AppendLine("endmodule");
        }
        if (block.Buses.Contains(BusProtocol.Axi4Full))
        {
            Module("axi4_full", $$"""
                input wire s_axi_aclk, s_axi_aresetn,
                input wire s_axi_awvalid, s_axi_awready, s_axi_bvalid, s_axi_bready,
                input wire s_axi_arvalid, s_axi_arready, s_axi_rvalid, s_axi_rready, s_axi_rlast,
                input wire {{width}} s_axi_awaddr, s_axi_araddr,
                input wire [ID_W-1:0] s_axi_awid, s_axi_bid, s_axi_arid, s_axi_rid,
                input wire [1:0] s_axi_bresp, s_axi_rresp
                """, " #(parameter integer ID_W = 4)");
            Channel(sb, "axi_write", "AXI4 write", "s_axi_aclk", "!s_axi_aresetn",
                "s_axi_awvalid && s_axi_awready", "s_axi_bvalid && s_axi_bready", "s_axi_bresp[1]",
                null, "s_axi_awaddr", aw, id: new("ID_W", "s_axi_awid", "s_axi_bid"));
            Channel(sb, "axi_read", "AXI4 read", "s_axi_aclk", "!s_axi_aresetn",
                "s_axi_arvalid && s_axi_arready", "s_axi_rvalid && s_axi_rready", "s_axi_rresp[1]",
                null, "s_axi_araddr", aw, id: new("ID_W", "s_axi_arid", "s_axi_rid"), last: "s_axi_rlast");
            sb.AppendLine("endmodule");
        }
        if (block.Buses.Contains(BusProtocol.Risc))
        {
            Module("risc_slave", $$"""
                input wire clk, rst_n, risc_req_i, risc_gnt_o, risc_we_i, risc_rvalid_o, risc_err_o,
                input wire {{width}} risc_addr_i
                """);
            Channel(sb, "risc", "RISC", "clk", "!rst_n", "risc_req_i && risc_gnt_o",
                "risc_rvalid_o", "risc_err_o", "risc_we_i", "risc_addr_i", aw, pipeline: true);
            sb.AppendLine("endmodule");
        }
        if (block.Buses.Contains(BusProtocol.Wishbone))
        {
            Module("wishbone", $$"""
                input wire wb_clk_i, wb_rst_i, wb_cyc_i, wb_stb_i, wb_we_i, wb_ack_o, wb_err_o,
                input wire {{width}} wb_adr_i
                """);
            // Classic cycles hold CYC/STB until termination. A withdrawal is
            // an abort. Never let the aborted key match the next completion.
            Channel(sb, "wishbone", "Wishbone", "wb_clk_i", "wb_rst_i",
                "wb_cyc_i && wb_stb_i && !wb_ack_o && !wb_err_o",
                "wb_ack_o || wb_err_o || !wb_cyc_i || !wb_stb_i", "wb_err_o || !wb_cyc_i || !wb_stb_i",
                "wb_we_i", "wb_adr_i", aw);
            sb.AppendLine("endmodule");
        }
        if (block.Buses.Contains(BusProtocol.TileLinkUl))
        {
            Module("tlul", $$"""
                input wire clk_i, rst_ni, tl_a_valid, tl_a_ready, tl_d_valid, tl_d_ready, tl_d_error,
                input wire [2:0] tl_a_opcode,
                input wire {{width}} tl_a_address,
                input wire [SRC_W-1:0] tl_a_source, tl_d_source
                """, " #(parameter integer SRC_W = 4)");
            Channel(sb, "tlul", "TL-UL", "clk_i", "!rst_ni", "tl_a_valid && tl_a_ready",
                "tl_d_valid && tl_d_ready", "tl_d_error", "tl_a_opcode <= 3'd1", "tl_a_address", aw,
                id: new("SRC_W", "tl_a_source", "tl_d_source"));
            sb.AppendLine("endmodule");
        }
        sb.AppendLine("`endif");
    }

    private sealed record Identity(string Width, string Request, string Response);

    // Generated direct and RISC slaves reply one edge after acceptance. Adjacent
    // transfers can start and finish together. Alternating scopes allow both
    // events at the same timestamp without violating one writer/event per scope.
    // The other generated adapters have a single outstanding slot per direction.
    private static void Channel(StringBuilder sb, string name, string label, string clock, string reset,
        string start, string beat, string error, string? write, string address, int width,
        bool pipeline = false, string? addressValid = null, Identity? id = null, string? last = null,
        string capture = "accepted_address")
    {
        string root = "rf_wf_" + name;
        if (pipeline)
        {
            sb.AppendLine($"    reg {root}_next = 1'b0;");
            sb.AppendLine($"    always @(posedge {clock}) begin");
            sb.AppendLine($"        if ({reset}) {root}_next <= 1'b0;");
            sb.AppendLine($"        else if ({start}) {root}_next <= ~{root}_next;");
            sb.AppendLine("    end");
        }
        for (int lane = 0; lane < (pipeline ? 2 : 1); lane++)
        {
            string suffix = pipeline ? $"_{lane}" : "";
            string accepted = pipeline ? $"({start}) && {root}_next == 1'b{lane}" : start;
            sb.AppendLine($"    generate if (1) begin : {root}{suffix}");
            sb.AppendLine("        `RF_WF_CHANNEL");
            sb.AppendLine("        reg active = 0;");
            sb.AppendLine("        reg [31:0] key = 0;");
            sb.AppendLine($"        reg [{width - 1}:0] {capture};");
            if (id != null) sb.AppendLine($"        reg [{id.Width}-1:0] transaction_id;");
            if (last != null) sb.AppendLine("        reg earlier_error = 0;");
            sb.AppendLine($"        always @(posedge {clock}) begin");
            sb.AppendLine($"            if ({reset}) begin");
            sb.AppendLine($"                if (active) `WF_END(1, key, \"{label} reset\");");
            sb.AppendLine("                active <= 0;");
            sb.AppendLine($"            end else if (!active && ({accepted})) begin");
            sb.AppendLine("                active <= 1;");
            sb.AppendLine("                key <= key + 32'd1;");
            if (id != null) sb.AppendLine($"                transaction_id <= {id.Request};");
            if (last != null) sb.AppendLine("                earlier_error <= 0;");
            sb.AppendLine($"                {capture} <= {(addressValid == null ? address : $"({addressValid}) ? {address} : 'x")};");
            if (write == null)
                sb.AppendLine($"                `WF_BEGIN(1, key + 32'd1, \"{label}\");");
            else
            {
                sb.AppendLine($"                if ({write}) `WF_BEGIN(1, key + 32'd1, \"{label} write\");");
                sb.AppendLine($"                else `WF_BEGIN(1, key + 32'd1, \"{label} read\");");
            }
            if (addressValid != null)
            {
                sb.AppendLine($"            end else if (active && ({addressValid})) begin");
                sb.AppendLine($"                {capture} <= {address};");
            }
            if (id != null)
            {
                sb.AppendLine($"            end else if (active && ({beat}) && ({id.Response} !== transaction_id)) begin");
                sb.AppendLine($"                `WF_ASSERT(1, {id.Response} == transaction_id, \"{label} response ID\");");
            }
            if (last != null)
            {
                sb.AppendLine($"            end else if (active && ({beat}) && !{last}) begin");
                sb.AppendLine($"                earlier_error <= earlier_error | ({error});");
            }
            sb.AppendLine($"            end else if (active && ({beat}){(last != null ? " && " + last : "")}) begin");
            sb.AppendLine("                active <= 0;");
            sb.AppendLine($"                if ({(last == null ? "" : "earlier_error || ")}{error}) `WF_END(1, key, \"{label} error\");");
            sb.AppendLine($"                else `WF_END(1, key, \"{label} complete\");");
            sb.AppendLine("            end");
            sb.AppendLine("        end");
            sb.AppendLine("    end endgenerate");
        }
    }
}
