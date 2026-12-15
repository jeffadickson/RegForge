// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: watchdog_ctrl_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module watchdog_ctrl_tb;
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
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "watchdog_ctrl_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, watchdog_ctrl_tb);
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
    wire tb_wdt_ctrl_enable_o;
    wire tb_wdt_ctrl_reset_en_o;
    wire tb_wdt_ctrl_window_en_o;
    wire tb_wdt_ctrl_freeze_dis_o;
    wire tb_wdt_kick_kick_pulse;
    wire [31:0] tb_wdt_period_ticks_o;
    reg  tb_wdt_status_warn_irq_set = 1'd0;
    reg  tb_wdt_status_reset_flag_set = 1'd0;
    reg  tb_wdt_status_active_i = 1'd0;

    watchdog_ctrl_top #(.UART_CLKS_PER_BIT(8), .UART_TIMEOUT_CYCLES(400)) u_top (
        .clk(clk),
        .rst_n(rst_n),
        .host_req_valid(req_valid), .host_req_ready(req_ready), .host_req_write(req_write),
        .host_req_addr(req_addr), .host_req_wdata(req_wdata), .host_req_wstrb(req_wstrb),
        .host_resp_valid(resp_valid), .host_resp_rdata(resp_rdata), .host_resp_err(resp_err),
        .dbg_uart_rx(dbg_uart_rx), .dbg_uart_tx(dbg_uart_tx),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .wdt_ctrl_enable_o(tb_wdt_ctrl_enable_o),
        .wdt_ctrl_reset_en_o(tb_wdt_ctrl_reset_en_o),
        .wdt_ctrl_window_en_o(tb_wdt_ctrl_window_en_o),
        .wdt_ctrl_freeze_dis_o(tb_wdt_ctrl_freeze_dis_o),
        .wdt_kick_kick_pulse_o(tb_wdt_kick_kick_pulse),
        .wdt_period_ticks_o(tb_wdt_period_ticks_o),
        .wdt_status_warn_irq_set_i(tb_wdt_status_warn_irq_set),
        .wdt_status_reset_flag_set_i(tb_wdt_status_reset_flag_set),
        .wdt_status_active_i(tb_wdt_status_active_i)
    );

    reg  [9:0] axil_awaddr = 10'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [9:0] axil_araddr = 10'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    watchdog_ctrl_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.wdt_status_warn_irq_set_i(1'd0)
        ,.wdt_status_reset_flag_set_i(1'd0)
        ,.wdt_status_active_i(1'd0)
    );

    // Universal Whole-Block CDC Bus Bridge DUT (async reg_clk + stopped-clock watchdog test)
    reg  cdc_reg_clk_en = 1'b1;
    reg  cdc_reg_clk_raw = 1'b0;
    always #6.3 cdc_reg_clk_raw = ~cdc_reg_clk_raw;
    wire cdc_reg_clk = cdc_reg_clk_raw & cdc_reg_clk_en;
    reg               cdc_req_valid = 1'b0; wire cdc_req_ready; reg cdc_req_write = 1'b0;
    reg  [9:0] cdc_req_addr  = 10'd0; reg [31:0] cdc_req_wdata = 32'd0; reg [3:0] cdc_req_wstrb = {4{1'b1}};
    wire              cdc_resp_valid; wire [31:0] cdc_resp_rdata; wire cdc_resp_err, cdc_timeout;
    watchdog_ctrl_cdc_regblock #(.CDC_STAGES(2), .CDC_TIMEOUT_W(6)) u_cdc_bridge (
        .bus_clk(clk), .bus_rst_n(rst_n), .reg_clk(cdc_reg_clk), .reg_rst_n(rst_n),
        .req_valid(cdc_req_valid), .req_ready(cdc_req_ready), .req_write(cdc_req_write),
        .req_addr(cdc_req_addr), .req_wdata(cdc_req_wdata), .req_wstrb(cdc_req_wstrb),
        .resp_valid(cdc_resp_valid), .resp_rdata(cdc_resp_rdata), .resp_err(cdc_resp_err), .cdc_timeout_o(cdc_timeout),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.wdt_status_warn_irq_set_i(1'd0)
        ,.wdt_status_reset_flag_set_i(1'd0)
        ,.wdt_status_active_i(1'd0)
    );

    task cdc_bus_read;
        input [9:0] addr; output [31:0] data; output err; output tout;
        begin
            @(negedge clk); while (!cdc_req_ready) @(negedge clk);
            cdc_req_valid = 1'b1; cdc_req_write = 1'b0; cdc_req_addr = addr; cdc_req_wstrb = {4{1'b1}};
            @(posedge clk); @(negedge clk); cdc_req_valid = 1'b0;
            while (!cdc_resp_valid) begin @(posedge clk); #1; end
            data = maybe_bswap(cdc_resp_rdata); err = cdc_resp_err; tout = cdc_timeout;
        end
    endtask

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
    reg        cdc_tout_flag;
    reg [1:0]  axi_resp;
    reg [7:0]  ub [0:31]; integer ui; reg [15:0] ucrc;

    initial begin
        $display("=== RegForge Self-Checking TB: watchdog_ctrl (Schema 0x8C864F37) ===");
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
        check_eq("RF_SCHEMA_HASH", rd_val, 32'h8C864F37);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_SCHEMA_HASH");
`endif
        bus_read(10'h3FC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(10'h10, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_WDT_CTRL", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCKED_BLOCK_WDT_CTRL");
`endif
        bus_write(10'h0, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_WDT_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_BADKEY_WDT_LOCK");
`endif
        bus_write(10'h0, 32'hA5, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h5A, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'hC3, {4{1'b1}}, err_flag);
        bus_write(10'h10, 32'hF, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_tmr_wdt_ctrl.q_a = ~u_top.u_regblock.u_tmr_wdt_ctrl.q_a;
        bus_read(10'h10, rd_val, err_flag);
        check_eq("TMR_VOTED_WDT_CTRL", rd_val, 32'hF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_VOTED_WDT_CTRL");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_WDT_CTRL", u_top.u_regblock.u_tmr_wdt_ctrl.q_a, 32'hF);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_SCRUBBED_WDT_CTRL");
`endif
        bus_write(10'h18, 32'h5A5A5A5A, {4{1'b1}}, err_flag);
        check_eq("LOCKED_BLOCK_WDT_PERIOD", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCKED_BLOCK_WDT_PERIOD");
`endif
        bus_write(10'h4, 32'hDEADBEEF, {4{1'b1}}, err_flag);
        check_eq("LOCK_BADKEY_WDT_PRESCALE_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "LOCK_BADKEY_WDT_PRESCALE_LOCK");
`endif
        bus_write(10'h4, 32'h57, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h44, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h54, {4{1'b1}}, err_flag);
        bus_write(10'h18, 32'h13572468, {4{1'b1}}, err_flag);
        u_top.u_regblock.u_secded_wdt_period.data_q = u_top.u_regblock.u_secded_wdt_period.data_q ^ 32'h8;
        bus_read(10'h18, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_WDT_PERIOD", rd_val, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_CORR_WDT_PERIOD");
`endif
        check_eq("SECDED_SBE_OK_WDT_PERIOD", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SBE_OK_WDT_PERIOD");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("SECDED_SCRUBBED_WDT_PERIOD", u_top.u_regblock.u_secded_wdt_period.data_q, 32'h13572468);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_SCRUBBED_WDT_PERIOD");
`endif
        u_top.u_regblock.u_secded_wdt_period.data_q = u_top.u_regblock.u_secded_wdt_period.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(10'h18, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_WDT_PERIOD", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SECDED_DBE_ERR_WDT_PERIOD");
`endif
        bus_write(10'h4, 32'h57, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h44, {4{1'b1}}, err_flag);
        bus_write(10'h4, 32'h54, {4{1'b1}}, err_flag);
        bus_write(10'h18, 32'h13572468, {4{1'b1}}, err_flag);
        // IRQ aggregation + W1C clear test on WDT_STATUS
        tb_wdt_status_warn_irq_set = 1'd1; @(posedge clk); @(negedge clk); tb_wdt_status_warn_irq_set = 1'd0; #1;
        check_eq("IRQ_ASSERT_WDT_STATUS", {31'd0, irq_out}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "IRQ_ASSERT_WDT_STATUS");
`endif
        bus_write(10'h1C, 32'h1, {4{1'b1}}, err_flag);
        @(posedge clk); #1;
        check_eq("IRQ_CLEARED_WDT_STATUS", {31'd0, irq_out}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "IRQ_CLEARED_WDT_STATUS");
`endif
        // Verify sequence window expiry on WDT_LOCK (seq_timeout=24 cycles)
        bus_write(10'h0, 32'hA5, {4{1'b1}}, err_flag); // key 0
        repeat (28) @(posedge clk); // expire sequence window!
        bus_write(10'h0, 32'h5A, {4{1'b1}}, err_flag); // key 1 too late -> rejected!
        check_eq("SEQ_TIMEOUT_WDT_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SEQ_TIMEOUT_WDT_LOCK");
`endif
        // Verify unlock window expiry auto-relock on WDT_LOCK (unlock_timeout=40 cycles)
        bus_write(10'h0, 32'hA5, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'h5A, {4{1'b1}}, err_flag);
        bus_write(10'h0, 32'hC3, {4{1'b1}}, err_flag);
        repeat (44) @(posedge clk); // expire unlock window without writing WDT_CTRL!
        bus_write(10'h10, 32'h1, {4{1'b1}}, err_flag);
        check_eq("UNLOCK_TIMEOUT_WDT_LOCK", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNLOCK_TIMEOUT_WDT_LOCK");
`endif
        // Verify RF_SCRUB_CTRL on-demand SCRUB_FORCE heals an upset when auto-scrub is disabled
        bus_write(10'h118, 32'h4, {4{1'b1}}, err_flag); // disable auto-scrub + clear SCRUB_CNT
        u_top.u_regblock.u_secded_wdt_period.data_q = u_top.u_regblock.u_secded_wdt_period.data_q ^ 32'h4;
        repeat (2) @(posedge clk);
        bus_write(10'h118, 32'h2, {4{1'b1}}, err_flag); // trigger SCRUB_FORCE!
        repeat (2) @(posedge clk);
        bus_read(10'h118, rd_val, err_flag);
        check_eq("SCRUB_FORCE_CNT", (rd_val >> 8) & 32'hFF, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_FORCE_CNT");
`endif
        bus_write(10'h118, 32'h1, {4{1'b1}}, err_flag); // re-enable auto-scrub
        axil_read_stalled(10'h100, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_MAGIC");
`endif
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_OKAY");
`endif
        // Universal Whole-Block CDC Bus Bridge test: async read + stopped-clock watchdog + recovery!
        cdc_bus_read(10'h100, rd_val, err_flag, cdc_tout_flag);
        check_eq("CDC_BRIDGE_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_MAGIC");
`endif
        check_eq("CDC_BRIDGE_OK", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_OK");
`endif
        // Gate reg_clk off -> watchdog MUST return error without hanging bus!
        cdc_reg_clk_en = 1'b0;
        cdc_bus_read(10'h100, rd_val, err_flag, cdc_tout_flag);
        check_eq("CDC_BRIDGE_STOP_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_STOP_ERR");
`endif
        check_eq("CDC_BRIDGE_STOP_TOUT", {31'd0, cdc_tout_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_STOP_TOUT");
`endif
        // Re-enable reg_clk -> bridge drains late ack and resumes cleanly!
        cdc_reg_clk_en = 1'b1; repeat (20) @(posedge clk);
        cdc_bus_read(10'h100, rd_val, err_flag, cdc_tout_flag);
        check_eq("CDC_BRIDGE_RECOVER", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_RECOVER");
`endif
        check_eq("CDC_BRIDGE_RECOVER_OK", {31'd0, err_flag}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CDC_BRIDGE_RECOVER_OK");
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
        check_eq("UART_PING_HASH", {ub[14], ub[13], ub[12], ub[11]}, 32'h8C864F37);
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
        // Primary-port access checks
        repeat (2) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(10'h0, rd_val, err_flag);
        check_eq("ACCESS_WDT_LOCK", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_WDT_LOCK");
`endif
        bus_read(10'h4, rd_val, err_flag);
        check_eq("ACCESS_WDT_PRESCALE_LOCK", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_WDT_PRESCALE_LOCK");
`endif
        bus_read(10'h10, rd_val, err_flag);
        check_eq("ACCESS_WDT_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_WDT_CTRL");
`endif
        bus_read(10'h18, rd_val, err_flag);
        check_eq("ACCESS_WDT_PERIOD", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_WDT_PERIOD");
`endif
        bus_read(10'h1C, rd_val, err_flag);
        check_eq("ACCESS_WDT_STATUS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_WDT_STATUS");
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
        bus_write(10'h14, 32'h1, {4{1'b1}}, err_flag);
        check_eq("WR_OK_WDT_KICK", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_WDT_KICK");
`endif
        check_eq("PULSE_WDT_KICK", {tb_wdt_kick_kick_pulse}, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PULSE_WDT_KICK");
`endif
        @(posedge clk); #1;
        check_eq("PULSE_OFF_WDT_KICK", {tb_wdt_kick_kick_pulse}, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PULSE_OFF_WDT_KICK");
`endif
        @(negedge clk);
        tb_wdt_status_warn_irq_set = '1;
        tb_wdt_status_reset_flag_set = '1;
        @(negedge clk);
        tb_wdt_status_warn_irq_set = '0;
        tb_wdt_status_reset_flag_set = '0;
        bus_read(10'h1C, rd_val, err_flag);
        check_eq("RD_OK_WDT_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_WDT_STATUS");
`endif
        check_eq("W1C_BEFORE_WDT_STATUS", rd_val & 32'h3, 32'h3);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_BEFORE_WDT_STATUS");
`endif
        bus_write(10'h1C, 32'h3, {4{1'b1}}, err_flag);
        check_eq("WR_OK_WDT_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_WDT_STATUS");
`endif
        bus_read(10'h1C, rd_val, err_flag);
        check_eq("RD_OK_WDT_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_WDT_STATUS");
`endif
        check_eq("W1C_AFTER_WDT_STATUS", rd_val & 32'h3, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_AFTER_WDT_STATUS");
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
    reg rf_wf_cdc_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_cdc_next <= 1'b0;
        else if (cdc_req_valid && cdc_req_ready) rf_wf_cdc_next <= ~rf_wf_cdc_next;
    end
    generate if (1) begin : rf_wf_cdc_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "CDC reset");
                active <= 0;
            end else if (!active && ((cdc_req_valid && cdc_req_ready) && rf_wf_cdc_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= cdc_req_addr;
                if (cdc_req_write) `WF_BEGIN(1, key + 32'd1, "CDC write");
                else `WF_BEGIN(1, key + 32'd1, "CDC read");
            end else if (active && (cdc_resp_valid)) begin
                active <= 0;
                if (cdc_resp_err || cdc_timeout) `WF_END(1, key, "CDC error");
                else `WF_END(1, key, "CDC complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_cdc_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [9:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "CDC reset");
                active <= 0;
            end else if (!active && ((cdc_req_valid && cdc_req_ready) && rf_wf_cdc_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= cdc_req_addr;
                if (cdc_req_write) `WF_BEGIN(1, key + 32'd1, "CDC write");
                else `WF_BEGIN(1, key + 32'd1, "CDC read");
            end else if (active && (cdc_resp_valid)) begin
                active <= 0;
                if (cdc_resp_err || cdc_timeout) `WF_END(1, key, "CDC error");
                else `WF_END(1, key, "CDC complete");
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
                        (address == 10'h0): `WF_COVER(1, 100, "READ_OK WDT_LOCK");
                        (address == 10'h4): `WF_COVER(1, 102, "READ_OK WDT_PRESCALE_LOCK");
                        (address == 10'h10): `WF_COVER(1, 104, "READ_OK WDT_CTRL");
                        (address == 10'h18): `WF_COVER(1, 108, "READ_OK WDT_PERIOD");
                        (address == 10'h1C): `WF_COVER(1, 110, "READ_OK WDT_STATUS");
                        (address == 10'h100): `WF_COVER(1, 112, "READ_OK RF_MAGIC_ID");
                        (address == 10'h104): `WF_COVER(1, 114, "READ_OK RF_SCHEMA_HASH");
                        (address == 10'h108): `WF_COVER(1, 116, "READ_OK RF_HEALTH_FLAGS");
                        (address == 10'h10C): `WF_COVER(1, 118, "READ_OK RF_FAULT_ADDR");
                        (address == 10'h110): `WF_COVER(1, 120, "READ_OK RF_ERR_COUNTERS");
                        (address == 10'h114): `WF_COVER(1, 122, "READ_OK RF_SEC_COUNTERS");
                        (address == 10'h118): `WF_COVER(1, 124, "READ_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 10'h0): `WF_COVER(1, 101, "WRITE_OK WDT_LOCK");
                        (address == 10'h4): `WF_COVER(1, 103, "WRITE_OK WDT_PRESCALE_LOCK");
                        (address == 10'h10): `WF_COVER(1, 105, "WRITE_OK WDT_CTRL");
                        (address == 10'h14): `WF_COVER(1, 107, "WRITE_OK WDT_KICK");
                        (address == 10'h18): `WF_COVER(1, 109, "WRITE_OK WDT_PERIOD");
                        (address == 10'h1C): `WF_COVER(1, 111, "WRITE_OK WDT_STATUS");
                        (address == 10'h108): `WF_COVER(1, 117, "WRITE_OK RF_HEALTH_FLAGS");
                        (address == 10'h118): `WF_COVER(1, 125, "WRITE_OK RF_SCRUB_CTRL");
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
// RF_WF_BIN 100 READ_OK WDT_LOCK
// RF_WF_SOURCE 100 06_watchdog_seq_lock.rfg:37
// RF_WF_BIN 101 WRITE_OK WDT_LOCK
// RF_WF_SOURCE 101 06_watchdog_seq_lock.rfg:37
// RF_WF_BIN 102 READ_OK WDT_PRESCALE_LOCK
// RF_WF_SOURCE 102 06_watchdog_seq_lock.rfg:47
// RF_WF_BIN 103 WRITE_OK WDT_PRESCALE_LOCK
// RF_WF_SOURCE 103 06_watchdog_seq_lock.rfg:47
// RF_WF_BIN 104 READ_OK WDT_CTRL
// RF_WF_SOURCE 104 06_watchdog_seq_lock.rfg:58
// RF_WF_BIN 105 WRITE_OK WDT_CTRL
// RF_WF_SOURCE 105 06_watchdog_seq_lock.rfg:58
// RF_WF_BIN 107 WRITE_OK WDT_KICK
// RF_WF_SOURCE 107 06_watchdog_seq_lock.rfg:71
// RF_WF_BIN 108 READ_OK WDT_PERIOD
// RF_WF_SOURCE 108 06_watchdog_seq_lock.rfg:78
// RF_WF_BIN 109 WRITE_OK WDT_PERIOD
// RF_WF_SOURCE 109 06_watchdog_seq_lock.rfg:78
// RF_WF_BIN 110 READ_OK WDT_STATUS
// RF_WF_SOURCE 110 06_watchdog_seq_lock.rfg:85
// RF_WF_BIN 111 WRITE_OK WDT_STATUS
// RF_WF_SOURCE 111 06_watchdog_seq_lock.rfg:85
// RF_WF_BIN 112 READ_OK RF_MAGIC_ID
// RF_WF_BIN 114 READ_OK RF_SCHEMA_HASH
// RF_WF_BIN 116 READ_OK RF_HEALTH_FLAGS
// RF_WF_BIN 117 WRITE_OK RF_HEALTH_FLAGS
// RF_WF_BIN 118 READ_OK RF_FAULT_ADDR
// RF_WF_BIN 120 READ_OK RF_ERR_COUNTERS
// RF_WF_BIN 122 READ_OK RF_SEC_COUNTERS
// RF_WF_BIN 124 READ_OK RF_SCRUB_CTRL
// RF_WF_BIN 125 WRITE_OK RF_SCRUB_CTRL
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
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_lock_wdt_lock
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.lk_wdt_lock_step);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "lock step");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_lock_wdt_prescale_lock
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'(u_top.u_regblock.lk_wdt_prescale_lock_step);
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "lock step");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_tmr_wdt_ctrl
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_wdt_ctrl_tmr_err)) begin
                    `WF_COVER(1, 32'd15, "TMR disagreement");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_wdt_ctrl_tmr_err)) begin
                    `WF_CHECKPOINT(1, 32'd15, "TMR agreement restored");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_sbe_wdt_period
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_wdt_period_sbe_err)) begin
                    `WF_COVER(1, 32'd13, "SECDED single-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_wdt_period_sbe_err && !u_top.u_regblock.reg_wdt_period_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd13, "SECDED clear after SBE");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_dbe_wdt_period
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_top.u_regblock.reg_wdt_period_dbe_err)) begin
                    `WF_COVER(1, 32'd14, "SECDED double-bit error");
                    pending <= 1'b1;
                end else if (pending && (!u_top.u_regblock.reg_wdt_period_sbe_err && !u_top.u_regblock.reg_wdt_period_dbe_err)) begin
                    `WF_CHECKPOINT(1, 32'd14, "SECDED clear after DBE");
                    pending <= 1'b0;
                end
            end
        end
    endgenerate
`endif
endmodule
`ifdef WAVEFORGE_TAGS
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
