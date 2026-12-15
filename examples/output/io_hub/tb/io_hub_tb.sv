// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: io_hub_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module io_hub_tb;
`ifdef WAVEFORGE_TAGS
`define RF_WF_CHANNEL \
    reg [63:0] wf_tag = 0, wf_fields = 0; \
    reg [63:0] wf_text3 = 0, wf_text2 = 0, wf_text1 = 0, wf_text0 = 0; \
    time rf_last_tick; \
    task automatic rf_publish(input [15:0] src, input integer ln, input [7:0] code, \
                              input [31:0] payload, input [255:0] caption); \
        reg [15:0] seqno; \
        begin \
            if (ln < 1 || ln > 65535) $fatal(1, "WaveForge source line overflow"); \
            if (wf_tag != 0 && rf_last_tick == $time) $fatal(1, "WaveForge same-tick collision %m"); \
            rf_last_tick = $time; \
            seqno = wf_tag[15:0] + 16'd1; \
            {wf_text3, wf_text2, wf_text1, wf_text0} = caption; \
            wf_fields = {code, 8'h00, seqno, payload}; \
            wf_tag = {code == 0 ? 16'h5746 : 16'h5747, src, ln[15:0], seqno}; \
        end \
    endtask
`define WF_NOTE(S,T) rf_publish(S,`__LINE__,0,0,T)
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`define WF_BEGIN(S,K,T) rf_publish(S,`__LINE__,2,K,T)
`define WF_END(S,K,T) rf_publish(S,`__LINE__,3,K,T)
`define WF_COVER(S,K,T) rf_publish(S,`__LINE__,4,K,T)
`define WF_STATE(S,A,B,T) rf_publish(S,`__LINE__,5,{16'(A),16'(B)},T)
`define WF_CHECKPOINT(S,K,T) rf_publish(S,`__LINE__,6,K,T)
    `RF_WF_CHANNEL
    string rf_wave_path;
    initial begin
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "io_hub_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, io_hub_tb);
    end
`endif
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

    reg               req_valid = 1'b0;
    wire              req_ready;
    reg               req_write = 1'b0;
    reg  [9:0] req_addr  = 10'd0;
    reg  [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = {4{1'b1}};
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;
    wire              irq_fault;
    wire              irq_out;
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    reg               dbg_uart_rx = 1'b1;
    wire              dbg_uart_tx;
    wire tb_hub_ctrl_enable_o;
    wire tb_hub_ctrl_loopback_o;
    wire tb_hub_ctrl_go_pulse;
    wire tb_fifo_cmd_fifo_push; wire [31:0] tb_fifo_cmd_fifo_wdata; reg tb_fifo_cmd_fifo_full = 1'b0;
    wire tb_fifo_resp_fifo_pop; reg [31:0] tb_fifo_resp_fifo_rdata = 32'd0; reg tb_fifo_resp_fifo_empty = 1'b1;
    wire tb_fifo_stream_fifo_push; wire [31:0] tb_fifo_stream_fifo_wdata; reg tb_fifo_stream_fifo_full = 1'b0;
    wire tb_fifo_stream_fifo_pop; reg [31:0] tb_fifo_stream_fifo_rdata = 32'd0; reg tb_fifo_stream_fifo_empty = 1'b1;
    wire tb_mem_wave_ram_en, tb_mem_wave_ram_we; wire [3:0] tb_mem_wave_ram_addr;
    wire [31:0] tb_mem_wave_ram_wdata; wire [3:0] tb_mem_wave_ram_wstrb;
    reg  [31:0] tb_mem_wave_ram_arr [0:15];
    always @(posedge clk) if (tb_mem_wave_ram_we) tb_mem_wave_ram_arr[tb_mem_wave_ram_addr] <= tb_mem_wave_ram_wdata;
    wire [31:0] tb_mem_wave_ram_rdata = tb_mem_wave_ram_arr[tb_mem_wave_ram_addr];
    reg tb_cnt_pkt_counter_incr = 1'b0, tb_cnt_pkt_counter_decr = 1'b0; wire tb_cnt_pkt_counter_ovf; wire [31:0] tb_cnt_pkt_counter_val;
    wire [31:0] tb_aes_key_128_w0_word0_o;
    wire [31:0] tb_aes_key_128_w1_word1_o;
    wire [31:0] tb_aes_key_128_w2_word2_o;
    wire [31:0] tb_aes_key_128_w3_word3_o;

    io_hub_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (
        .clk(clk),
        .rst_n(rst_n),
        .host_req_valid(req_valid), .host_req_ready(req_ready), .host_req_write(req_write),
        .host_req_addr(req_addr), .host_req_wdata(req_wdata), .host_req_wstrb(req_wstrb),
        .host_resp_valid(resp_valid), .host_resp_rdata(resp_rdata), .host_resp_err(resp_err),
        .dbg_uart_rx(dbg_uart_rx), .dbg_uart_tx(dbg_uart_tx),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .hub_ctrl_enable_o(tb_hub_ctrl_enable_o),
        .hub_ctrl_loopback_o(tb_hub_ctrl_loopback_o),
        .hub_ctrl_go_pulse_o(tb_hub_ctrl_go_pulse),
        .fifo_cmd_fifo_push_o(tb_fifo_cmd_fifo_push),
        .fifo_cmd_fifo_wdata_o(tb_fifo_cmd_fifo_wdata),
        .fifo_cmd_fifo_full_i(tb_fifo_cmd_fifo_full),
        .fifo_resp_fifo_pop_o(tb_fifo_resp_fifo_pop),
        .fifo_resp_fifo_rdata_i(tb_fifo_resp_fifo_rdata),
        .fifo_resp_fifo_empty_i(tb_fifo_resp_fifo_empty),
        .fifo_stream_fifo_push_o(tb_fifo_stream_fifo_push),
        .fifo_stream_fifo_wdata_o(tb_fifo_stream_fifo_wdata),
        .fifo_stream_fifo_full_i(tb_fifo_stream_fifo_full),
        .fifo_stream_fifo_pop_o(tb_fifo_stream_fifo_pop),
        .fifo_stream_fifo_rdata_i(tb_fifo_stream_fifo_rdata),
        .fifo_stream_fifo_empty_i(tb_fifo_stream_fifo_empty),
        .mem_wave_ram_en_o(tb_mem_wave_ram_en),
        .mem_wave_ram_we_o(tb_mem_wave_ram_we),
        .mem_wave_ram_addr_o(tb_mem_wave_ram_addr),
        .mem_wave_ram_wdata_o(tb_mem_wave_ram_wdata),
        .mem_wave_ram_wstrb_o(tb_mem_wave_ram_wstrb),
        .mem_wave_ram_rdata_i(tb_mem_wave_ram_rdata),
        .mem_wave_ram_err_i(1'b0),
        .cnt_pkt_counter_incr_i(tb_cnt_pkt_counter_incr),
        .cnt_pkt_counter_decr_i(tb_cnt_pkt_counter_decr),
        .cnt_pkt_counter_overflow_o(tb_cnt_pkt_counter_ovf),
        .cnt_pkt_counter_val_o(tb_cnt_pkt_counter_val),
        .aes_key_128_w0_word0_o(tb_aes_key_128_w0_word0_o),
        .aes_key_128_w1_word1_o(tb_aes_key_128_w1_word1_o),
        .aes_key_128_w2_word2_o(tb_aes_key_128_w2_word2_o),
        .aes_key_128_w3_word3_o(tb_aes_key_128_w3_word3_o)
    );

    reg  [9:0] axil_awaddr = 10'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [9:0] axil_araddr = 10'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    io_hub_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.fifo_cmd_fifo_full_i(1'b0)
        ,.fifo_resp_fifo_rdata_i(32'd0), .fifo_resp_fifo_empty_i(1'b1)
        ,.fifo_stream_fifo_full_i(1'b0)
        ,.fifo_stream_fifo_rdata_i(32'd0), .fifo_stream_fifo_empty_i(1'b1)
        ,.mem_wave_ram_rdata_i(32'd0), .mem_wave_ram_err_i(1'b0)
        ,.cnt_pkt_counter_incr_i(1'b0), .cnt_pkt_counter_decr_i(1'b0)
    );

    reg apb_psel = 1'b0, apb_penable = 1'b0, apb_pwrite = 1'b0;
    reg [9:0] apb_paddr = 10'd0; reg [31:0] apb_pwdata = 32'd0; reg [3:0] apb_pstrb = {4{1'b1}};
    wire [31:0] apb_prdata; wire apb_pready, apb_pslverr;
    wire apb_presetn = rst_n;
    io_hub_apb4 u_apb4 (
        .pclk(clk), .presetn(apb_presetn), .psel(apb_psel), .penable(apb_penable), .pwrite(apb_pwrite),
        .paddr(apb_paddr), .pwdata(apb_pwdata), .pstrb(apb_pstrb), .prdata(apb_prdata), .pready(apb_pready), .pslverr(apb_pslverr),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.fifo_cmd_fifo_full_i(1'b0)
        ,.fifo_resp_fifo_rdata_i(32'd0), .fifo_resp_fifo_empty_i(1'b1)
        ,.fifo_stream_fifo_full_i(1'b0)
        ,.fifo_stream_fifo_rdata_i(32'd0), .fifo_stream_fifo_empty_i(1'b1)
        ,.mem_wave_ram_rdata_i(32'd0), .mem_wave_ram_err_i(1'b0)
        ,.cnt_pkt_counter_incr_i(1'b0), .cnt_pkt_counter_decr_i(1'b0)
    );

    function automatic [31:0] maybe_bswap(input [31:0] val);
        begin
            maybe_bswap = val;
        end
    endfunction

    task check_eq;
        input [255:0] label;
        input [31:0] got, exp;
        begin
            if (got !== exp) begin
                $display("FAIL [%0s]: got=0x%0h exp=0x%0h", label, got, exp);
                fail_cnt = fail_cnt + 1;
            end else pass_cnt = pass_cnt + 1;
        end
    endtask

    task bus_write;
        input [9:0] addr; input [31:0] data; input [3:0] strb; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input [9:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    task axil_write_stalled;
        input [9:0] addr; input [31:0] data; output [1:0] bresp;
        begin
            // Send W before AW AND hold BREADY=0 for 3 cycles to verify backpressure stability!
            @(negedge clk); axil_wdata = maybe_bswap(data); axil_wstrb = {4{1'b1}}; axil_wvalid = 1'b1; axil_bready = 1'b0;
            @(posedge clk); while (!axil_wready) @(posedge clk);
            @(negedge clk); axil_wvalid = 1'b0; axil_awaddr = addr; axil_awvalid = 1'b1;
            @(posedge clk); while (!axil_awready) @(posedge clk);
            @(negedge clk); axil_awvalid = 1'b0;
            while (!axil_bvalid) @(posedge clk);
            repeat (3) begin @(posedge clk); #1; if (!axil_bvalid) fail_cnt = fail_cnt + 1; end
            bresp = axil_bresp;
            @(negedge clk); axil_bready = 1'b1; @(posedge clk); @(negedge clk); axil_bready = 1'b0;
        end
    endtask

    task axil_read_stalled;
        input [9:0] addr; output [31:0] data; output [1:0] rresp;
        begin
            @(negedge clk); axil_araddr = addr; axil_arvalid = 1'b1; axil_rready = 1'b0;
            @(posedge clk); while (!axil_arready) @(posedge clk);
            @(negedge clk); axil_arvalid = 1'b0;
            while (!axil_rvalid) @(posedge clk);
            repeat (3) begin @(posedge clk); #1; if (!axil_rvalid) fail_cnt = fail_cnt + 1; end
            data = maybe_bswap(axil_rdata); rresp = axil_rresp;
            @(negedge clk); axil_rready = 1'b1; @(posedge clk); @(negedge clk); axil_rready = 1'b0;
        end
    endtask

    task apb_read;
        input [9:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); apb_psel = 1'b1; apb_penable = 1'b0; apb_pwrite = 1'b0; apb_paddr = addr;
            @(negedge clk); apb_penable = 1'b1;
            @(posedge clk); while (!apb_pready) @(posedge clk);
            #1; data = maybe_bswap(apb_prdata); err = apb_pslverr;
            @(negedge clk); apb_psel = 1'b0; apb_penable = 1'b0;
        end
    endtask

    localparam integer SIM_CPB = 8;
    function automatic [15:0] tb_crc16(input [15:0] c_in, input [7:0] d);
        reg [15:0] c; integer k;
        begin
            c = c_in ^ {d, 8'h00};
            for (k = 0; k < 8; k = k + 1) c = c[15] ? ({c[14:0], 1'b0} ^ 16'h1021) : {c[14:0], 1'b0};
            tb_crc16 = c;
        end
    endfunction

    task uart_send_byte; input [7:0] b; integer k;
        begin
            dbg_uart_rx = 1'b0; repeat (SIM_CPB) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin dbg_uart_rx = b[k]; repeat (SIM_CPB) @(posedge clk); end
            dbg_uart_rx = 1'b1; repeat (SIM_CPB) @(posedge clk);
        end
    endtask

    task uart_recv_byte; output [7:0] b; integer k, guard;
        begin
            guard = 0;
            while (dbg_uart_tx === 1'b1 && guard < 4000) begin @(posedge clk); guard = guard + 1; end
            repeat (SIM_CPB + SIM_CPB/2) @(posedge clk);
            for (k = 0; k < 8; k = k + 1) begin b[k] = dbg_uart_tx; repeat (SIM_CPB) @(posedge clk); end
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;
    reg [7:0]  ub [0:31]; integer ui; reg [15:0] ucrc;

    initial begin
        $display("=== RegForge Self-Checking TB: io_hub (Schema 0x2078FE33) ===");
        repeat (6) @(posedge clk);
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h100, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
        bus_read(10'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'h2078FE33);
        bus_read(10'h3FC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
        bus_write(10'h0, 32'h3, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_tmr_hub_ctrl.q_a = ~u_top.u_regblock.u_tmr_hub_ctrl.q_a;
        bus_read(10'h0, rd_val, err_flag);
        check_eq("TMR_VOTED_HUB_CTRL", rd_val, 32'h3);
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_HUB_CTRL", u_top.u_regblock.u_tmr_hub_ctrl.q_a, 32'h3);
        // Burst Memory Window test: WAVE_RAM (16 words)
        bus_write(10'h40, 32'h11223344, {4{1'b1}}, err_flag);
        bus_write(10'h7C, 32'h55667788, {4{1'b1}}, err_flag);
        bus_read(10'h40, rd_val, err_flag); check_eq("MEM_WIN_0_WAVE_RAM", rd_val, 32'h11223344);
        bus_read(10'h7C, rd_val, err_flag); check_eq("MEM_WIN_N_WAVE_RAM", rd_val, 32'h55667788);
        // Hardware Counter increment test on PKT_COUNTER
        tb_cnt_pkt_counter_incr = 1'b1; repeat (3) @(posedge clk); @(negedge clk); tb_cnt_pkt_counter_incr = 1'b0;
        bus_read(10'h80, rd_val, err_flag);
        check_eq("CNT_INCR_PKT_COUNTER", rd_val, 32'h3);
        axil_read_stalled(10'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
        axil_write_stalled(10'h90, 32'hCAFE0055, axi_resp);
        check_eq("AXIL_WR_STALL_OK", {30'd0, axi_resp}, 32'd0);
        axil_read_stalled(10'h90, rd_val, axi_resp);
        check_eq("AXIL_WR_STALL_RD", rd_val, 32'hCAFE0055);
        apb_read(10'h100, rd_val, err_flag);
        check_eq("APB4_MAGIC", rd_val, 32'h52464731);
        check_eq("APB4_OKAY", {31'd0, err_flag}, 32'd0);
        // Debug UART RFGP v1: PING + ERR_CRC + READ_REG + HEALTH
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h42); ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h42); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 17; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_PING_ST", {24'd0, ub[7]}, 32'h00);
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'h2078FE33);
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h43); ucrc = tb_crc16(ucrc, 8'h07); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h43); uart_send_byte(8'h07); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 18; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_HEALTH_ST", {24'd0, ub[7]}, 32'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h99); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(8'hFF); uart_send_byte(8'hEE); end
            begin for (ui = 0; ui < 10; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_BAD_CRC", {24'd0, ub[7]}, 32'h01);
        bus_write(10'h84, 32'h1, {4{1'b1}}, err_flag);
        check_eq("ALIAS_WRITE_HUB_CTRL_ALIAS", {31'd0, err_flag}, 32'd0);
        bus_read(10'h0, rd_val, err_flag);
        check_eq("ALIAS_VALUE_HUB_CTRL", rd_val & 32'h1, 32'h1);
        bus_write(10'h0, 32'h0, {4{1'b1}}, err_flag);
        check_eq("ALIAS_WRITE_HUB_CTRL", {31'd0, err_flag}, 32'd0);
        bus_read(10'h84, rd_val, err_flag);
        check_eq("ALIAS_VALUE_HUB_CTRL_ALIAS", rd_val & 32'h1, 32'h0);
        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
`ifdef WAVEFORGE_TAGS
        `WF_CHECKPOINT(1, 1, "Self-check complete");
`endif
        $finish;
    end
endmodule
`ifdef WAVEFORGE_TAGS
`undef WF_NOTE
`undef WF_ASSERT
`undef WF_BEGIN
`undef WF_END
`undef WF_COVER
`undef WF_STATE
`undef WF_CHECKPOINT
`undef RF_WF_CHANNEL
`endif
