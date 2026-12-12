// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: rtl/phased_array_dsp_tlul.sv | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge OpenTitan TileLink-UL Slave Wrapper: phased_array_dsp_tlul
// Opcodes: A-ch PutFullData=0, PutPartialData=1, Get=4 | D-ch AccessAck=0, AccessAckData=1
// =============================================================================
`timescale 1ns/1ps

module phased_array_dsp_tlul #(
    parameter integer SRC_W = 4,
    parameter [63:0] LK_RF_TX_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_RF_TX_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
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
    input  wire                  rf_dsp_clk,
    input  wire                  rf_dsp_rst_n,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               array_ctrl_tx_en_o,
    output wire [2:0]         array_ctrl_mode_o,
    output wire               array_ctrl_sync_trig_pulse_o,
    output wire [3:0]         tr_power_lna_en_o,
    output wire [3:0]         tr_power_pa_en_o,
    output wire [11:0]        dac_ctrl_vbias_o,
    output wire [15:0]        dac_ctrl_vsteer_o,
    output wire [11:0]        temp_sns_pa_temp_o,
    output wire [11:0]        ch0_phase_gain_phase_deg_o,
    output wire [7:0]         ch0_phase_gain_atten_db_o,
    output wire               ch0_phase_gain_active_o,
    input  wire [15:0]        ch0_rssi_rssi_raw_i,
    output wire [11:0]        ch1_phase_gain_phase_deg_o,
    output wire [7:0]         ch1_phase_gain_atten_db_o,
    output wire               ch1_phase_gain_active_o,
    input  wire [15:0]        ch1_rssi_rssi_raw_i,
    output wire [11:0]        ch2_phase_gain_phase_deg_o,
    output wire [7:0]         ch2_phase_gain_atten_db_o,
    output wire               ch2_phase_gain_active_o,
    input  wire [15:0]        ch2_rssi_rssi_raw_i,
    output wire [11:0]        ch3_phase_gain_phase_deg_o,
    output wire [7:0]         ch3_phase_gain_atten_db_o,
    output wire               ch3_phase_gain_active_o,
    input  wire [15:0]        ch3_rssi_rssi_raw_i,
    output wire                  mem_beam_weight_lut_en_o,
    output wire                  mem_beam_weight_lut_we_o,
    output wire [3:0]           mem_beam_weight_lut_addr_o,
    output wire [31:0]           mem_beam_weight_lut_wdata_o,
    output wire [3:0]           mem_beam_weight_lut_wstrb_o,
    input  wire [31:0]           mem_beam_weight_lut_rdata_i,
    input  wire                  mem_beam_weight_lut_err_i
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

    phased_array_dsp_regblock #(
        .LK_RF_TX_LOCK_SEQ_TIMEOUT(LK_RF_TX_LOCK_SEQ_TIMEOUT),
        .LK_RF_TX_LOCK_UNLOCK_TIMEOUT(LK_RF_TX_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(clk_i), .rst_n(rst_ni),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(is_wr), .req_addr(tl_a_address), .req_wdata(tl_a_data), .req_wstrb(tl_a_mask),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .rf_dsp_clk(rf_dsp_clk),
        .rf_dsp_rst_n(rf_dsp_rst_n),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .array_ctrl_tx_en_o(array_ctrl_tx_en_o),
        .array_ctrl_mode_o(array_ctrl_mode_o),
        .array_ctrl_sync_trig_pulse_o(array_ctrl_sync_trig_pulse_o),
        .tr_power_lna_en_o(tr_power_lna_en_o),
        .tr_power_pa_en_o(tr_power_pa_en_o),
        .dac_ctrl_vbias_o(dac_ctrl_vbias_o),
        .dac_ctrl_vsteer_o(dac_ctrl_vsteer_o),
        .temp_sns_pa_temp_o(temp_sns_pa_temp_o),
        .ch0_phase_gain_phase_deg_o(ch0_phase_gain_phase_deg_o),
        .ch0_phase_gain_atten_db_o(ch0_phase_gain_atten_db_o),
        .ch0_phase_gain_active_o(ch0_phase_gain_active_o),
        .ch0_rssi_rssi_raw_i(ch0_rssi_rssi_raw_i),
        .ch1_phase_gain_phase_deg_o(ch1_phase_gain_phase_deg_o),
        .ch1_phase_gain_atten_db_o(ch1_phase_gain_atten_db_o),
        .ch1_phase_gain_active_o(ch1_phase_gain_active_o),
        .ch1_rssi_rssi_raw_i(ch1_rssi_rssi_raw_i),
        .ch2_phase_gain_phase_deg_o(ch2_phase_gain_phase_deg_o),
        .ch2_phase_gain_atten_db_o(ch2_phase_gain_atten_db_o),
        .ch2_phase_gain_active_o(ch2_phase_gain_active_o),
        .ch2_rssi_rssi_raw_i(ch2_rssi_rssi_raw_i),
        .ch3_phase_gain_phase_deg_o(ch3_phase_gain_phase_deg_o),
        .ch3_phase_gain_atten_db_o(ch3_phase_gain_atten_db_o),
        .ch3_phase_gain_active_o(ch3_phase_gain_active_o),
        .ch3_rssi_rssi_raw_i(ch3_rssi_rssi_raw_i),
        .mem_beam_weight_lut_en_o(mem_beam_weight_lut_en_o),
        .mem_beam_weight_lut_we_o(mem_beam_weight_lut_we_o),
        .mem_beam_weight_lut_addr_o(mem_beam_weight_lut_addr_o),
        .mem_beam_weight_lut_wdata_o(mem_beam_weight_lut_wdata_o),
        .mem_beam_weight_lut_wstrb_o(mem_beam_weight_lut_wstrb_o),
        .mem_beam_weight_lut_rdata_i(mem_beam_weight_lut_rdata_i),
        .mem_beam_weight_lut_err_i(mem_beam_weight_lut_err_i)
    );
endmodule
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
