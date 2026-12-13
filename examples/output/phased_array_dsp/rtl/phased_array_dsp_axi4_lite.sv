// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: rtl/phased_array_dsp_axi4_lite.sv | Block: phased_array_dsp v1.0.0 | Schema: 0xF7498B30
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge AMBA AXI4-Lite Slave Wrapper: phased_array_dsp_axi4_lite
// Decoupled AW/W capture buffers (zero deadlock for any AW/W arrival order)
// =============================================================================
`timescale 1ns/1ps

module phased_array_dsp_axi4_lite #(
    parameter [63:0] LK_RF_TX_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_RF_TX_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  s_axi_aclk,
    input  wire                  s_axi_aresetn,
    input  wire [9:0]           s_axi_awaddr,
    input  wire [2:0]            s_axi_awprot,
    input  wire                  s_axi_awvalid,
    output wire                  s_axi_awready,
    input  wire [31:0]           s_axi_wdata,
    input  wire [3:0]           s_axi_wstrb,
    input  wire                  s_axi_wvalid,
    output wire                  s_axi_wready,
    output reg  [1:0]            s_axi_bresp,
    output reg                   s_axi_bvalid,
    input  wire                  s_axi_bready,
    input  wire [9:0]           s_axi_araddr,
    input  wire [2:0]            s_axi_arprot,
    input  wire                  s_axi_arvalid,
    output wire                  s_axi_arready,
    output reg  [31:0]           s_axi_rdata,
    output reg  [1:0]            s_axi_rresp,
    output reg                   s_axi_rvalid,
    input  wire                  s_axi_rready,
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
    // Unused protection bits acknowledged cleanly for lint
    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};

    reg               aw_hold;
    reg  [9:0] aw_addr_r;
    reg               w_hold;
    reg  [31:0] w_data_r;
    reg  [3:0] w_strb_r;
    reg               wr_inflight;
    reg               rd_inflight;
    reg ar_hold; reg [9:0] ar_addr_r;

    wire aw_avail = aw_hold | s_axi_awvalid;
    wire w_avail  = w_hold  | s_axi_wvalid;
    wire can_wr   = aw_avail & w_avail & (~wr_inflight) & (~rd_inflight) & (~s_axi_bvalid);
    wire can_rd   = (ar_hold | s_axi_arvalid) & (~can_wr) & (~wr_inflight) & (~rd_inflight) & (~s_axi_rvalid);

    assign s_axi_awready = (~aw_hold) & (~wr_inflight) & (~s_axi_bvalid);
    assign s_axi_wready  = (~w_hold)  & (~wr_inflight) & (~s_axi_bvalid);
    assign s_axi_arready = (~ar_hold) & (~rd_inflight) & (~s_axi_rvalid);
    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            ar_hold <= 1'b0;
            ar_addr_r <= '0;
        end else if (can_rd) begin
            ar_hold <= 1'b0;
        end else if (s_axi_arvalid && s_axi_arready) begin
            ar_hold <= 1'b1;
            ar_addr_r <= s_axi_araddr;
        end
    end

    wire              req_valid = can_wr | can_rd;
    wire              req_ready;
    wire              req_write = can_wr;
    wire [9:0] req_addr  = can_wr ? (aw_hold ? aw_addr_r : s_axi_awaddr) : (ar_hold ? ar_addr_r : s_axi_araddr);
    wire [31:0] req_wdata = w_hold ? w_data_r : s_axi_wdata;
    wire [3:0] req_wstrb = w_hold ? w_strb_r : s_axi_wstrb;
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            aw_hold     <= 1'b0;
            aw_addr_r   <= 10'd0;
            w_hold      <= 1'b0;
            w_data_r    <= 32'd0;
            w_strb_r    <= 4'd0;
            wr_inflight <= 1'b0;
            rd_inflight <= 1'b0;
            s_axi_bvalid <= 1'b0;
            s_axi_bresp  <= 2'b00;
            s_axi_rvalid <= 1'b0;
            s_axi_rdata  <= 32'd0;
            s_axi_rresp  <= 2'b00;
        end else begin
            // Clear responses on handshake
            if (s_axi_bvalid && s_axi_bready) s_axi_bvalid <= 1'b0;
            if (s_axi_rvalid && s_axi_rready) s_axi_rvalid <= 1'b0;

            // Capture AW / W independently if not firing write immediately
            if (can_wr && req_ready) begin
                aw_hold     <= 1'b0;
                w_hold      <= 1'b0;
                wr_inflight <= 1'b1;
            end else begin
                if (s_axi_awvalid && s_axi_awready) begin
                    aw_hold   <= 1'b1;
                    aw_addr_r <= s_axi_awaddr;
                end
                if (s_axi_wvalid && s_axi_wready) begin
                    w_hold   <= 1'b1;
                    w_data_r <= s_axi_wdata;
                    w_strb_r <= s_axi_wstrb;
                end
            end

            if (can_rd && req_ready)
                rd_inflight <= 1'b1;

            if (resp_valid) begin
                if (wr_inflight && !s_axi_bvalid) begin
                    wr_inflight  <= 1'b0;
                    s_axi_bvalid <= 1'b1;
                    s_axi_bresp  <= resp_err ? 2'b10 : 2'b00;
                end else if (rd_inflight && !s_axi_rvalid) begin
                    rd_inflight  <= 1'b0;
                    s_axi_rvalid <= 1'b1;
                    s_axi_rdata  <= resp_rdata;
                    s_axi_rresp  <= resp_err ? 2'b10 : 2'b00;
                end
            end
        end
    end

    phased_array_dsp_regblock #(
        .LK_RF_TX_LOCK_SEQ_TIMEOUT(LK_RF_TX_LOCK_SEQ_TIMEOUT),
        .LK_RF_TX_LOCK_UNLOCK_TIMEOUT(LK_RF_TX_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(s_axi_aclk),
        .rst_n(s_axi_aresetn),
        .req_valid(req_valid),
        .req_ready(req_ready),
        .req_write(req_write),
        .req_addr(req_addr),
        .req_wdata(req_wdata),
        .req_wstrb(req_wstrb),
        .resp_valid(resp_valid),
        .resp_rdata(resp_rdata),
        .resp_err(resp_err),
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
