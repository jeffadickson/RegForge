// =============================================================================
// RegForge Dual-Master Top (spacecraft_ctrl_top): Primary Host Bus + Debug UART Bridge
// =============================================================================
`timescale 1ns/1ps

module spacecraft_ctrl_top #(
    parameter integer UART_CLKS_PER_BIT   = 434,
    parameter integer UART_TIMEOUT_CYCLES = 1250000,
    parameter [63:0] LK_FLIGHT_LOCK_UNLOCK_TIMEOUT = 64'd1024
) (
    input  wire                  clk,
    input  wire                  rst_n,
    // Primary Host Direct Bus,
    input  wire                  host_req_valid,
    output wire                  host_req_ready,
    input  wire                  host_req_write,
    input  wire [11:0]           host_req_addr,
    input  wire [31:0]           host_req_wdata,
    input  wire [3:0]           host_req_wstrb,
    output wire                  host_resp_valid,
    output wire [31:0]           host_resp_rdata,
    output wire                  host_resp_err,
    // Debug UART (RFGP v1 HSE/GSE Port),
    input  wire                  dbg_uart_rx,
    output wire                  dbg_uart_tx,
    input  wire                  adc_clk,
    input  wire                  adc_rst_n,
    input  wire                  rf_clk,
    input  wire                  rf_rst_n,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire                  mbox_rf_packet_valid_o,
    input  wire                  mbox_rf_packet_ready_i,
    output wire                  mbox_rf_packet_tx_ready_o,
    output wire               flight_ctrl_enable_o,
    output wire [2:0]         flight_ctrl_mode_o,
    output wire               flight_ctrl_wdt_kick_pulse_o,
    output wire               flight_ctrl_safe_req_o,
    output wire [7:0]         flight_ctrl_pwm_lim_o,
    output wire [31:0]        nav_gain_kp_o,
    output wire [31:0]        attitude_ref_q0_o,
    output wire [15:0]        sensor_cfg_sample_div_o,
    output wire               sensor_cfg_filter_en_o,
    output wire [2:0]         sensor_cfg_gain_sel_o,
    output wire [15:0]        pyro_arm_arm_code_o,
    output wire               pyro_arm_arm_en_o,
    output wire [3:0]         gpio_atomic_heaters_o,
    output wire [3:0]         gpio_atomic_pwr_rails_o,
    output wire [3:0]         gpio_atomic_leds_o,
    output wire                  adc_ctrl_cdc_valid_o,
    output wire               adc_ctrl_start_o,
    output wire [3:0]         adc_ctrl_ch_mask_o,
    output wire [3:0]         adc_ctrl_avg_log2_o,
    input  wire [15:0]        adc_sample_cnt_count_i,
    output wire               rf_trigger_tx_start_pulse_o,
    output wire               rf_trigger_cal_trig_pulse_o,
    input  wire               irq_status_adc_done_set_i,
    input  wire               irq_status_rf_locked_set_i,
    input  wire               irq_status_wdt_expire_set_i,
    input  wire               irq_status_over_temp_set_i,
    output wire [15:0]        ch_0_threshold_low_lim_o,
    output wire [15:0]        ch_0_threshold_high_lim_o,
    output wire [15:0]        ch_1_threshold_low_lim_o,
    output wire [15:0]        ch_1_threshold_high_lim_o,
    output wire [15:0]        ch_2_threshold_low_lim_o,
    output wire [15:0]        ch_2_threshold_high_lim_o,
    output wire [15:0]        ch_3_threshold_low_lim_o,
    output wire [15:0]        ch_3_threshold_high_lim_o,
    output wire                  ext_telem_fifo_wr_o,
    output wire                  ext_telem_fifo_rd_o,
    output wire [31:0]           ext_telem_fifo_wdata_o,
    output wire [3:0]           ext_telem_fifo_wstrb_o,
    input  wire [31:0]           ext_telem_fifo_rdata_i,
    input  wire                  ext_telem_fifo_err_i,
    output wire                  rf_cmd_mbox_mbox_valid_o,
    input  wire                  rf_cmd_mbox_mbox_ready_i,
    output wire                  rf_cmd_mbox_mbox_tx_ready_o,
    output wire [7:0]         rf_cmd_mbox_opcode_o,
    output wire [15:0]        rf_cmd_mbox_arg_o,
    output wire [7:0]         rf_pkt_hdr_dst_id_o,
    output wire [7:0]         rf_pkt_hdr_len_o,
    output wire [31:0]        rf_pkt_data_word_o,
    output wire [15:0]        rf_pkt_commit_launch_tag_o
);

    wire              uart_req_valid;
    wire              uart_req_ready;
    wire              uart_req_write;
    wire [11:0] uart_req_addr;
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
    wire [11:0] arb_req_addr  = grant_host ? host_req_addr  : uart_req_addr;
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

    spacecraft_ctrl_uart_bridge #(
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

    spacecraft_ctrl_regblock #(
        .LK_FLIGHT_LOCK_UNLOCK_TIMEOUT(LK_FLIGHT_LOCK_UNLOCK_TIMEOUT)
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
        .adc_clk(adc_clk),
        .adc_rst_n(adc_rst_n),
        .rf_clk(rf_clk),
        .rf_rst_n(rf_rst_n),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .mbox_rf_packet_valid_o(mbox_rf_packet_valid_o),
        .mbox_rf_packet_ready_i(mbox_rf_packet_ready_i),
        .mbox_rf_packet_tx_ready_o(mbox_rf_packet_tx_ready_o),
        .flight_ctrl_enable_o(flight_ctrl_enable_o),
        .flight_ctrl_mode_o(flight_ctrl_mode_o),
        .flight_ctrl_wdt_kick_pulse_o(flight_ctrl_wdt_kick_pulse_o),
        .flight_ctrl_safe_req_o(flight_ctrl_safe_req_o),
        .flight_ctrl_pwm_lim_o(flight_ctrl_pwm_lim_o),
        .nav_gain_kp_o(nav_gain_kp_o),
        .attitude_ref_q0_o(attitude_ref_q0_o),
        .sensor_cfg_sample_div_o(sensor_cfg_sample_div_o),
        .sensor_cfg_filter_en_o(sensor_cfg_filter_en_o),
        .sensor_cfg_gain_sel_o(sensor_cfg_gain_sel_o),
        .pyro_arm_arm_code_o(pyro_arm_arm_code_o),
        .pyro_arm_arm_en_o(pyro_arm_arm_en_o),
        .gpio_atomic_heaters_o(gpio_atomic_heaters_o),
        .gpio_atomic_pwr_rails_o(gpio_atomic_pwr_rails_o),
        .gpio_atomic_leds_o(gpio_atomic_leds_o),
        .adc_ctrl_cdc_valid_o(adc_ctrl_cdc_valid_o),
        .adc_ctrl_start_o(adc_ctrl_start_o),
        .adc_ctrl_ch_mask_o(adc_ctrl_ch_mask_o),
        .adc_ctrl_avg_log2_o(adc_ctrl_avg_log2_o),
        .adc_sample_cnt_count_i(adc_sample_cnt_count_i),
        .rf_trigger_tx_start_pulse_o(rf_trigger_tx_start_pulse_o),
        .rf_trigger_cal_trig_pulse_o(rf_trigger_cal_trig_pulse_o),
        .irq_status_adc_done_set_i(irq_status_adc_done_set_i),
        .irq_status_rf_locked_set_i(irq_status_rf_locked_set_i),
        .irq_status_wdt_expire_set_i(irq_status_wdt_expire_set_i),
        .irq_status_over_temp_set_i(irq_status_over_temp_set_i),
        .ch_0_threshold_low_lim_o(ch_0_threshold_low_lim_o),
        .ch_0_threshold_high_lim_o(ch_0_threshold_high_lim_o),
        .ch_1_threshold_low_lim_o(ch_1_threshold_low_lim_o),
        .ch_1_threshold_high_lim_o(ch_1_threshold_high_lim_o),
        .ch_2_threshold_low_lim_o(ch_2_threshold_low_lim_o),
        .ch_2_threshold_high_lim_o(ch_2_threshold_high_lim_o),
        .ch_3_threshold_low_lim_o(ch_3_threshold_low_lim_o),
        .ch_3_threshold_high_lim_o(ch_3_threshold_high_lim_o),
        .ext_telem_fifo_wr_o(ext_telem_fifo_wr_o),
        .ext_telem_fifo_rd_o(ext_telem_fifo_rd_o),
        .ext_telem_fifo_wdata_o(ext_telem_fifo_wdata_o),
        .ext_telem_fifo_wstrb_o(ext_telem_fifo_wstrb_o),
        .ext_telem_fifo_rdata_i(ext_telem_fifo_rdata_i),
        .ext_telem_fifo_err_i(ext_telem_fifo_err_i),
        .rf_cmd_mbox_mbox_valid_o(rf_cmd_mbox_mbox_valid_o),
        .rf_cmd_mbox_mbox_ready_i(rf_cmd_mbox_mbox_ready_i),
        .rf_cmd_mbox_mbox_tx_ready_o(rf_cmd_mbox_mbox_tx_ready_o),
        .rf_cmd_mbox_opcode_o(rf_cmd_mbox_opcode_o),
        .rf_cmd_mbox_arg_o(rf_cmd_mbox_arg_o),
        .rf_pkt_hdr_dst_id_o(rf_pkt_hdr_dst_id_o),
        .rf_pkt_hdr_len_o(rf_pkt_hdr_len_o),
        .rf_pkt_data_word_o(rf_pkt_data_word_o),
        .rf_pkt_commit_launch_tag_o(rf_pkt_commit_launch_tag_o)
    );
endmodule
