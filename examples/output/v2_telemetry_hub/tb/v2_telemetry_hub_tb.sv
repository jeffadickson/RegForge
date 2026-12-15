// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: tb/v2_telemetry_hub_tb.sv | Block: v2_telemetry_hub v2.0.0 | Schema: 0x0781348B
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: v2_telemetry_hub_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module v2_telemetry_hub_tb;
`ifdef WAVEFORGE_TAGS
`define RF_WF_CHANNEL \
    reg [63:0] wf_tag = 0, wf_fields = 0; \
    reg [63:0] wf_text3 = 0, wf_text2 = 0, wf_text1 = 0, wf_text0 = 0; \
    time rf_last_tick; \
    task automatic rf_publish(input [15:0] src, input integer ln, input [7:0] code, \
                              input [31:0] payload, input [255:0] caption); \
        reg [15:0] seqno; \
        begin \
            if (ln < 1 || ln > 65535) $fatal(1, "WaveForge source line overflow"); \
            if (wf_tag != 0 && rf_last_tick == $time) $fatal(1, "WaveForge same-tick collision %m"); \
            rf_last_tick = $time; \
            seqno = wf_tag[15:0] + 16'd1; \
            {wf_text3, wf_text2, wf_text1, wf_text0} = caption; \
            wf_fields = {code, 8'h00, seqno, payload}; \
            wf_tag = {code == 0 ? 16'h5746 : 16'h5747, src, ln[15:0], seqno}; \
        end \
    endtask
