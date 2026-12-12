// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: rtl/phased_array_dsp_top.sv | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Dual-Master Top (phased_array_dsp_top): Primary Host Bus + Debug UART Bridge
// =============================================================================
`timescale 1ns/1ps

module phased_array_dsp_top #(
    parameter integer UART_CLKS_PER_BIT   = 868,
    parameter integer UART_TIMEOUT_CYCLES = 2500000,
    parameter [63:0] LK_RF_TX_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_RF_TX_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  clk,
    input  wire                  rst_n,
    // Primary Host Direct Bus,
    input  wire                  host_req_valid,
    output wire                  host_req_ready,
    input  wire                  host_req_write,
    input  wire [9:0]           host_req_addr,
    input  wire [31:0]           host_req_wdata,
    input  wire [3:0]           host_req_wstrb,
    output wire                  host_resp_valid,
    output wire [31:0]           host_resp_rdata,
    output wire                  host_resp_err,
    // Debug UART (RFGP v1 HSE/GSE Port),
    input  wire                  dbg_uart_rx,
    output wire                  dbg_uart_tx,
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

    wire              uart_req_valid;
    wire              uart_req_ready;
    wire              uart_req_write;
    wire [9:0] uart_req_addr;
    wire [31:0] uart_req_wdata;
    wire [3:0] uart_req_wstrb;
    wire              uart_resp_valid;
    wire [31:0] uart_resp_rdata;
    wire              uart_resp_err;

    // Fair 2-to-1 Round-Robin Arbiter (prevents Debug UART starvation under 100% host load!)
    reg               rr_prefer_uart;
    wire              arb_req_ready;
    wire              grant_uart = uart_req_valid & ((~host_req_valid) | rr_prefer_uart);
    wire              grant_host = host_req_valid & (~grant_uart);
    assign host_req_ready = grant_host & arb_req_ready;
    assign uart_req_ready = grant_uart & arb_req_ready;

    wire              arb_req_valid = grant_host | grant_uart;
    wire              arb_req_write = grant_host ? host_req_write : uart_req_write;
    wire [9:0] arb_req_addr  = grant_host ? host_req_addr  : uart_req_addr;
    wire [31:0] arb_req_wdata = grant_host ? host_req_wdata : uart_req_wdata;
    wire [3:0] arb_req_wstrb = grant_host ? host_req_wstrb : uart_req_wstrb;
    wire              arb_resp_valid;
    wire [31:0] arb_resp_rdata;
    wire              arb_resp_err;

    reg last_owner_uart;
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            last_owner_uart <= 1'b0;
            rr_prefer_uart  <= 1'b0;
        end else if (arb_req_valid && arb_req_ready) begin
            last_owner_uart <= grant_uart;
            rr_prefer_uart  <= grant_host;
        end
    end

    assign host_resp_valid = arb_resp_valid & (~last_owner_uart);
    assign host_resp_rdata = arb_resp_rdata;
    assign host_resp_err   = arb_resp_err;
    assign uart_resp_valid = arb_resp_valid & last_owner_uart;
    assign uart_resp_rdata = arb_resp_rdata;
    assign uart_resp_err   = arb_resp_err;

    phased_array_dsp_uart_bridge #(
        .CLKS_PER_BIT(UART_CLKS_PER_BIT),
        .TIMEOUT_CYCLES(UART_TIMEOUT_CYCLES)
    ) u_uart_bridge (
        .clk(clk),
        .rst_n(rst_n),
        .uart_rx(dbg_uart_rx),
        .uart_tx(dbg_uart_tx),
        .req_valid(uart_req_valid),
        .req_ready(uart_req_ready),
        .req_write(uart_req_write),
        .req_addr(uart_req_addr),
        .req_wdata(uart_req_wdata),
        .req_wstrb(uart_req_wstrb),
        .resp_valid(uart_resp_valid),
        .resp_rdata(uart_resp_rdata),
        .resp_err(uart_resp_err),
        .health_summary_i(health_summary_o)
    );

    phased_array_dsp_regblock #(
        .LK_RF_TX_LOCK_SEQ_TIMEOUT(LK_RF_TX_LOCK_SEQ_TIMEOUT),
        .LK_RF_TX_LOCK_UNLOCK_TIMEOUT(LK_RF_TX_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(clk),
        .rst_n(rst_n),
        .req_valid(arb_req_valid),
        .req_ready(arb_req_ready),
        .req_write(arb_req_write),
        .req_addr(arb_req_addr),
        .req_wdata(arb_req_wdata),
        .req_wstrb(arb_req_wstrb),
        .resp_valid(arb_resp_valid),
        .resp_rdata(arb_resp_rdata),
        .resp_err(arb_resp_err),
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
