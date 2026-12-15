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

`ifdef WAVEFORGE_TAGS
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_check(S,`__LINE__,(V),T)
`endif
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

    // Sample all FIFO strobes together to catch unintended transfers on other ports.
    reg [3:0] fifo_sampled_controls;
    reg [31:0] tb_fifo_cmd_fifo_sampled_wdata;
    reg [31:0] tb_fifo_stream_fifo_sampled_wdata;
    always @(posedge clk) if (req_valid && req_ready) begin
        fifo_sampled_controls <= {tb_fifo_cmd_fifo_push, tb_fifo_resp_fifo_pop, tb_fifo_stream_fifo_push, tb_fifo_stream_fifo_pop};
        tb_fifo_cmd_fifo_sampled_wdata <= tb_fifo_cmd_fifo_wdata;
        tb_fifo_stream_fifo_sampled_wdata <= tb_fifo_stream_fifo_wdata;
    end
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
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_MAGIC_ID");
`endif
        bus_read(10'h104, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'h2078FE33);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_SCHEMA_HASH");
`endif
        bus_read(10'h3FC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(10'h0, 32'h3, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_tmr_hub_ctrl.q_a = ~u_top.u_regblock.u_tmr_hub_ctrl.q_a;
        bus_read(10'h0, rd_val, err_flag);
        check_eq("TMR_VOTED_HUB_CTRL", rd_val, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_VOTED_HUB_CTRL");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_HUB_CTRL", u_top.u_regblock.u_tmr_hub_ctrl.q_a, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_SCRUBBED_HUB_CTRL");
`endif
        // Burst Memory Window test: WAVE_RAM (16 words)
        bus_write(10'h40, 32'h11223344, {4{1'b1}}, err_flag);
        bus_write(10'h7C, 32'h55667788, {4{1'b1}}, err_flag);
        bus_read(10'h40, rd_val, err_flag); check_eq("MEM_WIN_0_WAVE_RAM", rd_val, 32'h11223344);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MEM_WIN_0_WAVE_RAM");
`endif
        bus_read(10'h7C, rd_val, err_flag); check_eq("MEM_WIN_N_WAVE_RAM", rd_val, 32'h55667788);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "MEM_WIN_N_WAVE_RAM");
`endif
        // Hardware Counter increment test on PKT_COUNTER
        tb_cnt_pkt_counter_incr = 1'b1; repeat (3) @(posedge clk); @(negedge clk); tb_cnt_pkt_counter_incr = 1'b0;
        bus_read(10'h80, rd_val, err_flag);
        check_eq("CNT_INCR_PKT_COUNTER", rd_val, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CNT_INCR_PKT_COUNTER");
`endif
        axil_read_stalled(10'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_MAGIC");
`endif
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_OKAY");
`endif
        axil_write_stalled(10'h90, 32'hCAFE0055, axi_resp);
        check_eq("AXIL_WR_STALL_OK", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_OK");
`endif
        axil_read_stalled(10'h90, rd_val, axi_resp);
        check_eq("AXIL_WR_STALL_RD", rd_val, 32'hCAFE0055);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_WR_STALL_RD");
`endif
        apb_read(10'h100, rd_val, err_flag);
        check_eq("APB4_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "APB4_MAGIC");
`endif
        check_eq("APB4_OKAY", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "APB4_OKAY");
`endif
        // Debug UART RFGP v1: PING + ERR_CRC + READ_REG + HEALTH
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h42); ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h42); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 17; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_PING_ST", {24'd0, ub[7]}, 32'h00);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_PING_ST");
`endif
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'h2078FE33);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_PING_HASH");
`endif
        ucrc = 16'hFFFF;
        ucrc = tb_crc16(ucrc, 8'h01); ucrc = tb_crc16(ucrc, 8'h43); ucrc = tb_crc16(ucrc, 8'h07); ucrc = tb_crc16(ucrc, 8'h00); ucrc = tb_crc16(ucrc, 8'h00);
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h43); uart_send_byte(8'h07); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(ucrc[15:8]); uart_send_byte(ucrc[7:0]); end
            begin for (ui = 0; ui < 18; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_HEALTH_ST", {24'd0, ub[7]}, 32'h00);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_HEALTH_ST");
`endif
        fork
            begin uart_send_byte(8'hA5); uart_send_byte(8'h5A); uart_send_byte(8'h01); uart_send_byte(8'h99); uart_send_byte(8'h01); uart_send_byte(8'h00); uart_send_byte(8'h00); uart_send_byte(8'hFF); uart_send_byte(8'hEE); end
            begin for (ui = 0; ui < 10; ui = ui + 1) uart_recv_byte(ub[ui]); end
        join
        check_eq("UART_BAD_CRC", {24'd0, ub[7]}, 32'h01);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UART_BAD_CRC");
`endif
        bus_write(10'h84, 32'h1, {4{1'b1}}, err_flag);
        check_eq("ALIAS_WRITE_HUB_CTRL_ALIAS", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ALIAS_WRITE_HUB_CTRL_ALIAS");
`endif
        bus_read(10'h0, rd_val, err_flag);
        check_eq("ALIAS_VALUE_HUB_CTRL", rd_val & 32'h1, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ALIAS_VALUE_HUB_CTRL");
`endif
        bus_write(10'h0, 32'h0, {4{1'b1}}, err_flag);
        check_eq("ALIAS_WRITE_HUB_CTRL", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ALIAS_WRITE_HUB_CTRL");
`endif
        bus_read(10'h84, rd_val, err_flag);
        check_eq("ALIAS_VALUE_HUB_CTRL_ALIAS", rd_val & 32'h1, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ALIAS_VALUE_HUB_CTRL_ALIAS");
`endif
        // Primary-port access checks
        repeat (2) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h0, rd_val, err_flag);
        check_eq("ACCESS_HUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_HUB_CTRL");
`endif
        bus_read(10'h80, rd_val, err_flag);
        check_eq("ACCESS_PKT_COUNTER", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_PKT_COUNTER");
`endif
        bus_read(10'h90, rd_val, err_flag);
        check_eq("ACCESS_AES_KEY_128_W0", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_AES_KEY_128_W0");
`endif
        bus_read(10'h94, rd_val, err_flag);
        check_eq("ACCESS_AES_KEY_128_W1", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_AES_KEY_128_W1");
`endif
        bus_read(10'h98, rd_val, err_flag);
        check_eq("ACCESS_AES_KEY_128_W2", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_AES_KEY_128_W2");
`endif
        bus_read(10'h9C, rd_val, err_flag);
        check_eq("ACCESS_AES_KEY_128_W3", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_AES_KEY_128_W3");
`endif
        bus_read(10'h100, rd_val, err_flag);
        check_eq("ACCESS_RF_MAGIC_ID", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_MAGIC_ID");
`endif
        bus_read(10'h104, rd_val, err_flag);
        check_eq("ACCESS_RF_SCHEMA_HASH", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCHEMA_HASH");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("ACCESS_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_HEALTH_FLAGS");
`endif
        bus_read(10'h10C, rd_val, err_flag);
        check_eq("ACCESS_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_FAULT_ADDR");
`endif
        bus_read(10'h110, rd_val, err_flag);
        check_eq("ACCESS_RF_ERR_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_ERR_COUNTERS");
`endif
        bus_read(10'h114, rd_val, err_flag);
        check_eq("ACCESS_RF_SEC_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SEC_COUNTERS");
`endif
        bus_read(10'h118, rd_val, err_flag);
        check_eq("ACCESS_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCRUB_CTRL");
`endif
        bus_write(10'h3FC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("UNMAPPED_WRITE_ERR", err_flag, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_WRITE_ERR");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("FAULT_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_STICKY", rd_val & 32'h80, 32'h80);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_STICKY");
`endif
        bus_read(10'h10C, rd_val, err_flag);
        check_eq("FAULT_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_FAULT_ADDR");
`endif
        check_eq("DECODE_ADDR", rd_val, 32'h3FC);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_ADDR");
`endif
        bus_write(10'h108, 32'h80, {4{1'b1}}, err_flag);
        check_eq("CLEAR_BUS_FAULT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEAR_BUS_FAULT");
`endif
        bus_read(10'h108, rd_val, err_flag);
        check_eq("CLEARED_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEARED_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_CLEARED", rd_val & 32'h80, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_CLEARED");
`endif
        bus_write(10'h118, 32'h1, {4{1'b1}}, err_flag);
        check_eq("SCRUB_ENABLE", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLE");
`endif
        bus_read(10'h118, rd_val, err_flag);
        check_eq("ENABLED_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ENABLED_RF_SCRUB_CTRL");
`endif
        check_eq("SCRUB_ENABLED", rd_val & 32'd1, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLED");
`endif
        // FIFO CMD_FIFO: keep both directions available to expose stray strobes.
        tb_fifo_cmd_fifo_full = 1'b0;
        bus_write(10'h4, 32'h4536271A, {4{1'b1}}, err_flag);
        check_eq("FIFO_PUSH_ERR_CMD_FIFO", err_flag, 1'b0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_ERR_CMD_FIFO");
`endif
        check_eq("FIFO_PUSH_PINS_CMD_FIFO", (fifo_sampled_controls == (4'b1 << 3)), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_PINS_CMD_FIFO");
`endif
        check_eq("FIFO_PUSH_DATA_CMD_FIFO", tb_fifo_cmd_fifo_sampled_wdata, 32'h4536271A);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_DATA_CMD_FIFO");
`endif
        tb_fifo_cmd_fifo_full = 1'b1;
        bus_write(10'h4, ~32'h4536271A, {4{1'b1}}, err_flag);
        check_eq("FIFO_FULL_ERR_CMD_FIFO", err_flag, 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_FULL_ERR_CMD_FIFO");
`endif
        check_eq("FIFO_FULL_PINS_CMD_FIFO", (fifo_sampled_controls == '0), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_FULL_PINS_CMD_FIFO");
`endif
        tb_fifo_cmd_fifo_full = 1'b0;
        // FIFO RESP_FIFO: keep both directions available to expose stray strobes.
        tb_fifo_resp_fifo_rdata = 32'hA53CE719;
        tb_fifo_resp_fifo_empty = 1'b0;
        bus_read(10'h8, rd_val, err_flag);
        check_eq("FIFO_POP_ERR_RESP_FIFO", err_flag, 1'b0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_ERR_RESP_FIFO");
`endif
        check_eq("FIFO_POP_PINS_RESP_FIFO", (fifo_sampled_controls == (4'b1 << 2)), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_PINS_RESP_FIFO");
`endif
        check_eq("FIFO_POP_DATA_RESP_FIFO", rd_val, 32'hA53CE719);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_DATA_RESP_FIFO");
`endif
        tb_fifo_resp_fifo_empty = 1'b1;
        bus_read(10'h8, rd_val, err_flag);
        check_eq("FIFO_EMPTY_ERR_RESP_FIFO", err_flag, 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_ERR_RESP_FIFO");
`endif
        check_eq("FIFO_EMPTY_PINS_RESP_FIFO", (fifo_sampled_controls == '0), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_PINS_RESP_FIFO");
`endif
        check_eq("FIFO_EMPTY_DATA_RESP_FIFO", rd_val, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_DATA_RESP_FIFO");
`endif
        tb_fifo_resp_fifo_rdata = 32'd0;
        // FIFO STREAM_FIFO: keep both directions available to expose stray strobes.
        tb_fifo_stream_fifo_rdata = 32'hA53CE719;
        tb_fifo_stream_fifo_empty = 1'b0;
        tb_fifo_stream_fifo_full = 1'b0;
        bus_write(10'hC, 32'h4536271A, {4{1'b1}}, err_flag);
        check_eq("FIFO_PUSH_ERR_STREAM_FIFO", err_flag, 1'b0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_ERR_STREAM_FIFO");
`endif
        check_eq("FIFO_PUSH_PINS_STREAM_FIFO", (fifo_sampled_controls == (4'b1 << 1)), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_PINS_STREAM_FIFO");
`endif
        check_eq("FIFO_PUSH_DATA_STREAM_FIFO", tb_fifo_stream_fifo_sampled_wdata, 32'h4536271A);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_PUSH_DATA_STREAM_FIFO");
`endif
        tb_fifo_stream_fifo_full = 1'b1;
        bus_write(10'hC, ~32'h4536271A, {4{1'b1}}, err_flag);
        check_eq("FIFO_FULL_ERR_STREAM_FIFO", err_flag, 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_FULL_ERR_STREAM_FIFO");
`endif
        check_eq("FIFO_FULL_PINS_STREAM_FIFO", (fifo_sampled_controls == '0), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_FULL_PINS_STREAM_FIFO");
`endif
        tb_fifo_stream_fifo_full = 1'b0;
        bus_read(10'hC, rd_val, err_flag);
        check_eq("FIFO_POP_ERR_STREAM_FIFO", err_flag, 1'b0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_ERR_STREAM_FIFO");
`endif
        check_eq("FIFO_POP_PINS_STREAM_FIFO", (fifo_sampled_controls == (4'b1 << 0)), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_PINS_STREAM_FIFO");
`endif
        check_eq("FIFO_POP_DATA_STREAM_FIFO", rd_val, 32'hA53CE719);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_POP_DATA_STREAM_FIFO");
`endif
        tb_fifo_stream_fifo_empty = 1'b1;
        bus_read(10'hC, rd_val, err_flag);
        check_eq("FIFO_EMPTY_ERR_STREAM_FIFO", err_flag, 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_ERR_STREAM_FIFO");
`endif
        check_eq("FIFO_EMPTY_PINS_STREAM_FIFO", (fifo_sampled_controls == '0), 1'b1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_PINS_STREAM_FIFO");
`endif
        check_eq("FIFO_EMPTY_DATA_STREAM_FIFO", rd_val, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FIFO_EMPTY_DATA_STREAM_FIFO");
`endif
        tb_fifo_stream_fifo_rdata = 32'd0;
        bus_write(10'h80, 32'h96965A25, {4{1'b1}}, err_flag);
        check_eq("WR_OK_PKT_COUNTER", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_PKT_COUNTER");
`endif
        bus_write(10'h90, 32'h96965A35, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W0", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W0");
`endif
        bus_write(10'h94, 32'h96965A31, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W1", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W1");
`endif
        bus_write(10'h98, 32'h96965A3D, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W2", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W2");
`endif
        bus_write(10'h9C, 32'h96965A39, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W3", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W3");
`endif
        bus_read(10'h80, rd_val, err_flag);
        check_eq("RD_OK_PKT_COUNTER", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_PKT_COUNTER");
`endif
        check_eq("WR_DATA_PKT_COUNTER", rd_val & 32'hFFFFFFFF, 32'h96965A25);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_PKT_COUNTER");
`endif
        bus_read(10'h90, rd_val, err_flag);
        check_eq("RD_OK_AES_KEY_128_W0", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_AES_KEY_128_W0");
`endif
        check_eq("WR_DATA_AES_KEY_128_W0", rd_val & 32'hFFFFFFFF, 32'h96965A35);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_AES_KEY_128_W0");
`endif
        bus_read(10'h94, rd_val, err_flag);
        check_eq("RD_OK_AES_KEY_128_W1", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_AES_KEY_128_W1");
`endif
        check_eq("WR_DATA_AES_KEY_128_W1", rd_val & 32'hFFFFFFFF, 32'h96965A31);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_AES_KEY_128_W1");
`endif
        bus_read(10'h98, rd_val, err_flag);
        check_eq("RD_OK_AES_KEY_128_W2", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_AES_KEY_128_W2");
`endif
        check_eq("WR_DATA_AES_KEY_128_W2", rd_val & 32'hFFFFFFFF, 32'h96965A3D);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_AES_KEY_128_W2");
`endif
        bus_read(10'h9C, rd_val, err_flag);
        check_eq("RD_OK_AES_KEY_128_W3", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_AES_KEY_128_W3");
`endif
        check_eq("WR_DATA_AES_KEY_128_W3", rd_val & 32'hFFFFFFFF, 32'h96965A39);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_AES_KEY_128_W3");
`endif
        bus_write(10'h80, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_PKT_COUNTER", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_PKT_COUNTER");
`endif
        bus_write(10'h90, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W0", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W0");
`endif
        bus_write(10'h94, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W1", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W1");
`endif
        bus_write(10'h98, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W2", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W2");
`endif
        bus_write(10'h9C, 32'h0, {4{1'b1}}, err_flag);
        check_eq("WR_OK_AES_KEY_128_W3", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_AES_KEY_128_W3");
`endif
        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
`ifdef WAVEFORGE_TAGS
        if (rf_wf_direct_0.active || rf_wf_direct_1.active) begin @(posedge clk); #1; end
        `WF_CHECKPOINT(1, 1, "Self-check complete");
`endif
        $finish;
    end
`ifdef WAVEFORGE_TAGS
    // Simultaneous results must remain distinct in a value change dump.
    if (1) begin : rf_check0
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check1
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check2
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check3
        `RF_WF_CHANNEL
    end
    time rf_checked_at;
    integer rf_slot = 0;
    task automatic rf_check(input [15:0] src, input integer ln, input verdict, input [255:0] caption);
        integer result;
        begin
            result = verdict === 1'b1 ? 1 : verdict === 1'b0 ? 0 : 2;
            if (rf_checked_at != $time) rf_slot = 0;
            rf_checked_at = $time;
            case (rf_slot)
                0: rf_check0.rf_publish(src, ln, 1, result, caption);
                1: rf_check1.rf_publish(src, ln, 1, result, caption);
                2: rf_check2.rf_publish(src, ln, 1, result, caption);
                3: rf_check3.rf_publish(src, ln, 1, result, caption);
                default: $fatal(1, "Too many simultaneous RegForge comparisons");
            endcase
            rf_slot = rf_slot + 1;
        end
    endtask
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`endif
`ifdef WAVEFORGE_TAGS
    // WaveForge intervals start on accepted requests and end on consumed responses.
    reg rf_wf_direct_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_direct_next <= 1'b0;
        else if (req_valid && req_ready) rf_wf_direct_next <= ~rf_wf_direct_next;
    end
    generate if (1) begin : rf_wf_direct_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_direct_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_axil_write
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!axil_aresetn) begin
                if (active) `WF_END(1, key, "AXI4-Lite write reset");
                active <= 0;
            end else if (!active && ((axil_awvalid && axil_awready) || (axil_wvalid && axil_wready))) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= (axil_awvalid && axil_awready) ? axil_awaddr : 'x;
                `WF_BEGIN(1, key + 32'd1, "AXI4-Lite write");
            end else if (active && (axil_awvalid && axil_awready)) begin
                accepted_address <= axil_awaddr;
            end else if (active && (axil_bvalid && axil_bready)) begin
                active <= 0;
                if (axil_bresp[1]) `WF_END(1, key, "AXI4-Lite write error");
                else `WF_END(1, key, "AXI4-Lite write complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_axil_read
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!axil_aresetn) begin
                if (active) `WF_END(1, key, "AXI4-Lite read reset");
                active <= 0;
            end else if (!active && (axil_arvalid && axil_arready)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= axil_araddr;
                `WF_BEGIN(1, key + 32'd1, "AXI4-Lite read");
            end else if (active && (axil_rvalid && axil_rready)) begin
                active <= 0;
                if (axil_rresp[1]) `WF_END(1, key, "AXI4-Lite read error");
                else `WF_END(1, key, "AXI4-Lite read complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_apb
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!apb_presetn) begin
                if (active) `WF_END(1, key, "APB4 reset");
                active <= 0;
            end else if (!active && (apb_psel && !apb_penable)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= apb_paddr;
                if (apb_pwrite) `WF_BEGIN(1, key + 32'd1, "APB4 write");
                else `WF_BEGIN(1, key + 32'd1, "APB4 read");
            end else if (active && (apb_psel && apb_penable && apb_pready)) begin
                active <= 0;
                if (apb_pslverr) `WF_END(1, key, "APB4 error");
                else `WF_END(1, key, "APB4 complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_uart_frame
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [7:0] packet_sequence;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART frame reset");
                active <= 0;
            end else if (!active && (u_top.u_uart_bridge.rx_valid && u_top.u_uart_bridge.p_state == u_top.u_uart_bridge.P_CRC_LO)) begin
                active <= 1;
                key <= key + 32'd1;
                packet_sequence <= u_top.u_uart_bridge.pkt_seq;
                `WF_BEGIN(1, key + 32'd1, "UART frame");
            end else if (active && (u_top.u_uart_bridge.tx_start && u_top.u_uart_bridge.tx_idx == u_top.u_uart_bridge.tx_total)) begin
                active <= 0;
                if (u_top.u_uart_bridge.tx_buf[7] != 0) `WF_END(1, key, "UART frame error");
                else `WF_END(1, key, "UART frame complete");
            end
        end
    end endgenerate
    reg rf_wf_uart_bus_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_uart_bus_next <= 1'b0;
        else if (u_top.uart_req_valid && u_top.uart_req_ready) rf_wf_uart_bus_next <= ~rf_wf_uart_bus_next;
    end
    generate if (1) begin : rf_wf_uart_bus_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART bus reset");
                active <= 0;
            end else if (!active && ((u_top.uart_req_valid && u_top.uart_req_ready) && rf_wf_uart_bus_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= u_top.uart_req_addr;
                if (u_top.uart_req_write) `WF_BEGIN(1, key + 32'd1, "UART bus write");
                else `WF_BEGIN(1, key + 32'd1, "UART bus read");
            end else if (active && (u_top.uart_resp_valid)) begin
                active <= 0;
                if (u_top.uart_resp_err) `WF_END(1, key, "UART bus error");
                else `WF_END(1, key, "UART bus complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_uart_bus_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "UART bus reset");
                active <= 0;
            end else if (!active && ((u_top.uart_req_valid && u_top.uart_req_ready) && rf_wf_uart_bus_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= u_top.uart_req_addr;
                if (u_top.uart_req_write) `WF_BEGIN(1, key + 32'd1, "UART bus write");
                else `WF_BEGIN(1, key + 32'd1, "UART bus read");
            end else if (active && (u_top.uart_resp_valid)) begin
                active <= 0;
                if (u_top.uart_resp_err) `WF_END(1, key, "UART bus error");
                else `WF_END(1, key, "UART bus complete");
            end
        end
    end endgenerate
`endif
`ifdef WAVEFORGE_TAGS
    // Capture the accepted request before the requester can change it.
    // The core registers its response on that edge. Sample it after NBA
    // updates at the falling edge, including on consecutive transfers.
    generate if (1) begin : rf_word_cov
        `RF_WF_CHANNEL
        reg pending = 1'b0;
        reg writing;
        reg [9:0] address;
        reg [3:0] strobes;
        wire active = (rst_n === 1'b1);
        wire completed = active && pending && (u_top.u_regblock.resp_valid === 1'b1);
        always @(posedge clk) begin
            pending <= active && (u_top.u_regblock.req_valid === 1'b1) && (u_top.u_regblock.req_ready === 1'b1);
            writing <= u_top.u_regblock.req_write;
            address <= u_top.u_regblock.req_addr;
            strobes <= u_top.u_regblock.req_wstrb;
        end
        always @(negedge clk) begin
            if (completed) begin
                case ({writing, u_top.u_regblock.resp_err})
                    2'b01: `WF_COVER(1, 1, "READ_ERR");
                    2'b11: `WF_COVER(1, 2, "WRITE_ERR");
                    2'b00: case (1'b1)
                        (address == 10'h0): `WF_COVER(1, 100, "READ_OK HUB_CTRL");
                        (address == 10'h8): `WF_COVER(1, 104, "READ_OK RESP_FIFO");
                        (address == 10'hC): `WF_COVER(1, 106, "READ_OK STREAM_FIFO");
                        (address >= 10'h40 && address <= 10'h7C && ((address - 10'h40) % 64'd4 == 0)): `WF_COVER(1, 108, "READ_OK WAVE_RAM");
                        (address == 10'h80): `WF_COVER(1, 110, "READ_OK PKT_COUNTER");
                        (address == 10'h84): `WF_COVER(1, 112, "READ_OK HUB_CTRL_ALIAS");
                        (address == 10'h90): `WF_COVER(1, 114, "READ_OK AES_KEY_128_W0");
                        (address == 10'h94): `WF_COVER(1, 116, "READ_OK AES_KEY_128_W1");
                        (address == 10'h98): `WF_COVER(1, 118, "READ_OK AES_KEY_128_W2");
                        (address == 10'h9C): `WF_COVER(1, 120, "READ_OK AES_KEY_128_W3");
                        (address == 10'h100): `WF_COVER(1, 122, "READ_OK RF_MAGIC_ID");
                        (address == 10'h104): `WF_COVER(1, 124, "READ_OK RF_SCHEMA_HASH");
                        (address == 10'h108): `WF_COVER(1, 126, "READ_OK RF_HEALTH_FLAGS");
                        (address == 10'h10C): `WF_COVER(1, 128, "READ_OK RF_FAULT_ADDR");
                        (address == 10'h110): `WF_COVER(1, 130, "READ_OK RF_ERR_COUNTERS");
                        (address == 10'h114): `WF_COVER(1, 132, "READ_OK RF_SEC_COUNTERS");
                        (address == 10'h118): `WF_COVER(1, 134, "READ_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 10'h0): `WF_COVER(1, 101, "WRITE_OK HUB_CTRL");
                        (address == 10'h4): `WF_COVER(1, 103, "WRITE_OK CMD_FIFO");
                        (address == 10'hC): `WF_COVER(1, 107, "WRITE_OK STREAM_FIFO");
                        (address >= 10'h40 && address <= 10'h7C && ((address - 10'h40) % 64'd4 == 0)): `WF_COVER(1, 109, "WRITE_OK WAVE_RAM");
                        (address == 10'h80): `WF_COVER(1, 111, "WRITE_OK PKT_COUNTER");
                        (address == 10'h84): `WF_COVER(1, 113, "WRITE_OK HUB_CTRL_ALIAS");
                        (address == 10'h90): `WF_COVER(1, 115, "WRITE_OK AES_KEY_128_W0");
                        (address == 10'h94): `WF_COVER(1, 117, "WRITE_OK AES_KEY_128_W1");
                        (address == 10'h98): `WF_COVER(1, 119, "WRITE_OK AES_KEY_128_W2");
                        (address == 10'h9C): `WF_COVER(1, 121, "WRITE_OK AES_KEY_128_W3");
                        (address == 10'h108): `WF_COVER(1, 127, "WRITE_OK RF_HEALTH_FLAGS");
                        (address == 10'h118): `WF_COVER(1, 135, "WRITE_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    default: begin end
                endcase
            end
        end
    if (1) begin : lane_0
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[0] === 1'b1))
                `WF_COVER(1, 3, "WSTRB 0");
        end
    end
    if (1) begin : lane_1
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[1] === 1'b1))
                `WF_COVER(1, 4, "WSTRB 1");
        end
    end
    if (1) begin : lane_2
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[2] === 1'b1))
                `WF_COVER(1, 5, "WSTRB 2");
        end
    end
    if (1) begin : lane_3
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_top.u_regblock.resp_err === 1'b0) && (strobes[3] === 1'b1))
                `WF_COVER(1, 6, "WSTRB 3");
        end
    end
    end endgenerate
`endif
// RF_WF_BIN 1 READ_ERR
// RF_WF_BIN 2 WRITE_ERR
// RF_WF_BIN 3 WSTRB 0
// RF_WF_BIN 4 WSTRB 1
// RF_WF_BIN 5 WSTRB 2
// RF_WF_BIN 6 WSTRB 3
// RF_WF_BIN 100 READ_OK HUB_CTRL
// RF_WF_SOURCE 100 08_bus_adapters_fifo_mem.rfg:28
// RF_WF_BIN 101 WRITE_OK HUB_CTRL
// RF_WF_SOURCE 101 08_bus_adapters_fifo_mem.rfg:28
// RF_WF_BIN 103 WRITE_OK CMD_FIFO
// RF_WF_SOURCE 103 08_bus_adapters_fifo_mem.rfg:39
// RF_WF_BIN 104 READ_OK RESP_FIFO
// RF_WF_SOURCE 104 08_bus_adapters_fifo_mem.rfg:46
// RF_WF_BIN 106 READ_OK STREAM_FIFO
// RF_WF_SOURCE 106 08_bus_adapters_fifo_mem.rfg:53
// RF_WF_BIN 107 WRITE_OK STREAM_FIFO
// RF_WF_SOURCE 107 08_bus_adapters_fifo_mem.rfg:53
// RF_WF_BIN 108 READ_OK WAVE_RAM
// RF_WF_SOURCE 108 08_bus_adapters_fifo_mem.rfg:60
// RF_WF_BIN 109 WRITE_OK WAVE_RAM
// RF_WF_SOURCE 109 08_bus_adapters_fifo_mem.rfg:60
// RF_WF_BIN 110 READ_OK PKT_COUNTER
// RF_WF_SOURCE 110 08_bus_adapters_fifo_mem.rfg:64
// RF_WF_BIN 111 WRITE_OK PKT_COUNTER
// RF_WF_SOURCE 111 08_bus_adapters_fifo_mem.rfg:64
// RF_WF_BIN 112 READ_OK HUB_CTRL_ALIAS
// RF_WF_SOURCE 112 08_bus_adapters_fifo_mem.rfg:70
// RF_WF_BIN 113 WRITE_OK HUB_CTRL_ALIAS
// RF_WF_SOURCE 113 08_bus_adapters_fifo_mem.rfg:70
// RF_WF_BIN 114 READ_OK AES_KEY_128_W0
// RF_WF_SOURCE 114 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 115 WRITE_OK AES_KEY_128_W0
// RF_WF_SOURCE 115 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 116 READ_OK AES_KEY_128_W1
// RF_WF_SOURCE 116 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 117 WRITE_OK AES_KEY_128_W1
// RF_WF_SOURCE 117 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 118 READ_OK AES_KEY_128_W2
// RF_WF_SOURCE 118 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 119 WRITE_OK AES_KEY_128_W2
// RF_WF_SOURCE 119 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 120 READ_OK AES_KEY_128_W3
// RF_WF_SOURCE 120 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 121 WRITE_OK AES_KEY_128_W3
// RF_WF_SOURCE 121 08_bus_adapters_fifo_mem.rfg:77
// RF_WF_BIN 122 READ_OK RF_MAGIC_ID
// RF_WF_BIN 124 READ_OK RF_SCHEMA_HASH
// RF_WF_BIN 126 READ_OK RF_HEALTH_FLAGS
// RF_WF_BIN 127 WRITE_OK RF_HEALTH_FLAGS
// RF_WF_BIN 128 READ_OK RF_FAULT_ADDR
// RF_WF_BIN 130 READ_OK RF_ERR_COUNTERS
// RF_WF_BIN 132 READ_OK RF_SEC_COUNTERS
// RF_WF_BIN 134 READ_OK RF_SCRUB_CTRL
// RF_WF_BIN 135 WRITE_OK RF_SCRUB_CTRL
`ifdef WAVEFORGE_TAGS
    // Sample on acceptance, before nonblocking updates can scrub a transient fault.
    // Shared monitors stay active. Select another 24 detail channels at compile time.
    `ifdef RF_WF_STATE_PAGE
        localparam integer RF_WF_SELECTED_PAGE = `RF_WF_STATE_PAGE;
    `else
        localparam integer RF_WF_SELECTED_PAGE = 0;
    `endif
    generate
        if (1) begin : rf_wf_bus
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_top.u_regblock.resp_valid, (u_top.u_regblock.req_valid & u_top.u_regblock.req_ready)});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "bus reply and accept");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_response
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.resp_valid && u_top.u_regblock.resp_err)) begin
                    `WF_COVER(1, 32'd11, "bus error");
                    pending <= 1'b1;
                end else if (pending && (u_top.u_regblock.resp_valid && !u_top.u_regblock.resp_err)) begin
                    `WF_CHECKPOINT(1, 32'd11, "bus success after error");
                    pending <= 1'b0;
                end
            end
        end
        if (1) begin : rf_wf_uart_rx
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.rx_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART receiver");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_tx
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.tx_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART transmitter");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_parser
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_uart_bridge.p_state);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "RFGP parser");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_uart_owner
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.last_owner_uart);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "UART response owner");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        // Fault bits 6:0 = lock, parity, SBE, DBE, TMR, shadow update, shadow storage.
        if (1) begin : rf_wf_faults
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_top.u_regblock.any_lock_err, u_top.u_regblock.any_parity_err, u_top.u_regblock.any_sbe_err, u_top.u_regblock.any_dbe_err, u_top.u_regblock.any_tmr_err, u_top.u_regblock.any_shd_upd_err, u_top.u_regblock.any_shd_stg_err});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "fault flags");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_scrub
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.ecc_scrub_pulse_o);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "ECC or TMR scrub pulse");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_tmr_hub_ctrl
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_hub_ctrl_tmr_err)) begin
                    `WF_COVER(1, 32'd15, "TMR disagreement");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_hub_ctrl_tmr_err)) begin
                    `WF_CHECKPOINT(1, 32'd15, "TMR agreement restored");
                    pending <= 1'b0;
                end
            end
        end
    endgenerate
`endif
endmodule
`ifdef WAVEFORGE_TAGS
// Instantiate io_hub_wf_spi_bus trace (.*); beside the adapter using its pin names.
module io_hub_wf_spi_bus (
input wire clk, rst_n, req_valid, req_ready, req_write, resp_valid, resp_err,
input wire [9:0] req_addr
);
    reg rf_wf_spi_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_spi_next <= 1'b0;
        else if (req_valid && req_ready) rf_wf_spi_next <= ~rf_wf_spi_next;
    end
    generate if (1) begin : rf_wf_spi_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "SPI bus reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_spi_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "SPI bus write");
                else `WF_BEGIN(1, key + 32'd1, "SPI bus read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "SPI bus error");
                else `WF_END(1, key, "SPI bus complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_spi_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "SPI bus reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_spi_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "SPI bus write");
                else `WF_BEGIN(1, key + 32'd1, "SPI bus read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "SPI bus error");
                else `WF_END(1, key, "SPI bus complete");
            end
        end
    end endgenerate
endmodule
// Instantiate io_hub_wf_axi4_full trace (.*); beside the adapter using its pin names.
// Match the adapter's ID/source width parameter when overriding the default.
module io_hub_wf_axi4_full #(parameter integer ID_W = 4) (
input wire s_axi_aclk, s_axi_aresetn,
input wire s_axi_awvalid, s_axi_awready, s_axi_bvalid, s_axi_bready,
input wire s_axi_arvalid, s_axi_arready, s_axi_rvalid, s_axi_rready, s_axi_rlast,
input wire [9:0] s_axi_awaddr, s_axi_araddr,
input wire [ID_W-1:0] s_axi_awid, s_axi_bid, s_axi_arid, s_axi_rid,
input wire [1:0] s_axi_bresp, s_axi_rresp
);
    generate if (1) begin : rf_wf_axi_write
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        reg [ID_W-1:0] transaction_id;
        always @(posedge s_axi_aclk) begin
            if (!s_axi_aresetn) begin
                if (active) `WF_END(1, key, "AXI4 write reset");
                active <= 0;
            end else if (!active && (s_axi_awvalid && s_axi_awready)) begin
                active <= 1;
                key <= key + 32'd1;
                transaction_id <= s_axi_awid;
                accepted_address <= s_axi_awaddr;
                `WF_BEGIN(1, key + 32'd1, "AXI4 write");
            end else if (active && (s_axi_bvalid && s_axi_bready) && (s_axi_bid !== transaction_id)) begin
                `WF_ASSERT(1, s_axi_bid == transaction_id, "AXI4 write response ID");
            end else if (active && (s_axi_bvalid && s_axi_bready)) begin
                active <= 0;
                if (s_axi_bresp[1]) `WF_END(1, key, "AXI4 write error");
                else `WF_END(1, key, "AXI4 write complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_axi_read
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        reg [ID_W-1:0] transaction_id;
        reg earlier_error = 0;
        always @(posedge s_axi_aclk) begin
            if (!s_axi_aresetn) begin
                if (active) `WF_END(1, key, "AXI4 read reset");
                active <= 0;
            end else if (!active && (s_axi_arvalid && s_axi_arready)) begin
                active <= 1;
                key <= key + 32'd1;
                transaction_id <= s_axi_arid;
                earlier_error <= 0;
                accepted_address <= s_axi_araddr;
                `WF_BEGIN(1, key + 32'd1, "AXI4 read");
            end else if (active && (s_axi_rvalid && s_axi_rready) && (s_axi_rid !== transaction_id)) begin
                `WF_ASSERT(1, s_axi_rid == transaction_id, "AXI4 read response ID");
            end else if (active && (s_axi_rvalid && s_axi_rready) && !s_axi_rlast) begin
                earlier_error <= earlier_error | (s_axi_rresp[1]);
            end else if (active && (s_axi_rvalid && s_axi_rready) && s_axi_rlast) begin
                active <= 0;
                if (earlier_error || s_axi_rresp[1]) `WF_END(1, key, "AXI4 read error");
                else `WF_END(1, key, "AXI4 read complete");
            end
        end
    end endgenerate
endmodule
// Instantiate io_hub_wf_risc_slave trace (.*); beside the adapter using its pin names.
module io_hub_wf_risc_slave (
input wire clk, rst_n, risc_req_i, risc_gnt_o, risc_we_i, risc_rvalid_o, risc_err_o,
input wire [9:0] risc_addr_i
);
    reg rf_wf_risc_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_risc_next <= 1'b0;
        else if (risc_req_i && risc_gnt_o) rf_wf_risc_next <= ~rf_wf_risc_next;
    end
    generate if (1) begin : rf_wf_risc_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "RISC reset");
                active <= 0;
            end else if (!active && ((risc_req_i && risc_gnt_o) && rf_wf_risc_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= risc_addr_i;
                if (risc_we_i) `WF_BEGIN(1, key + 32'd1, "RISC write");
                else `WF_BEGIN(1, key + 32'd1, "RISC read");
            end else if (active && (risc_rvalid_o)) begin
                active <= 0;
                if (risc_err_o) `WF_END(1, key, "RISC error");
                else `WF_END(1, key, "RISC complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_risc_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "RISC reset");
                active <= 0;
            end else if (!active && ((risc_req_i && risc_gnt_o) && rf_wf_risc_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= risc_addr_i;
                if (risc_we_i) `WF_BEGIN(1, key + 32'd1, "RISC write");
                else `WF_BEGIN(1, key + 32'd1, "RISC read");
            end else if (active && (risc_rvalid_o)) begin
                active <= 0;
                if (risc_err_o) `WF_END(1, key, "RISC error");
                else `WF_END(1, key, "RISC complete");
            end
        end
    end endgenerate
endmodule
// Instantiate io_hub_wf_wishbone trace (.*); beside the adapter using its pin names.
module io_hub_wf_wishbone (
input wire wb_clk_i, wb_rst_i, wb_cyc_i, wb_stb_i, wb_we_i, wb_ack_o, wb_err_o,
input wire [9:0] wb_adr_i
);
    generate if (1) begin : rf_wf_wishbone
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge wb_clk_i) begin
            if (wb_rst_i) begin
                if (active) `WF_END(1, key, "Wishbone reset");
                active <= 0;
            end else if (!active && (wb_cyc_i && wb_stb_i && !wb_ack_o && !wb_err_o)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= wb_adr_i;
                if (wb_we_i) `WF_BEGIN(1, key + 32'd1, "Wishbone write");
                else `WF_BEGIN(1, key + 32'd1, "Wishbone read");
            end else if (active && (wb_ack_o || wb_err_o || !wb_cyc_i || !wb_stb_i)) begin
                active <= 0;
                if (wb_err_o || !wb_cyc_i || !wb_stb_i) `WF_END(1, key, "Wishbone error");
                else `WF_END(1, key, "Wishbone complete");
            end
        end
    end endgenerate
endmodule
// Instantiate io_hub_wf_tlul trace (.*); beside the adapter using its pin names.
// Match the adapter's ID/source width parameter when overriding the default.
module io_hub_wf_tlul #(parameter integer SRC_W = 4) (
input wire clk_i, rst_ni, tl_a_valid, tl_a_ready, tl_d_valid, tl_d_ready, tl_d_error,
input wire [2:0] tl_a_opcode,
input wire [9:0] tl_a_address,
input wire [SRC_W-1:0] tl_a_source, tl_d_source
);
    generate if (1) begin : rf_wf_tlul
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        reg [SRC_W-1:0] transaction_id;
        always @(posedge clk_i) begin
            if (!rst_ni) begin
                if (active) `WF_END(1, key, "TL-UL reset");
                active <= 0;
            end else if (!active && (tl_a_valid && tl_a_ready)) begin
                active <= 1;
                key <= key + 32'd1;
                transaction_id <= tl_a_source;
                accepted_address <= tl_a_address;
                if (tl_a_opcode <= 3'd1) `WF_BEGIN(1, key + 32'd1, "TL-UL write");
                else `WF_BEGIN(1, key + 32'd1, "TL-UL read");
            end else if (active && (tl_d_valid && tl_d_ready) && (tl_d_source !== transaction_id)) begin
                `WF_ASSERT(1, tl_d_source == transaction_id, "TL-UL response ID");
            end else if (active && (tl_d_valid && tl_d_ready)) begin
                active <= 0;
                if (tl_d_error) `WF_END(1, key, "TL-UL error");
                else `WF_END(1, key, "TL-UL complete");
            end
        end
    end endgenerate
endmodule
`endif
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
