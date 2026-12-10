// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: spacecraft_ctrl_tb
// Run with: iverilog -g2012 -o sim.vvp ... && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module spacecraft_ctrl_tb;
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk; // 100 MHz bus clock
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
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    reg               dbg_uart_rx = 1'b1;
    wire              dbg_uart_tx;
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

    spacecraft_ctrl_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (
        .clk(clk),
        .rst_n(rst_n),
        .host_req_valid(req_valid),
        .host_req_ready(req_ready),
        .host_req_write(req_write),
        .host_req_addr(req_addr),
        .host_req_wdata(req_wdata),
        .host_req_wstrb(req_wstrb),
        .host_resp_valid(resp_valid),
        .host_resp_rdata(resp_rdata),
        .host_resp_err(resp_err),
        .dbg_uart_rx(dbg_uart_rx),
        .dbg_uart_tx(dbg_uart_tx),
        .adc_clk(adc_clk),
        .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk),
        .rf_rst_n(rf_rst_n),
        .irq_fault_o(irq_fault),
        .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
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
        .ch_3_threshold_high_lim_o(tb_ch_3_threshold_high_lim_o)
    );

    // Secondary AXI4-Lite DUT instance for AMBA protocol verification
    reg  [11:0] axil_awaddr = 12'd0;
    reg               axil_awvalid = 1'b0;
    wire              axil_awready;
    reg  [31:0] axil_wdata = 32'd0;
    reg  [3:0] axil_wstrb = {4{1'b1}};
    reg               axil_wvalid = 1'b0;
    wire              axil_wready;
    wire [1:0]        axil_bresp;
    wire              axil_bvalid;
    reg               axil_bready = 1'b0;
    reg  [11:0] axil_araddr = 12'd0;
    reg               axil_arvalid = 1'b0;
    wire              axil_arready;
    wire [31:0] axil_rdata;
    wire [1:0]        axil_rresp;
    wire              axil_rvalid;
    reg               axil_rready = 1'b0;
    wire              axil_aresetn = rst_n;

    spacecraft_ctrl_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .adc_clk(adc_clk), .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk), .rf_rst_n(rf_rst_n),
        .irq_fault_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.adc_sample_cnt_count_i(16'd0)
        ,.irq_status_adc_done_set_i(1'd0)
        ,.irq_status_rf_locked_set_i(1'd0)
        ,.irq_status_wdt_expire_set_i(1'd0)
        ,.irq_status_over_temp_set_i(1'd0)
    );

    function automatic [31:0] maybe_bswap(input [31:0] val);
        begin
            maybe_bswap = val;
        end
    endfunction

    task check_eq;
        input [255:0] label;
        input [31:0] got;
        input [31:0] exp;
        begin
            if (got !== exp) begin
                $display("FAIL [%0s]: got=0x%0h exp=0x%0h", label, got, exp);
                fail_cnt = fail_cnt + 1;
            end else begin
                pass_cnt = pass_cnt + 1;
            end
        end
    endtask

    task bus_write;
        input  [11:0] addr;
        input  [31:0] data;
        input  [3:0] strb;
        output              err;
        begin
            @(negedge clk);
            req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk);
            while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input  [11:0] addr;
        output [31:0] data;
        output              err;
        begin
            @(negedge clk);
            req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk);
            while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    task axil_write_w_first;
        input  [11:0] addr;
        input  [31:0] data;
        output [1:0]        bresp;
        begin
            // Deliberately send W before AW to verify zero-deadlock decoupling!
            @(negedge clk); axil_wdata = maybe_bswap(data); axil_wstrb = {4{1'b1}}; axil_wvalid = 1'b1;
            @(posedge clk); while (!axil_wready) @(posedge clk);
            @(negedge clk); axil_wvalid = 1'b0; axil_awaddr = addr; axil_awvalid = 1'b1; axil_bready = 1'b1;
            @(posedge clk); while (!axil_awready) @(posedge clk);
            @(negedge clk); axil_awvalid = 1'b0;
            while (!axil_bvalid) @(posedge clk);
            #1; bresp = axil_bresp;
            @(negedge clk); axil_bready = 1'b0;
        end
    endtask

    task axil_read;
        input  [11:0] addr;
        output [31:0] data;
        output [1:0]        rresp;
        begin
            @(negedge clk); axil_araddr = addr; axil_arvalid = 1'b1; axil_rready = 1'b1;
            @(posedge clk); while (!axil_arready) @(posedge clk);
            @(negedge clk); axil_arvalid = 1'b0;
            while (!axil_rvalid) @(posedge clk);
            #1; data = maybe_bswap(axil_rdata); rresp = axil_rresp;
            @(negedge clk); axil_rready = 1'b0;
        end
    endtask

    // UART bit-bang helpers (CLKS_PER_BIT = 8 in simulation)
    localparam integer SIM_CPB = 8;
    function automatic [15:0] tb_crc16(input [15:0] c_in, input [7:0] d);
        reg [15:0] c;
        integer k;
        begin
            c = c_in ^ {d, 8'h00};
            for (k = 0; k < 8; k = k + 1) c = c[15] ? ({c[14:0], 1'b0} ^ 16'h1021) : {c[14:0], 1'b0};
            tb_crc16 = c;
        end
    endfunction

    task uart_send_byte;
        input [7:0] b;
        integer k;
        begin
            dbg_uart_rx = 1'b0; repeat (SIM_CPB) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin
                dbg_uart_rx = b[k]; repeat (SIM_CPB) @(posedge clk);
            end
            dbg_uart_rx = 1'b1; repeat (SIM_CPB) @(posedge clk);
        end
    endtask

    task uart_recv_byte;
        output [7:0] b;
        integer k, guard;
        begin
            guard = 0;
            while (dbg_uart_tx === 1'b1 && guard < 2000) begin @(posedge clk); guard = guard + 1; end
            repeat (SIM_CPB + SIM_CPB/2) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin
                b[k] = dbg_uart_tx;
                repeat (SIM_CPB) @(posedge clk);
            end
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;
    reg [7:0]  ub [0:31]; integer ui; reg [15:0] ucrc;

    initial begin
        $display("=== RegForge Self-Checking TB: spacecraft_ctrl (Schema 0xFB3548AF) ===");
        repeat (6) @(posedge clk);
        rst_n = 1'b1;
        adc_rst_n = 1'b1;
        rf_rst_n = 1'b1;
        repeat (6) @(posedge clk);

        // 1. Verify RF_MAGIC_ID and RF_SCHEMA_HASH
        bus_read(12'h100, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
        check_eq("RF_MAGIC_ID_OK", {31'd0, err_flag}, 32'd0);
        bus_read(12'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'hFB3548AF);
        // 2. Verify unmapped address returns bus error
        bus_read(12'hFFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
        // Lock test for FLIGHT_CTRL protected by FLIGHT_LOCK
        bus_write(12'h10, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_FLIGHT_CTRL", {31'd0, err_flag}, 32'd1);
        bus_write(12'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_FLIGHT_LOCK", {31'd0, err_flag}, 32'd1);
        // Live TMR Replica SEU fault injection on FLIGHT_CTRL
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h10, 32'h5503, {4{1'b1}}, err_flag);
        // Corrupt replica A completely -> B & C majority vote MUST keep output 100% intact!
        u_top.u_regblock.u_tmr_flight_ctrl.q_a = ~u_top.u_regblock.u_tmr_flight_ctrl.q_a;
        bus_read(12'h10, rd_val, err_flag);
        check_eq("TMR_VOTED_FLIGHT_CTRL", rd_val, 32'h5503);
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_FLIGHT_CTRL", u_top.u_regblock.u_tmr_flight_ctrl.q_a, 32'h5503);
        // Lock test for NAV_GAIN protected by FLIGHT_LOCK
        bus_write(12'h14, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_NAV_GAIN", {31'd0, err_flag}, 32'd1);
        bus_write(12'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_FLIGHT_LOCK", {31'd0, err_flag}, 32'd1);
        // Live Hsiao SECDED SBE (correct + scrub) & DBE fault injection on NAV_GAIN
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h14, 32'h13572468, {4{1'b1}}, err_flag);
        bus_read(12'h14, rd_val, err_flag);
        check_eq("SECDED_WR_NAV_GAIN", rd_val, 32'h13572468);
        // Inject 1-bit SEU into data_q[3] -> MUST read back corrected & auto-scrub!
        u_top.u_regblock.u_secded_nav_gain.data_q = u_top.u_regblock.u_secded_nav_gain.data_q ^ 32'h8;
        bus_read(12'h14, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_NAV_GAIN", rd_val, 32'h13572468);
        check_eq("SECDED_SBE_NO_BUS_ERR", {31'd0, err_flag}, 32'd0);
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_NAV_GAIN", u_top.u_regblock.u_secded_nav_gain.data_q, 32'h13572468);
        // Inject 2-bit MBU into data_q[1:0] -> MUST detect DBE and return bus error!
        u_top.u_regblock.u_secded_nav_gain.data_q = u_top.u_regblock.u_secded_nav_gain.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(12'h14, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_NAV_GAIN", {31'd0, err_flag}, 32'd1);
        bus_write(12'h0, 32'hCAFEBABE, {4{1'b1}}, err_flag);
        bus_write(12'h0, 32'hA55A1234, {4{1'b1}}, err_flag);
        bus_write(12'h14, 32'h13572468, {4{1'b1}}, err_flag);
        // Live Hsiao SECDED SBE (correct + scrub) & DBE fault injection on ATTITUDE_REF
        bus_write(12'h18, 32'h13572468, {4{1'b1}}, err_flag);
        bus_read(12'h18, rd_val, err_flag);
        check_eq("SECDED_WR_ATTITUDE_REF", rd_val, 32'h13572468);
        // Inject 1-bit SEU into data_q[3] -> MUST read back corrected & auto-scrub!
        u_top.u_regblock.u_secded_attitude_ref.data_q = u_top.u_regblock.u_secded_attitude_ref.data_q ^ 32'h8;
        bus_read(12'h18, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_ATTITUDE_REF", rd_val, 32'h13572468);
        check_eq("SECDED_SBE_NO_BUS_ERR", {31'd0, err_flag}, 32'd0);
        repeat (10) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_ATTITUDE_REF", u_top.u_regblock.u_secded_attitude_ref.data_q, 32'h13572468);
        // Inject 2-bit MBU into data_q[1:0] -> MUST detect DBE and return bus error!
        u_top.u_regblock.u_secded_attitude_ref.data_q = u_top.u_regblock.u_secded_attitude_ref.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(12'h18, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_ATTITUDE_REF", {31'd0, err_flag}, 32'd1);
        bus_write(12'h18, 32'h13572468, {4{1'b1}}, err_flag);
        // Live Parity SEU fault injection on SENSOR_CFG
        bus_write(12'h1C, 32'h51234, {4{1'b1}}, err_flag);
        bus_read(12'h1C, rd_val, err_flag);
        check_eq("PARITY_CLEAN_RD_SENSOR_CFG", {31'd0, err_flag}, 32'd0);
        // Inject single-bit upset directly into storage flop q_r
        u_top.u_regblock.u_parity_sensor_cfg.q_r = u_top.u_regblock.u_parity_sensor_cfg.q_r ^ 32'h1;
        @(posedge clk); #1;
        check_eq("PARITY_FAULT_IRQ_SENSOR_CFG", {31'd0, irq_fault}, 32'd1);
        bus_read(12'h1C, rd_val, err_flag);
        check_eq("PARITY_RD_ERR_SENSOR_CFG", {31'd0, err_flag}, 32'd1);
        bus_write(12'h1C, 32'h51234, {4{1'b1}}, err_flag);
        // Shadowed dual-write test on PYRO_ARM
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag); // 1st write stages only
        bus_write(12'h20, 32'h11234, {4{1'b1}}, err_flag); // mismatched 2nd write -> upd_err!
        repeat (2) @(posedge clk);
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag); // 1st write
        bus_write(12'h20, 32'h1A55A, {4{1'b1}}, err_flag); // matching 2nd write -> commit!
        bus_read(12'h20, rd_val, err_flag);
        check_eq("SHADOW_COMMIT_PYRO_ARM", rd_val, 32'h1A55A);
        // Atomic Upper-Half Write-Mask test on GPIO_ATOMIC
        bus_write(12'h24, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(12'h24, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_ATOMIC", rd_val & 32'h1, 32'h1);
        bus_write(12'h24, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(12'h24, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_ATOMIC", rd_val & 32'h1, 32'd0);
        // Async Multi-Clock CDC MCP test on ADC_CTRL -> adc_clk
        bus_write(12'h30, 32'h3A1, {4{1'b1}}, err_flag);
        repeat (20) @(posedge clk);
        check_eq("CDC_MCP_ADC_CTRL", {31'd0, tb_adc_ctrl_start_o}, 32'h1);
        // Async Multi-Clock CDC Gray Counter test on ADC_SAMPLE_CNT (adc_clk -> bus_clk)
        tb_adc_sample_cnt_count_i = 16'h1234;
        repeat (25) @(posedge clk);
        bus_read(12'h34, rd_val, err_flag);
        check_eq("CDC_GRAY_ADC_SAMPLE_CNT", (rd_val >> 0) & 32'hFFFF, 32'h1234);
        // Lock-Until-Reset test for BOOT_CFG_LOCK protecting SENSOR_CFG
        bus_write(12'h4, 32'd0, {4{1'b1}}, err_flag); // Permanently lock!
        bus_write(12'h1C, 32'h11223344, {4{1'b1}}, err_flag);
        check_eq("LOCK_RST_BLK_SENSOR_CFG", {31'd0, err_flag}, 32'd1);
        // AXI4-Lite protocol verification (read + W-before-AW write)
        axil_read(12'h100, rd_val, axi_resp);
        check_eq("AXIL_MAGIC", rd_val, 32'h52464731);
        check_eq("AXIL_OKAY", {30'd0, axi_resp}, 32'd0);
        axil_write_w_first(12'h30, 32'h151, axi_resp);
        check_eq("AXIL_W_FIRST_OK", {30'd0, axi_resp}, 32'd0);
        axil_read(12'h30, rd_val, axi_resp);
        check_eq("AXIL_RD_BACK", rd_val, 32'h151);
        // Debug UART RFGP v1 End-to-End Bit-Banged Serial Protocol Test (PING)
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); // VER
        ucrc = tb_crc16(ucrc, 8'h42); // SEQ
        ucrc = tb_crc16(ucrc, 8'h01); // CMD_PING
        ucrc = tb_crc16(ucrc, 8'h00); // LEN_LO
        ucrc = tb_crc16(ucrc, 8'h00); // LEN_HI
        fork
            begin
                uart_send_byte(8'hA5); uart_send_byte(8'h5A);
                uart_send_byte(8'h01); uart_send_byte(8'h42); uart_send_byte(8'h01);
                uart_send_byte(8'h00); uart_send_byte(8'h00);
                uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]);
            end
            begin
                for (ui = 0; ui < 17; ui = ui + 1) uart_recv_byte(ub[ui]);
            end
        join
        check_eq("UART_PING_SOF0", {24'd0, ub[0]}, 32'hA5);
        check_eq("UART_PING_SOF1", {24'd0, ub[1]}, 32'h5A);
        check_eq("UART_PING_SEQ",  {24'd0, ub[3]}, 32'h42);
        check_eq("UART_PING_ST",   {24'd0, ub[7]}, 32'h00);
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'hFB3548AF);
        // Send deliberately corrupted CRC -> MUST reply ST_ERR_CRC (0x01)
        fork
            begin
                uart_send_byte(8'hA5); uart_send_byte(8'h5A);
                uart_send_byte(8'h01); uart_send_byte(8'h99); uart_send_byte(8'h01);
                uart_send_byte(8'h00); uart_send_byte(8'h00);
                uart_send_byte(8'hFF); uart_send_byte(8'hEE);
            end
            begin
                for (ui = 0; ui < 10; ui = ui + 1) uart_recv_byte(ub[ui]);
            end
        join
        check_eq("UART_BAD_CRC", {24'd0, ub[7]}, 32'h01);

        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
        $finish;
    end
endmodule
