// =============================================================================
// RegForge OpenTitan TileLink-UL Slave Wrapper: io_hub_tlul
// Opcodes: A-ch PutFullData=0, PutPartialData=1, Get=4 | D-ch AccessAck=0, AccessAckData=1
// =============================================================================
`timescale 1ns/1ps

module io_hub_tlul #(
    parameter integer SRC_W = 4
) (
    input  wire                  clk_i,
    input  wire                  rst_ni,
    input  wire                  tl_a_valid,
    output wire                  tl_a_ready,
    input  wire [2:0]            tl_a_opcode,
    input  wire [9:0]           tl_a_address,
    input  wire [3:0]           tl_a_mask,
    input  wire [31:0]           tl_a_data,
    input  wire [SRC_W-1:0]      tl_a_source,
    output reg                   tl_d_valid,
    input  wire                  tl_d_ready,
    output reg  [2:0]            tl_d_opcode,
    output reg  [31:0]           tl_d_data,
    output reg  [SRC_W-1:0]      tl_d_source,
    output reg                   tl_d_error,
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
    wire req_ready, resp_valid, resp_err;
    wire [31:0] resp_rdata;
    reg  inflight, was_read;
    reg  [SRC_W-1:0] src_lat;
    wire is_wr = (tl_a_opcode == 3'd0) || (tl_a_opcode == 3'd1);
    wire is_rd = (tl_a_opcode == 3'd4);
    assign tl_a_ready = (~inflight) & (~tl_d_valid) & req_ready;
    wire req_valid = tl_a_valid & tl_a_ready & (is_wr | is_rd);

    always @(posedge clk_i or negedge rst_ni) begin
        if (!rst_ni) begin
            inflight <= 1'b0; was_read <= 1'b0; src_lat <= {SRC_W{1'b0}};
            tl_d_valid <= 1'b0; tl_d_opcode <= 3'd0; tl_d_data <= 32'd0; tl_d_source <= {SRC_W{1'b0}}; tl_d_error <= 1'b0;
        end else begin
            if (tl_d_valid && tl_d_ready) tl_d_valid <= 1'b0;
            if (tl_a_valid && tl_a_ready) begin
                if (is_wr || is_rd) begin
                    inflight <= 1'b1; was_read <= is_rd; src_lat <= tl_a_source;
                end else begin
                    tl_d_valid <= 1'b1; tl_d_opcode <= 3'd0; tl_d_data <= 32'd0; tl_d_source <= tl_a_source; tl_d_error <= 1'b1;
                end
            end
            if (resp_valid && inflight) begin
                inflight <= 1'b0; tl_d_valid <= 1'b1; tl_d_opcode <= was_read ? 3'd1 : 3'd0;
                tl_d_data <= resp_rdata; tl_d_source <= src_lat; tl_d_error <= resp_err;
            end
        end
    end

    io_hub_regblock u_regblock (
        .clk(clk_i), .rst_n(rst_ni),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(is_wr), .req_addr(tl_a_address), .req_wdata(tl_a_data), .req_wstrb(tl_a_mask),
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
