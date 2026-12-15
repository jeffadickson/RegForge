// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: spacecraft_ctrl_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module spacecraft_ctrl_tb;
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
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "spacecraft_ctrl_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, spacecraft_ctrl_tb);
    end
`endif
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;
    reg adc_clk = 1'b0;
    reg adc_rst_n = 1'b0;
    always #3.7 adc_clk = ~adc_clk;
    reg rf_clk = 1'b0;
    reg rf_rst_n = 1'b0;
    always #7.3 rf_clk = ~rf_clk;

    reg               req_valid = 1'b0;
    wire              req_ready;
    reg               req_write = 1'b0;
    reg  [11:0] req_addr  = 12'd0;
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
    wire tb_mbox_rf_packet_valid;
    reg  tb_mbox_rf_packet_ready = 1'b0;
    wire tb_mbox_rf_packet_tx_ready;
    wire tb_flight_ctrl_enable_o;
    wire [2:0] tb_flight_ctrl_mode_o;
    wire tb_flight_ctrl_wdt_kick_pulse;
    wire tb_flight_ctrl_safe_req_o;
    wire [7:0] tb_flight_ctrl_pwm_lim_o;
    wire [31:0] tb_nav_gain_kp_o;
    wire [31:0] tb_attitude_ref_q0_o;
    wire [15:0] tb_sensor_cfg_sample_div_o;
    wire tb_sensor_cfg_filter_en_o;
    wire [2:0] tb_sensor_cfg_gain_sel_o;
    wire [15:0] tb_pyro_arm_arm_code_o;
    wire tb_pyro_arm_arm_en_o;
    wire [3:0] tb_gpio_atomic_heaters_o;
    wire [3:0] tb_gpio_atomic_pwr_rails_o;
    wire [3:0] tb_gpio_atomic_leds_o;
    wire tb_adc_ctrl_cdc_valid;
    wire tb_adc_ctrl_start_o;
    wire [3:0] tb_adc_ctrl_ch_mask_o;
    wire [3:0] tb_adc_ctrl_avg_log2_o;
    reg  [15:0] tb_adc_sample_cnt_count_i = 16'd0;
    wire tb_rf_trigger_tx_start_pulse;
    wire tb_rf_trigger_cal_trig_pulse;
    reg  tb_irq_status_adc_done_set = 1'd0;
    reg  tb_irq_status_rf_locked_set = 1'd0;
    reg  tb_irq_status_wdt_expire_set = 1'd0;
    reg  tb_irq_status_over_temp_set = 1'd0;
    wire [15:0] tb_ch_0_threshold_low_lim_o;
    wire [15:0] tb_ch_0_threshold_high_lim_o;
    wire [15:0] tb_ch_1_threshold_low_lim_o;
    wire [15:0] tb_ch_1_threshold_high_lim_o;
    wire [15:0] tb_ch_2_threshold_low_lim_o;
    wire [15:0] tb_ch_2_threshold_high_lim_o;
    wire [15:0] tb_ch_3_threshold_low_lim_o;
    wire [15:0] tb_ch_3_threshold_high_lim_o;
    wire              tb_ext_telem_fifo_wr, tb_ext_telem_fifo_rd;
    wire [31:0] tb_ext_telem_fifo_wdata;
    wire [3:0] tb_ext_telem_fifo_wstrb;
    reg  [31:0] tb_ext_telem_fifo_mem = 32'h0;
    always @(posedge clk) if (tb_ext_telem_fifo_wr) tb_ext_telem_fifo_mem <= tb_ext_telem_fifo_wdata;
    wire tb_rf_cmd_mbox_mbox_valid;
    reg  tb_rf_cmd_mbox_mbox_ready = 1'b0;
    wire tb_rf_cmd_mbox_mbox_tx_ready;
    wire [7:0] tb_rf_cmd_mbox_opcode_o;
    wire [15:0] tb_rf_cmd_mbox_arg_o;
    wire [7:0] tb_rf_pkt_hdr_dst_id_o;
    wire [7:0] tb_rf_pkt_hdr_len_o;
    wire [31:0] tb_rf_pkt_data_word_o;
    wire [15:0] tb_rf_pkt_commit_launch_tag_o;

    spacecraft_ctrl_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (
        .clk(clk),
        .rst_n(rst_n),
        .host_req_valid(req_valid), .host_req_ready(req_ready), .host_req_write(req_write),
        .host_req_addr(req_addr), .host_req_wdata(req_wdata), .host_req_wstrb(req_wstrb),
        .host_resp_valid(resp_valid), .host_resp_rdata(resp_rdata), .host_resp_err(resp_err),
        .dbg_uart_rx(dbg_uart_rx), .dbg_uart_tx(dbg_uart_tx),
        .adc_clk(adc_clk), .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk), .rf_rst_n(rf_rst_n),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .mbox_rf_packet_valid_o(tb_mbox_rf_packet_valid),
        .mbox_rf_packet_ready_i(tb_mbox_rf_packet_ready),
        .mbox_rf_packet_tx_ready_o(tb_mbox_rf_packet_tx_ready),
        .flight_ctrl_enable_o(tb_flight_ctrl_enable_o),
        .flight_ctrl_mode_o(tb_flight_ctrl_mode_o),
        .flight_ctrl_wdt_kick_pulse_o(tb_flight_ctrl_wdt_kick_pulse),
        .flight_ctrl_safe_req_o(tb_flight_ctrl_safe_req_o),
        .flight_ctrl_pwm_lim_o(tb_flight_ctrl_pwm_lim_o),
        .nav_gain_kp_o(tb_nav_gain_kp_o),
        .attitude_ref_q0_o(tb_attitude_ref_q0_o),
        .sensor_cfg_sample_div_o(tb_sensor_cfg_sample_div_o),
        .sensor_cfg_filter_en_o(tb_sensor_cfg_filter_en_o),
        .sensor_cfg_gain_sel_o(tb_sensor_cfg_gain_sel_o),
        .pyro_arm_arm_code_o(tb_pyro_arm_arm_code_o),
        .pyro_arm_arm_en_o(tb_pyro_arm_arm_en_o),
        .gpio_atomic_heaters_o(tb_gpio_atomic_heaters_o),
        .gpio_atomic_pwr_rails_o(tb_gpio_atomic_pwr_rails_o),
        .gpio_atomic_leds_o(tb_gpio_atomic_leds_o),
        .adc_ctrl_cdc_valid_o(tb_adc_ctrl_cdc_valid),
        .adc_ctrl_start_o(tb_adc_ctrl_start_o),
        .adc_ctrl_ch_mask_o(tb_adc_ctrl_ch_mask_o),
        .adc_ctrl_avg_log2_o(tb_adc_ctrl_avg_log2_o),
        .adc_sample_cnt_count_i(tb_adc_sample_cnt_count_i),
        .rf_trigger_tx_start_pulse_o(tb_rf_trigger_tx_start_pulse),
        .rf_trigger_cal_trig_pulse_o(tb_rf_trigger_cal_trig_pulse),
        .irq_status_adc_done_set_i(tb_irq_status_adc_done_set),
        .irq_status_rf_locked_set_i(tb_irq_status_rf_locked_set),
        .irq_status_wdt_expire_set_i(tb_irq_status_wdt_expire_set),
        .irq_status_over_temp_set_i(tb_irq_status_over_temp_set),
        .ch_0_threshold_low_lim_o(tb_ch_0_threshold_low_lim_o),
        .ch_0_threshold_high_lim_o(tb_ch_0_threshold_high_lim_o),
        .ch_1_threshold_low_lim_o(tb_ch_1_threshold_low_lim_o),
        .ch_1_threshold_high_lim_o(tb_ch_1_threshold_high_lim_o),
        .ch_2_threshold_low_lim_o(tb_ch_2_threshold_low_lim_o),
        .ch_2_threshold_high_lim_o(tb_ch_2_threshold_high_lim_o),
        .ch_3_threshold_low_lim_o(tb_ch_3_threshold_low_lim_o),
        .ch_3_threshold_high_lim_o(tb_ch_3_threshold_high_lim_o),
        .ext_telem_fifo_wr_o(tb_ext_telem_fifo_wr),
        .ext_telem_fifo_rd_o(tb_ext_telem_fifo_rd),
        .ext_telem_fifo_wdata_o(tb_ext_telem_fifo_wdata),
        .ext_telem_fifo_wstrb_o(tb_ext_telem_fifo_wstrb),
        .ext_telem_fifo_rdata_i(tb_ext_telem_fifo_mem),
        .ext_telem_fifo_err_i(1'b0),
        .rf_cmd_mbox_mbox_valid_o(tb_rf_cmd_mbox_mbox_valid),
        .rf_cmd_mbox_mbox_ready_i(tb_rf_cmd_mbox_mbox_ready),
        .rf_cmd_mbox_mbox_tx_ready_o(tb_rf_cmd_mbox_mbox_tx_ready),
        .rf_cmd_mbox_opcode_o(tb_rf_cmd_mbox_opcode_o),
        .rf_cmd_mbox_arg_o(tb_rf_cmd_mbox_arg_o),
        .rf_pkt_hdr_dst_id_o(tb_rf_pkt_hdr_dst_id_o),
        .rf_pkt_hdr_len_o(tb_rf_pkt_hdr_len_o),
        .rf_pkt_data_word_o(tb_rf_pkt_data_word_o),
        .rf_pkt_commit_launch_tag_o(tb_rf_pkt_commit_launch_tag_o)
    );

    reg  [11:0] axil_awaddr = 12'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [11:0] axil_araddr = 12'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    spacecraft_ctrl_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .adc_clk(adc_clk), .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk), .rf_rst_n(rf_rst_n),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.mbox_rf_packet_ready_i(1'b1)
        ,.adc_sample_cnt_count_i(16'd0)
        ,.irq_status_adc_done_set_i(1'd0)
        ,.irq_status_rf_locked_set_i(1'd0)
        ,.irq_status_wdt_expire_set_i(1'd0)
        ,.irq_status_over_temp_set_i(1'd0)
        ,.ext_telem_fifo_rdata_i(32'd0), .ext_telem_fifo_err_i(1'b0)
        ,.rf_cmd_mbox_mbox_ready_i(1'b1)
    );

    reg apb_psel = 1'b0, apb_penable = 1'b0, apb_pwrite = 1'b0;
    reg [11:0] apb_paddr = 12'd0; reg [31:0] apb_pwdata = 32'd0; reg [3:0] apb_pstrb = {4{1'b1}};
    wire [31:0] apb_prdata; wire apb_pready, apb_pslverr;
    wire apb_presetn = rst_n;
    spacecraft_ctrl_apb4 u_apb4 (
        .pclk(clk), .presetn(apb_presetn), .psel(apb_psel), .penable(apb_penable), .pwrite(apb_pwrite),
        .paddr(apb_paddr), .pwdata(apb_pwdata), .pstrb(apb_pstrb), .prdata(apb_prdata), .pready(apb_pready), .pslverr(apb_pslverr),
        .adc_clk(adc_clk), .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk), .rf_rst_n(rf_rst_n),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.mbox_rf_packet_ready_i(1'b1)
        ,.adc_sample_cnt_count_i(16'd0)
        ,.irq_status_adc_done_set_i(1'd0)
        ,.irq_status_rf_locked_set_i(1'd0)
        ,.irq_status_wdt_expire_set_i(1'd0)
        ,.irq_status_over_temp_set_i(1'd0)
        ,.ext_telem_fifo_rdata_i(32'd0), .ext_telem_fifo_err_i(1'b0)
        ,.rf_cmd_mbox_mbox_ready_i(1'b1)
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
        input [11:0] addr; input [31:0] data; input [3:0] strb; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input [11:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    task axil_write_stalled;
        input [11:0] addr; input [31:0] data; output [1:0] bresp;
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
        input [11:0] addr; output [31:0] data; output [1:0] rresp;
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

    task apb_read;
        input [11:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); apb_psel = 1'b1; apb_penable = 1'b0; apb_pwrite = 1'b0; apb_paddr = addr;
            @(negedge clk); apb_penable = 1'b1;
            @(posedge clk); while (!apb_pready) @(posedge clk);
            #1; data = maybe_bswap(apb_prdata); err = apb_pslverr;
            @(negedge clk); apb_psel = 1'b0; apb_penable = 1'b0;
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
        $display("=== RegForge Self-Checking TB: spacecraft_ctrl (Schema 0xA8F048DA) ===");
        repeat (6) @(posedge clk);
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        adc_rst_n = 1'b1;
        rf_rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(12'h100, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_MAGIC_ID");
`endif
        bus_read(12'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'hA8F048DA);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_SCHEMA_HASH");
