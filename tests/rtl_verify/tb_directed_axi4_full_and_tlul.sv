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
    integer lane;
    always @(posedge clk) if (mem_en && mem_we)
        for (lane = 0; lane < 4; lane = lane + 1)
            if (mem_wstrb[lane]) wave_ram[mem_addr][lane*8 +: 8] <= mem_wdata[lane*8 +: 8];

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

    // Monitor accepted requests below the wrapper. Invalid headers, illegal byte
    // enables and framing errors must not reach side-effecting register ports.
    integer issued = 0;
    always @(posedge clk) if (u_axi4.req_valid && u_axi4.req_ready) issued = issued + 1;
    initial begin #200000; $fatal(1, "AXI transaction timeout"); end

    task automatic start_write(input [9:0] addr, input [7:0] len, input [2:0] size, input [1:0] burst);
        begin
            @(negedge clk);
            awid = 4'hB; awaddr = addr; awlen = len; awsize = size; awburst = burst; awvalid = 1;
            bready = 0;
            do @(posedge clk); while (!awready);
            @(negedge clk); awvalid = 0;
        end
    endtask

    task automatic send_beat(input [31:0] data, input [3:0] mask, input last);
        begin
            @(negedge clk); wvalid = 1; wdata = data; wstrb = mask; wlast = last;
            do @(posedge clk); while (!wready);
            @(negedge clk); wvalid = 0; wlast = 0;
        end
    endtask

    task automatic finish_write(input [1:0] status);
        begin
            do @(posedge clk); while (!bvalid);
            repeat (3) begin
                check(bvalid && bid == 4'hB && bresp == status, "AXI_STABLE_B");
                @(posedge clk);
            end
            @(negedge clk); bready = 1;
            @(posedge clk);
        end
    endtask

    task automatic start_read(input [9:0] addr, input [7:0] len, input [2:0] size, input [1:0] burst);
        begin
            @(negedge clk);
            arid = 4'h7; araddr = addr; arlen = len; arsize = size; arburst = burst; arvalid = 1;
            rready = 0;
            do @(posedge clk); while (!arready);
            @(negedge clk); arvalid = 0;
        end
    endtask

    task automatic receive_beat(input [31:0] data, input [1:0] status, input last);
        begin
            do @(posedge clk); while (!rvalid);
            repeat (3) begin
                check(rvalid && rid == 4'h7 && rresp == status && rlast == last && rdata == data, "AXI_STABLE_R");
                @(posedge clk);
            end
            @(negedge clk); rready = 1;
            @(posedge clk);
            @(negedge clk); rready = 0;
        end
    endtask

    integer sample, size, kind, count, bytes, offset, span, base, index, j;
    reg [31:0] expected, seed;
    integer saved;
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

        // WRAP from the last word of a 16-byte region. Verify actual memory
        // indices independently so matching read/write decoder errors cannot pass.
        start_write('h4C, 3, 2, 2);
        send_beat('h44, 'hF, 0); send_beat('h11, 'hF, 0);
        send_beat('h22, 'hF, 0); send_beat('h33, 'hF, 1);
        finish_write(0);
        check(wave_ram[0] == 'h11 && wave_ram[1] == 'h22 && wave_ram[2] == 'h33 && wave_ram[3] == 'h44, "AXI_WRAP_ORDER");
        start_read('h48, 3, 2, 2);
        receive_beat('h33, 0, 0); receive_beat('h44, 0, 0);
        receive_beat('h11, 0, 0); receive_beat('h22, 0, 1);

        // Narrow transfers use the byte address to select actual W/R lanes.
        start_write('h42, 1, 1, 1);
        send_beat('hABCD0000, 'hC, 0); send_beat('h1234, 'h3, 1);
        finish_write(0);
        check(wave_ram[0] == 'hABCD0011 && wave_ram[1] == 'h1234, "AXI_HALFWORD_MASKS");
        start_read('h42, 1, 1, 1);
        receive_beat('hABCD0000, 0, 0); receive_beat('h1234, 0, 1);
        start_read('h43, 1, 0, 1);
        receive_beat('hAB000000, 0, 0); receive_beat('h34, 0, 1);

        // Only the first transfer of an unaligned INCR is partial. FIXED
        // keeps the original lane selection throughout the burst.
        start_write('h41, 1, 1, 0);
        send_beat('hAA00, 'h2, 0); send_beat('hBB00, 'h2, 1);
        finish_write(0);
        check(wave_ram[0] == 'hABCDBB11, "AXI_FIXED");
        start_read('h41, 1, 1, 1);
        receive_beat('hBB00, 0, 0); receive_beat('hABCD0000, 0, 1);

        saved = issued;
        // Rejected writes consume the W stream without changing state.
        start_write('h40, 1, 3, 1);
        send_beat(0, 'hF, 0); send_beat(0, 'hF, 1); finish_write(2);
        start_write('h40, 0, 2, 3); send_beat(0, 'hF, 1); finish_write(2);
        start_write('h41, 0, 0, 1); send_beat(0, 'h1, 1); finish_write(2);
        start_write('h40, 1, 2, 1); send_beat(0, 'hF, 1); finish_write(2);
        start_write('h40, 0, 2, 1); send_beat(0, 'hF, 0);
        repeat (4) begin @(posedge clk); check(!bvalid, "AXI_WAIT_FOR_WLAST"); end
        send_beat(0, 'hF, 1); finish_write(2);
        // All-zero strobes are legal, including on a memory-mapped FIFO.
        start_write('h04, 0, 2, 1); send_beat(0, 0, 1); finish_write(0);

        // Invalid WRAP length, misalignment, oversized beat, reserved type,
        // too many FIXED beats and local aperture crossing must return all beats.
        start_read('h40, 2, 2, 2);
        for (b = 0; b < 3; b = b + 1) receive_beat(0, 2, b == 2);
        start_read('h41, 1, 1, 2); receive_beat(0, 2, 0); receive_beat(0, 2, 1);
        start_read('h40, 0, 3, 1); receive_beat(0, 2, 1);
        start_read('h40, 0, 2, 3); receive_beat(0, 2, 1);
        start_read('h40, 16, 2, 0);
        for (b = 0; b < 17; b = b + 1) receive_beat(0, 2, b == 16);
        start_read('h3FC, 1, 2, 1);
        receive_beat(0, 2, 0); receive_beat(0, 2, 1);
        check(issued == saved, "AXI_INVALID_NO_DIRECT_REQUEST");

        // Verify recovery after rejected transactions.
        start_read('h40, 0, 2, 1); receive_beat('hABCDBB11, 0, 1);

        // Fill 64 distinct bytes. Compare the wrapper with arithmetic on
        // byte indices, including the first partial beat of unaligned reads.
        start_write('h40, 15, 2, 1);
        for (b = 0; b < 16; b = b + 1)
            send_beat(32'h04030201 + b * 32'h04040404, 'hF, b == 15);
        finish_write(0);
        seed = 32'd49004;
        for (sample = 0; sample < 54; sample = sample + 1) begin
            seed = seed ^ (seed << 13); seed = seed ^ (seed >> 17); seed = seed ^ (seed << 5);
            size = sample % 3;
            kind = (sample / 3) % 3;
            count = 1 << (1 + (sample / 9) % 3);
            bytes = 1 << size;
            offset = seed % 32;
            if (kind == 2) offset = (offset / bytes) * bytes;
            span = count * bytes;
            base = (offset / span) * span;
            start_read('h40 + offset, count - 1, size, kind);
            for (b = 0; b < count; b = b + 1) begin
                index = offset;
                if (kind == 1 && b != 0) index = (offset / bytes + b) * bytes;
                if (kind == 2) index = base + (offset - base + b * bytes) % span;
                expected = 0;
                for (j = index; j < (index / bytes + 1) * bytes; j = j + 1)
                    expected[(j % 4) * 8 +: 8] = j + 1;
                receive_beat(expected, 0, b == count - 1);
            end
        end

        // A full-length invalid INCR must still return exactly 256 responses.
        saved = issued;
        start_read('h40, 255, 2, 1);
        for (b = 0; b < 256; b = b + 1) receive_beat(0, 2, b == 255);
        check(issued == saved, "AXI_256_INVALID_APERTURE");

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
