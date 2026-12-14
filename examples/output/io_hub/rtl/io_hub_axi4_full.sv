// =============================================================================
// RegForge AMBA AXI4-Full Burst Slave Wrapper: io_hub_axi4_full
// AXI byte addressing, INCR up to 256 beats, FIXED and WRAP up to 16, one outstanding burst.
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
    // The smaller of the 4 KiB AXI page and local byte aperture bounds a burst.
    // Use 16 bits so even 256 beats of the largest AxSIZE cannot wrap the check.
    function automatic invalid_header(
        input [9:0] offset, input [7:0] len, input [2:0] size, input [1:0] burst);
        reg [15:0] first, span, low_mask;
        begin
            first = { 6'd0, offset };
            span = ({8'd0,len} + 16'd1) << size;
            low_mask = (16'd1 << size) - 16'd1;
            invalid_header = (size > 3'd2);
            case (burst)
                2'b00: if (len > 15) invalid_header = 1'b1;
                2'b01: if (((first & ~low_mask) + span) > 16'd1024) invalid_header = 1'b1;
                2'b10: if ((first & low_mask) != 0 || span > 16'd1024 ||
                           !(len == 1 || len == 3 || len == 7 || len == 15)) invalid_header = 1'b1;
                default: invalid_header = 1'b1;
            endcase
        end
    endfunction

    localparam [2:0] ST_IDLE = 3'd0, ST_WR_DATA = 3'd1, ST_WR_WAIT = 3'd2, ST_WR_RESP = 3'd3,
                     ST_RD_ISSUE = 3'd4, ST_RD_WAIT = 3'd5, ST_RD_HOLD = 3'd6, ST_WR_DRAIN = 3'd7;
    localparam [9:0] WORD_MASK = 10'd3;
    reg [2:0] st, cur_size;
    reg [9:0] cur_addr;
    reg [7:0] beats_rem;
    reg [1:0] cur_burst;
    reg [3:0] wrap_len;
    reg bad_header, wr_err_acc, skip_write;
    reg req_valid, req_write;
    reg [9:0] req_addr;
    reg [31:0] req_wdata;
    reg [3:0] req_wstrb;
    wire req_ready, resp_valid, resp_err;
    wire [31:0] resp_rdata;

    // Align the second INCR beat even when the first beat starts mid-transfer.
    // A legal WRAP span is a power of two. Only its low address bits advance.
    wire [9:0] step_bytes = 10'd1 << cur_size;
    wire [9:0] low_mask = step_bytes - 10'd1;
    wire [9:0] increment = (cur_addr & ~low_mask) + step_bytes;
    wire [9:0] wrap_mask = (10'(wrap_len) << cur_size) | low_mask;
    wire [9:0] next_addr = cur_burst == 2'b00 ? cur_addr :
        cur_burst == 2'b10 ? ((cur_addr & ~wrap_mask) | (increment & wrap_mask)) : increment;
    wire [9:0] word_addr = cur_addr & ~WORD_MASK;
    wire [9:0] first_lane = cur_addr & WORD_MASK;
    wire [3:0] lanes;
    assign lanes[0] = first_lane == 0;
    assign lanes[1] = first_lane <= 10'd1 && (first_lane | low_mask) >= 10'd1;
    assign lanes[2] = first_lane <= 10'd2 && (first_lane | low_mask) >= 10'd2;
    assign lanes[3] = first_lane <= 10'd3 && (first_lane | low_mask) >= 10'd3;
    wire [31:0] read_mask = { {8{lanes[3]}}, {8{lanes[2]}}, {8{lanes[1]}}, {8{lanes[0]}} };
    wire bad_write = bad_header || |(s_axi_wstrb & ~lanes) || (s_axi_wlast != (beats_rem == 0));
    wire write_error = wr_err_acc || (!skip_write && resp_err);
    assign s_axi_awready = (st == ST_IDLE);
    assign s_axi_arready = (st == ST_IDLE) && !s_axi_awvalid;
    assign s_axi_wready = (st == ST_WR_DATA) || (st == ST_WR_DRAIN);

    always @(posedge s_axi_aclk or negedge s_axi_aresetn) begin
        if (!s_axi_aresetn) begin
            st <= ST_IDLE; cur_addr <= 0; beats_rem <= 0; cur_burst <= 0; cur_size <= 0;
            wrap_len <= 0; bad_header <= 0; wr_err_acc <= 0; skip_write <= 0;
            req_valid <= 0; req_write <= 0; req_addr <= 0; req_wdata <= 0; req_wstrb <= 0;
            s_axi_bid <= 0; s_axi_bresp <= 0; s_axi_bvalid <= 0;
            s_axi_rid <= 0; s_axi_rdata <= 0; s_axi_rresp <= 0; s_axi_rlast <= 0; s_axi_rvalid <= 0;
        end else begin
            if (req_valid && req_ready) req_valid <= 1'b0;
            case (st)
                ST_IDLE: begin
                    if (s_axi_awvalid) begin
                        s_axi_bid <= s_axi_awid; cur_addr <= s_axi_awaddr; beats_rem <= s_axi_awlen;
                        cur_burst <= s_axi_awburst; cur_size <= s_axi_awsize; wrap_len <= s_axi_awlen[3:0];
                        bad_header <= invalid_header(s_axi_awaddr[9:0], s_axi_awlen, s_axi_awsize, s_axi_awburst);
                        wr_err_acc <= 1'b0; st <= ST_WR_DATA;
                    end else if (s_axi_arvalid) begin
                        s_axi_rid <= s_axi_arid; cur_addr <= s_axi_araddr; beats_rem <= s_axi_arlen;
                        cur_burst <= s_axi_arburst; cur_size <= s_axi_arsize; wrap_len <= s_axi_arlen[3:0];
                        bad_header <= invalid_header(s_axi_araddr[9:0], s_axi_arlen, s_axi_arsize, s_axi_arburst);
                        st <= ST_RD_ISSUE;
                    end
                end
                ST_WR_DATA, ST_WR_DRAIN: if (s_axi_wvalid) begin
                    // Suppress the offending beat and drain to WLAST. Never let
                    // remaining data from a rejected burst spill into the next one.
                    if (st == ST_WR_DRAIN || bad_write) begin
                        if (s_axi_wlast) begin
                            s_axi_bvalid <= 1'b1; s_axi_bresp <= 2'b10; st <= ST_WR_RESP;
                        end else st <= ST_WR_DRAIN;
                    end else begin
                        // Even a zero-strobe write can push a FIFO on the direct port.
                        skip_write <= !(|s_axi_wstrb); req_valid <= |s_axi_wstrb; req_write <= 1'b1;
                        req_addr <= word_addr; req_wdata <= s_axi_wdata; req_wstrb <= s_axi_wstrb;
                        st <= ST_WR_WAIT;
                    end
                end
                ST_WR_WAIT: if (resp_valid || skip_write) begin
                    wr_err_acc <= write_error;
                    if (beats_rem == 0) begin
                        s_axi_bvalid <= 1'b1; s_axi_bresp <= write_error ? 2'b10 : 2'b00; st <= ST_WR_RESP;
                    end else begin
                        beats_rem <= beats_rem - 8'd1; cur_addr <= next_addr; st <= ST_WR_DATA;
                    end
                end
                ST_WR_RESP: if (s_axi_bready) begin s_axi_bvalid <= 1'b0; st <= ST_IDLE; end
                ST_RD_ISSUE: begin
                    req_valid <= !bad_header; req_write <= 1'b0; req_addr <= word_addr;
                    req_wstrb <= lanes; st <= ST_RD_WAIT;
                end
                ST_RD_WAIT: if (resp_valid || bad_header) begin
                    s_axi_rvalid <= 1'b1; s_axi_rdata <= bad_header ? 32'd0 : (resp_rdata & read_mask);
                    s_axi_rresp <= (bad_header || resp_err) ? 2'b10 : 2'b00;
                    s_axi_rlast <= (beats_rem == 0); st <= ST_RD_HOLD;
                end
                ST_RD_HOLD: if (s_axi_rready) begin
                    s_axi_rvalid <= 1'b0;
                    if (beats_rem == 0) st <= ST_IDLE;
                    else begin beats_rem <= beats_rem - 8'd1; cur_addr <= next_addr; st <= ST_RD_ISSUE; end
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
