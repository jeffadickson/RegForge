// =============================================================================
// RegForge Directed Tester 6: AXI-to-RISC, Wishbone B4, 4-Wire SPI Slave,
// External Off-Chip SPI Master Adapter, Hardware FIFOs & Burst Memory Window!
// =============================================================================
`timescale 1ns/1ps

module tb_directed_adapters_fifo_mem;
    integer pass_cnt = 0;
    integer fail_cnt = 0;

    reg clk = 1'b0, rst_n = 1'b0;
    always #5 clk = ~clk;

    task check;
        input cond; input [255:0] msg;
        begin
            if (cond !== 1'b1) begin $display("FAIL: %0s", msg); fail_cnt = fail_cnt + 1; end
            else pass_cnt = pass_cnt + 1;
        end
    endtask

    // -------------------------------------------------------------------------
    // 1. AXI4-Lite -> io_hub_axi_to_risc -> io_hub_risc_slave (FIFOs + WAVE_RAM!)
    // -------------------------------------------------------------------------
    reg  [9:0] awaddr = 0, araddr = 0;
    reg        awvalid = 0, wvalid = 0, arvalid = 0, bready = 0, rready = 0;
    reg [31:0] wdata = 0; reg [3:0] wstrb = 4'hF;
    wire       awready, wready, bvalid, arready, rvalid;
    wire [1:0] bresp, rresp;
    wire [31:0] rdata;

    wire       risc_req, risc_gnt, risc_we, risc_rvalid, risc_err;
    wire [3:0] risc_be; wire [9:0] risc_addr; wire [31:0] risc_wdata, risc_rdata;

    io_hub_axi_to_risc u_axi2risc (
        .clk(clk), .rst_n(rst_n),
        .s_axi_awaddr(awaddr), .s_axi_awprot(3'b0), .s_axi_awvalid(awvalid), .s_axi_awready(awready),
        .s_axi_wdata(wdata), .s_axi_wstrb(wstrb), .s_axi_wvalid(wvalid), .s_axi_wready(wready),
        .s_axi_bresp(bresp), .s_axi_bvalid(bvalid), .s_axi_bready(bready),
        .s_axi_araddr(araddr), .s_axi_arprot(3'b0), .s_axi_arvalid(arvalid), .s_axi_arready(arready),
        .s_axi_rdata(rdata), .s_axi_rresp(rresp), .s_axi_rvalid(rvalid), .s_axi_rready(rready),
        .risc_req_o(risc_req), .risc_gnt_i(risc_gnt), .risc_we_o(risc_we), .risc_be_o(risc_be),
        .risc_addr_o(risc_addr), .risc_wdata_o(risc_wdata),
        .risc_rvalid_i(risc_rvalid), .risc_rdata_i(risc_rdata), .risc_err_i(risc_err)
    );

    // Behavioral 4-entry TX FIFO, RX FIFO, and 16-word WAVE_RAM SRAM
    wire        cmd_push; wire [31:0] cmd_wdata;
    reg  [31:0] cmd_fifo_mem [0:3]; reg [2:0] cmd_cnt = 0;
    wire        cmd_full = (cmd_cnt == 3'd4);
    always @(posedge clk) if (cmd_push) begin cmd_fifo_mem[cmd_cnt[1:0]] <= cmd_wdata; cmd_cnt <= cmd_cnt + 1; end

    wire        resp_pop;
    reg  [31:0] resp_fifo_mem [0:3]; reg [2:0] resp_rd_idx = 0, resp_wr_idx = 0;
    wire        resp_empty = (resp_rd_idx == resp_wr_idx);
    wire [31:0] resp_rdata_w = resp_fifo_mem[resp_rd_idx[1:0]];
    always @(posedge clk) if (resp_pop) resp_rd_idx <= resp_rd_idx + 1;

    wire        st_push, st_pop; wire [31:0] st_wdata;
    reg  [31:0] st_reg = 0; reg st_has = 0;
    always @(posedge clk) begin
        if (st_push) begin st_reg <= st_wdata; st_has <= 1'b1; end
        else if (st_pop) st_has <= 1'b0;
    end

    wire        mem_en, mem_we; wire [3:0] mem_addr; wire [31:0] mem_wdata; wire [3:0] mem_wstrb;
    reg  [31:0] wave_sram [0:15];
    always @(posedge clk) if (mem_we) wave_sram[mem_addr] <= mem_wdata;
    wire [31:0] wave_rdata = wave_sram[mem_addr];

    io_hub_risc_slave u_risc (
        .clk(clk), .rst_n(rst_n),
        .risc_req_i(risc_req), .risc_gnt_o(risc_gnt), .risc_we_i(risc_we), .risc_be_i(risc_be),
        .risc_addr_i(risc_addr), .risc_wdata_i(risc_wdata),
        .risc_rvalid_o(risc_rvalid), .risc_rdata_o(risc_rdata), .risc_err_o(risc_err),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o(),
        .hub_ctrl_enable_o(), .hub_ctrl_loopback_o(), .hub_ctrl_go_pulse_o(),
        .fifo_cmd_fifo_push_o(cmd_push), .fifo_cmd_fifo_wdata_o(cmd_wdata), .fifo_cmd_fifo_full_i(cmd_full),
        .fifo_resp_fifo_pop_o(resp_pop), .fifo_resp_fifo_rdata_i(resp_rdata_w), .fifo_resp_fifo_empty_i(resp_empty),
        .fifo_stream_fifo_push_o(st_push), .fifo_stream_fifo_wdata_o(st_wdata), .fifo_stream_fifo_full_i(st_has),
        .fifo_stream_fifo_pop_o(st_pop), .fifo_stream_fifo_rdata_i(st_reg), .fifo_stream_fifo_empty_i(~st_has),
        .mem_wave_ram_en_o(mem_en), .mem_wave_ram_we_o(mem_we), .mem_wave_ram_addr_o(mem_addr),
        .mem_wave_ram_wdata_o(mem_wdata), .mem_wave_ram_wstrb_o(mem_wstrb),
        .mem_wave_ram_rdata_i(wave_rdata), .mem_wave_ram_err_i(1'b0),
        .cnt_pkt_counter_incr_i(1'b0), .cnt_pkt_counter_decr_i(1'b0), .cnt_pkt_counter_overflow_o(), .cnt_pkt_counter_val_o(),
        .aes_key_128_w0_word0_o(), .aes_key_128_w1_word1_o(), .aes_key_128_w2_word2_o(), .aes_key_128_w3_word3_o()
    );

    // -------------------------------------------------------------------------
    // 2. Wishbone B4 Slave
    // -------------------------------------------------------------------------
    reg wb_cyc = 0, wb_stb = 0, wb_we = 0; reg [9:0] wb_adr = 0; reg [31:0] wb_dat_i = 0;
    wire [31:0] wb_dat_o; wire wb_ack, wb_err;
    io_hub_wishbone u_wb (
        .wb_clk_i(clk), .wb_rst_i(~rst_n), .wb_cyc_i(wb_cyc), .wb_stb_i(wb_stb), .wb_we_i(wb_we),
        .wb_adr_i(wb_adr), .wb_dat_i(wb_dat_i), .wb_sel_i(4'hF), .wb_dat_o(wb_dat_o), .wb_ack_o(wb_ack), .wb_err_o(wb_err),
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

    // -------------------------------------------------------------------------
    // 3. 4-Wire SPI Mode 0 Slave -> io_hub_regblock
    // -------------------------------------------------------------------------
    reg spi_sclk = 0, spi_cs_n = 1, spi_mosi = 0; wire spi_miso;
    wire s_rv, s_rr, s_rw, s_rspv, s_rspe; wire [9:0] s_ra; wire [31:0] s_rwd, s_rrd; wire [3:0] s_rws;
    io_hub_spi_slave u_spi (
        .clk(clk), .rst_n(rst_n), .spi_sclk(spi_sclk), .spi_cs_n(spi_cs_n), .spi_mosi(spi_mosi), .spi_miso(spi_miso),
        .req_valid(s_rv), .req_ready(s_rr), .req_write(s_rw), .req_addr(s_ra), .req_wdata(s_rwd), .req_wstrb(s_rws),
        .resp_valid(s_rspv), .resp_rdata(s_rrd), .resp_err(s_rspe)
    );
    io_hub_regblock u_spi_regs (
        .clk(clk), .rst_n(rst_n),
        .req_valid(s_rv), .req_ready(s_rr), .req_write(s_rw), .req_addr(s_ra), .req_wdata(s_rwd), .req_wstrb(s_rws),
        .resp_valid(s_rspv), .resp_rdata(s_rrd), .resp_err(s_rspe),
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

    // -------------------------------------------------------------------------
    // 4. External Off-Chip SPI Master Adapter + Behavioral Off-Chip SPI Slave
    // -------------------------------------------------------------------------
    reg ext_req_v = 0, ext_req_w = 0; reg [9:0] ext_req_a = 0; reg [31:0] ext_req_d = 0;
    wire ext_req_r, ext_rsp_v, ext_rsp_e; wire [31:0] ext_rsp_d;
    wire ext_cs_n, ext_sclk, ext_mosi;
    reg [31:0] offchip_miso_word = 32'hCAFE_BEEF;
    reg [39:0] offchip_rx = 0;
    reg [5:0]  offchip_cnt = 0;
    wire ext_miso = (offchip_cnt >= 6'd8) ? offchip_miso_word[39 - offchip_cnt] : 1'b0;
    always @(posedge ext_sclk or posedge ext_cs_n) begin
        if (ext_cs_n) offchip_cnt <= 6'd0;
        else begin offchip_rx <= {offchip_rx[38:0], ext_mosi}; offchip_cnt <= offchip_cnt + 6'd1; end
    end
    io_hub_ext_chip_adapter #(.CLK_DIV(2)) u_ext (
        .clk(clk), .rst_n(rst_n),
        .req_valid(ext_req_v), .req_ready(ext_req_r), .req_write(ext_req_w),
        .req_addr(ext_req_a), .req_wdata(ext_req_d), .req_wstrb(4'hF),
        .resp_valid(ext_rsp_v), .resp_rdata(ext_rsp_d), .resp_err(ext_rsp_e),
        .ext_cs_n(ext_cs_n), .ext_sclk(ext_sclk), .ext_mosi(ext_mosi), .ext_miso(ext_miso)
    );

    // Helper tasks
    task axi_wr; input [9:0] a; input [31:0] d; output [1:0] r;
        begin
            @(negedge clk); awaddr=a; awvalid=1; wdata=d; wstrb=4'hF; wvalid=1; bready=1;
            @(posedge clk); while(!awready) @(posedge clk);
            @(negedge clk); awvalid=0; wvalid=0;
            while(!bvalid) begin @(posedge clk); #1; end
            r = bresp; @(negedge clk); bready=0;
        end
    endtask

    task axi_rd; input [9:0] a; output [31:0] d; output [1:0] r;
        begin
            @(negedge clk); araddr=a; arvalid=1; rready=1;
            @(posedge clk); while(!arready) @(posedge clk);
            @(negedge clk); arvalid=0;
            while(!rvalid) begin @(posedge clk); #1; end
            d = rdata; r = rresp; @(negedge clk); rready=0;
        end
    endtask

    task spi_xfer_byte; input [7:0] tx; output [7:0] rx; integer k;
        begin
            for (k = 7; k >= 0; k = k - 1) begin
                spi_mosi = tx[k];
                repeat (4) @(posedge clk);
                spi_sclk = 1'b1;
                repeat (4) @(posedge clk);
                rx[k] = spi_miso;
                spi_sclk = 1'b0;
            end
        end
    endtask

    reg [31:0] rd; reg [1:0] resp; reg [7:0] sb0, sb1, sb2, sb3, sdum; integer i;

    initial begin
        $display("=== Directed Tester 6: AXI-to-RISC, Wishbone, SPI Slave, Ext Chip, FIFOs & Burst Mem ===");
        repeat (5) @(posedge clk); rst_n = 1'b1; repeat (5) @(posedge clk);

        // 1. AXI4-Lite -> RISC Bus -> RegBlock: Read Magic + Test TX/RX/BI FIFOs!
        axi_rd(10'h100, rd, resp); check(rd == 32'h5246_4731 && resp == 2'b00, "AXI2RISC_MAGIC_OK");

        // TX FIFO: push 4 words OK, 5th returns SLVERR!
        for (i = 0; i < 4; i = i + 1) begin
            axi_wr(10'h004, 32'hA000_0000 + i, resp);
            check(resp == 2'b00, "FIFO_TX_PUSH_OK");
        end
        axi_wr(10'h004, 32'hDEAD_0005, resp); check(resp == 2'b10, "FIFO_TX_FULL_SLVERR");
        check(cmd_fifo_mem[0] == 32'hA000_0000 && cmd_fifo_mem[3] == 32'hA000_0003, "FIFO_TX_DATA_EXACT");

        // RX FIFO: read when empty -> SLVERR; load 2 words -> pop both cleanly!
        axi_rd(10'h008, rd, resp); check(resp == 2'b10, "FIFO_RX_EMPTY_SLVERR");
        resp_fifo_mem[0] = 32'h1111_AAAA; resp_fifo_mem[1] = 32'h2222_BBBB; resp_wr_idx = 3'd2;
        axi_rd(10'h008, rd, resp); check(resp == 2'b00 && rd == 32'h1111_AAAA, "FIFO_RX_POP0");
        axi_rd(10'h008, rd, resp); check(resp == 2'b00 && rd == 32'h2222_BBBB, "FIFO_RX_POP1");
        axi_rd(10'h008, rd, resp); check(resp == 2'b10, "FIFO_RX_EMPTY_AGAIN");

        // Bidirectional FIFO: push then pop at same address 0x00C
        axi_wr(10'h00C, 32'h55AA_9966, resp); check(resp == 2'b00, "FIFO_BI_PUSH");
        axi_rd(10'h00C, rd, resp); check(resp == 2'b00 && rd == 32'h55AA_9966, "FIFO_BI_POP");

        // Burst Memory Window WAVE_RAM (16 words @ 0x040..0x07C) + Alias (0x084 -> HUB_CTRL) + 128-bit Wide AES Key (0x090..0x09C)!
        for (i = 0; i < 16; i = i + 1) begin
            axi_wr(10'h040 + (i * 4), 32'hBEEF_0000 + i, resp);
            check(resp == 2'b00, "MEM_WIN_WR");
        end
        for (i = 0; i < 16; i = i + 1) begin
            axi_rd(10'h040 + (i * 4), rd, resp);
            check(resp == 2'b00 && rd == (32'hBEEF_0000 + i), "MEM_WIN_RD");
        end
        axi_rd(10'h088, rd, resp); check(resp == 2'b10, "MEM_WIN_OOB_SLVERR");

        // Zero-Flop Register Alias: write via HUB_CTRL_ALIAS (0x084), read via HUB_CTRL (0x000)!
        axi_wr(10'h084, 32'h0000_0003, resp); check(resp == 2'b00, "ALIAS_WRITE_OK");
        axi_rd(10'h000, rd, resp); check(resp == 2'b00 && rd == 32'h0000_0003, "ALIAS_SHARED_STORAGE");

        // 128-bit Wide Register (4 words @ 0x090..0x09C)
        for (i = 0; i < 4; i = i + 1) begin
            axi_wr(10'h090 + (i * 4), 32'hCAFE_0000 + i, resp);
            check(resp == 2'b00, "WIDE128_WR");
        end
        axi_rd(10'h09C, rd, resp); check(resp == 2'b00 && rd == 32'hCAFE_0003, "WIDE128_RD_W3");

        // 2. Wishbone B4 Slave Read Magic ID
        @(negedge clk); wb_cyc = 1; wb_stb = 1; wb_we = 0; wb_adr = 10'h100;
        while (!wb_ack) begin @(posedge clk); #1; end
        check(wb_dat_o == 32'h5246_4731 && !wb_err, "WISHBONE_MAGIC_OK");
        @(negedge clk); wb_cyc = 0; wb_stb = 0;

        // 3. 4-Wire SPI Mode 0 Slave: Write HUB_CTRL (0x000) = 0x0000_0003 then Readback!
        spi_cs_n = 1'b0; repeat (4) @(posedge clk);
        spi_xfer_byte(8'h02, sdum); spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h00, sdum);
        spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h03, sdum);
        repeat (6) @(posedge clk); spi_cs_n = 1'b1; repeat (8) @(posedge clk);

        spi_cs_n = 1'b0; repeat (4) @(posedge clk);
        spi_xfer_byte(8'h03, sdum); spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h00, sdum); spi_xfer_byte(8'h00, sdum);
        spi_xfer_byte(8'h00, sb3); spi_xfer_byte(8'h00, sb2); spi_xfer_byte(8'h00, sb1); spi_xfer_byte(8'h00, sb0);
        repeat (6) @(posedge clk); spi_cs_n = 1'b1;
        check({sb3, sb2, sb1, sb0} == 32'h0000_0003, "SPI_SLAVE_WR_RD_EXACT");

        // 4. External Off-Chip SPI Master Adapter: Shift out write & capture MISO word 0xCAFE_BEEF!
        @(negedge clk); ext_req_v = 1'b1; ext_req_w = 1'b0; ext_req_a = 10'h015; ext_req_d = 32'h1234_5678;
        @(posedge clk); @(negedge clk); ext_req_v = 1'b0;
        while (!ext_rsp_v) begin @(posedge clk); #1; end
        check(ext_rsp_d == 32'hCAFE_BEEF && !ext_rsp_e, "EXT_CHIP_SPI_MASTER_MISO_OK");
        check(offchip_rx[39:32] == 8'h95, "EXT_CHIP_SPI_MASTER_CMD_ADDR_OK");

        $display("=== Directed Adapters/FIFO/MemWindow: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed Adapters/FIFO/MemWindow test FAILED");
        $finish;
    end
endmodule