`endif
        bus_read(12'hFFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(12'h10, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_FLIGHT_CTRL", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCKED_BLOCK_FLIGHT_CTRL");
`endif
        bus_write(12'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_FLIGHT_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_BADKEY_FLIGHT_LOCK");
`endif
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h10, 32'h5503, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_tmr_flight_ctrl.q_a = ~u_top.u_regblock.u_tmr_flight_ctrl.q_a;
        bus_read(12'h10, rd_val, err_flag);
        check_eq("TMR_VOTED_FLIGHT_CTRL", rd_val, 32'h5503);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_VOTED_FLIGHT_CTRL");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_FLIGHT_CTRL", u_top.u_regblock.u_tmr_flight_ctrl.q_a, 32'h5503);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_SCRUBBED_FLIGHT_CTRL");
`endif
        bus_write(12'h14, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_NAV_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCKED_BLOCK_NAV_GAIN");
`endif
        bus_write(12'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_FLIGHT_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_BADKEY_FLIGHT_LOCK");
`endif
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h14, 32'h13572468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_nav_gain.data_q = u_top.u_regblock.u_secded_nav_gain.data_q ^ 32'h8;
        bus_read(12'h14, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_NAV_GAIN", rd_val, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_NAV_GAIN");
`endif
        check_eq("SECDED_SBE_OK_NAV_GAIN", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_NAV_GAIN");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_NAV_GAIN", u_top.u_regblock.u_secded_nav_gain.data_q, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_NAV_GAIN");
`endif
        u_top.u_regblock.u_secded_nav_gain.data_q = u_top.u_regblock.u_secded_nav_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(12'h14, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_NAV_GAIN", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_NAV_GAIN");
`endif
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h14, 32'h13572468, {4{1'b1}}, err_flag);
        bus_write(12'h18, 32'h13572468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_attitude_ref.data_q = u_top.u_regblock.u_secded_attitude_ref.data_q ^ 32'h8;
        bus_read(12'h18, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_ATTITUDE_REF", rd_val, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_ATTITUDE_REF");
`endif
        check_eq("SECDED_SBE_OK_ATTITUDE_REF", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_ATTITUDE_REF");
`endif
        repeat (10) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_ATTITUDE_REF", u_top.u_regblock.u_secded_attitude_ref.data_q, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_ATTITUDE_REF");
`endif
        u_top.u_regblock.u_secded_attitude_ref.data_q = u_top.u_regblock.u_secded_attitude_ref.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(12'h18, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_ATTITUDE_REF", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_ATTITUDE_REF");
`endif
        bus_write(12'h18, 32'h13572468, {4{1'b1}}, err_flag);
        bus_write(12'h1C, 32'h51234, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_parity_sensor_cfg.q_r = u_top.u_regblock.u_parity_sensor_cfg.q_r ^ 32'h1;
        @(posedge clk); #1;
        check_eq("PARITY_FAULT_IRQ_SENSOR_CFG", {31'd0, irq_fault}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PARITY_FAULT_IRQ_SENSOR_CFG");
`endif
        bus_read(12'h1C, rd_val, err_flag);
        check_eq("PARITY_RD_ERR_SENSOR_CFG", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PARITY_RD_ERR_SENSOR_CFG");
`endif
        bus_write(12'h1C, 32'h51234, {4{1'b1}}, err_flag);
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag);
        bus_write(12'h20, 32'h11234, {4{1'b1}}, err_flag);
        repeat (2) @(posedge clk);
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag);
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag);
        bus_read(12'h20, rd_val, err_flag);
        check_eq("SHADOW_COMMIT_PYRO_ARM", rd_val, 32'h1A55A);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SHADOW_COMMIT_PYRO_ARM");
`endif
        bus_write(12'h24, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(12'h24, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_ATOMIC", rd_val & 32'h1, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_SET_GPIO_ATOMIC");
`endif
        bus_write(12'h24, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(12'h24, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_ATOMIC", rd_val & 32'h1, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_CLR_GPIO_ATOMIC");
`endif
        bus_write(12'h30, 32'h3A1, {4{1'b1}}, err_flag);
        repeat (20) @(posedge clk);
        check_eq("CDC_MCP_ADC_CTRL", {31'd0, tb_adc_ctrl_start_o}, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_MCP_ADC_CTRL");
`endif
        tb_adc_sample_cnt_count_i = 16'h1234;
        repeat (25) @(posedge clk);
        bus_read(12'h34, rd_val, err_flag);
        check_eq("CDC_GRAY_ADC_SAMPLE_CNT", (rd_val >> 0) & 32'hFFFF, 32'h1234);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_GRAY_ADC_SAMPLE_CNT");
`endif
        // IRQ aggregation + W1C clear test on IRQ_STATUS
        tb_irq_status_adc_done_set = 1'd1; @(posedge clk); @(negedge clk); tb_irq_status_adc_done_set = 1'd0; #1;
        check_eq("IRQ_ASSERT_IRQ_STATUS", {31'd0, irq_out}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "IRQ_ASSERT_IRQ_STATUS");
`endif
        bus_write(12'h3C, 32'h1, {4{1'b1}}, err_flag);
        @(posedge clk); #1;
        check_eq("IRQ_CLEARED_IRQ_STATUS", {31'd0, irq_out}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "IRQ_CLEARED_IRQ_STATUS");
`endif
        // External Register Window loopback test: TELEM_FIFO
        bus_write(12'h50, 32'h55AA1234, {4{1'b1}}, err_flag);
        bus_read(12'h50, rd_val, err_flag);
        check_eq("EXT_WIN_TELEM_FIFO", rd_val, 32'h55AA1234);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "EXT_WIN_TELEM_FIFO");
`endif
        // Backpressured CDC Bus Mailbox test on RF_CMD_MBOX (bus_clk -> rf_clk)
        tb_rf_cmd_mbox_mbox_ready = 1'b0;
        bus_write(12'h54, 32'hA51234, {4{1'b1}}, err_flag);
        check_eq("MBOX_TX_OK_RF_CMD_MBOX", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_TX_OK_RF_CMD_MBOX");
`endif
        repeat (16) @(posedge clk);
        check_eq("MBOX_DST_VALID_RF_CMD_MBOX", {31'd0, tb_rf_cmd_mbox_mbox_valid}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_DST_VALID_RF_CMD_MBOX");
`endif
        check_eq("MBOX_DST_DATA_RF_CMD_MBOX", {24'd0, tb_rf_cmd_mbox_opcode_o}, 32'h34);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_DST_DATA_RF_CMD_MBOX");
`endif
        // Second write while dst_ready==0 MUST backpressure with bus error!
        bus_write(12'h54, 32'hA51234, {4{1'b1}}, err_flag);
        check_eq("MBOX_BACKPRESSURE_RF_CMD_MBOX", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_BACKPRESSURE_RF_CMD_MBOX");
`endif
        // Assert dst_ready to complete handoff & release src_ready
        tb_rf_cmd_mbox_mbox_ready = 1'b1; repeat (20) @(posedge clk); tb_rf_cmd_mbox_mbox_ready = 1'b0;
        check_eq("MBOX_TX_READY_AGAIN_RF_CMD_MBOX", {31'd0, tb_rf_cmd_mbox_mbox_tx_ready}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_TX_READY_AGAIN_RF_CMD_MBOX");
`endif
        // Multi-Register Atomic CDC Mailbox test (RF_PACKET: 3 registers)
        tb_mbox_rf_packet_ready = 1'b0;
        bus_write(12'h60, 32'h2293, {4{1'b1}}, err_flag);
        check_eq("MBOX_GRP_STAGE_RF_PKT_HDR", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_STAGE_RF_PKT_HDR");
`endif
        bus_write(12'h64, 32'h112297, {4{1'b1}}, err_flag);
        check_eq("MBOX_GRP_STAGE_RF_PKT_DATA", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_STAGE_RF_PKT_DATA");
`endif
        repeat (8) @(posedge clk);
        check_eq("MBOX_GRP_NOT_YET_VALID_RF_PACKET", {31'd0, tb_mbox_rf_packet_valid}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_NOT_YET_VALID_RF_PACKET");
`endif
        bus_write(12'h68, 32'h5501, {4{1'b1}}, err_flag);
        check_eq("MBOX_GRP_COMMIT_RF_PACKET", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_COMMIT_RF_PACKET");
`endif
        repeat (16) @(posedge clk);
        check_eq("MBOX_GRP_VALID_RF_PACKET", {31'd0, tb_mbox_rf_packet_valid}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_VALID_RF_PACKET");
`endif
        check_eq("MBOX_GRP_DATA_RF_PKT_HDR", {24'd0, tb_rf_pkt_hdr_dst_id_o}, 32'h93);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_DATA_RF_PKT_HDR");
`endif
        check_eq("MBOX_GRP_DATA_RF_PKT_DATA", tb_rf_pkt_data_word_o, 32'h112297);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_DATA_RF_PKT_DATA");
`endif
        check_eq("MBOX_GRP_DATA_RF_PKT_COMMIT", {16'd0, tb_rf_pkt_commit_launch_tag_o}, 32'h5501);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_DATA_RF_PKT_COMMIT");
`endif
        bus_write(12'h60, 32'h1, {4{1'b1}}, err_flag);
        check_eq("MBOX_GRP_BP_RF_PACKET", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_BP_RF_PACKET");
`endif
        tb_mbox_rf_packet_ready = 1'b1; repeat (20) @(posedge clk); tb_mbox_rf_packet_ready = 1'b0;
        check_eq("MBOX_GRP_RELEASED_RF_PACKET", {31'd0, tb_mbox_rf_packet_tx_ready}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MBOX_GRP_RELEASED_RF_PACKET");
`endif
        // Verify RF_SCRUB_CTRL on-demand SCRUB_FORCE heals an upset when auto-scrub is disabled
        bus_write(12'h118, 32'h4, {4{1'b1}}, err_flag); // disable auto-scrub + clear SCRUB_CNT
        u_top.u_regblock.u_secded_nav_gain.data_q = u_top.u_regblock.u_secded_nav_gain.data_q ^ 32'h4;
        repeat (2) @(posedge clk);
        bus_write(12'h118, 32'h2, {4{1'b1}}, err_flag); // trigger SCRUB_FORCE!
        repeat (2) @(posedge clk);
        bus_read(12'h118, rd_val, err_flag);
        check_eq("SCRUB_FORCE_CNT", (rd_val >> 8) & 32'hFF, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_FORCE_CNT");
`endif
        bus_write(12'h118, 32'h1, {4{1'b1}}, err_flag); // re-enable auto-scrub
        bus_write(12'h4, 32'd0, {4{1'b1}}, err_flag);
        bus_write(12'h1C, 32'h11223344, {4{1'b1}}, err_flag);
        check_eq("LOCK_RST_BLK_SENSOR_CFG", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_RST_BLK_SENSOR_CFG");
`endif
        axil_read_stalled(12'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_MAGIC");
`endif
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_OKAY");
`endif
        axil_write_stalled(12'h40, 32'hCAFE0055, axi_resp);
        check_eq("AXIL_WR_STALL_OK", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_OK");
`endif
        axil_read_stalled(12'h40, rd_val, axi_resp);
        check_eq("AXIL_WR_STALL_RD", rd_val, 32'hCAFE0055);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_RD");
`endif
        apb_read(12'h100, rd_val, err_flag);
        check_eq("APB4_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "APB4_MAGIC");
`endif
        check_eq("APB4_OKAY", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "APB4_OKAY");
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
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'hA8F048DA);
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
        adc_rst_n = 1'b0;
        rf_rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        adc_rst_n = 1'b1;
        rf_rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(12'h0, rd_val, err_flag);
        check_eq("ACCESS_FLIGHT_LOCK", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_FLIGHT_LOCK");
`endif
        bus_read(12'h4, rd_val, err_flag);
        check_eq("ACCESS_BOOT_CFG_LOCK", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_BOOT_CFG_LOCK");
`endif
        bus_read(12'h10, rd_val, err_flag);
        check_eq("ACCESS_FLIGHT_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_FLIGHT_CTRL");
`endif
        bus_read(12'h14, rd_val, err_flag);
        check_eq("ACCESS_NAV_GAIN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_NAV_GAIN");
`endif
        bus_read(12'h18, rd_val, err_flag);
        check_eq("ACCESS_ATTITUDE_REF", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_ATTITUDE_REF");
`endif
        bus_read(12'h1C, rd_val, err_flag);
        check_eq("ACCESS_SENSOR_CFG", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_SENSOR_CFG");
`endif
        bus_read(12'h20, rd_val, err_flag);
        check_eq("ACCESS_PYRO_ARM", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_PYRO_ARM");
`endif
        bus_read(12'h24, rd_val, err_flag);
        check_eq("ACCESS_GPIO_ATOMIC", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_GPIO_ATOMIC");
`endif
        bus_read(12'h30, rd_val, err_flag);
        check_eq("ACCESS_ADC_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_ADC_CTRL");
`endif
        bus_read(12'h34, rd_val, err_flag);
        check_eq("ACCESS_ADC_SAMPLE_CNT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_ADC_SAMPLE_CNT");
`endif
        bus_read(12'h3C, rd_val, err_flag);
        check_eq("ACCESS_IRQ_STATUS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_IRQ_STATUS");
`endif
        bus_read(12'h40, rd_val, err_flag);
        check_eq("ACCESS_CH_0_THRESHOLD", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH_0_THRESHOLD");
`endif
        bus_read(12'h44, rd_val, err_flag);
        check_eq("ACCESS_CH_1_THRESHOLD", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH_1_THRESHOLD");
`endif
        bus_read(12'h48, rd_val, err_flag);
        check_eq("ACCESS_CH_2_THRESHOLD", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH_2_THRESHOLD");
`endif
        bus_read(12'h4C, rd_val, err_flag);
        check_eq("ACCESS_CH_3_THRESHOLD", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CH_3_THRESHOLD");
`endif
        bus_read(12'h54, rd_val, err_flag);
        check_eq("ACCESS_RF_CMD_MBOX", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_CMD_MBOX");
`endif
        bus_read(12'h60, rd_val, err_flag);
        check_eq("ACCESS_RF_PKT_HDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_PKT_HDR");
`endif
        bus_read(12'h64, rd_val, err_flag);
        check_eq("ACCESS_RF_PKT_DATA", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_PKT_DATA");
`endif
        bus_read(12'h68, rd_val, err_flag);
        check_eq("ACCESS_RF_PKT_COMMIT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_PKT_COMMIT");
`endif
        bus_read(12'h100, rd_val, err_flag);
        check_eq("ACCESS_RF_MAGIC_ID", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_MAGIC_ID");
`endif
        bus_read(12'h104, rd_val, err_flag);
        check_eq("ACCESS_RF_SCHEMA_HASH", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCHEMA_HASH");
`endif
        bus_read(12'h108, rd_val, err_flag);
        check_eq("ACCESS_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_HEALTH_FLAGS");
`endif
        bus_read(12'h10C, rd_val, err_flag);
        check_eq("ACCESS_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_FAULT_ADDR");
`endif
        bus_read(12'h110, rd_val, err_flag);
        check_eq("ACCESS_RF_ERR_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_ERR_COUNTERS");
`endif
        bus_read(12'h114, rd_val, err_flag);
        check_eq("ACCESS_RF_SEC_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SEC_COUNTERS");
`endif
        bus_read(12'h118, rd_val, err_flag);
        check_eq("ACCESS_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCRUB_CTRL");
`endif
        bus_write(12'hFFC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("UNMAPPED_WRITE_ERR", err_flag, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_WRITE_ERR");
`endif
        bus_read(12'h108, rd_val, err_flag);
        check_eq("FAULT_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_STICKY", rd_val & 32'h80, 32'h80);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_STICKY");
`endif
        bus_read(12'h10C, rd_val, err_flag);
        check_eq("FAULT_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_FAULT_ADDR");
`endif
        check_eq("DECODE_ADDR", rd_val, 32'hFFC);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_ADDR");
`endif
        bus_write(12'h108, 32'h80, {4{1'b1}}, err_flag);
        check_eq("CLEAR_BUS_FAULT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEAR_BUS_FAULT");
`endif
        bus_read(12'h108, rd_val, err_flag);
        check_eq("CLEARED_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEARED_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_CLEARED", rd_val & 32'h80, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_CLEARED");
`endif
        bus_write(12'h118, 32'h1, {4{1'b1}}, err_flag);
        check_eq("SCRUB_ENABLE", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLE");
`endif
        bus_read(12'h118, rd_val, err_flag);
        check_eq("ENABLED_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ENABLED_RF_SCRUB_CTRL");
`endif
        check_eq("SCRUB_ENABLED", rd_val & 32'd1, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLED");
`endif
        bus_write(12'h38, 32'h1, {4{1'b1}}, err_flag);
        check_eq("WR_OK_RF_TRIGGER", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_RF_TRIGGER");
`endif
        begin
            integer pulse_count;
            pulse_count = 0;
            repeat (6) begin
                @(posedge rf_clk); #1;
                if ({tb_rf_trigger_cal_trig_pulse, tb_rf_trigger_tx_start_pulse} !== 32'h0) begin
        check_eq("CDC_PULSE_RF_TRIGGER", {tb_rf_trigger_cal_trig_pulse, tb_rf_trigger_tx_start_pulse}, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_PULSE_RF_TRIGGER");
`endif
                    pulse_count = pulse_count + 1;
                end
            end
        check_eq("CDC_COUNT_RF_TRIGGER", pulse_count, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_COUNT_RF_TRIGGER");
`endif
        end
        repeat (3) @(posedge clk);
        bus_write(12'h38, 32'h2, {4{1'b1}}, err_flag);
        check_eq("WR_OK_RF_TRIGGER", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_RF_TRIGGER");
`endif
        begin
            integer pulse_count;
            pulse_count = 0;
            repeat (6) begin
                @(posedge rf_clk); #1;
                if ({tb_rf_trigger_cal_trig_pulse, tb_rf_trigger_tx_start_pulse} !== 32'h0) begin
        check_eq("CDC_PULSE_RF_TRIGGER", {tb_rf_trigger_cal_trig_pulse, tb_rf_trigger_tx_start_pulse}, 32'h2);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_PULSE_RF_TRIGGER");
`endif
                    pulse_count = pulse_count + 1;
                end
            end
        check_eq("CDC_COUNT_RF_TRIGGER", pulse_count, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_COUNT_RF_TRIGGER");
`endif
        end
        repeat (3) @(posedge clk);
        @(negedge clk);
        tb_irq_status_adc_done_set = '1;
        tb_irq_status_rf_locked_set = '1;
        tb_irq_status_wdt_expire_set = '1;
        tb_irq_status_over_temp_set = '1;
        @(negedge clk);
        tb_irq_status_adc_done_set = '0;
        tb_irq_status_rf_locked_set = '0;
        tb_irq_status_wdt_expire_set = '0;
        tb_irq_status_over_temp_set = '0;
        bus_read(12'h3C, rd_val, err_flag);
        check_eq("RD_OK_IRQ_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_IRQ_STATUS");
`endif
        check_eq("W1C_BEFORE_IRQ_STATUS", rd_val & 32'hF, 32'hF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_BEFORE_IRQ_STATUS");
`endif
        bus_write(12'h3C, 32'hF, {4{1'b1}}, err_flag);
        check_eq("WR_OK_IRQ_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_IRQ_STATUS");
`endif
        bus_read(12'h3C, rd_val, err_flag);
        check_eq("RD_OK_IRQ_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_IRQ_STATUS");
`endif
        check_eq("W1C_AFTER_IRQ_STATUS", rd_val & 32'hF, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_AFTER_IRQ_STATUS");
`endif
        bus_write(12'h40, 32'h96965AE5, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_0_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_0_THRESHOLD");
`endif
        bus_write(12'h44, 32'h96965AE1, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_1_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_1_THRESHOLD");
`endif
        bus_write(12'h48, 32'h96965AED, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_2_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_2_THRESHOLD");
`endif
        bus_write(12'h4C, 32'h96965AE9, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_3_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_3_THRESHOLD");
`endif
        bus_read(12'h40, rd_val, err_flag);
        check_eq("RD_OK_CH_0_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_CH_0_THRESHOLD");
`endif
        check_eq("WR_DATA_CH_0_THRESHOLD", rd_val & 32'hFFFFFFFF, 32'h96965AE5);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_CH_0_THRESHOLD");
`endif
        bus_read(12'h44, rd_val, err_flag);
        check_eq("RD_OK_CH_1_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_CH_1_THRESHOLD");
`endif
        check_eq("WR_DATA_CH_1_THRESHOLD", rd_val & 32'hFFFFFFFF, 32'h96965AE1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_CH_1_THRESHOLD");
`endif
        bus_read(12'h48, rd_val, err_flag);
        check_eq("RD_OK_CH_2_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_CH_2_THRESHOLD");
`endif
        check_eq("WR_DATA_CH_2_THRESHOLD", rd_val & 32'hFFFFFFFF, 32'h96965AED);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_CH_2_THRESHOLD");
`endif
        bus_read(12'h4C, rd_val, err_flag);
        check_eq("RD_OK_CH_3_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_CH_3_THRESHOLD");
`endif
        check_eq("WR_DATA_CH_3_THRESHOLD", rd_val & 32'hFFFFFFFF, 32'h96965AE9);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_CH_3_THRESHOLD");
`endif
        bus_write(12'h40, 32'hFE000100, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_0_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_0_THRESHOLD");
`endif
        bus_write(12'h44, 32'hFE000100, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_1_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_1_THRESHOLD");
`endif
        bus_write(12'h48, 32'hFE000100, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_2_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_2_THRESHOLD");
`endif
        bus_write(12'h4C, 32'hFE000100, {4{1'b1}}, err_flag);
        check_eq("WR_OK_CH_3_THRESHOLD", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_CH_3_THRESHOLD");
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
        reg [11:0] accepted_address;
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
        reg [11:0] accepted_address;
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
        reg [11:0] accepted_address;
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
        reg [11:0] accepted_address;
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
    generate if (1) begin : rf_wf_apb
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [11:0] accepted_address;
        always @(posedge clk) begin
            if (!apb_presetn) begin
                if (active) `WF_END(1, key, "APB4 reset");
                active <= 0;
            end else if (!active && (apb_psel && !apb_penable)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= apb_paddr;
                if (apb_pwrite) `WF_BEGIN(1, key + 32'd1, "APB4 write");
                else `WF_BEGIN(1, key + 32'd1, "APB4 read");
            end else if (active && (apb_psel && apb_penable && apb_pready)) begin
                active <= 0;
                if (apb_pslverr) `WF_END(1, key, "APB4 error");
                else `WF_END(1, key, "APB4 complete");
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
        reg [11:0] accepted_address;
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
        reg [11:0] accepted_address;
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
        reg [11:0] address;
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
                        (address == 12'h0): `WF_COVER(1, 100, "READ_OK FLIGHT_LOCK");
                        (address == 12'h4): `WF_COVER(1, 102, "READ_OK BOOT_CFG_LOCK");
                        (address == 12'h10): `WF_COVER(1, 104, "READ_OK FLIGHT_CTRL");
                        (address == 12'h14): `WF_COVER(1, 106, "READ_OK NAV_GAIN");
                        (address == 12'h18): `WF_COVER(1, 108, "READ_OK ATTITUDE_REF");
                        (address == 12'h1C): `WF_COVER(1, 110, "READ_OK SENSOR_CFG");
                        (address == 12'h20): `WF_COVER(1, 112, "READ_OK PYRO_ARM");
                        (address == 12'h24): `WF_COVER(1, 114, "READ_OK GPIO_ATOMIC");
                        (address == 12'h30): `WF_COVER(1, 116, "READ_OK ADC_CTRL");
                        (address == 12'h34): `WF_COVER(1, 118, "READ_OK ADC_SAMPLE_CNT");
                        (address == 12'h3C): `WF_COVER(1, 122, "READ_OK IRQ_STATUS");
                        (address == 12'h40): `WF_COVER(1, 124, "READ_OK CH_0_THRESHOLD");
                        (address == 12'h44): `WF_COVER(1, 126, "READ_OK CH_1_THRESHOLD");
                        (address == 12'h48): `WF_COVER(1, 128, "READ_OK CH_2_THRESHOLD");
                        (address == 12'h4C): `WF_COVER(1, 130, "READ_OK CH_3_THRESHOLD");
                        (address == 12'h50): `WF_COVER(1, 132, "READ_OK TELEM_FIFO");
                        (address == 12'h54): `WF_COVER(1, 134, "READ_OK RF_CMD_MBOX");
                        (address == 12'h60): `WF_COVER(1, 136, "READ_OK RF_PKT_HDR");
                        (address == 12'h64): `WF_COVER(1, 138, "READ_OK RF_PKT_DATA");
                        (address == 12'h68): `WF_COVER(1, 140, "READ_OK RF_PKT_COMMIT");
                        (address == 12'h100): `WF_COVER(1, 142, "READ_OK RF_MAGIC_ID");
                        (address == 12'h104): `WF_COVER(1, 144, "READ_OK RF_SCHEMA_HASH");
                        (address == 12'h108): `WF_COVER(1, 146, "READ_OK RF_HEALTH_FLAGS");
                        (address == 12'h10C): `WF_COVER(1, 148, "READ_OK RF_FAULT_ADDR");
                        (address == 12'h110): `WF_COVER(1, 150, "READ_OK RF_ERR_COUNTERS");
                        (address == 12'h114): `WF_COVER(1, 152, "READ_OK RF_SEC_COUNTERS");
                        (address == 12'h118): `WF_COVER(1, 154, "READ_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 12'h0): `WF_COVER(1, 101, "WRITE_OK FLIGHT_LOCK");
                        (address == 12'h4): `WF_COVER(1, 103, "WRITE_OK BOOT_CFG_LOCK");
                        (address == 12'h10): `WF_COVER(1, 105, "WRITE_OK FLIGHT_CTRL");
                        (address == 12'h14): `WF_COVER(1, 107, "WRITE_OK NAV_GAIN");
                        (address == 12'h18): `WF_COVER(1, 109, "WRITE_OK ATTITUDE_REF");
                        (address == 12'h1C): `WF_COVER(1, 111, "WRITE_OK SENSOR_CFG");
                        (address == 12'h20): `WF_COVER(1, 113, "WRITE_OK PYRO_ARM");
                        (address == 12'h24): `WF_COVER(1, 115, "WRITE_OK GPIO_ATOMIC");
                        (address == 12'h30): `WF_COVER(1, 117, "WRITE_OK ADC_CTRL");
                        (address == 12'h38): `WF_COVER(1, 121, "WRITE_OK RF_TRIGGER");
                        (address == 12'h3C): `WF_COVER(1, 123, "WRITE_OK IRQ_STATUS");
                        (address == 12'h40): `WF_COVER(1, 125, "WRITE_OK CH_0_THRESHOLD");
                        (address == 12'h44): `WF_COVER(1, 127, "WRITE_OK CH_1_THRESHOLD");
                        (address == 12'h48): `WF_COVER(1, 129, "WRITE_OK CH_2_THRESHOLD");
                        (address == 12'h4C): `WF_COVER(1, 131, "WRITE_OK CH_3_THRESHOLD");
                        (address == 12'h50): `WF_COVER(1, 133, "WRITE_OK TELEM_FIFO");
                        (address == 12'h54): `WF_COVER(1, 135, "WRITE_OK RF_CMD_MBOX");
                        (address == 12'h60): `WF_COVER(1, 137, "WRITE_OK RF_PKT_HDR");
                        (address == 12'h64): `WF_COVER(1, 139, "WRITE_OK RF_PKT_DATA");
                        (address == 12'h68): `WF_COVER(1, 141, "WRITE_OK RF_PKT_COMMIT");
                        (address == 12'h108): `WF_COVER(1, 147, "WRITE_OK RF_HEALTH_FLAGS");
                        (address == 12'h118): `WF_COVER(1, 155, "WRITE_OK RF_SCRUB_CTRL");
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
// RF_WF_BIN 100 READ_OK FLIGHT_LOCK
// RF_WF_SOURCE 100 01_spacecraft_telemetry.rfg:51
// RF_WF_BIN 101 WRITE_OK FLIGHT_LOCK
// RF_WF_SOURCE 101 01_spacecraft_telemetry.rfg:51
// RF_WF_BIN 102 READ_OK BOOT_CFG_LOCK
// RF_WF_SOURCE 102 01_spacecraft_telemetry.rfg:60
// RF_WF_BIN 103 WRITE_OK BOOT_CFG_LOCK
// RF_WF_SOURCE 103 01_spacecraft_telemetry.rfg:60
// RF_WF_BIN 104 READ_OK FLIGHT_CTRL
// RF_WF_SOURCE 104 01_spacecraft_telemetry.rfg:68
// RF_WF_BIN 105 WRITE_OK FLIGHT_CTRL
// RF_WF_SOURCE 105 01_spacecraft_telemetry.rfg:68
// RF_WF_BIN 106 READ_OK NAV_GAIN
// RF_WF_SOURCE 106 01_spacecraft_telemetry.rfg:83
// RF_WF_BIN 107 WRITE_OK NAV_GAIN
// RF_WF_SOURCE 107 01_spacecraft_telemetry.rfg:83
// RF_WF_BIN 108 READ_OK ATTITUDE_REF
// RF_WF_SOURCE 108 01_spacecraft_telemetry.rfg:90
// RF_WF_BIN 109 WRITE_OK ATTITUDE_REF
// RF_WF_SOURCE 109 01_spacecraft_telemetry.rfg:90
// RF_WF_BIN 110 READ_OK SENSOR_CFG
// RF_WF_SOURCE 110 01_spacecraft_telemetry.rfg:97
// RF_WF_BIN 111 WRITE_OK SENSOR_CFG
// RF_WF_SOURCE 111 01_spacecraft_telemetry.rfg:97
// RF_WF_BIN 112 READ_OK PYRO_ARM
// RF_WF_SOURCE 112 01_spacecraft_telemetry.rfg:108
// RF_WF_BIN 113 WRITE_OK PYRO_ARM
// RF_WF_SOURCE 113 01_spacecraft_telemetry.rfg:108
// RF_WF_BIN 114 READ_OK GPIO_ATOMIC
// RF_WF_SOURCE 114 01_spacecraft_telemetry.rfg:117
// RF_WF_BIN 115 WRITE_OK GPIO_ATOMIC
// RF_WF_SOURCE 115 01_spacecraft_telemetry.rfg:117
// RF_WF_BIN 116 READ_OK ADC_CTRL
// RF_WF_SOURCE 116 01_spacecraft_telemetry.rfg:128
// RF_WF_BIN 117 WRITE_OK ADC_CTRL
// RF_WF_SOURCE 117 01_spacecraft_telemetry.rfg:128
// RF_WF_BIN 118 READ_OK ADC_SAMPLE_CNT
// RF_WF_SOURCE 118 01_spacecraft_telemetry.rfg:139
// RF_WF_BIN 121 WRITE_OK RF_TRIGGER
// RF_WF_SOURCE 121 01_spacecraft_telemetry.rfg:146
// RF_WF_BIN 122 READ_OK IRQ_STATUS
// RF_WF_SOURCE 122 01_spacecraft_telemetry.rfg:155
// RF_WF_BIN 123 WRITE_OK IRQ_STATUS
// RF_WF_SOURCE 123 01_spacecraft_telemetry.rfg:155
// RF_WF_BIN 124 READ_OK CH_0_THRESHOLD
// RF_WF_SOURCE 124 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 125 WRITE_OK CH_0_THRESHOLD
// RF_WF_SOURCE 125 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 126 READ_OK CH_1_THRESHOLD
// RF_WF_SOURCE 126 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 127 WRITE_OK CH_1_THRESHOLD
// RF_WF_SOURCE 127 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 128 READ_OK CH_2_THRESHOLD
// RF_WF_SOURCE 128 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 129 WRITE_OK CH_2_THRESHOLD
// RF_WF_SOURCE 129 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 130 READ_OK CH_3_THRESHOLD
// RF_WF_SOURCE 130 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 131 WRITE_OK CH_3_THRESHOLD
// RF_WF_SOURCE 131 01_spacecraft_telemetry.rfg:164
// RF_WF_BIN 132 READ_OK TELEM_FIFO
// RF_WF_SOURCE 132 01_spacecraft_telemetry.rfg:173
// RF_WF_BIN 133 WRITE_OK TELEM_FIFO
// RF_WF_SOURCE 133 01_spacecraft_telemetry.rfg:173
// RF_WF_BIN 134 READ_OK RF_CMD_MBOX
// RF_WF_SOURCE 134 01_spacecraft_telemetry.rfg:180
// RF_WF_BIN 135 WRITE_OK RF_CMD_MBOX
// RF_WF_SOURCE 135 01_spacecraft_telemetry.rfg:180
// RF_WF_BIN 136 READ_OK RF_PKT_HDR
// RF_WF_SOURCE 136 01_spacecraft_telemetry.rfg:191
// RF_WF_BIN 137 WRITE_OK RF_PKT_HDR
// RF_WF_SOURCE 137 01_spacecraft_telemetry.rfg:191
// RF_WF_BIN 138 READ_OK RF_PKT_DATA
// RF_WF_SOURCE 138 01_spacecraft_telemetry.rfg:197
// RF_WF_BIN 139 WRITE_OK RF_PKT_DATA
// RF_WF_SOURCE 139 01_spacecraft_telemetry.rfg:197
// RF_WF_BIN 140 READ_OK RF_PKT_COMMIT
// RF_WF_SOURCE 140 01_spacecraft_telemetry.rfg:202
// RF_WF_BIN 141 WRITE_OK RF_PKT_COMMIT
// RF_WF_SOURCE 141 01_spacecraft_telemetry.rfg:202
// RF_WF_BIN 142 READ_OK RF_MAGIC_ID
// RF_WF_BIN 144 READ_OK RF_SCHEMA_HASH
// RF_WF_BIN 146 READ_OK RF_HEALTH_FLAGS
// RF_WF_BIN 147 WRITE_OK RF_HEALTH_FLAGS
// RF_WF_BIN 148 READ_OK RF_FAULT_ADDR
// RF_WF_BIN 150 READ_OK RF_ERR_COUNTERS
// RF_WF_BIN 152 READ_OK RF_SEC_COUNTERS
// RF_WF_BIN 154 READ_OK RF_SCRUB_CTRL
// RF_WF_BIN 155 WRITE_OK RF_SCRUB_CTRL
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
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_lock_flight_lock
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.lk_flight_lock_step);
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
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_lock_boot_cfg_lock
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.lk_boot_cfg_lock_unlocked);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "lock unlocked");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_tmr_flight_ctrl
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_flight_ctrl_tmr_err)) begin
                    `WF_COVER(1, 32'd15, "TMR disagreement");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_flight_ctrl_tmr_err)) begin
                    `WF_CHECKPOINT(1, 32'd15, "TMR agreement restored");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_nav_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_nav_gain_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_nav_gain_sbe_err && !u_top.u_regblock.reg_nav_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_nav_gain
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_nav_gain_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_nav_gain_sbe_err && !u_top.u_regblock.reg_nav_gain_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_attitude_ref
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_attitude_ref_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_attitude_ref_sbe_err && !u_top.u_regblock.reg_attitude_ref_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_attitude_ref
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_attitude_ref_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_attitude_ref_sbe_err && !u_top.u_regblock.reg_attitude_ref_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_parity_sensor_cfg
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_sensor_cfg_parity_err)) begin
                    `WF_COVER(1, 32'd12, "parity error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_sensor_cfg_parity_err)) begin
                    `WF_CHECKPOINT(1, 32'd12, "parity clear");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_shadow_phase_pyro_arm
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.u_shadow_pyro_arm.staged_q);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "shadow staged");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_shadow_update_pyro_arm
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_pyro_arm_shd_upd_err)) begin
                    `WF_COVER(1, 32'd16, "shadow update mismatch");
                    pending <= 1'b1;
                end else if (pending && (u_top.u_regblock.u_shadow_pyro_arm.staged_q && u_top.u_regblock.u_shadow_pyro_arm.we && !u_top.u_regblock.u_shadow_pyro_arm.re && (u_top.u_regblock.u_shadow_pyro_arm.d == u_top.u_regblock.u_shadow_pyro_arm.q_shadow))) begin
                    `WF_CHECKPOINT(1, 32'd16, "shadow retry accepted");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_shadow_storage_pyro_arm
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.reg_pyro_arm_shd_stg_err);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "shadow storage error");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
    endgenerate
`endif
endmodule
`ifdef WAVEFORGE_TAGS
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
