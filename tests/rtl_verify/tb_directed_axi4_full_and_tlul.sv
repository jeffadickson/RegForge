// =============================================================================
// RegForge Directed Tester 7: Live AMBA AXI4-Full Burst & OpenTitan TileLink-UL
// Exercises io_hub_axi4_full (INCR 4-beat burst, FIXED burst, AWID/ARID echo,
// WLAST/RLAST, SLVERR) AND io_hub_tlul (PutFullData, PutPartialData byte mask,
// Get, a_source->d_source echo, AccessAck/AccessAckData, d_error)!
// =============================================================================
`timescale 1ns/1ps

module tb_directed_axi4_full_and_tlul;
    reg clk = 1'b0, rst_n = 1'b0;
    always #5 clk = ~clk;

    integer pass_cnt = 0, fail_cnt = 0;
    task check(input cond, input [255:0] tag);
        begin
            if (cond) pass_cnt = pass_cnt + 1;
            else begin $display("FAIL [%0s]", tag); fail_cnt = fail_cnt + 1; end
        end
    endtask

    // ---- DUT 1: AMBA AXI4-Full Burst Slave ----
    reg  [3:0]  awid = 0, arid = 0, wstrb = 4'hF;
    reg  [9:0]  awaddr = 0, araddr = 0;
    reg  [7:0]  awlen = 0, arlen = 0;
    reg  [2:0]  awsize = 3'd2, arsize = 3'd2;
    reg  [1:0]  awburst = 2'b01, arburst = 2'b01;
    reg         awvalid = 0, wvalid = 0, wlast = 0, bready = 1, arvalid = 0, rready = 1;
    reg  [31:0] wdata = 0;
    wire        awready, wready, bvalid, arready, rvalid, rlast;
    wire [3:0]  bid, rid;
    wire [1:0]  bresp, rresp;
    wire [31:0] rdata;

    wire        mem_en, mem_we;
    wire [3:0]  mem_addr;
    wire [31:0] mem_wdata;
    wire [3:0]  mem_wstrb;
    reg  [31:0] wave_ram [0:15];
    wire [31:0] mem_rdata = wave_ram[mem_addr];
    always @(posedge clk) if (mem_en && mem_we) wave_ram[mem_addr] <= mem_wdata;

    io_hub_axi4_full #(.ID_W(4)) u_axi4 (
        .s_axi_aclk(clk), .s_axi_aresetn(rst_n),
        .s_axi_awid(awid), .s_axi_awaddr(awaddr), .s_axi_awlen(awlen), .s_axi_awsize(awsize), .s_axi_awburst(awburst),
        .s_axi_awvalid(awvalid), .s_axi_awready(awready),
        .s_axi_wdata(wdata), .s_axi_wstrb(wstrb), .s_axi_wlast(wlast), .s_axi_wvalid(wvalid), .s_axi_wready(wready),
        .s_axi_bid(bid), .s_axi_bresp(bresp), .s_axi_bvalid(bvalid), .s_axi_bready(bready),
        .s_axi_arid(arid), .s_axi_araddr(araddr), .s_axi_arlen(arlen), .s_axi_arsize(arsize), .s_axi_arburst(arburst),
        .s_axi_arvalid(arvalid), .s_axi_arready(arready),
        .s_axi_rid(rid), .s_axi_rdata(rdata), .s_axi_rresp(rresp), .s_axi_rlast(rlast), .s_axi_rvalid(rvalid), .s_axi_rready(rready),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o(),
        .hub_ctrl_enable_o(), .hub_ctrl_loopback_o(), .hub_ctrl_go_pulse_o(),
        .fifo_cmd_fifo_push_o(), .fifo_cmd_fifo_wdata_o(), .fifo_cmd_fifo_full_i(1'b0),
        .fifo_resp_fifo_pop_o(), .fifo_resp_fifo_rdata_i(32'd0), .fifo_resp_fifo_empty_i(1'b1),
        .fifo_stream_fifo_push_o(), .fifo_stream_fifo_wdata_o(), .fifo_stream_fifo_full_i(1'b0),
        .fifo_stream_fifo_pop_o(), .fifo_stream_fifo_rdata_i(32'd0), .fifo_stream_fifo_empty_i(1'b1),
        .mem_wave_ram_en_o(mem_en), .mem_wave_ram_we_o(mem_we), .mem_wave_ram_addr_o(mem_addr),
        .mem_wave_ram_wdata_o(mem_wdata), .mem_wave_ram_wstrb_o(mem_wstrb),
        .mem_wave_ram_rdata_i(mem_rdata), .mem_wave_ram_err_i(1'b0),
        .cnt_pkt_counter_incr_i(1'b0), .cnt_pkt_counter_decr_i(1'b0), .cnt_pkt_counter_overflow_o(), .cnt_pkt_counter_val_o(),
        .aes_key_128_w0_word0_o(), .aes_key_128_w1_word1_o(), .aes_key_128_w2_word2_o(), .aes_key_128_w3_word3_o()
    );

    // ---- DUT 2: OpenTitan TileLink-UL Slave ----
    reg         tl_a_valid = 0, tl_d_ready = 1;
    reg  [2:0]  tl_a_opcode = 0;
    reg  [9:0]  tl_a_address = 0;
    reg  [3:0]  tl_a_mask = 4'hF;
    reg  [31:0] tl_a_data = 0;
    reg  [3:0]  tl_a_source = 0;
    wire        tl_a_ready, tl_d_valid, tl_d_error;
    wire [2:0]  tl_d_opcode;
    wire [31:0] tl_d_data;
    wire [3:0]  tl_d_source;

    io_hub_tlul #(.SRC_W(4)) u_tlul (
        .clk_i(clk), .rst_ni(rst_n),
        .tl_a_valid(tl_a_valid), .tl_a_ready(tl_a_ready), .tl_a_opcode(tl_a_opcode),
        .tl_a_address(tl_a_address), .tl_a_mask(tl_a_mask), .tl_a_data(tl_a_data), .tl_a_source(tl_a_source),
        .tl_d_valid(tl_d_valid), .tl_d_ready(tl_d_ready), .tl_d_opcode(tl_d_opcode),
        .tl_d_data(tl_d_data), .tl_d_source(tl_d_source), .tl_d_error(tl_d_error),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o(),
        .hub_ctrl_enable_o(), .hub_ctrl_loopback_o(), .hub_ctrl_go_pulse_o(),
        .fifo_cmd_fifo_push_o(), .fifo_cmd_fifo_wdata_o(), .fifo_cmd_fifo_full_i(1'b0),
        .fifo_resp_fifo_pop_o(), .fifo_resp_fifo_rdata_i(32'd0), .fifo_resp_fifo_empty_i(1'b1),
        .fifo_stream_fifo_push_o(), .fifo_stream_fifo_wdata_o(), .fifo_stream_fifo_full_i(1'b0),
        .fifo_stream_fifo_pop_o(), .fifo_stream_fifo_rdata_i(32'd0), .fifo_stream_fifo_empty_i(1'b1),
        .mem_wave_ram_en_o(), .mem_wave_ram_we_o(), .mem_wave_ram_addr_o(), .mem_wave_ram_wdata_o(),
        .mem_wave_ram_wstrb_o(), .mem_wave_ram_rdata_i(32'd0), .mem_wave_ram_err_i(1'b0),
        .cnt_pkt_counter_incr_i(1'b0), .cnt_pkt_counter_decr_i(1'b0), .cnt_pkt_counter_overflow_o(), .cnt_pkt_counter_val_o(),
        .aes_key_128_w0_word0_o(), .aes_key_128_w1_word1_o(), .aes_key_128_w2_word2_o(), .aes_key_128_w3_word3_o()
    );

    task tlul_req(
        input [2:0] op, input [9:0] addr, input [3:0] mask, input [31:0] data, input [3:0] src,
        output [2:0] dop, output [31:0] ddata, output [3:0] dsrc, output derr
    );
        begin
            @(negedge clk);
            tl_a_valid = 1; tl_a_opcode = op; tl_a_address = addr; tl_a_mask = mask; tl_a_data = data; tl_a_source = src;
            @(posedge clk);
            while (!tl_a_ready) @(posedge clk);
            @(negedge clk);
            tl_a_valid = 0;
            while (!tl_d_valid) @(posedge clk);
            dop = tl_d_opcode; ddata = tl_d_data; dsrc = tl_d_source; derr = tl_d_error;
            @(posedge clk);
        end
    endtask

    integer b;
    reg [2:0]  t_op;
    reg [31:0] t_data;
    reg [3:0]  t_src;
    reg        t_err;

    initial begin
        $display("=== Directed Tester 7: Live AMBA AXI4-Full Burst & OpenTitan TileLink-UL ===");
        for (b = 0; b < 16; b = b + 1) wave_ram[b] = 32'd0;
        repeat (4) @(posedge clk);
        rst_n = 1'b1;
        repeat (2) @(posedge clk);

        // ---- 1. AXI4-Full: 4-beat INCR Burst Write to WAVE_RAM (0x040..0x04C), AWID=4'hA ----
        @(negedge clk);
        awid = 4'hA; awaddr = 10'h040; awlen = 8'd3; awburst = 2'b01; awvalid = 1'b1;
        @(posedge clk);
        while (!awready) @(posedge clk);
        @(negedge clk); awvalid = 1'b0;

        for (b = 0; b < 4; b = b + 1) begin
            @(negedge clk);
            wvalid = 1'b1; wdata = 32'hA400_0000 + b; wstrb = 4'hF; wlast = (b == 3);
            @(posedge clk);
            while (!wready) @(posedge clk);
            @(negedge clk); wvalid = 1'b0; wlast = 1'b0;
        end
        while (!bvalid) @(posedge clk);
        check(bid == 4'hA && bresp == 2'b00, "AXI4_BURST_WR_BID_OKAY");
        @(posedge clk);

        // ---- 2. AXI4-Full: 4-beat INCR Burst Read from WAVE_RAM (0x040..0x04C), ARID=4'h5 ----
        @(negedge clk);
        arid = 4'h5; araddr = 10'h040; arlen = 8'd3; arburst = 2'b01; arvalid = 1'b1;
        @(posedge clk);
        while (!arready) @(posedge clk);
        @(negedge clk); arvalid = 1'b0;

        for (b = 0; b < 4; b = b + 1) begin
            while (!rvalid) @(posedge clk);
            check(rid == 4'h5 && rresp == 2'b00 && rdata == (32'hA400_0000 + b), "AXI4_BURST_RD_BEAT");
            check(rlast == (b == 3), "AXI4_BURST_RLAST");
            @(posedge clk);
        end

        // ---- 3. AXI4-Full: Unmapped single-beat read -> SLVERR + RLAST ----
        @(negedge clk);
        arid = 4'hC; araddr = 10'h3FC; arlen = 8'd0; arburst = 2'b00; arvalid = 1'b1;
        @(posedge clk);
        while (!arready) @(posedge clk);
        @(negedge clk); arvalid = 1'b0;
        while (!rvalid) @(posedge clk);
        check(rid == 4'hC && rresp == 2'b10 && rlast == 1'b1, "AXI4_UNMAPPED_SLVERR");
        @(posedge clk);

        // ---- 4. TileLink-UL: Get RF_MAGIC_ID (0x0C0? check 0x100) ----
        // PutFullData (op=0) to AES_KEY_128_W0 (0x090) with source=4'h7
        tlul_req(3'd0, 10'h090, 4'hF, 32'h1234_5678, 4'h7, t_op, t_data, t_src, t_err);
        check(t_op == 3'd0 && t_src == 4'h7 && t_err == 1'b0, "TLUL_PUT_FULL_ACK");

        // PutPartialData (op=1) updating ONLY byte 1 (mask=4'b0010) -> 0x1234_AA78, source=4'h9
        tlul_req(3'd1, 10'h090, 4'b0010, 32'h0000_AA00, 4'h9, t_op, t_data, t_src, t_err);
        check(t_op == 3'd0 && t_src == 4'h9 && t_err == 1'b0, "TLUL_PUT_PARTIAL_ACK");

        // Get (op=4) from AES_KEY_128_W0 (0x090), source=4'hB -> AccessAckData (op=1), 0x1234_AA78
        tlul_req(3'd4, 10'h090, 4'hF, 32'd0, 4'hB, t_op, t_data, t_src, t_err);
        check(t_op == 3'd1 && t_src == 4'hB && t_err == 1'b0 && t_data == 32'h1234_AA78, "TLUL_GET_DATA");

        // Get (op=4) from unmapped address 0x3FC -> d_error=1
        tlul_req(3'd4, 10'h3FC, 4'hF, 32'd0, 4'hE, t_op, t_data, t_src, t_err);
        check(t_op == 3'd1 && t_src == 4'hE && t_err == 1'b1, "TLUL_UNMAPPED_ERR");

        $display("=== Directed AXI4-Full & TileLink-UL: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed AXI4-Full / TileLink-UL test FAILED");
        $finish;
    end
endmodule
