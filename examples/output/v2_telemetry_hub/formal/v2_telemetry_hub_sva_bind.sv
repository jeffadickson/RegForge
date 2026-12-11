// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: formal/v2_telemetry_hub_sva_bind.sv | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge IEEE 1800 SVA Bind Checker for v2_telemetry_hub_regblock
// Compatible with JasperGold, VC Formal, Questa Formal, and SymbiYosys (sby)
// =============================================================================
module v2_telemetry_hub_sva_checker (
    input wire                  clk,
    input wire                  rst_n,
    input wire                  req_valid,
    input wire                  req_ready,
    input wire                  req_write,
    input wire [9:0]           req_addr,
    input wire [31:0]           req_wdata,
    input wire [3:0]           req_wstrb,
    input wire                  resp_valid,
    input wire [31:0]           resp_rdata,
    input wire                  resp_err,
    input wire                  irq_fault_o
);
    // Unused inputs acknowledged cleanly
    wire _unused = &{1'b0, req_wdata, req_wstrb, resp_rdata, irq_fault_o};

    // Direct bus is always ready
    a_ready_const: assert property (@(posedge clk) disable iff (!rst_n) req_ready == 1'b1);

    // 1-cycle deterministic response latency
    a_resp_next:   assert property (@(posedge clk) disable iff (!rst_n) req_valid |=> resp_valid);
    a_no_spurious: assert property (@(posedge clk) disable iff (!rst_n) !req_valid |=> !resp_valid);

    a_magic_rd_ok:  assert property (@(posedge clk) disable iff (!rst_n) (req_valid && !req_write && req_addr == 10'h100) |=> (resp_valid && !resp_err));
    a_magic_wr_err: assert property (@(posedge clk) disable iff (!rst_n) (req_valid &&  req_write && req_addr == 10'h100) |=> (resp_valid &&  resp_err));

    c_read:  cover property (@(posedge clk) disable iff (!rst_n) req_valid && !req_write);
    c_write: cover property (@(posedge clk) disable iff (!rst_n) req_valid &&  req_write);
endmodule

bind v2_telemetry_hub_regblock v2_telemetry_hub_sva_checker u_sva_chk (.*);
