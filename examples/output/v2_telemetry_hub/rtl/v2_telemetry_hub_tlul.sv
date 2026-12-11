// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: rtl/v2_telemetry_hub_tlul.sv | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge OpenTitan TileLink-UL Slave Wrapper: v2_telemetry_hub_tlul
// Opcodes: A-ch PutFullData=0, PutPartialData=1, Get=4 | D-ch AccessAck=0, AccessAckData=1
// =============================================================================
`timescale 1ns/1ps

module v2_telemetry_hub_tlul #(
    parameter integer SRC_W = 4,
    parameter [63:0] LK_ARM_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_ARM_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  clk_i,
    input  wire                  rst_ni,
    input  wire                  tl_a_valid,
    output wire                  tl_a_ready,
    input  wire [2:0]            tl_a_opcode,
    input  wire [9:0]           tl_a_address,
    input  wire [3:0]           tl_a_mask,
    input  wire [31:0]           tl_a_data,
    input  wire [SRC_W-1:0]      tl_a_source,
    output reg                   tl_d_valid,
    input  wire                  tl_d_ready,
    output reg  [2:0]            tl_d_opcode,
    output reg  [31:0]           tl_d_data,
    output reg  [SRC_W-1:0]      tl_d_source,
    output reg                   tl_d_error,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               master_ctrl_enable_o,
    output wire               master_ctrl_safe_mode_o,
    output wire [7:0]         master_ctrl_rate_hz_o,
    output wire [31:0]        cal_scale_coeff_o,
    output wire [1:0]         ch0_ctrl_state_o,
    output wire [7:0]         ch0_ctrl_gain_o,
    input  wire [31:0]        ch0_data_sample_i,
    output wire [1:0]         ch1_ctrl_state_o,
    output wire [7:0]         ch1_ctrl_gain_o,
    input  wire [31:0]        ch1_data_sample_i
);
    wire req_ready, resp_valid, resp_err;
    wire [31:0] resp_rdata;
    reg  inflight, was_read;
    reg  [SRC_W-1:0] src_lat;
    wire is_wr = (tl_a_opcode == 3'd0) || (tl_a_opcode == 3'd1);
    wire is_rd = (tl_a_opcode == 3'd4);
    assign tl_a_ready = (~inflight) & (~tl_d_valid) & req_ready;
    wire req_valid = tl_a_valid & tl_a_ready & (is_wr | is_rd);

    always @(posedge clk_i or negedge rst_ni) begin
        if (!rst_ni) begin
            inflight <= 1'b0; was_read <= 1'b0; src_lat <= {SRC_W{1'b0}};
            tl_d_valid <= 1'b0; tl_d_opcode <= 3'd0; tl_d_data <= 32'd0; tl_d_source <= {SRC_W{1'b0}}; tl_d_error <= 1'b0;
        end else begin
            if (tl_d_valid && tl_d_ready) tl_d_valid <= 1'b0;
            if (tl_a_valid && tl_a_ready) begin
                if (is_wr || is_rd) begin
                    inflight <= 1'b1; was_read <= is_rd; src_lat <= tl_a_source;
                end else begin
                    tl_d_valid <= 1'b1; tl_d_opcode <= 3'd0; tl_d_data <= 32'd0; tl_d_source <= tl_a_source; tl_d_error <= 1'b1;
                end
            end
            if (resp_valid && inflight) begin
                inflight <= 1'b0; tl_d_valid <= 1'b1; tl_d_opcode <= was_read ? 3'd1 : 3'd0;
                tl_d_data <= resp_rdata; tl_d_source <= src_lat; tl_d_error <= resp_err;
            end
        end
    end

    v2_telemetry_hub_regblock #(
        .LK_ARM_LOCK_SEQ_TIMEOUT(LK_ARM_LOCK_SEQ_TIMEOUT),
        .LK_ARM_LOCK_UNLOCK_TIMEOUT(LK_ARM_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(clk_i), .rst_n(rst_ni),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(is_wr), .req_addr(tl_a_address), .req_wdata(tl_a_data), .req_wstrb(tl_a_mask),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .master_ctrl_enable_o(master_ctrl_enable_o),
        .master_ctrl_safe_mode_o(master_ctrl_safe_mode_o),
        .master_ctrl_rate_hz_o(master_ctrl_rate_hz_o),
        .cal_scale_coeff_o(cal_scale_coeff_o),
        .ch0_ctrl_state_o(ch0_ctrl_state_o),
        .ch0_ctrl_gain_o(ch0_ctrl_gain_o),
        .ch0_data_sample_i(ch0_data_sample_i),
        .ch1_ctrl_state_o(ch1_ctrl_state_o),
        .ch1_ctrl_gain_o(ch1_ctrl_gain_o),
        .ch1_data_sample_i(ch1_data_sample_i)
    );
endmodule
