// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// VeloFormal / Cameo.Formal Formal Proof Obligation
// File: formal/adc24_ctrl_sva_bind.sv | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge IEEE 1800 SVA Bind Checker for adc24_ctrl_regblock
// Compatible with JasperGold, VC Formal, Questa Formal, and SymbiYosys (sby)
// =============================================================================
module adc24_ctrl_sva_checker (
    input wire                  clk,
    input wire                  rst_n,
    input wire                  req_valid,
    input wire                  req_ready,
    input wire                  req_write,
    input wire [9:0]           req_addr,
    input wire [23:0]           req_wdata,
    input wire [2:0]           req_wstrb,
    input wire                  resp_valid,
    input wire [23:0]           resp_rdata,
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

bind adc24_ctrl_regblock adc24_ctrl_sva_checker u_sva_chk (.*);
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
