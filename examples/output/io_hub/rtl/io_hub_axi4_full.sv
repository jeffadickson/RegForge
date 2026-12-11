// =============================================================================
// RegForge AMBA AXI4-Full Burst Slave Wrapper: io_hub_axi4_full
// Supports INCR & FIXED bursts up to 256 beats, AWID/ARID echoing, WLAST/RLAST.
// =============================================================================
`timescale 1ns/1ps

module io_hub_axi4_full #(
    parameter integer ID_W = 4
) (
    input  wire                  s_axi_aclk,
    input  wire                  s_axi_aresetn,
    input  wire [ID_W-1:0]       s_axi_awid,
    input  wire [9:0]           s_axi_awaddr,
    input  wire [7:0]            s_axi_awlen,
    input  wire [2:0]            s_axi_awsize,
    input  wire [1:0]            s_axi_awburst,
    input  wire                  s_axi_awvalid,
    output wire                  s_axi_awready,
    input  wire [31:0]           s_axi_wdata,
    input  wire [3:0]           s_axi_wstrb,
    input  wire                  s_axi_wlast,
    input  wire                  s_axi_wvalid,
    output wire                  s_axi_wready,
    output reg  [ID_W-1:0]       s_axi_bid,
    output reg  [1:0]            s_axi_bresp,
    output reg                   s_axi_bvalid,
    input  wire                  s_axi_bready,
    input  wire [ID_W-1:0]       s_axi_arid,
    input  wire [9:0]           s_axi_araddr,
    input  wire [7:0]            s_axi_arlen,
    input  wire [2:0]            s_axi_arsize,
    input  wire [1:0]            s_axi_arburst,
    input  wire                  s_axi_arvalid,
    output wire                  s_axi_arready,
    output reg  [ID_W-1:0]       s_axi_rid,
    output reg  [31:0]           s_axi_rdata,
    output reg  [1:0]            s_axi_rresp,
    output reg                   s_axi_rlast,
    output reg                   s_axi_rvalid,
    input  wire                  s_axi_rready,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               hub_ctrl_enable_o,
    output wire               hub_ctrl_loopback_o,
    output wire               hub_ctrl_go_pulse_o,
    output wire                  fifo_cmd_fifo_push_o,
    output wire [31:0]           fifo_cmd_fifo_wdata_o,
    input  wire                  fifo_cmd_fifo_full_i,
    output wire                  fifo_resp_fifo_pop_o,
    input  wire [31:0]           fifo_resp_fifo_rdata_i,
    input  wire                  fifo_resp_fifo_empty_i,
    output wire                  fifo_stream_fifo_push_o,
    output wire [31:0]           fifo_stream_fifo_wdata_o,
    input  wire                  fifo_stream_fifo_full_i,
    output wire                  fifo_stream_fifo_pop_o,
    input  wire [31:0]           fifo_stream_fifo_rdata_i,
    input  wire                  fifo_stream_fifo_empty_i,
    output wire                  mem_wave_ram_en_o,
    output wire                  mem_wave_ram_we_o,
    output wire [3:0]           mem_wave_ram_addr_o,
    output wire [31:0]           mem_wave_ram_wdata_o,
    output wire [3:0]           mem_wave_ram_wstrb_o,
    input  wire [31:0]           mem_wave_ram_rdata_i,
    input  wire                  mem_wave_ram_err_i,
    input  wire                  cnt_pkt_counter_incr_i,
    input  wire                  cnt_pkt_counter_decr_i,
    output wire                  cnt_pkt_counter_overflow_o,
    output wire [31:0]           cnt_pkt_counter_val_o,
    output wire [31:0]        aes_key_128_w0_word0_o,
    output wire [31:0]        aes_key_128_w1_word1_o,
    output wire [31:0]        aes_key_128_w2_word2_o,
    output wire [31:0]        aes_key_128_w3_word3_o
);
    wire _unused = &{1'b0, s_axi_awsize, s_axi_arsize, s_axi_wlast};
    localparam [2:0] ST_IDLE = 3'd0, ST_WR_DATA = 3'd1, ST_WR_WAIT = 3'd2, ST_WR_RESP = 3'd3, ST_RD_ISSUE = 3'd4, ST_RD_WAIT = 3'd5, ST_RD_HOLD = 3'd6;
    reg [2:0]        st;
    reg [9:0] cur_addr;
    reg [7:0]        beats_rem;
    reg [1:0]        cur_burst;
    reg              wr_err_acc;
    reg              req_valid, req_write;
    reg [9:0] req_addr;
    reg [31:0] req_wdata;
    reg [3:0] req_wstrb;
    wire             req_ready, resp_valid, resp_err;
    wire [31:0] resp_rdata;

    assign s_axi_awready = (st == ST_IDLE);
    assign s_axi_arready = (st == ST_IDLE) & (~s_axi_awvalid);
    assign s_axi_wready  = (st == ST_WR_DATA);

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            st <= ST_IDLE; cur_addr <= 10'd0; beats_rem <= 8'd0; cur_burst <= 2'b01; wr_err_acc <= 1'b0;
            req_valid <= 1'b0; req_write <= 1'b0; req_addr <= 10'd0; req_wdata <= 32'd0; req_wstrb <= 4'd0;
            s_axi_bid <= {ID_W{1'b0}}; s_axi_bresp <= 2'b00; s_axi_bvalid <= 1'b0;
            s_axi_rid <= {ID_W{1'b0}}; s_axi_rdata <= 32'd0; s_axi_rresp <= 2'b00; s_axi_rlast <= 1'b0; s_axi_rvalid <= 1'b0;
        end else begin
            req_valid <= 1'b0;
            case (st)
                ST_IDLE: begin
                    if (s_axi_awvalid) begin
                        s_axi_bid <= s_axi_awid; cur_addr <= s_axi_awaddr; beats_rem <= s_axi_awlen; cur_burst <= s_axi_awburst; wr_err_acc <= 1'b0; st <= ST_WR_DATA;
                    end else if (s_axi_arvalid) begin
                        s_axi_rid <= s_axi_arid; cur_addr <= s_axi_araddr; beats_rem <= s_axi_arlen; cur_burst <= s_axi_arburst; st <= ST_RD_ISSUE;
                    end
                end
                ST_WR_DATA: if (s_axi_wvalid) begin
                    req_valid <= 1'b1; req_write <= 1'b1; req_addr <= cur_addr; req_wdata <= s_axi_wdata; req_wstrb <= s_axi_wstrb; st <= ST_WR_WAIT;
                end
                ST_WR_WAIT: if (resp_valid) begin
                    wr_err_acc <= wr_err_acc | resp_err;
                    if (beats_rem == 8'd0) begin
                        s_axi_bvalid <= 1'b1; s_axi_bresp <= (wr_err_acc | resp_err) ? 2'b10 : 2'b00; st <= ST_WR_RESP;
                    end else begin
                        beats_rem <= beats_rem - 8'd1; if (cur_burst == 2'b01) cur_addr <= cur_addr + 10'd4; st <= ST_WR_DATA;
                    end
                end
                ST_WR_RESP: if (s_axi_bready) begin s_axi_bvalid <= 1'b0; st <= ST_IDLE; end
                ST_RD_ISSUE: begin
                    req_valid <= 1'b1; req_write <= 1'b0; req_addr <= cur_addr; req_wstrb <= {4{1'b1}}; st <= ST_RD_WAIT;
                end
                ST_RD_WAIT: if (resp_valid) begin
                    s_axi_rvalid <= 1'b1; s_axi_rdata <= resp_rdata; s_axi_rresp <= resp_err ? 2'b10 : 2'b00; s_axi_rlast <= (beats_rem == 8'd0); st <= ST_RD_HOLD;
                end
                ST_RD_HOLD: if (s_axi_rready) begin
                    s_axi_rvalid <= 1'b0;
                    if (beats_rem == 8'd0) st <= ST_IDLE;
                    else begin beats_rem <= beats_rem - 8'd1; if (cur_burst == 2'b01) cur_addr <= cur_addr + 10'd4; st <= ST_RD_ISSUE; end
                end
                default: st <= ST_IDLE;
            endcase
        end
    end

    io_hub_regblock u_regblock (
        .clk(s_axi_aclk), .rst_n(s_axi_aresetn),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .hub_ctrl_enable_o(hub_ctrl_enable_o),
        .hub_ctrl_loopback_o(hub_ctrl_loopback_o),
        .hub_ctrl_go_pulse_o(hub_ctrl_go_pulse_o),
        .fifo_cmd_fifo_push_o(fifo_cmd_fifo_push_o),
        .fifo_cmd_fifo_wdata_o(fifo_cmd_fifo_wdata_o),
        .fifo_cmd_fifo_full_i(fifo_cmd_fifo_full_i),
        .fifo_resp_fifo_pop_o(fifo_resp_fifo_pop_o),
        .fifo_resp_fifo_rdata_i(fifo_resp_fifo_rdata_i),
        .fifo_resp_fifo_empty_i(fifo_resp_fifo_empty_i),
        .fifo_stream_fifo_push_o(fifo_stream_fifo_push_o),
        .fifo_stream_fifo_wdata_o(fifo_stream_fifo_wdata_o),
        .fifo_stream_fifo_full_i(fifo_stream_fifo_full_i),
        .fifo_stream_fifo_pop_o(fifo_stream_fifo_pop_o),
        .fifo_stream_fifo_rdata_i(fifo_stream_fifo_rdata_i),
        .fifo_stream_fifo_empty_i(fifo_stream_fifo_empty_i),
        .mem_wave_ram_en_o(mem_wave_ram_en_o),
        .mem_wave_ram_we_o(mem_wave_ram_we_o),
        .mem_wave_ram_addr_o(mem_wave_ram_addr_o),
        .mem_wave_ram_wdata_o(mem_wave_ram_wdata_o),
        .mem_wave_ram_wstrb_o(mem_wave_ram_wstrb_o),
        .mem_wave_ram_rdata_i(mem_wave_ram_rdata_i),
        .mem_wave_ram_err_i(mem_wave_ram_err_i),
        .cnt_pkt_counter_incr_i(cnt_pkt_counter_incr_i),
        .cnt_pkt_counter_decr_i(cnt_pkt_counter_decr_i),
        .cnt_pkt_counter_overflow_o(cnt_pkt_counter_overflow_o),
        .cnt_pkt_counter_val_o(cnt_pkt_counter_val_o),
        .aes_key_128_w0_word0_o(aes_key_128_w0_word0_o),
        .aes_key_128_w1_word1_o(aes_key_128_w1_word1_o),
        .aes_key_128_w2_word2_o(aes_key_128_w2_word2_o),
        .aes_key_128_w3_word3_o(aes_key_128_w3_word3_o)
    );
endmodule