`define WF_NOTE(S,T) rf_publish(S,`__LINE__,0,0,T)
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`define WF_BEGIN(S,K,T) rf_publish(S,`__LINE__,2,K,T)
`define WF_END(S,K,T) rf_publish(S,`__LINE__,3,K,T)
`define WF_COVER(S,K,T) rf_publish(S,`__LINE__,4,K,T)
`define WF_STATE(S,A,B,T) rf_publish(S,`__LINE__,5,{16'(A),16'(B)},T)
`define WF_CHECKPOINT(S,K,T) rf_publish(S,`__LINE__,6,K,T)
    `RF_WF_CHANNEL
    string rf_wave_path;
    initial begin
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "v2_telemetry_hub_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, v2_telemetry_hub_tb);
    end
`endif
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

    reg               req_valid = 1'b0;
    wire              req_ready;
    reg               req_write = 1'b0;
    reg  [9:0] req_addr  = 10'd0;
    reg  [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = {4{1'b1}};
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;
    wire              irq_fault;
    wire              irq_out;
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    wire tb_master_ctrl_enable_o;
    wire tb_master_ctrl_safe_mode_o;
    wire [7:0] tb_master_ctrl_rate_hz_o;
    wire [31:0] tb_cal_scale_coeff_o;
    wire [1:0] tb_ch0_ctrl_state_o;
    wire [7:0] tb_ch0_ctrl_gain_o;
    reg  [31:0] tb_ch0_data_sample_i = 32'd0;
    wire [1:0] tb_ch1_ctrl_state_o;
    wire [7:0] tb_ch1_ctrl_gain_o;
    reg  [31:0] tb_ch1_data_sample_i = 32'd0;

    v2_telemetry_hub_regblock u_dut (
        .clk(clk),
        .rst_n(rst_n),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write),
        .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .master_ctrl_enable_o(tb_master_ctrl_enable_o),
        .master_ctrl_safe_mode_o(tb_master_ctrl_safe_mode_o),
        .master_ctrl_rate_hz_o(tb_master_ctrl_rate_hz_o),
        .cal_scale_coeff_o(tb_cal_scale_coeff_o),
        .ch0_ctrl_state_o(tb_ch0_ctrl_state_o),
        .ch0_ctrl_gain_o(tb_ch0_ctrl_gain_o),
        .ch0_data_sample_i(tb_ch0_data_sample_i),
        .ch1_ctrl_state_o(tb_ch1_ctrl_state_o),
        .ch1_ctrl_gain_o(tb_ch1_ctrl_gain_o),
        .ch1_data_sample_i(tb_ch1_data_sample_i)
    );

    reg  [9:0] axil_awaddr = 10'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [9:0] axil_araddr = 10'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    v2_telemetry_hub_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.ch0_data_sample_i(32'd0)
        ,.ch1_data_sample_i(32'd0)
    );

    function automatic [31:0] maybe_bswap(input [31:0] val);
        begin
            maybe_bswap = val;
        end
    endfunction

    task check_eq;
        input [255:0] label;
        input [31:0] got, exp;
        begin
            if (got !== exp) begin
                $display("FAIL [%0s]: got=0x%0h exp=0x%0h", label, got, exp);
                fail_cnt = fail_cnt + 1;
            end else pass_cnt = pass_cnt + 1;
        end
    endtask

    task bus_write;
        input [9:0] addr; input [31:0] data; input [3:0] strb; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input [9:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    task axil_write_stalled;
        input [9:0] addr; input [31:0] data; output [1:0] bresp;
        begin
            // Send W before AW AND hold BREADY=0 for 3 cycles to verify backpressure stability!
            @(negedge clk); axil_wdata = maybe_bswap(data); axil_wstrb = {4{1'b1}}; axil_wvalid = 1'b1; axil_bready = 1'b0;
            @(posedge clk); while (!axil_wready) @(posedge clk);
            @(negedge clk); axil_wvalid = 1'b0; axil_awaddr = addr; axil_awvalid = 1'b1;
            @(posedge clk); while (!axil_awready) @(posedge clk);
            @(negedge clk); axil_awvalid = 1'b0;
            while (!axil_bvalid) @(posedge clk);
            repeat (3) begin @(posedge clk); #1; if (!axil_bvalid) fail_cnt = fail_cnt + 1; end
            bresp = axil_bresp;
            @(negedge clk); axil_bready = 1'b1; @(posedge clk); @(negedge clk); axil_bready = 1'b0;
        end
    endtask

    task axil_read_stalled;
        input [9:0] addr; output [31:0] data; output [1:0] rresp;
        begin
            @(negedge clk); axil_araddr = addr; axil_arvalid = 1'b1; axil_rready = 1'b0;
            @(posedge clk); while (!axil_arready) @(posedge clk);
            @(negedge clk); axil_arvalid = 1'b0;
            while (!axil_rvalid) @(posedge clk);
            repeat (3) begin @(posedge clk); #1; if (!axil_rvalid) fail_cnt = fail_cnt + 1; end
            data = maybe_bswap(axil_rdata); rresp = axil_rresp;
            @(negedge clk); axil_rready = 1'b1; @(posedge clk); @(negedge clk); axil_rready = 1'b0;
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;

    initial begin
        $display("=== RegForge Self-Checking TB: v2_telemetry_hub (Schema 0x0781348B) ===");
        repeat (6) @(posedge clk);
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h100, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
        bus_read(10'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'h781348B);
        bus_read(10'h3FC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
        bus_write(10'h4, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_MASTER_CTRL", {31'd0, err_flag}, 32'd1);
        bus_write(10'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_ARM_LOCK", {31'd0, err_flag}, 32'd1);
        bus_write(10'h0, 32'h41, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h52, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h4D, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h5503, {4{1'b1}}, err_flag);
        u_dut.u_tmr_master_ctrl.q_a = ~u_dut.u_tmr_master_ctrl.q_a;
        bus_read(10'h4, rd_val, err_flag);
        check_eq("TMR_VOTED_MASTER_CTRL", rd_val, 32'h5503);
        bus_write(10'h8, 32'h13572468, {4{1'b1}}, err_flag);
        u_dut.u_secded_cal_scale.data_q = u_dut.u_secded_cal_scale.data_q ^ 32'h8;
        bus_read(10'h8, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CAL_SCALE", rd_val, 32'h13572468);
        check_eq("SECDED_SBE_OK_CAL_SCALE", {31'd0, err_flag}, 32'd0);
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_CAL_SCALE", u_dut.u_secded_cal_scale.data_q, 32'h13572468);
        u_dut.u_secded_cal_scale.data_q = u_dut.u_secded_cal_scale.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h8, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CAL_SCALE", {31'd0, err_flag}, 32'd1);
        bus_write(10'h8, 32'h13572468, {4{1'b1}}, err_flag);
        // HDL Physical-Unit Calibrated Boundary Vectors on CAL_SCALE (min / mid / max)
        bus_write(10'h8, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CAL_SCALE", {31'd0, err_flag}, 32'd0);
        bus_read(10'h8, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CAL_SCALE_COEFF", (rd_val >> 0) & 32'hFFFFFFFF, 32'h0);
        check_eq("PHYS_MIN_HW_CAL_SCALE_COEFF", tb_cal_scale_coeff_o, 32'h0);
        bus_write(10'h8, 32'h7FFFFFFF, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CAL_SCALE", {31'd0, err_flag}, 32'd0);
        bus_read(10'h8, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CAL_SCALE_COEFF", (rd_val >> 0) & 32'hFFFFFFFF, 32'h7FFFFFFF);
        check_eq("PHYS_MID_HW_CAL_SCALE_COEFF", tb_cal_scale_coeff_o, 32'h7FFFFFFF);
        bus_write(10'h8, 32'hFFFFFFFF, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CAL_SCALE", {31'd0, err_flag}, 32'd0);
        bus_read(10'h8, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CAL_SCALE_COEFF", (rd_val >> 0) & 32'hFFFFFFFF, 32'hFFFFFFFF);
        check_eq("PHYS_MAX_HW_CAL_SCALE_COEFF", tb_cal_scale_coeff_o, 32'hFFFFFFFF);
        // HDL Physical-Unit Calibrated Boundary Vectors on CH0_CTRL (min / mid / max)
        bus_write(10'h40, 32'h100, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH0_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH0_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'h1);
        check_eq("PHYS_MIN_HW_CH0_CTRL_GAIN", {24'd0, tb_ch0_ctrl_gain_o}, 32'h1);
        bus_write(10'h40, 32'h6400, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH0_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH0_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'h64);
        check_eq("PHYS_MID_HW_CH0_CTRL_GAIN", {24'd0, tb_ch0_ctrl_gain_o}, 32'h64);
        bus_write(10'h40, 32'hC800, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH0_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH0_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'hC8);
        check_eq("PHYS_MAX_HW_CH0_CTRL_GAIN", {24'd0, tb_ch0_ctrl_gain_o}, 32'hC8);
        // HDL Physical-Unit Calibrated Boundary Vectors on CH1_CTRL (min / mid / max)
        bus_write(10'h50, 32'h100, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH1_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH1_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'h1);
        check_eq("PHYS_MIN_HW_CH1_CTRL_GAIN", {24'd0, tb_ch1_ctrl_gain_o}, 32'h1);
        bus_write(10'h50, 32'h6400, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH1_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH1_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'h64);
        check_eq("PHYS_MID_HW_CH1_CTRL_GAIN", {24'd0, tb_ch1_ctrl_gain_o}, 32'h64);
        bus_write(10'h50, 32'hC800, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH1_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH1_CTRL_GAIN", (rd_val >> 8) & 32'hFF, 32'hC8);
        check_eq("PHYS_MAX_HW_CH1_CTRL_GAIN", {24'd0, tb_ch1_ctrl_gain_o}, 32'hC8);
        // Verify RF_SCRUB_CTRL on-demand SCRUB_FORCE heals an upset when auto-scrub is disabled
        bus_write(10'h118, 32'h4, {4{1'b1}}, err_flag); // disable auto-scrub + clear SCRUB_CNT
        u_dut.u_secded_cal_scale.data_q = u_dut.u_secded_cal_scale.data_q ^ 32'h4;
        repeat (2) @(posedge clk);
        bus_write(10'h118, 32'h2, {4{1'b1}}, err_flag); // trigger SCRUB_FORCE!
        repeat (2) @(posedge clk);
        bus_read(10'h118, rd_val, err_flag);
        check_eq("SCRUB_FORCE_CNT", (rd_val >> 8) & 32'hFF, 32'd1);
        bus_write(10'h118, 32'h1, {4{1'b1}}, err_flag); // re-enable auto-scrub
        axil_read_stalled(10'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
        axil_write_stalled(10'h40, 32'h101, axi_resp);
        check_eq("AXIL_WR_STALL_OK", {30'd0, axi_resp}, 32'd0);
        axil_read_stalled(10'h40, rd_val, axi_resp);
        check_eq("AXIL_WR_STALL_RD", rd_val, 32'h101);
        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
`ifdef WAVEFORGE_TAGS
        `WF_CHECKPOINT(1, 1, "Self-check complete");
`endif
        $finish;
    end
endmodule
`ifdef WAVEFORGE_TAGS
`undef WF_NOTE
`undef WF_ASSERT
`undef WF_BEGIN
`undef WF_END
`undef WF_COVER
`undef WF_STATE
`undef WF_CHECKPOINT
`undef RF_WF_CHANNEL
`endif
