// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: tb/phased_array_dsp_tb.sv | Block: phased_array_dsp v1.0.0 | Schema: 0xF7498B30
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: phased_array_dsp_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module phased_array_dsp_tb;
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
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "phased_array_dsp_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, phased_array_dsp_tb);
    end
`endif
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;
    reg rf_dsp_clk = 1'b0;
    reg rf_dsp_rst_n = 1'b0;
    always #3.7 rf_dsp_clk = ~rf_dsp_clk;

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
    reg               dbg_uart_rx = 1'b1;
    wire              dbg_uart_tx;
    wire tb_array_ctrl_tx_en_o;
    wire [2:0] tb_array_ctrl_mode_o;
    wire tb_array_ctrl_sync_trig_pulse;
    wire [3:0] tb_tr_power_lna_en_o;
    wire [3:0] tb_tr_power_pa_en_o;
    wire [11:0] tb_dac_ctrl_vbias_o;
    wire [15:0] tb_dac_ctrl_vsteer_o;
    wire [11:0] tb_temp_sns_pa_temp_o;
    wire [11:0] tb_ch0_phase_gain_phase_deg_o;
    wire [7:0] tb_ch0_phase_gain_atten_db_o;
    wire tb_ch0_phase_gain_active_o;
    reg  [15:0] tb_ch0_rssi_rssi_raw_i = 16'd0;
    wire [11:0] tb_ch1_phase_gain_phase_deg_o;
    wire [7:0] tb_ch1_phase_gain_atten_db_o;
    wire tb_ch1_phase_gain_active_o;
    reg  [15:0] tb_ch1_rssi_rssi_raw_i = 16'd0;
    wire [11:0] tb_ch2_phase_gain_phase_deg_o;
    wire [7:0] tb_ch2_phase_gain_atten_db_o;
    wire tb_ch2_phase_gain_active_o;
    reg  [15:0] tb_ch2_rssi_rssi_raw_i = 16'd0;
    wire [11:0] tb_ch3_phase_gain_phase_deg_o;
    wire [7:0] tb_ch3_phase_gain_atten_db_o;
    wire tb_ch3_phase_gain_active_o;
    reg  [15:0] tb_ch3_rssi_rssi_raw_i = 16'd0;
    wire tb_mem_beam_weight_lut_en, tb_mem_beam_weight_lut_we; wire [3:0] tb_mem_beam_weight_lut_addr;
    wire [31:0] tb_mem_beam_weight_lut_wdata; wire [3:0] tb_mem_beam_weight_lut_wstrb;
    reg  [31:0] tb_mem_beam_weight_lut_arr [0:15];
    always @(posedge clk) if (tb_mem_beam_weight_lut_we) tb_mem_beam_weight_lut_arr[tb_mem_beam_weight_lut_addr] <= tb_mem_beam_weight_lut_wdata;
    wire [31:0] tb_mem_beam_weight_lut_rdata = tb_mem_beam_weight_lut_arr[tb_mem_beam_weight_lut_addr];

    phased_array_dsp_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (
        .clk(clk),
        .rst_n(rst_n),
        .host_req_valid(req_valid), .host_req_ready(req_ready), .host_req_write(req_write),
        .host_req_addr(req_addr), .host_req_wdata(req_wdata), .host_req_wstrb(req_wstrb),
        .host_resp_valid(resp_valid), .host_resp_rdata(resp_rdata), .host_resp_err(resp_err),
        .dbg_uart_rx(dbg_uart_rx), .dbg_uart_tx(dbg_uart_tx),
        .rf_dsp_clk(rf_dsp_clk), .rf_dsp_rst_n(rf_dsp_rst_n),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .array_ctrl_tx_en_o(tb_array_ctrl_tx_en_o),
        .array_ctrl_mode_o(tb_array_ctrl_mode_o),
        .array_ctrl_sync_trig_pulse_o(tb_array_ctrl_sync_trig_pulse),
        .tr_power_lna_en_o(tb_tr_power_lna_en_o),
        .tr_power_pa_en_o(tb_tr_power_pa_en_o),
        .dac_ctrl_vbias_o(tb_dac_ctrl_vbias_o),
        .dac_ctrl_vsteer_o(tb_dac_ctrl_vsteer_o),
        .temp_sns_pa_temp_o(tb_temp_sns_pa_temp_o),
        .ch0_phase_gain_phase_deg_o(tb_ch0_phase_gain_phase_deg_o),
        .ch0_phase_gain_atten_db_o(tb_ch0_phase_gain_atten_db_o),
        .ch0_phase_gain_active_o(tb_ch0_phase_gain_active_o),
        .ch0_rssi_rssi_raw_i(tb_ch0_rssi_rssi_raw_i),
        .ch1_phase_gain_phase_deg_o(tb_ch1_phase_gain_phase_deg_o),
        .ch1_phase_gain_atten_db_o(tb_ch1_phase_gain_atten_db_o),
        .ch1_phase_gain_active_o(tb_ch1_phase_gain_active_o),
        .ch1_rssi_rssi_raw_i(tb_ch1_rssi_rssi_raw_i),
        .ch2_phase_gain_phase_deg_o(tb_ch2_phase_gain_phase_deg_o),
        .ch2_phase_gain_atten_db_o(tb_ch2_phase_gain_atten_db_o),
        .ch2_phase_gain_active_o(tb_ch2_phase_gain_active_o),
        .ch2_rssi_rssi_raw_i(tb_ch2_rssi_rssi_raw_i),
        .ch3_phase_gain_phase_deg_o(tb_ch3_phase_gain_phase_deg_o),
        .ch3_phase_gain_atten_db_o(tb_ch3_phase_gain_atten_db_o),
        .ch3_phase_gain_active_o(tb_ch3_phase_gain_active_o),
        .ch3_rssi_rssi_raw_i(tb_ch3_rssi_rssi_raw_i),
        .mem_beam_weight_lut_en_o(tb_mem_beam_weight_lut_en),
        .mem_beam_weight_lut_we_o(tb_mem_beam_weight_lut_we),
        .mem_beam_weight_lut_addr_o(tb_mem_beam_weight_lut_addr),
        .mem_beam_weight_lut_wdata_o(tb_mem_beam_weight_lut_wdata),
        .mem_beam_weight_lut_wstrb_o(tb_mem_beam_weight_lut_wstrb),
        .mem_beam_weight_lut_rdata_i(tb_mem_beam_weight_lut_rdata),
        .mem_beam_weight_lut_err_i(1'b0)
    );

    reg  [9:0] axil_awaddr = 10'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [9:0] axil_araddr = 10'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    phased_array_dsp_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .rf_dsp_clk(rf_dsp_clk), .rf_dsp_rst_n(rf_dsp_rst_n),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.ch0_rssi_rssi_raw_i(16'd0)
        ,.ch1_rssi_rssi_raw_i(16'd0)
        ,.ch2_rssi_rssi_raw_i(16'd0)
        ,.ch3_rssi_rssi_raw_i(16'd0)
        ,.mem_beam_weight_lut_rdata_i(32'd0), .mem_beam_weight_lut_err_i(1'b0)
    );

    function automatic [31:0] maybe_bswap(input [31:0] val);
        begin
            maybe_bswap = val;
        end
    endfunction

`ifdef WAVEFORGE_TAGS
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_check(S,`__LINE__,(V),T)
`endif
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

    localparam integer SIM_CPB = 8;
    function automatic [15:0] tb_crc16(input [15:0] c_in, input [7:0] d);
        reg [15:0] c; integer k;
        begin
            c = c_in ^ {d, 8'h00};
            for (k = 0; k < 8; k = k + 1) c = c[15] ? ({c[14:0], 1'b0} ^ 16'h1021) : {c[14:0], 1'b0};
            tb_crc16 = c;
        end
    endfunction

    task uart_send_byte; input [7:0] b; integer k;
        begin
            dbg_uart_rx = 1'b0; repeat (SIM_CPB) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin dbg_uart_rx = b[k]; repeat (SIM_CPB) @(posedge clk); end
            dbg_uart_rx = 1'b1; repeat (SIM_CPB) @(posedge clk);
        end
    endtask

    task uart_recv_byte; output [7:0] b; integer k, guard;
        begin
            guard = 0;
            while (dbg_uart_tx === 1'b1 && guard < 4000) begin @(posedge clk); guard = guard + 1; end
            repeat (SIM_CPB + SIM_CPB/2) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin b[k] = dbg_uart_tx; repeat (SIM_CPB) @(posedge clk); end
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;
    reg [7:0]  ub [0:31]; integer ui; reg [15:0] ucrc;

    initial begin
        $display("=== RegForge Self-Checking TB: phased_array_dsp (Schema 0xF7498B30) ===");
        repeat (6) @(posedge clk);
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        rf_dsp_rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h100, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_MAGIC_ID");
`endif
        bus_read(10'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'hF7498B30);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_SCHEMA_HASH");
`endif
        bus_read(10'h3FC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(10'h4, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_ARRAY_CTRL", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCKED_BLOCK_ARRAY_CTRL");
`endif
        bus_write(10'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_RF_TX_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_BADKEY_RF_TX_LOCK");
`endif
        bus_write(10'h0, 32'h52, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h44, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h52, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h3, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_tmr_array_ctrl.q_a = ~u_top.u_regblock.u_tmr_array_ctrl.q_a;
        bus_read(10'h4, rd_val, err_flag);
        check_eq("TMR_VOTED_ARRAY_CTRL", rd_val, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_VOTED_ARRAY_CTRL");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_ARRAY_CTRL", u_top.u_regblock.u_tmr_array_ctrl.q_a, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_SCRUBBED_ARRAY_CTRL");
`endif
        bus_write(10'h8, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(10'h8, rd_val, err_flag);
        check_eq("WMASK_SET_TR_POWER", rd_val & 32'h1, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_SET_TR_POWER");
`endif
        bus_write(10'h8, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(10'h8, rd_val, err_flag);
        check_eq("WMASK_CLR_TR_POWER", rd_val & 32'h1, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_CLR_TR_POWER");
`endif
        bus_write(10'h20, 32'h172468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_ch0_phase_gain.data_q = u_top.u_regblock.u_secded_ch0_phase_gain.data_q ^ 32'h8;
        bus_read(10'h20, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CH0_PHASE_GAIN", rd_val, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_CH0_PHASE_GAIN");
`endif
        check_eq("SECDED_SBE_OK_CH0_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_CH0_PHASE_GAIN");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_CH0_PHASE_GAIN", u_top.u_regblock.u_secded_ch0_phase_gain.data_q, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_CH0_PHASE_GAIN");
`endif
        u_top.u_regblock.u_secded_ch0_phase_gain.data_q = u_top.u_regblock.u_secded_ch0_phase_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h20, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CH0_PHASE_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_CH0_PHASE_GAIN");
`endif
        bus_write(10'h20, 32'h172468, {4{1'b1}}, err_flag);
        bus_write(10'h30, 32'h172468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_ch1_phase_gain.data_q = u_top.u_regblock.u_secded_ch1_phase_gain.data_q ^ 32'h8;
        bus_read(10'h30, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CH1_PHASE_GAIN", rd_val, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_CH1_PHASE_GAIN");
`endif
        check_eq("SECDED_SBE_OK_CH1_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_CH1_PHASE_GAIN");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_CH1_PHASE_GAIN", u_top.u_regblock.u_secded_ch1_phase_gain.data_q, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_CH1_PHASE_GAIN");
`endif
        u_top.u_regblock.u_secded_ch1_phase_gain.data_q = u_top.u_regblock.u_secded_ch1_phase_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h30, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CH1_PHASE_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_CH1_PHASE_GAIN");
`endif
        bus_write(10'h30, 32'h172468, {4{1'b1}}, err_flag);
        bus_write(10'h40, 32'h172468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_ch2_phase_gain.data_q = u_top.u_regblock.u_secded_ch2_phase_gain.data_q ^ 32'h8;
        bus_read(10'h40, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CH2_PHASE_GAIN", rd_val, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_CH2_PHASE_GAIN");
`endif
        check_eq("SECDED_SBE_OK_CH2_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_CH2_PHASE_GAIN");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_CH2_PHASE_GAIN", u_top.u_regblock.u_secded_ch2_phase_gain.data_q, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_CH2_PHASE_GAIN");
`endif
        u_top.u_regblock.u_secded_ch2_phase_gain.data_q = u_top.u_regblock.u_secded_ch2_phase_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h40, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CH2_PHASE_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_CH2_PHASE_GAIN");
`endif
        bus_write(10'h40, 32'h172468, {4{1'b1}}, err_flag);
        bus_write(10'h50, 32'h172468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_ch3_phase_gain.data_q = u_top.u_regblock.u_secded_ch3_phase_gain.data_q ^ 32'h8;
        bus_read(10'h50, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CH3_PHASE_GAIN", rd_val, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_CH3_PHASE_GAIN");
`endif
        check_eq("SECDED_SBE_OK_CH3_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_CH3_PHASE_GAIN");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_CH3_PHASE_GAIN", u_top.u_regblock.u_secded_ch3_phase_gain.data_q, 32'h172468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_CH3_PHASE_GAIN");
`endif
        u_top.u_regblock.u_secded_ch3_phase_gain.data_q = u_top.u_regblock.u_secded_ch3_phase_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h50, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CH3_PHASE_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_CH3_PHASE_GAIN");
`endif
        bus_write(10'h50, 32'h172468, {4{1'b1}}, err_flag);
        // Burst Memory Window test: BEAM_WEIGHT_LUT (16 words)
        bus_write(10'h80, 32'h11223344, {4{1'b1}}, err_flag);
        bus_write(10'hBC, 32'h55667788, {4{1'b1}}, err_flag);
        bus_read(10'h80, rd_val, err_flag); check_eq("MEM_WIN_0_BEAM_WEIGHT_LUT", rd_val, 32'h11223344);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MEM_WIN_0_BEAM_WEIGHT_LUT");
`endif
        bus_read(10'hBC, rd_val, err_flag); check_eq("MEM_WIN_N_BEAM_WEIGHT_LUT", rd_val, 32'h55667788);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MEM_WIN_N_BEAM_WEIGHT_LUT");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on DAC_CTRL (min / mid / max)
        bus_write(10'hC, 32'h80000000, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_DAC_CTRL", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_DAC_CTRL");
`endif
        bus_read(10'hC, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_DAC_CTRL_VBIAS", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MIN_HW_DAC_CTRL_VBIAS", {20'd0, tb_dac_ctrl_vbias_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MIN_RD_DAC_CTRL_VSTEER", (rd_val >> 16) & 32'hFFFF, 32'h8000);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_DAC_CTRL_VSTEER");
`endif
        check_eq("PHYS_MIN_HW_DAC_CTRL_VSTEER", {16'd0, tb_dac_ctrl_vsteer_o}, 32'h8000);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_DAC_CTRL_VSTEER");
`endif
        bus_write(10'hC, 32'hC00007FF, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_DAC_CTRL", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_DAC_CTRL");
`endif
        bus_read(10'hC, rd_val, err_flag);
        check_eq("PHYS_MID_RD_DAC_CTRL_VBIAS", (rd_val >> 0) & 32'hFFF, 32'h7FF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MID_HW_DAC_CTRL_VBIAS", {20'd0, tb_dac_ctrl_vbias_o}, 32'h7FF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MID_RD_DAC_CTRL_VSTEER", (rd_val >> 16) & 32'hFFFF, 32'hC000);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_DAC_CTRL_VSTEER");
`endif
        check_eq("PHYS_MID_HW_DAC_CTRL_VSTEER", {16'd0, tb_dac_ctrl_vsteer_o}, 32'hC000);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_DAC_CTRL_VSTEER");
`endif
        bus_write(10'hC, 32'h7FFF0FFF, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_DAC_CTRL", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_DAC_CTRL");
`endif
        bus_read(10'hC, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_DAC_CTRL_VBIAS", (rd_val >> 0) & 32'hFFF, 32'hFFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MAX_HW_DAC_CTRL_VBIAS", {20'd0, tb_dac_ctrl_vbias_o}, 32'hFFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_DAC_CTRL_VBIAS");
`endif
        check_eq("PHYS_MAX_RD_DAC_CTRL_VSTEER", (rd_val >> 16) & 32'hFFFF, 32'h7FFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_DAC_CTRL_VSTEER");
`endif
        check_eq("PHYS_MAX_HW_DAC_CTRL_VSTEER", {16'd0, tb_dac_ctrl_vsteer_o}, 32'h7FFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_DAC_CTRL_VSTEER");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on TEMP_SNS (min / mid / max)
        bus_write(10'h10, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_TEMP_SNS", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_TEMP_SNS");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_TEMP_SNS_PA_TEMP", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_TEMP_SNS_PA_TEMP");
`endif
        check_eq("PHYS_MIN_HW_TEMP_SNS_PA_TEMP", {20'd0, tb_temp_sns_pa_temp_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_TEMP_SNS_PA_TEMP");
`endif
        bus_write(10'h10, 32'h800, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_TEMP_SNS", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_TEMP_SNS");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("PHYS_MID_RD_TEMP_SNS_PA_TEMP", (rd_val >> 0) & 32'hFFF, 32'h800);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_TEMP_SNS_PA_TEMP");
`endif
        check_eq("PHYS_MID_HW_TEMP_SNS_PA_TEMP", {20'd0, tb_temp_sns_pa_temp_o}, 32'h800);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_TEMP_SNS_PA_TEMP");
`endif
        bus_write(10'h10, 32'hFFF, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_TEMP_SNS", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_TEMP_SNS");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_TEMP_SNS_PA_TEMP", (rd_val >> 0) & 32'hFFF, 32'hFFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_TEMP_SNS_PA_TEMP");
`endif
        check_eq("PHYS_MAX_HW_TEMP_SNS_PA_TEMP", {20'd0, tb_temp_sns_pa_temp_o}, 32'hFFF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_TEMP_SNS_PA_TEMP");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on CH0_PHASE_GAIN (min / mid / max)
        bus_write(10'h20, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH0_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_CH0_PHASE_GAIN");
`endif
        bus_read(10'h20, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH0_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_HW_CH0_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch0_phase_gain_phase_deg_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_RD_CH0_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH0_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MIN_HW_CH0_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch0_phase_gain_atten_db_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH0_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h20, 32'h3F708, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH0_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_CH0_PHASE_GAIN");
`endif
        bus_read(10'h20, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH0_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_HW_CH0_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch0_phase_gain_phase_deg_o}, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_RD_CH0_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH0_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MID_HW_CH0_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch0_phase_gain_atten_db_o}, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH0_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h20, 32'h7FE10, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH0_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_CH0_PHASE_GAIN");
`endif
        bus_read(10'h20, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH0_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_HW_CH0_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch0_phase_gain_phase_deg_o}, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH0_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_RD_CH0_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH0_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MAX_HW_CH0_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch0_phase_gain_atten_db_o}, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH0_PHASE_GAIN_ATTEN");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on CH1_PHASE_GAIN (min / mid / max)
        bus_write(10'h30, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH1_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_CH1_PHASE_GAIN");
`endif
        bus_read(10'h30, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH1_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_HW_CH1_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch1_phase_gain_phase_deg_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_RD_CH1_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH1_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MIN_HW_CH1_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch1_phase_gain_atten_db_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH1_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h30, 32'h3F708, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH1_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_CH1_PHASE_GAIN");
`endif
        bus_read(10'h30, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH1_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_HW_CH1_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch1_phase_gain_phase_deg_o}, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_RD_CH1_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH1_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MID_HW_CH1_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch1_phase_gain_atten_db_o}, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH1_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h30, 32'h7FE10, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH1_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_CH1_PHASE_GAIN");
`endif
        bus_read(10'h30, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH1_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_HW_CH1_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch1_phase_gain_phase_deg_o}, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH1_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_RD_CH1_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH1_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MAX_HW_CH1_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch1_phase_gain_atten_db_o}, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH1_PHASE_GAIN_ATTEN");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on CH2_PHASE_GAIN (min / mid / max)
        bus_write(10'h40, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH2_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_CH2_PHASE_GAIN");
`endif
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH2_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_HW_CH2_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch2_phase_gain_phase_deg_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_RD_CH2_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH2_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MIN_HW_CH2_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch2_phase_gain_atten_db_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH2_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h40, 32'h3F708, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH2_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_CH2_PHASE_GAIN");
`endif
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH2_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_HW_CH2_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch2_phase_gain_phase_deg_o}, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_RD_CH2_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH2_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MID_HW_CH2_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch2_phase_gain_atten_db_o}, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH2_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h40, 32'h7FE10, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH2_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_CH2_PHASE_GAIN");
`endif
        bus_read(10'h40, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH2_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_HW_CH2_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch2_phase_gain_phase_deg_o}, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH2_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_RD_CH2_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH2_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MAX_HW_CH2_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch2_phase_gain_atten_db_o}, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH2_PHASE_GAIN_ATTEN");
`endif
        // HDL Physical-Unit Calibrated Boundary Vectors on CH3_PHASE_GAIN (min / mid / max)
        bus_write(10'h50, 32'h0, {4{1'b1}}, err_flag);
        check_eq("PHYS_MIN_WR_CH3_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_WR_CH3_PHASE_GAIN");
`endif
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MIN_RD_CH3_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_HW_CH3_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch3_phase_gain_phase_deg_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MIN_RD_CH3_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_RD_CH3_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MIN_HW_CH3_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch3_phase_gain_atten_db_o}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MIN_HW_CH3_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h50, 32'h3F708, {4{1'b1}}, err_flag);
        check_eq("PHYS_MID_WR_CH3_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_WR_CH3_PHASE_GAIN");
`endif
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MID_RD_CH3_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_HW_CH3_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch3_phase_gain_phase_deg_o}, 32'h708);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MID_RD_CH3_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_RD_CH3_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MID_HW_CH3_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch3_phase_gain_atten_db_o}, 32'h3F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MID_HW_CH3_PHASE_GAIN_ATTEN");
`endif
        bus_write(10'h50, 32'h7FE10, {4{1'b1}}, err_flag);
        check_eq("PHYS_MAX_WR_CH3_PHASE_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_WR_CH3_PHASE_GAIN");
`endif
        bus_read(10'h50, rd_val, err_flag);
        check_eq("PHYS_MAX_RD_CH3_PHASE_GAIN_PHASE_DEG", (rd_val >> 0) & 32'hFFF, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_HW_CH3_PHASE_GAIN_PHASE_DEG", {20'd0, tb_ch3_phase_gain_phase_deg_o}, 32'hE10);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH3_PHASE_GAIN_PHASE");
`endif
        check_eq("PHYS_MAX_RD_CH3_PHASE_GAIN_ATTEN_DB", (rd_val >> 12) & 32'hFF, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_RD_CH3_PHASE_GAIN_ATTEN");
`endif
        check_eq("PHYS_MAX_HW_CH3_PHASE_GAIN_ATTEN_DB", {24'd0, tb_ch3_phase_gain_atten_db_o}, 32'h7F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PHYS_MAX_HW_CH3_PHASE_GAIN_ATTEN");
`endif
        // Verify RF_SCRUB_CTRL on-demand SCRUB_FORCE heals an upset when auto-scrub is disabled
        bus_write(10'h118, 32'h4, {4{1'b1}}, err_flag); // disable auto-scrub + clear SCRUB_CNT
        u_top.u_regblock.u_secded_ch0_phase_gain.data_q = u_top.u_regblock.u_secded_ch0_phase_gain.data_q ^ 32'h4;
        repeat (2) @(posedge clk);
        bus_write(10'h118, 32'h2, {4{1'b1}}, err_flag); // trigger SCRUB_FORCE!
        repeat (2) @(posedge clk);
        bus_read(10'h118, rd_val, err_flag);
        check_eq("SCRUB_FORCE_CNT", (rd_val >> 8) & 32'hFF, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_FORCE_CNT");
`endif
        bus_write(10'h118, 32'h1, {4{1'b1}}, err_flag); // re-enable auto-scrub
        axil_read_stalled(10'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_MAGIC");
`endif
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_OKAY");
`endif
        axil_write_stalled(10'hC, 32'hCAFE0055, axi_resp);
        check_eq("AXIL_WR_STALL_OK", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_OK");
`endif
        axil_read_stalled(10'hC, rd_val, axi_resp);
        check_eq("AXIL_WR_STALL_RD", rd_val, 32'hCAFE0055);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_RD");
`endif
        // Debug UART RFGP v1: PING + ERR_CRC + READ_REG + HEALTH
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h42); ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h42); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 17; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_PING_ST", {24'd0, ub[7]}, 32'h00);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_PING_ST");
`endif
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'hF7498B30);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_PING_HASH");
`endif
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h43); ucrc = tb_crc16(ucrc, 8'h07); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h43); uart_send_byte(8'h07); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 18; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_HEALTH_ST", {24'd0, ub[7]}, 32'h00);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_HEALTH_ST");
`endif
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h99); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(8'hFF); uart_send_byte(8'hEE); end
            begin for (ui = 0; ui < 10; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_BAD_CRC", {24'd0, ub[7]}, 32'h01);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_BAD_CRC");
`endif
        // Primary-port access checks
        repeat (2) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b0;
        rf_dsp_rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        rf_dsp_rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h0, rd_val, err_flag);
        check_eq("ACCESS_RF_TX_LOCK", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_TX_LOCK");
`endif
        bus_read(10'h4, rd_val, err_flag);
        check_eq("ACCESS_ARRAY_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_ARRAY_CTRL");
`endif
        bus_read(10'h8, rd_val, err_flag);
        check_eq("ACCESS_TR_POWER", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_TR_POWER");
`endif
        bus_read(10'hC, rd_val, err_flag);
        check_eq("ACCESS_DAC_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_DAC_CTRL");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("ACCESS_TEMP_SNS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_TEMP_SNS");
`endif
        bus_read(10'h20, rd_val, err_flag);
        check_eq("ACCESS_CH0_PHASE_GAIN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH0_PHASE_GAIN");
`endif
        bus_read(10'h24, rd_val, err_flag);
        check_eq("ACCESS_CH0_RSSI", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH0_RSSI");
`endif
        bus_read(10'h30, rd_val, err_flag);
        check_eq("ACCESS_CH1_PHASE_GAIN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH1_PHASE_GAIN");
`endif
        bus_read(10'h34, rd_val, err_flag);
        check_eq("ACCESS_CH1_RSSI", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH1_RSSI");
`endif
        bus_read(10'h40, rd_val, err_flag);
        check_eq("ACCESS_CH2_PHASE_GAIN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH2_PHASE_GAIN");
`endif
        bus_read(10'h44, rd_val, err_flag);
        check_eq("ACCESS_CH2_RSSI", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH2_RSSI");
`endif
        bus_read(10'h50, rd_val, err_flag);
        check_eq("ACCESS_CH3_PHASE_GAIN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH3_PHASE_GAIN");
`endif
        bus_read(10'h54, rd_val, err_flag);
        check_eq("ACCESS_CH3_RSSI", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH3_RSSI");
`endif
        bus_read(10'h100, rd_val, err_flag);
        check_eq("ACCESS_RF_MAGIC_ID", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_MAGIC_ID");
`endif
        bus_read(10'h104, rd_val, err_flag);
        check_eq("ACCESS_RF_SCHEMA_HASH", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCHEMA_HASH");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("ACCESS_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_HEALTH_FLAGS");
`endif
        bus_read(10'h10C, rd_val, err_flag);
        check_eq("ACCESS_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_FAULT_ADDR");
`endif
        bus_read(10'h110, rd_val, err_flag);
        check_eq("ACCESS_RF_ERR_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_ERR_COUNTERS");
`endif
        bus_read(10'h114, rd_val, err_flag);
        check_eq("ACCESS_RF_SEC_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SEC_COUNTERS");
`endif
        bus_read(10'h118, rd_val, err_flag);
        check_eq("ACCESS_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCRUB_CTRL");
`endif
        bus_write(10'h3FC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("UNMAPPED_WRITE_ERR", err_flag, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_WRITE_ERR");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("FAULT_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_STICKY", rd_val & 32'h80, 32'h80);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_STICKY");
`endif
        bus_read(10'h10C, rd_val, err_flag);
        check_eq("FAULT_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_FAULT_ADDR");
`endif
        check_eq("DECODE_ADDR", rd_val, 32'h3FC);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_ADDR");
`endif
        bus_write(10'h108, 32'h80, {4{1'b1}}, err_flag);
        check_eq("CLEAR_BUS_FAULT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEAR_BUS_FAULT");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("CLEARED_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEARED_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_CLEARED", rd_val & 32'h80, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_CLEARED");
`endif
        bus_write(10'h118, 32'h1, {4{1'b1}}, err_flag);
        check_eq("SCRUB_ENABLE", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLE");
`endif
        bus_read(10'h118, rd_val, err_flag);
        check_eq("ENABLED_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ENABLED_RF_SCRUB_CTRL");
`endif
        check_eq("SCRUB_ENABLED", rd_val & 32'd1, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLED");
`endif
        bus_write(10'hC, 32'h96960AA9, {4{1'b1}}, err_flag);
        check_eq("WR_OK_DAC_CTRL", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_DAC_CTRL");
`endif
        bus_write(10'h10, 32'hAB5, {4{1'b1}}, err_flag);
        check_eq("WR_OK_TEMP_SNS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_TEMP_SNS");
`endif
        bus_read(10'hC, rd_val, err_flag);
        check_eq("RD_OK_DAC_CTRL", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_DAC_CTRL");
`endif
        check_eq("WR_DATA_DAC_CTRL", rd_val & 32'hFFFF0FFF, 32'h96960AA9);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_DAC_CTRL");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("RD_OK_TEMP_SNS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_TEMP_SNS");
`endif
        check_eq("WR_DATA_TEMP_SNS", rd_val & 32'hFFF, 32'hAB5);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_TEMP_SNS");
`endif
        bus_write(10'hC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_DAC_CTRL", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_DAC_CTRL");
`endif
        bus_write(10'h10, 32'h800, {4{1'b1}}, err_flag);
        check_eq("WR_OK_TEMP_SNS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_TEMP_SNS");
`endif
        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
`ifdef WAVEFORGE_TAGS
        if (rf_wf_direct_0.active || rf_wf_direct_1.active) begin @(posedge clk); #1; end
        `WF_CHECKPOINT(1, 1, "Self-check complete");
`endif
        $finish;
    end
`ifdef WAVEFORGE_TAGS
    // Simultaneous results must remain distinct in a value change dump.
    if (1) begin : rf_check0
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check1
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check2
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check3
        `RF_WF_CHANNEL
    end
    time rf_checked_at;
    integer rf_slot = 0;
    task automatic rf_check(input [15:0] src, input integer ln, input verdict, input [255:0] caption);
        integer result;
        begin
            result = verdict === 1'b1 ? 1 : verdict === 1'b0 ? 0 : 2;
            if (rf_checked_at != $time) rf_slot = 0;
            rf_checked_at = $time;
            case (rf_slot)
                0: rf_check0.rf_publish(src, ln, 1, result, caption);
                1: rf_check1.rf_publish(src, ln, 1, result, caption);
                2: rf_check2.rf_publish(src, ln, 1, result, caption);
                3: rf_check3.rf_publish(src, ln, 1, result, caption);
                default: $fatal(1, "Too many simultaneous RegForge comparisons");
            endcase
            rf_slot = rf_slot + 1;
        end
    endtask
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`endif
`ifdef WAVEFORGE_TAGS
    // WaveForge intervals start on accepted requests and end on consumed responses.
    reg rf_wf_direct_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_direct_next <= 1'b0;
        else if (req_valid && req_ready) rf_wf_direct_next <= ~rf_wf_direct_next;
    end
    generate if (1) begin : rf_wf_direct_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_direct_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_axil_write
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!axil_aresetn) begin
                if (active) `WF_END(1, key, "AXI4-Lite write reset");
                active <= 0;
            end else if (!active && ((axil_awvalid && axil_awready) || (axil_wvalid && axil_wready))) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= (axil_awvalid && axil_awready) ? axil_awaddr : 'x;
                `WF_BEGIN(1, key + 32'd1, "AXI4-Lite write");
            end else if (active && (axil_awvalid && axil_awready)) begin
                accepted_address <= axil_awaddr;
            end else if (active && (axil_bvalid && axil_bready)) begin
                active <= 0;
                if (axil_bresp[1]) `WF_END(1, key, "AXI4-Lite write error");
                else `WF_END(1, key, "AXI4-Lite write complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_axil_read
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!axil_aresetn) begin
                if (active) `WF_END(1, key, "AXI4-Lite read reset");
                active <= 0;
            end else if (!active && (axil_arvalid && axil_arready)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= axil_araddr;
                `WF_BEGIN(1, key + 32'd1, "AXI4-Lite read");
            end else if (active && (axil_rvalid && axil_rready)) begin
                active <= 0;
                if (axil_rresp[1]) `WF_END(1, key, "AXI4-Lite read error");
                else `WF_END(1, key, "AXI4-Lite read complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_uart_frame
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [7:0] packet_sequence;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART frame reset");
                active <= 0;
            end else if (!active && (u_top.u_uart_bridge.rx_valid && u_top.u_uart_bridge.p_state == u_top.u_uart_bridge.P_CRC_LO)) begin
                active <= 1;
                key <= key + 32'd1;
                packet_sequence <= u_top.u_uart_bridge.pkt_seq;
                `WF_BEGIN(1, key + 32'd1, "UART frame");
            end else if (active && (u_top.u_uart_bridge.tx_start && u_top.u_uart_bridge.tx_idx == u_top.u_uart_bridge.tx_total)) begin
                active <= 0;
                if (u_top.u_uart_bridge.tx_buf[7] != 0) `WF_END(1, key, "UART frame error");
                else `WF_END(1, key, "UART frame complete");
            end
        end
    end endgenerate
    reg rf_wf_uart_bus_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_uart_bus_next <= 1'b0;
        else if (u_top.uart_req_valid && u_top.uart_req_ready) rf_wf_uart_bus_next <= ~rf_wf_uart_bus_next;
    end
    generate if (1) begin : rf_wf_uart_bus_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART bus reset");
                active <= 0;
            end else if (!active && ((u_top.uart_req_valid && u_top.uart_req_ready) && rf_wf_uart_bus_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= u_top.uart_req_addr;
                if (u_top.uart_req_write) `WF_BEGIN(1, key + 32'd1, "UART bus write");
                else `WF_BEGIN(1, key + 32'd1, "UART bus read");
            end else if (active && (u_top.uart_resp_valid)) begin
                active <= 0;
                if (u_top.uart_resp_err) `WF_END(1, key, "UART bus error");
                else `WF_END(1, key, "UART bus complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_uart_bus_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART bus reset");
                active <= 0;
            end else if (!active && ((u_top.uart_req_valid && u_top.uart_req_ready) && rf_wf_uart_bus_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= u_top.uart_req_addr;
                if (u_top.uart_req_write) `WF_BEGIN(1, key + 32'd1, "UART bus write");
                else `WF_BEGIN(1, key + 32'd1, "UART bus read");
            end else if (active && (u_top.uart_resp_valid)) begin
                active <= 0;
                if (u_top.uart_resp_err) `WF_END(1, key, "UART bus error");
                else `WF_END(1, key, "UART bus complete");
            end
        end
    end endgenerate
`endif
`ifdef WAVEFORGE_TAGS
    // Capture the accepted request before the requester can change it.
    // The core registers its response on that edge. Sample it after NBA
    // updates at the falling edge, including on consecutive transfers.
    generate if (1) begin : rf_word_cov
        `RF_WF_CHANNEL
        reg pending = 1'b0;
        reg writing;
        reg [9:0] address;
        reg [3:0] strobes;
        wire active = (rst_n === 1'b1);
        wire completed = active && pending && (u_top.u_regblock.resp_valid === 1'b1);
        always @(posedge clk) begin
            pending <= active && (u_top.u_regblock.req_valid === 1'b1) && (u_top.u_regblock.req_ready === 1'b1);
            writing <= u_top.u_regblock.req_write;
            address <= u_top.u_regblock.req_addr;
            strobes <= u_top.u_regblock.req_wstrb;
        end
        always @(negedge clk) begin
            if (completed) begin
                case ({writing, u_top.u_regblock.resp_err})
                    2'b01: `WF_COVER(1, 1, "READ_ERR");
                    2'b11: `WF_COVER(1, 2, "WRITE_ERR");
                    2'b00: case (1'b1)
                        (address == 10'h0): `WF_COVER(1, 100, "READ_OK RF_TX_LOCK");
                        (address == 10'h4): `WF_COVER(1, 102, "READ_OK ARRAY_CTRL");
                        (address == 10'h8): `WF_COVER(1, 104, "READ_OK TR_POWER");
                        (address == 10'hC): `WF_COVER(1, 106, "READ_OK DAC_CTRL");
                        (address == 10'h10): `WF_COVER(1, 108, "READ_OK TEMP_SNS");
                        (address == 10'h20): `WF_COVER(1, 110, "READ_OK CH0_PHASE_GAIN");
                        (address == 10'h24): `WF_COVER(1, 112, "READ_OK CH0_RSSI");
                        (address == 10'h30): `WF_COVER(1, 114, "READ_OK CH1_PHASE_GAIN");
                        (address == 10'h34): `WF_COVER(1, 116, "READ_OK CH1_RSSI");
                        (address == 10'h40): `WF_COVER(1, 118, "READ_OK CH2_PHASE_GAIN");
                        (address == 10'h44): `WF_COVER(1, 120, "READ_OK CH2_RSSI");
                        (address == 10'h50): `WF_COVER(1, 122, "READ_OK CH3_PHASE_GAIN");
                        (address == 10'h54): `WF_COVER(1, 124, "READ_OK CH3_RSSI");
                        (address >= 10'h80 && address <= 10'hBC && ((address - 10'h80) % 64'd4 == 0)): `WF_COVER(1, 126, "READ_OK BEAM_WEIGHT_LUT");
                        (address == 10'h100): `WF_COVER(1, 128, "READ_OK RF_MAGIC_ID");
                        (address == 10'h104): `WF_COVER(1, 130, "READ_OK RF_SCHEMA_HASH");
                        (address == 10'h108): `WF_COVER(1, 132, "READ_OK RF_HEALTH_FLAGS");
                        (address == 10'h10C): `WF_COVER(1, 134, "READ_OK RF_FAULT_ADDR");
                        (address == 10'h110): `WF_COVER(1, 136, "READ_OK RF_ERR_COUNTERS");
                        (address == 10'h114): `WF_COVER(1, 138, "READ_OK RF_SEC_COUNTERS");
                        (address == 10'h118): `WF_COVER(1, 140, "READ_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 10'h0): `WF_COVER(1, 101, "WRITE_OK RF_TX_LOCK");
                        (address == 10'h4): `WF_COVER(1, 103, "WRITE_OK ARRAY_CTRL");
                        (address == 10'h8): `WF_COVER(1, 105, "WRITE_OK TR_POWER");
                        (address == 10'hC): `WF_COVER(1, 107, "WRITE_OK DAC_CTRL");
                        (address == 10'h10): `WF_COVER(1, 109, "WRITE_OK TEMP_SNS");
                        (address == 10'h20): `WF_COVER(1, 111, "WRITE_OK CH0_PHASE_GAIN");
                        (address == 10'h30): `WF_COVER(1, 115, "WRITE_OK CH1_PHASE_GAIN");
                        (address == 10'h40): `WF_COVER(1, 119, "WRITE_OK CH2_PHASE_GAIN");
                        (address == 10'h50): `WF_COVER(1, 123, "WRITE_OK CH3_PHASE_GAIN");
                        (address >= 10'h80 && address <= 10'hBC && ((address - 10'h80) % 64'd4 == 0)): `WF_COVER(1, 127, "WRITE_OK BEAM_WEIGHT_LUT");
                        (address == 10'h108): `WF_COVER(1, 133, "WRITE_OK RF_HEALTH_FLAGS");
                        (address == 10'h118): `WF_COVER(1, 141, "WRITE_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    default: begin end
                endcase
            end
        end
    if (1) begin : lane_0
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[0] === 1'b1))
                `WF_COVER(1, 3, "WSTRB 0");
        end
    end
    if (1) begin : lane_1
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[1] === 1'b1))
                `WF_COVER(1, 4, "WSTRB 1");
        end
    end
    if (1) begin : lane_2
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[2] === 1'b1))
                `WF_COVER(1, 5, "WSTRB 2");
        end
    end
    if (1) begin : lane_3
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[3] === 1'b1))
                `WF_COVER(1, 6, "WSTRB 3");
        end
    end
    end endgenerate
`endif
// RF_WF_BIN 1 READ_ERR
// RF_WF_BIN 2 WRITE_ERR
// RF_WF_BIN 3 WSTRB 0
// RF_WF_BIN 4 WSTRB 1
// RF_WF_BIN 5 WSTRB 2
// RF_WF_BIN 6 WSTRB 3
// RF_WF_BIN 100 READ_OK RF_TX_LOCK
// RF_WF_SOURCE 100 11_cameo_script_phased_array.cameo:54
// RF_WF_BIN 101 WRITE_OK RF_TX_LOCK
// RF_WF_SOURCE 101 11_cameo_script_phased_array.cameo:54
// RF_WF_BIN 102 READ_OK ARRAY_CTRL
// RF_WF_SOURCE 102 11_cameo_script_phased_array.cameo:57
// RF_WF_BIN 103 WRITE_OK ARRAY_CTRL
// RF_WF_SOURCE 103 11_cameo_script_phased_array.cameo:57
// RF_WF_BIN 104 READ_OK TR_POWER
// RF_WF_SOURCE 104 11_cameo_script_phased_array.cameo:64
// RF_WF_BIN 105 WRITE_OK TR_POWER
// RF_WF_SOURCE 105 11_cameo_script_phased_array.cameo:64
// RF_WF_BIN 106 READ_OK DAC_CTRL
// RF_WF_SOURCE 106 11_cameo_script_phased_array.cameo:71
// RF_WF_BIN 107 WRITE_OK DAC_CTRL
// RF_WF_SOURCE 107 11_cameo_script_phased_array.cameo:71
// RF_WF_BIN 108 READ_OK TEMP_SNS
// RF_WF_SOURCE 108 11_cameo_script_phased_array.cameo:77
// RF_WF_BIN 109 WRITE_OK TEMP_SNS
// RF_WF_SOURCE 109 11_cameo_script_phased_array.cameo:77
// RF_WF_BIN 110 READ_OK CH0_PHASE_GAIN
// RF_WF_SOURCE 110 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 111 WRITE_OK CH0_PHASE_GAIN
// RF_WF_SOURCE 111 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 112 READ_OK CH0_RSSI
// RF_WF_SOURCE 112 11_cameo_script_phased_array.cameo:90
// RF_WF_BIN 114 READ_OK CH1_PHASE_GAIN
// RF_WF_SOURCE 114 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 115 WRITE_OK CH1_PHASE_GAIN
// RF_WF_SOURCE 115 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 116 READ_OK CH1_RSSI
// RF_WF_SOURCE 116 11_cameo_script_phased_array.cameo:90
// RF_WF_BIN 118 READ_OK CH2_PHASE_GAIN
// RF_WF_SOURCE 118 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 119 WRITE_OK CH2_PHASE_GAIN
// RF_WF_SOURCE 119 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 120 READ_OK CH2_RSSI
// RF_WF_SOURCE 120 11_cameo_script_phased_array.cameo:90
// RF_WF_BIN 122 READ_OK CH3_PHASE_GAIN
// RF_WF_SOURCE 122 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 123 WRITE_OK CH3_PHASE_GAIN
// RF_WF_SOURCE 123 11_cameo_script_phased_array.cameo:85
// RF_WF_BIN 124 READ_OK CH3_RSSI
// RF_WF_SOURCE 124 11_cameo_script_phased_array.cameo:90
// RF_WF_BIN 126 READ_OK BEAM_WEIGHT_LUT
// RF_WF_SOURCE 126 11_cameo_script_phased_array.cameo:100
// RF_WF_BIN 127 WRITE_OK BEAM_WEIGHT_LUT
// RF_WF_SOURCE 127 11_cameo_script_phased_array.cameo:100
// RF_WF_BIN 128 READ_OK RF_MAGIC_ID
// RF_WF_BIN 130 READ_OK RF_SCHEMA_HASH
// RF_WF_BIN 132 READ_OK RF_HEALTH_FLAGS
// RF_WF_BIN 133 WRITE_OK RF_HEALTH_FLAGS
// RF_WF_BIN 134 READ_OK RF_FAULT_ADDR
// RF_WF_BIN 136 READ_OK RF_ERR_COUNTERS
// RF_WF_BIN 138 READ_OK RF_SEC_COUNTERS
// RF_WF_BIN 140 READ_OK RF_SCRUB_CTRL
// RF_WF_BIN 141 WRITE_OK RF_SCRUB_CTRL
`ifdef WAVEFORGE_TAGS
    // Sample on acceptance, before nonblocking updates can scrub a transient fault.
    // Shared monitors stay active. Select another 24 detail channels at compile time.
    `ifdef RF_WF_STATE_PAGE
        localparam integer RF_WF_SELECTED_PAGE = `RF_WF_STATE_PAGE;
    `else
        localparam integer RF_WF_SELECTED_PAGE = 0;
    `endif
    generate
        if (1) begin : rf_wf_bus
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_top.u_regblock.resp_valid, (u_top.u_regblock.req_valid & u_top.u_regblock.req_ready)});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "bus reply and accept");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_response
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.resp_valid && u_top.u_regblock.resp_err)) begin
                    `WF_COVER(1, 32'd11, "bus error");
                    pending <= 1'b1;
                end else if (pending && (u_top.u_regblock.resp_valid && !u_top.u_regblock.resp_err)) begin
                    `WF_CHECKPOINT(1, 32'd11, "bus success after error");
                    pending <= 1'b0;
                end
            end
        end
        if (1) begin : rf_wf_uart_rx
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.rx_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART receiver");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_tx
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.tx_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART transmitter");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_parser
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.p_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "RFGP parser");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_owner
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.last_owner_uart);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART response owner");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        // Fault bits 6:0 = lock, parity, SBE, DBE, TMR, shadow update, shadow storage.
        if (1) begin : rf_wf_faults
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_top.u_regblock.any_lock_err, u_top.u_regblock.any_parity_err, u_top.u_regblock.any_sbe_err, u_top.u_regblock.any_dbe_err, u_top.u_regblock.any_tmr_err, u_top.u_regblock.any_shd_upd_err, u_top.u_regblock.any_shd_stg_err});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "fault flags");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_scrub
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.ecc_scrub_pulse_o);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "ECC or TMR scrub pulse");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_lock_rf_tx_lock
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.lk_rf_tx_lock_step);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "lock step");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_tmr_array_ctrl
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_array_ctrl_tmr_err)) begin
                    `WF_COVER(1, 32'd15, "TMR disagreement");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_array_ctrl_tmr_err)) begin
                    `WF_CHECKPOINT(1, 32'd15, "TMR agreement restored");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_ch0_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch0_phase_gain_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch0_phase_gain_sbe_err && !u_top.u_regblock.reg_ch0_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_ch0_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch0_phase_gain_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch0_phase_gain_sbe_err && !u_top.u_regblock.reg_ch0_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_ch1_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch1_phase_gain_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch1_phase_gain_sbe_err && !u_top.u_regblock.reg_ch1_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_ch1_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch1_phase_gain_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch1_phase_gain_sbe_err && !u_top.u_regblock.reg_ch1_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_ch2_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch2_phase_gain_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch2_phase_gain_sbe_err && !u_top.u_regblock.reg_ch2_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_ch2_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch2_phase_gain_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch2_phase_gain_sbe_err && !u_top.u_regblock.reg_ch2_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_ch3_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch3_phase_gain_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch3_phase_gain_sbe_err && !u_top.u_regblock.reg_ch3_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_ch3_phase_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_ch3_phase_gain_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_ch3_phase_gain_sbe_err && !u_top.u_regblock.reg_ch3_phase_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
    endgenerate
`endif
endmodule
`ifdef WAVEFORGE_TAGS
// Instantiate phased_array_dsp_wf_tlul trace (.*); beside the adapter using its pin names.
// Match the adapter's ID/source width parameter when overriding the default.
module phased_array_dsp_wf_tlul #(parameter integer SRC_W = 4) (
input wire clk_i, rst_ni, tl_a_valid, tl_a_ready, tl_d_valid, tl_d_ready, tl_d_error,
input wire [2:0] tl_a_opcode,
input wire [9:0] tl_a_address,
input wire [SRC_W-1:0] tl_a_source, tl_d_source
);
    generate if (1) begin : rf_wf_tlul
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        reg [SRC_W-1:0] transaction_id;
        always @(posedge clk_i) begin
            if (!rst_ni) begin
                if (active) `WF_END(1, key, "TL-UL reset");
                active <= 0;
            end else if (!active && (tl_a_valid && tl_a_ready)) begin
                active <= 1;
                key <= key + 32'd1;
                transaction_id <= tl_a_source;
                accepted_address <= tl_a_address;
                if (tl_a_opcode <= 3'd1) `WF_BEGIN(1, key + 32'd1, "TL-UL write");
                else `WF_BEGIN(1, key + 32'd1, "TL-UL read");
            end else if (active && (tl_d_valid && tl_d_ready) && (tl_d_source !== transaction_id)) begin
                `WF_ASSERT(1, tl_d_source == transaction_id, "TL-UL response ID");
            end else if (active && (tl_d_valid && tl_d_ready)) begin
                active <= 0;
                if (tl_d_error) `WF_END(1, key, "TL-UL error");
                else `WF_END(1, key, "TL-UL complete");
            end
        end
    end endgenerate
endmodule
`endif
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
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
