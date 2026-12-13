// =============================================================================
// RegForge Universal Whole-Block CDC Bus Wrapper: watchdog_ctrl_cdc_regblock
// Bridges ANY register type (TMR, SECDED+Scrub, Parity, Shadow, Locks, W1C,
// W1P, Upper-Half Write-Mask, External Windows) across bus_clk <-> reg_clk!
// Includes stopped-clock watchdog timeout (returns resp_err/SLVERR without hang).
// =============================================================================
`timescale 1ns/1ps

module watchdog_ctrl_cdc_regblock #(
    parameter integer CDC_STAGES    = 2,
    parameter integer CDC_TIMEOUT_W = 10,
    parameter [63:0] LK_WDT_LOCK_SEQ_TIMEOUT = 64'd24,
    parameter [63:0] LK_WDT_LOCK_UNLOCK_TIMEOUT = 64'd40,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  bus_clk,
    input  wire                  bus_rst_n,
    input  wire                  reg_clk,
    input  wire                  reg_rst_n,
    // Bus-domain Direct Register Interface (bus_clk),
    input  wire                  req_valid,
    output wire                  req_ready,
    input  wire                  req_write,
    input  wire [9:0]           req_addr,
    input  wire [31:0]           req_wdata,
    input  wire [3:0]           req_wstrb,
    output wire                  resp_valid,
    output wire [31:0]           resp_rdata,
    output wire                  resp_err,
    output wire                  cdc_timeout_o,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               wdt_ctrl_enable_o,
    output wire               wdt_ctrl_reset_en_o,
    output wire               wdt_ctrl_window_en_o,
    output wire               wdt_ctrl_freeze_dis_o,
    output wire               wdt_kick_kick_pulse_o,
    output wire [31:0]        wdt_period_ticks_o,
    input  wire               wdt_status_warn_irq_set_i,
    input  wire               wdt_status_reset_flag_set_i,
    input  wire               wdt_status_active_i
);
    wire [46:0]  src_req_packed = {req_write, req_addr, req_wdata, req_wstrb};
    wire [32:0] src_resp_packed;
    wire [46:0]  dst_req_packed;
    wire              dst_req_valid, dst_req_ready;
    wire              dst_resp_valid, dst_resp_ready_unused;
    wire [31:0]  dst_resp_rdata;
    wire              dst_resp_err;

    watchdog_ctrl_req_resp_cdc #(
        .REQ_W(47), .RESP_W(33), .STAGES(CDC_STAGES), .TIMEOUT_W(CDC_TIMEOUT_W)
    ) u_req_resp_cdc (
        .src_clk(bus_clk), .src_rst_n(bus_rst_n),
        .src_req_valid(req_valid), .src_req_ready(req_ready), .src_req_data(src_req_packed),
        .src_resp_valid(resp_valid), .src_resp_ready(1'b1), .src_resp_data(src_resp_packed),
        .src_timeout(cdc_timeout_o),
        .dst_clk(reg_clk), .dst_rst_n(reg_rst_n),
        .dst_req_valid(dst_req_valid), .dst_req_ready(dst_req_ready), .dst_req_data(dst_req_packed),
        .dst_resp_valid(dst_resp_valid), .dst_resp_ready(dst_resp_ready_unused), .dst_resp_data({dst_resp_err, dst_resp_rdata})
    );

    assign resp_err   = src_resp_packed[32];
    assign resp_rdata = src_resp_packed[31:0];

    wire              dst_req_write = dst_req_packed[46];
    wire [9:0] dst_req_addr  = dst_req_packed[45:36];
    wire [31:0] dst_req_wdata = dst_req_packed[35:4];
    wire [3:0] dst_req_wstrb = dst_req_packed[3:0];

    watchdog_ctrl_regblock #(
        .LK_WDT_LOCK_SEQ_TIMEOUT(LK_WDT_LOCK_SEQ_TIMEOUT),
        .LK_WDT_LOCK_UNLOCK_TIMEOUT(LK_WDT_LOCK_UNLOCK_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT(LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT(LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(reg_clk), .rst_n(reg_rst_n),
        .req_valid(dst_req_valid), .req_ready(dst_req_ready), .req_write(dst_req_write),
        .req_addr(dst_req_addr), .req_wdata(dst_req_wdata), .req_wstrb(dst_req_wstrb),
        .resp_valid(dst_resp_valid), .resp_rdata(dst_resp_rdata), .resp_err(dst_resp_err),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .wdt_ctrl_enable_o(wdt_ctrl_enable_o),
        .wdt_ctrl_reset_en_o(wdt_ctrl_reset_en_o),
        .wdt_ctrl_window_en_o(wdt_ctrl_window_en_o),
        .wdt_ctrl_freeze_dis_o(wdt_ctrl_freeze_dis_o),
        .wdt_kick_kick_pulse_o(wdt_kick_kick_pulse_o),
        .wdt_period_ticks_o(wdt_period_ticks_o),
        .wdt_status_warn_irq_set_i(wdt_status_warn_irq_set_i),
        .wdt_status_reset_flag_set_i(wdt_status_reset_flag_set_i),
        .wdt_status_active_i(wdt_status_active_i)
    );
endmodule

module watchdog_ctrl_axi4_lite_cdc #(
    parameter integer CDC_STAGES    = 2,
    parameter integer CDC_TIMEOUT_W = 10,
    parameter [63:0] LK_WDT_LOCK_SEQ_TIMEOUT = 64'd24,
    parameter [63:0] LK_WDT_LOCK_UNLOCK_TIMEOUT = 64'd40,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  s_axi_aclk,
    input  wire                  s_axi_aresetn,
    input  wire                  reg_clk,
    input  wire                  reg_rst_n,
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
    output wire                  cdc_timeout_o,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               wdt_ctrl_enable_o,
    output wire               wdt_ctrl_reset_en_o,
    output wire               wdt_ctrl_window_en_o,
    output wire               wdt_ctrl_freeze_dis_o,
    output wire               wdt_kick_kick_pulse_o,
    output wire [31:0]        wdt_period_ticks_o,
    input  wire               wdt_status_warn_irq_set_i,
    input  wire               wdt_status_reset_flag_set_i,
    input  wire               wdt_status_active_i
);
    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};
    reg aw_hold; reg [9:0] aw_addr_r;
    reg w_hold;  reg [31:0] w_data_r; reg [3:0] w_strb_r;
    reg wr_inflight, rd_inflight;
    reg ar_hold; reg [9:0] ar_addr_r;
    wire req_ready, resp_valid, resp_err;
    wire [31:0] resp_rdata;
    wire aw_avail = aw_hold | s_axi_awvalid;
    wire w_avail  = w_hold  | s_axi_wvalid;
    wire can_wr   = aw_avail & w_avail & req_ready & (~wr_inflight) & (~rd_inflight) & (~s_axi_bvalid);
    wire can_rd   = (ar_hold | s_axi_arvalid) & req_ready & (~can_wr) & (~wr_inflight) & (~rd_inflight) & (~s_axi_rvalid);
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
    wire              req_write = can_wr;
    wire [9:0] req_addr  = can_wr ? (aw_hold ? aw_addr_r : s_axi_awaddr) : (ar_hold ? ar_addr_r : s_axi_araddr);
    wire [31:0] req_wdata = w_hold ? w_data_r : s_axi_wdata;
    wire [3:0] req_wstrb = w_hold ? w_strb_r : s_axi_wstrb;

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            aw_hold <= 1'b0; aw_addr_r <= 10'd0; w_hold <= 1'b0; w_data_r <= 32'd0; w_strb_r <= 4'd0;
            wr_inflight <= 1'b0; rd_inflight <= 1'b0;
            s_axi_bvalid <= 1'b0; s_axi_bresp <= 2'b00; s_axi_rvalid <= 1'b0; s_axi_rdata <= 32'd0; s_axi_rresp <= 2'b00;
        end else begin
            if (s_axi_bvalid && s_axi_bready) s_axi_bvalid <= 1'b0;
            if (s_axi_rvalid && s_axi_rready) s_axi_rvalid <= 1'b0;
            if (can_wr) begin aw_hold <= 1'b0; w_hold <= 1'b0; wr_inflight <= 1'b1; end
            else begin
                if (s_axi_awvalid && s_axi_awready) begin aw_hold <= 1'b1; aw_addr_r <= s_axi_awaddr; end
                if (s_axi_wvalid  && s_axi_wready)  begin w_hold  <= 1'b1; w_data_r  <= s_axi_wdata; w_strb_r <= s_axi_wstrb; end
            end
            if (can_rd) rd_inflight <= 1'b1;
            if (resp_valid) begin
                if (wr_inflight && !s_axi_bvalid) begin wr_inflight <= 1'b0; s_axi_bvalid <= 1'b1; s_axi_bresp <= resp_err ? 2'b10 : 2'b00; end
                else if (rd_inflight && !s_axi_rvalid) begin rd_inflight <= 1'b0; s_axi_rvalid <= 1'b1; s_axi_rdata <= resp_rdata; s_axi_rresp <= resp_err ? 2'b10 : 2'b00; end
            end
        end
    end

    watchdog_ctrl_cdc_regblock #(
        .CDC_STAGES(CDC_STAGES), .CDC_TIMEOUT_W(CDC_TIMEOUT_W),
        .LK_WDT_LOCK_SEQ_TIMEOUT(LK_WDT_LOCK_SEQ_TIMEOUT),
        .LK_WDT_LOCK_UNLOCK_TIMEOUT(LK_WDT_LOCK_UNLOCK_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT(LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT(LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT)
    ) u_cdc_regblock (
        .bus_clk(s_axi_aclk), .bus_rst_n(s_axi_aresetn), .reg_clk(reg_clk), .reg_rst_n(reg_rst_n),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err), .cdc_timeout_o(cdc_timeout_o),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .wdt_ctrl_enable_o(wdt_ctrl_enable_o),
        .wdt_ctrl_reset_en_o(wdt_ctrl_reset_en_o),
        .wdt_ctrl_window_en_o(wdt_ctrl_window_en_o),
        .wdt_ctrl_freeze_dis_o(wdt_ctrl_freeze_dis_o),
        .wdt_kick_kick_pulse_o(wdt_kick_kick_pulse_o),
        .wdt_period_ticks_o(wdt_period_ticks_o),
        .wdt_status_warn_irq_set_i(wdt_status_warn_irq_set_i),
        .wdt_status_reset_flag_set_i(wdt_status_reset_flag_set_i),
        .wdt_status_active_i(wdt_status_active_i)
    );
endmodule
