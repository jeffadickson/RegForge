using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates Cummings SNUG 2008 / CDCForge-grade Clock Domain Crossing (CDC) primitives:
/// - rf_sync_ff: N-stage (2..4) synchronizer with vendor ASYNC_REG / syn_preserve attributes
/// - rf_pulse_sync: Closed-loop toggle handshake pulse synchronizer (fast<->slow safe)
/// - rf_gray_sync: Registered Binary->Gray -> N-FF -> Gray->Binary counter synchronizer
/// - rf_mcp_reg: Closed-loop Multi-Cycle Path (MCP) coherent multi-bit word synchronizer
/// </summary>
public static class CdcPrimitives
{
    public static string VendorAsyncAttr(VendorTarget vendor) => vendor switch
    {
        VendorTarget.Xilinx => "(* ASYNC_REG = \"TRUE\", SHREG_EXTRACT = \"NO\", dont_touch = \"true\" *)",
        VendorTarget.Actel or VendorTarget.Rtg4 => "(* syn_preserve = 1, syn_srlstyle = \"registers\" *)",
        VendorTarget.Rtax => "(* syn_preserve = 1, syn_radhardlevel = \"none\" *)",
        VendorTarget.Lattice or VendorTarget.Gowin => "(* syn_preserve = 1, syn_srlstyle = \"registers\" *)",
        _ => "(* ASYNC_REG = \"TRUE\", keep = \"true\" *)"
    };

