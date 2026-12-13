// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// RTL Standard: IEEE 1800-2012 Synthesizable | Target: Microchip RTG4
// File: rtl/adc24_ctrl_axi4_lite.sv | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge AMBA AXI4-Lite Slave Wrapper: adc24_ctrl_axi4_lite
// Decoupled AW/W capture buffers (zero deadlock for any AW/W arrival order)
// =============================================================================
`timescale 1ns/1ps

module adc24_ctrl_axi4_lite #(
    parameter [63:0] LK_CAL_LOCK_SEQ_TIMEOUT = 64'd30,
    parameter [63:0] LK_CAL_LOCK_UNLOCK_TIMEOUT = 64'd60
) (
    input  wire                  s_axi_aclk,
    input  wire                  s_axi_aresetn,
    input  wire [9:0]           s_axi_awaddr,
    input  wire [2:0]            s_axi_awprot,
    input  wire                  s_axi_awvalid,
    output wire                  s_axi_awready,
    input  wire [23:0]           s_axi_wdata,
    input  wire [2:0]           s_axi_wstrb,
    input  wire                  s_axi_wvalid,
    output wire                  s_axi_wready,
    output reg  [1:0]            s_axi_bresp,
    output reg                   s_axi_bvalid,
    input  wire                  s_axi_bready,
    input  wire [9:0]           s_axi_araddr,
    input  wire [2:0]            s_axi_arprot,
    input  wire                  s_axi_arvalid,
    output wire                  s_axi_arready,
    output reg  [23:0]           s_axi_rdata,
    output reg  [1:0]            s_axi_rresp,
    output reg                   s_axi_rvalid,
    input  wire                  s_axi_rready,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               adc_ctrl_enable_o,
    output wire               adc_ctrl_cont_o,
    output wire [3:0]         adc_ctrl_osr_o,
    output wire [2:0]         adc_ctrl_gain_o,
    output wire [23:0]        cal_offset_24_trim_o,
    output wire [23:0]        cal_scale_24_scale_o,
    input  wire [23:0]        sample_data_code_i
);
    // Unused protection bits acknowledged cleanly for lint
    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};

    reg               aw_hold;
    reg  [9:0] aw_addr_r;
    reg               w_hold;
    reg  [23:0] w_data_r;
    reg  [2:0] w_strb_r;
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
    wire [23:0] req_wdata = w_hold ? w_data_r : s_axi_wdata;
    wire [2:0] req_wstrb = w_hold ? w_strb_r : s_axi_wstrb;
    wire              resp_valid;
    wire [23:0] resp_rdata;
    wire              resp_err;

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            aw_hold     <= 1'b0;
            aw_addr_r   <= 10'd0;
            w_hold      <= 1'b0;
            w_data_r    <= 24'd0;
            w_strb_r    <= 3'd0;
            wr_inflight <= 1'b0;
            rd_inflight <= 1'b0;
            s_axi_bvalid <= 1'b0;
            s_axi_bresp  <= 2'b00;
            s_axi_rvalid <= 1'b0;
            s_axi_rdata  <= 24'd0;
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

    adc24_ctrl_regblock #(
        .LK_CAL_LOCK_SEQ_TIMEOUT(LK_CAL_LOCK_SEQ_TIMEOUT),
        .LK_CAL_LOCK_UNLOCK_TIMEOUT(LK_CAL_LOCK_UNLOCK_TIMEOUT)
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
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .adc_ctrl_enable_o(adc_ctrl_enable_o),
        .adc_ctrl_cont_o(adc_ctrl_cont_o),
        .adc_ctrl_osr_o(adc_ctrl_osr_o),
        .adc_ctrl_gain_o(adc_ctrl_gain_o),
        .cal_offset_24_trim_o(cal_offset_24_trim_o),
        .cal_scale_24_scale_o(cal_scale_24_scale_o),
        .sample_data_code_i(sample_data_code_i)
    );
endmodule
// -----------------------------------------------------------------------------
// End of Synthesizable Verilog RTL
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
