// =============================================================================
// RegForge AXI4-Lite <-> RISC / OBI Native Bus Adapter: io_hub_axi_to_risc
// Bridges AMBA AXI4-Lite transactions cleanly to a simple RISC CPU data bus:
//   risc_req_o / risc_gnt_i / risc_we_o / risc_be_o / risc_addr_o /
//   risc_wdata_o / risc_rvalid_i / risc_rdata_i / risc_err_i
// =============================================================================
`timescale 1ns/1ps

module io_hub_axi_to_risc (
    input  wire                  clk,
    input  wire                  rst_n,
    // AMBA AXI4-Lite Slave Interface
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
    // Simple RISC / OBI Native Bus Master Interface
    output wire                  risc_req_o,
    input  wire                  risc_gnt_i,
    output wire                  risc_we_o,
    output wire [3:0]           risc_be_o,
    output wire [9:0]           risc_addr_o,
    output wire [31:0]           risc_wdata_o,
    input  wire                  risc_rvalid_i,
    input  wire [31:0]           risc_rdata_i,
    input  wire                  risc_err_i
);
    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};

    reg               aw_hold; reg [9:0] aw_addr_r;
    reg               w_hold;  reg [31:0] w_data_r; reg [3:0] w_strb_r;
    reg               wr_inflight, rd_inflight;
    reg ar_hold; reg [9:0] ar_addr_r;
    reg read_wait;

    wire aw_avail = aw_hold | s_axi_awvalid;
    wire w_avail  = w_hold  | s_axi_wvalid;
    wire can_wr   = (~read_wait) & aw_avail & w_avail & (~wr_inflight) & (~rd_inflight) & (~s_axi_bvalid);
    wire can_rd   = (ar_hold | s_axi_arvalid) & (~can_wr) & (~wr_inflight) & (~rd_inflight) & (~s_axi_rvalid);

    assign s_axi_awready = (~aw_hold) & (~wr_inflight) & (~s_axi_bvalid);
    assign s_axi_wready  = (~w_hold)  & (~wr_inflight) & (~s_axi_bvalid);
    assign s_axi_arready = (~ar_hold) & (~rd_inflight) & (~s_axi_rvalid);
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            ar_hold <= 1'b0;
            ar_addr_r <= '0;
        end else if (can_rd && risc_gnt_i) begin
            ar_hold <= 1'b0;
        end else if (s_axi_arvalid && s_axi_arready) begin
            ar_hold <= 1'b1;
            ar_addr_r <= s_axi_araddr;
        end
    end

    assign risc_req_o   = can_wr | can_rd;
    assign risc_we_o    = can_wr;
    assign risc_addr_o  = can_wr ? (aw_hold ? aw_addr_r : s_axi_awaddr) : (ar_hold ? ar_addr_r : s_axi_araddr);
    assign risc_wdata_o = w_hold ? w_data_r : s_axi_wdata;
    assign risc_be_o    = can_wr ? (w_hold ? w_strb_r : s_axi_wstrb) : {4{1'b1}};

    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            aw_hold <= 1'b0; aw_addr_r <= 10'd0;
            w_hold  <= 1'b0; w_data_r  <= 32'd0; w_strb_r <= 4'd0;
            wr_inflight <= 1'b0; rd_inflight <= 1'b0; read_wait <= 1'b0;
            s_axi_bvalid <= 1'b0; s_axi_bresp <= 2'b00;
            s_axi_rvalid <= 1'b0; s_axi_rdata <= 32'd0; s_axi_rresp <= 2'b00;
        end else begin
            if (s_axi_bvalid && s_axi_bready) s_axi_bvalid <= 1'b0;
            if (s_axi_rvalid && s_axi_rready) s_axi_rvalid <= 1'b0;
            if (can_wr && risc_gnt_i) begin
                aw_hold <= 1'b0; w_hold <= 1'b0; wr_inflight <= 1'b1;
            end else begin
                if (s_axi_awvalid && s_axi_awready) begin aw_hold <= 1'b1; aw_addr_r <= s_axi_awaddr; end
                if (s_axi_wvalid  && s_axi_wready)  begin w_hold  <= 1'b1; w_data_r  <= s_axi_wdata; w_strb_r <= s_axi_wstrb; end
            end
            read_wait <= can_rd && !risc_gnt_i;
            if (can_rd && risc_gnt_i) rd_inflight <= 1'b1;
            if (risc_rvalid_i) begin
                if (wr_inflight && !s_axi_bvalid) begin
                    wr_inflight <= 1'b0; s_axi_bvalid <= 1'b1; s_axi_bresp <= risc_err_i ? 2'b10 : 2'b00;
                end else if (rd_inflight && !s_axi_rvalid) begin
                    rd_inflight <= 1'b0; s_axi_rvalid <= 1'b1; s_axi_rdata <= risc_rdata_i; s_axi_rresp <= risc_err_i ? 2'b10 : 2'b00;
                end
            end
        end
    end
endmodule

module io_hub_risc_slave (
    input  wire                  clk,
    input  wire                  rst_n,
    // RISC / OBI Native Bus Slave Interface,
    input  wire                  risc_req_i,
    output wire                  risc_gnt_o,
    input  wire                  risc_we_i,
    input  wire [3:0]           risc_be_i,
    input  wire [9:0]           risc_addr_i,
    input  wire [31:0]           risc_wdata_i,
    output wire                  risc_rvalid_o,
    output wire [31:0]           risc_rdata_o,
    output wire                  risc_err_o,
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
    io_hub_regblock u_regblock (
        .clk(clk), .rst_n(rst_n),
        .req_valid(risc_req_i), .req_ready(risc_gnt_o), .req_write(risc_we_i),
        .req_addr(risc_addr_i), .req_wdata(risc_wdata_i), .req_wstrb(risc_be_i),
        .resp_valid(risc_rvalid_o), .resp_rdata(risc_rdata_o), .resp_err(risc_err_o),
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
