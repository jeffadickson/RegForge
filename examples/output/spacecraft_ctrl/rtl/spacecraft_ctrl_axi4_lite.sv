// =============================================================================
// RegForge AMBA AXI4-Lite Slave Wrapper: spacecraft_ctrl_axi4_lite
// Decoupled AW/W capture buffers (zero deadlock for any AW/W arrival order)
// =============================================================================
`timescale 1ns/1ps

module spacecraft_ctrl_axi4_lite #(
    parameter [63:0] LK_FLIGHT_LOCK_UNLOCK_TIMEOUT = 64'd1024
) (
    input  wire                  s_axi_aclk,
    input  wire                  s_axi_aresetn,
    input  wire [11:0]           s_axi_awaddr,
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
    input  wire [11:0]           s_axi_araddr,
    input  wire [2:0]            s_axi_arprot,
    input  wire                  s_axi_arvalid,
    output wire                  s_axi_arready,
    output reg  [31:0]           s_axi_rdata,
    output reg  [1:0]            s_axi_rresp,
    output reg                   s_axi_rvalid,
    input  wire                  s_axi_rready,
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
    // Unused protection bits acknowledged cleanly for lint
    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};

    reg               aw_hold;
    reg  [11:0] aw_addr_r;
    reg               w_hold;
    reg  [31:0] w_data_r;
    reg  [3:0] w_strb_r;
    reg               wr_inflight;
    reg               rd_inflight;
    reg ar_hold; reg [11:0] ar_addr_r;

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
    wire [11:0] req_addr  = can_wr ? (aw_hold ? aw_addr_r : s_axi_awaddr) : (ar_hold ? ar_addr_r : s_axi_araddr);
    wire [31:0] req_wdata = w_hold ? w_data_r : s_axi_wdata;
    wire [3:0] req_wstrb = w_hold ? w_strb_r : s_axi_wstrb;
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            aw_hold     <= 1'b0;
            aw_addr_r   <= 12'd0;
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

    spacecraft_ctrl_regblock #(
        .LK_FLIGHT_LOCK_UNLOCK_TIMEOUT(LK_FLIGHT_LOCK_UNLOCK_TIMEOUT)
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