    public static string Generate(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string asyncAttr = VendorAsyncAttr(block.Vendor);
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string srcRst = $"src_{rstPort}";
        string dstRst = $"dst_{rstPort}";
        string dstSens = HardeningPrimitives.ResetSensitivity(block.Reset, "dst_clk", dstRst);
        string srcSens = HardeningPrimitives.ResetSensitivity(block.Reset, "src_clk", srcRst);
        string dstCond = HardeningPrimitives.ResetCondition(block.Reset, dstRst);
        string srcCond = HardeningPrimitives.ResetCondition(block.Reset, srcRst);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated CDC Primitives ({pfx})");
        sb.AppendLine($"// Vendor Target: {block.Vendor} | Reset Style: {block.Reset}");
        sb.AppendLine("// Reference: Cummings SNUG 2008 / CDCForge");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();

        // 1. N-stage Synchronizer Flip-Flop Chain
        sb.AppendLine($"module {pfx}_sync_ff #(");
        sb.AppendLine("    parameter integer WIDTH = 1,");
        sb.AppendLine("    parameter integer STAGES = 2,");
        sb.AppendLine("    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire             dst_clk,");
        sb.AppendLine($"    input  wire             {dstRst},");
        sb.AppendLine("    input  wire [WIDTH-1:0] d_in,");
        sb.AppendLine("    output wire [WIDTH-1:0] q_out");
        sb.AppendLine(");");
        sb.AppendLine($"    {asyncAttr} reg [WIDTH-1:0] sync_pipe [0:STAGES-1];");
        sb.AppendLine("    integer i;");
        sb.AppendLine();
        sb.AppendLine($"    always @({dstSens}) begin");
        sb.AppendLine($"        if ({dstCond}) begin");
        sb.AppendLine("            for (i = 0; i < STAGES; i = i + 1)");
        sb.AppendLine("                sync_pipe[i] <= RESET_VAL;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            sync_pipe[0] <= d_in;");
        sb.AppendLine("            for (i = 1; i < STAGES; i = i + 1)");
        sb.AppendLine("                sync_pipe[i] <= sync_pipe[i-1];");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("    assign q_out = sync_pipe[STAGES-1];");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // 2. Closed-Loop Toggle Pulse Synchronizer
        sb.AppendLine($"module {pfx}_pulse_sync #(");
        sb.AppendLine("    parameter integer STAGES = 2");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire src_clk,");
        sb.AppendLine($"    input  wire {srcRst},");
        sb.AppendLine("    input  wire src_pulse,");
        sb.AppendLine("    output wire src_busy,");
        sb.AppendLine("    input  wire dst_clk,");
        sb.AppendLine($"    input  wire {dstRst},");
        sb.AppendLine("    output reg  dst_pulse");
        sb.AppendLine(");");
        sb.AppendLine("    reg  src_tog;");
        sb.AppendLine("    wire dst_tog_sync;");
        sb.AppendLine("    reg  dst_tog_d;");
        sb.AppendLine("    wire src_ack_sync;");
        sb.AppendLine();
        sb.AppendLine("    assign src_busy = src_tog ^ src_ack_sync;");
        sb.AppendLine();
        sb.AppendLine($"    always @({srcSens}) begin");
        sb.AppendLine($"        if ({srcCond})");
        sb.AppendLine("            src_tog <= 1'b0;");
        sb.AppendLine("        else if (src_pulse && !src_busy)");
        sb.AppendLine("            src_tog <= ~src_tog;");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_fwd (");
        sb.AppendLine($"        .dst_clk(dst_clk), .{dstRst}({dstRst}), .d_in(src_tog), .q_out(dst_tog_sync)");
        sb.AppendLine("    );");
        sb.AppendLine();
        sb.AppendLine($"    always @({dstSens}) begin");
        sb.AppendLine($"        if ({dstCond}) begin");
        sb.AppendLine("            dst_tog_d <= 1'b0;");
        sb.AppendLine("            dst_pulse <= 1'b0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            dst_tog_d <= dst_tog_sync;");
        sb.AppendLine("            dst_pulse <= dst_tog_sync ^ dst_tog_d;");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack (");
        sb.AppendLine($"        .dst_clk(src_clk), .{dstRst}({srcRst}), .d_in(dst_tog_d), .q_out(src_ack_sync)");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // 3. Registered Gray-Code Counter Synchronizer
        sb.AppendLine($"module {pfx}_gray_sync #(");
        sb.AppendLine("    parameter integer WIDTH = 16,");
        sb.AppendLine("    parameter integer STAGES = 2");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire             src_clk,");
        sb.AppendLine($"    input  wire             {srcRst},");
        sb.AppendLine("    input  wire [WIDTH-1:0] src_bin,");
        sb.AppendLine("    input  wire             dst_clk,");
        sb.AppendLine($"    input  wire             {dstRst},");
        sb.AppendLine("    output reg  [WIDTH-1:0] dst_bin");
        sb.AppendLine(");");
        sb.AppendLine("    reg  [WIDTH-1:0] src_gray_r;");
        sb.AppendLine("    wire [WIDTH-1:0] dst_gray_sync;");
        sb.AppendLine();
        sb.AppendLine($"    always @({srcSens}) begin");
        sb.AppendLine($"        if ({srcCond})");
        sb.AppendLine("            src_gray_r <= {WIDTH{1'b0}};");
        sb.AppendLine("        else");
        sb.AppendLine("            src_gray_r <= src_bin ^ (src_bin >> 1);");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(WIDTH), .STAGES(STAGES)) u_gray_ff (");
        sb.AppendLine($"        .dst_clk(dst_clk), .{dstRst}({dstRst}), .d_in(src_gray_r), .q_out(dst_gray_sync)");
        sb.AppendLine("    );");
        sb.AppendLine();
        sb.AppendLine("    reg [WIDTH-1:0] bin_comb;");
        sb.AppendLine("    integer g;");
        sb.AppendLine("    always @(*) begin");
        sb.AppendLine("        bin_comb[WIDTH-1] = dst_gray_sync[WIDTH-1];");
        sb.AppendLine("        for (g = WIDTH - 2; g >= 0; g = g - 1)");
        sb.AppendLine("            bin_comb[g] = bin_comb[g+1] ^ dst_gray_sync[g];");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    always @({dstSens}) begin");
        sb.AppendLine($"        if ({dstCond})");
        sb.AppendLine("            dst_bin <= {WIDTH{1'b0}};");
        sb.AppendLine("        else");
        sb.AppendLine("            dst_bin <= bin_comb;");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // 4. Closed-Loop Multi-Cycle Path (MCP) Coherent Word Synchronizer
        sb.AppendLine($"module {pfx}_mcp_reg #(");
        sb.AppendLine("    parameter integer WIDTH = 32,");
        sb.AppendLine("    parameter integer STAGES = 2,");
        sb.AppendLine("    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire             src_clk,");
        sb.AppendLine($"    input  wire             {srcRst},");
        sb.AppendLine("    input  wire             src_send,");
        sb.AppendLine("    input  wire [WIDTH-1:0] src_data,");
        sb.AppendLine("    output wire             src_busy,");
        sb.AppendLine("    input  wire             dst_clk,");
        sb.AppendLine($"    input  wire             {dstRst},");
        sb.AppendLine("    output reg  [WIDTH-1:0] dst_data,");
        sb.AppendLine("    output reg              dst_valid");
        sb.AppendLine(");");
        sb.AppendLine("    reg [WIDTH-1:0] src_hold;");
        sb.AppendLine("    reg             src_pending;");
        sb.AppendLine("    reg [WIDTH-1:0] src_pend_data;");
        sb.AppendLine("    reg             src_req_tog;");
        sb.AppendLine("    wire            src_ack_sync;");
        sb.AppendLine("    wire            dst_req_sync;");
        sb.AppendLine("    reg             dst_ack_tog;");
        sb.AppendLine();
        sb.AppendLine("    assign src_busy = (src_req_tog ^ src_ack_sync) | src_pending;");
        sb.AppendLine("    wire   inflight = src_req_tog ^ src_ack_sync;");
        sb.AppendLine();
        sb.AppendLine($"    always @({srcSens}) begin");
        sb.AppendLine($"        if ({srcCond}) begin");
        sb.AppendLine("            src_hold      <= RESET_VAL;");
        sb.AppendLine("            src_pend_data <= RESET_VAL;");
        sb.AppendLine("            src_pending   <= 1'b0;");
        sb.AppendLine("            src_req_tog   <= 1'b0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            if (src_send) begin");
        sb.AppendLine("                if (!inflight && !src_pending) begin");
        sb.AppendLine("                    src_hold    <= src_data;");
        sb.AppendLine("                    src_req_tog <= ~src_req_tog;");
        sb.AppendLine("                end else begin");
        sb.AppendLine("                    src_pend_data <= src_data;");
        sb.AppendLine("                    src_pending   <= 1'b1;");
        sb.AppendLine("                end");
        sb.AppendLine("            end else if (!inflight && src_pending) begin");
        sb.AppendLine("                src_hold    <= src_pend_data;");
        sb.AppendLine("                src_pending <= 1'b0;");
        sb.AppendLine("                src_req_tog <= ~src_req_tog;");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_req_sync (");
        sb.AppendLine($"        .dst_clk(dst_clk), .{dstRst}({dstRst}), .d_in(src_req_tog), .q_out(dst_req_sync)");
        sb.AppendLine("    );");
        sb.AppendLine();
        sb.AppendLine($"    always @({dstSens}) begin");
        sb.AppendLine($"        if ({dstCond}) begin");
        sb.AppendLine("            dst_data    <= RESET_VAL;");
        sb.AppendLine("            dst_ack_tog <= 1'b0;");
        sb.AppendLine("            dst_valid   <= 1'b0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            dst_valid <= 1'b0;");
        sb.AppendLine("            if (dst_req_sync != dst_ack_tog) begin");
        sb.AppendLine("                dst_data    <= src_hold;");
        sb.AppendLine("                dst_ack_tog <= dst_req_sync;");
        sb.AppendLine("                dst_valid   <= 1'b1;");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack_sync (");
        sb.AppendLine($"        .dst_clk(src_clk), .{dstRst}({srcRst}), .d_in(dst_ack_tog), .q_out(src_ack_sync)");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // 5. Backpressured Ready/Valid CDC Bus Mailbox (CDCForge / Cummings SNUG 2008 §5.6)
        sb.AppendLine($"// Backpressured Ready/Valid CDC Bus Mailbox ({pfx}_bus_mailbox)");
        sb.AppendLine("// Holds dst_valid and dst_data strictly stable while !dst_ready;");
        sb.AppendLine("// src_ready stays LOW until downstream handoff (dst_valid && dst_ready) acknowledges.");
        sb.AppendLine($"module {pfx}_bus_mailbox #(");
        sb.AppendLine("    parameter integer WIDTH = 32,");
        sb.AppendLine("    parameter integer STAGES = 2,");
        sb.AppendLine("    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire             src_clk,");
        sb.AppendLine($"    input  wire             {srcRst},");
        sb.AppendLine("    input  wire             src_valid,");
        sb.AppendLine("    output wire             src_ready,");
        sb.AppendLine("    input  wire [WIDTH-1:0] src_data,");
        sb.AppendLine("    input  wire             dst_clk,");
        sb.AppendLine($"    input  wire             {dstRst},");
        sb.AppendLine("    output reg              dst_valid,");
        sb.AppendLine("    input  wire             dst_ready,");
        sb.AppendLine("    output reg  [WIDTH-1:0] dst_data");
        sb.AppendLine(");");
        sb.AppendLine("    reg  [WIDTH-1:0] msg_reg;");
        sb.AppendLine("    reg              src_req_tog;");
        sb.AppendLine("    wire             src_ack_sync;");
        sb.AppendLine("    wire             dst_req_sync;");
        sb.AppendLine("    reg              dst_ack_tog;");
        sb.AppendLine("    wire             dst_pending = dst_req_sync ^ dst_ack_tog;");
        sb.AppendLine();
        sb.AppendLine($"    assign src_ready = (!({srcCond})) & (~(src_req_tog ^ src_ack_sync));");
        sb.AppendLine();
        sb.AppendLine($"    always @({srcSens}) begin");
        sb.AppendLine($"        if ({srcCond}) begin");
        sb.AppendLine("            src_req_tog <= 1'b0;");
        sb.AppendLine("            msg_reg     <= RESET_VAL;");
        sb.AppendLine("        end else if (src_valid && src_ready) begin");
        sb.AppendLine("            src_req_tog <= ~src_req_tog;");
        sb.AppendLine("            msg_reg     <= src_data;");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_req_sync (");
        sb.AppendLine($"        .dst_clk(dst_clk), .{dstRst}({dstRst}), .d_in(src_req_tog), .q_out(dst_req_sync)");
        sb.AppendLine("    );");
        sb.AppendLine();
        sb.AppendLine($"    always @({dstSens}) begin");
        sb.AppendLine($"        if ({dstCond}) begin");
        sb.AppendLine("            dst_valid   <= 1'b0;");
        sb.AppendLine("            dst_data    <= RESET_VAL;");
        sb.AppendLine("            dst_ack_tog <= 1'b0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            if (!dst_valid && dst_pending) begin");
        sb.AppendLine("                dst_valid <= 1'b1;");
        sb.AppendLine("                dst_data  <= msg_reg;");
        sb.AppendLine("            end else if (dst_valid && dst_ready) begin");
        sb.AppendLine("                dst_valid   <= 1'b0;");
        sb.AppendLine("                dst_ack_tog <= ~dst_ack_tog;");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack_sync (");
        sb.AppendLine($"        .dst_clk(src_clk), .{dstRst}({srcRst}), .d_in(dst_ack_tog), .q_out(src_ack_sync)");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // 6. Async-Assert / Sync-Deassert Reset Bridge (RDC-safe reset synchronizer)
        sb.AppendLine($"// RDC-Safe Async-Assert, Sync-Deassert Reset Bridge ({pfx}_rst_sync)");
        sb.AppendLine($"module {pfx}_rst_sync #(");
        sb.AppendLine("    parameter integer STAGES = 2");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire clk,");
        sb.AppendLine("    input  wire arst_n,");
        sb.AppendLine("    output wire srst_n");
        sb.AppendLine(");");
        sb.AppendLine($"    {asyncAttr} reg [STAGES-1:0] rst_pipe;");
        sb.AppendLine("    always @(posedge clk or negedge arst_n) begin");
        sb.AppendLine("        if (!arst_n) rst_pipe <= {STAGES{1'b0}};");
        sb.AppendLine("        else         rst_pipe <= {rst_pipe[STAGES-2:0], 1'b1};");
        sb.AppendLine("    end");
        sb.AppendLine("    assign srst_n = rst_pipe[STAGES-1];");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        return sb.ToString();
    }
}
