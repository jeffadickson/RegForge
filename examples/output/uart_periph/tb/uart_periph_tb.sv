// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: uart_periph_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module uart_periph_tb;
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
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "uart_periph_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, uart_periph_tb);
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
    reg  [7:0] req_addr  = 8'd0;
    reg  [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = {4{1'b1}};
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;
    wire              irq_fault;
    wire              irq_out;
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    wire tb_ctrl_tx_en_o;
    wire tb_ctrl_rx_en_o;
    wire [1:0] tb_ctrl_parity_mode_o;
    wire [15:0] tb_baud_div_div_o;
    reg  tb_status_tx_full_i = 1'd0;
    reg  tb_status_rx_valid_i = 1'd0;
    reg  tb_status_frame_err_set = 1'd0;

    uart_periph_regblock u_dut (
        .clk(clk),
        .rst_n(rst_n),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write),
        .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .ctrl_tx_en_o(tb_ctrl_tx_en_o),
        .ctrl_rx_en_o(tb_ctrl_rx_en_o),
        .ctrl_parity_mode_o(tb_ctrl_parity_mode_o),
        .baud_div_div_o(tb_baud_div_div_o),
        .status_tx_full_i(tb_status_tx_full_i),
        .status_rx_valid_i(tb_status_rx_valid_i),
        .status_frame_err_set_i(tb_status_frame_err_set)
    );

    reg  [7:0] axil_awaddr = 8'd0; reg axil_awvalid = 1'b0; wire axil_awready;
    reg  [31:0] axil_wdata  = 32'd0; reg [3:0] axil_wstrb = {4{1'b1}}; reg axil_wvalid = 1'b0; wire axil_wready;
    wire [1:0] axil_bresp; wire axil_bvalid; reg axil_bready = 1'b0;
    reg  [7:0] axil_araddr = 8'd0; reg axil_arvalid = 1'b0; wire axil_arready;
    wire [31:0] axil_rdata; wire [1:0] axil_rresp; wire axil_rvalid; reg axil_rready = 1'b0;
    wire axil_aresetn = rst_n;
    uart_periph_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o()
        ,.status_tx_full_i(1'd0)
        ,.status_rx_valid_i(1'd0)
        ,.status_frame_err_set_i(1'd0)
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
        input [7:0] addr; input [31:0] data; input [3:0] strb; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input [7:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    task axil_write_stalled;
        input [7:0] addr; input [31:0] data; output [1:0] bresp;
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
        input [7:0] addr; output [31:0] data; output [1:0] rresp;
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

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;

    initial begin
        $display("=== RegForge Self-Checking TB: uart_periph (Schema 0xACA6297F) ===");
        repeat (6) @(posedge clk);
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(8'hC, rd_val, err_flag);
        check_eq("RF_MAGIC_ID", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_MAGIC_ID");
`endif
        bus_read(8'h10, rd_val, err_flag);
        check_eq("RF_SCHEMA_HASH", rd_val, 32'hACA6297F);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RF_SCHEMA_HASH");
`endif
        bus_read(8'hFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(8'h0, 32'h7, {4{1'b1}}, err_flag);
        u_dut.u_tmr_ctrl.q_a = ~u_dut.u_tmr_ctrl.q_a;
        bus_read(8'h0, rd_val, err_flag);
        check_eq("TMR_VOTED_CTRL", rd_val, 32'h7);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_VOTED_CTRL");
`endif
        repeat (2) @(posedge clk); #1;
        check_eq("TMR_SCRUBBED_CTRL", u_dut.u_tmr_ctrl.q_a, 32'h7);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "TMR_SCRUBBED_CTRL");
`endif
        bus_write(8'h4, 32'h1234, {4{1'b1}}, err_flag);
        u_dut.u_parity_baud_div.q_r = u_dut.u_parity_baud_div.q_r ^ 32'h1;
        @(posedge clk); #1;
        check_eq("PARITY_FAULT_IRQ_BAUD_DIV", {31'd0, irq_fault}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PARITY_FAULT_IRQ_BAUD_DIV");
`endif
        bus_read(8'h4, rd_val, err_flag);
        check_eq("PARITY_RD_ERR_BAUD_DIV", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "PARITY_RD_ERR_BAUD_DIV");
`endif
        bus_write(8'h4, 32'h1234, {4{1'b1}}, err_flag);
        axil_read_stalled(8'hC, rd_val, axi_resp);
        check_eq("AXIL_STALL_MAGIC", rd_val, 32'h52464731);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_MAGIC");
`endif
        check_eq("AXIL_STALL_OKAY", {30'd0, axi_resp}, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "AXIL_STALL_OKAY");
`endif
        // Primary-port access checks
        repeat (2) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("ACCESS_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_CTRL");
`endif
        bus_read(8'h4, rd_val, err_flag);
        check_eq("ACCESS_BAUD_DIV", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_BAUD_DIV");
`endif
        bus_read(8'h8, rd_val, err_flag);
        check_eq("ACCESS_STATUS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_STATUS");
`endif
        bus_read(8'hC, rd_val, err_flag);
        check_eq("ACCESS_RF_MAGIC_ID", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_MAGIC_ID");
`endif
        bus_read(8'h10, rd_val, err_flag);
        check_eq("ACCESS_RF_SCHEMA_HASH", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCHEMA_HASH");
`endif
        bus_read(8'h14, rd_val, err_flag);
        check_eq("ACCESS_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_HEALTH_FLAGS");
`endif
        bus_read(8'h18, rd_val, err_flag);
        check_eq("ACCESS_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_FAULT_ADDR");
`endif
        bus_read(8'h1C, rd_val, err_flag);
        check_eq("ACCESS_RF_ERR_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_ERR_COUNTERS");
`endif
        bus_read(8'h20, rd_val, err_flag);
        check_eq("ACCESS_RF_SEC_COUNTERS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SEC_COUNTERS");
`endif
        bus_read(8'h24, rd_val, err_flag);
        check_eq("ACCESS_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_RF_SCRUB_CTRL");
`endif
        bus_write(8'hFC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("UNMAPPED_WRITE_ERR", err_flag, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_WRITE_ERR");
`endif
        bus_read(8'h14, rd_val, err_flag);
        check_eq("FAULT_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_STICKY", rd_val & 32'h80, 32'h80);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_STICKY");
`endif
        bus_read(8'h18, rd_val, err_flag);
        check_eq("FAULT_RF_FAULT_ADDR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "FAULT_RF_FAULT_ADDR");
`endif
        check_eq("DECODE_ADDR", rd_val, 32'hFC);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_ADDR");
`endif
        bus_write(8'h14, 32'h80, {4{1'b1}}, err_flag);
        check_eq("CLEAR_BUS_FAULT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEAR_BUS_FAULT");
`endif
        bus_read(8'h14, rd_val, err_flag);
        check_eq("CLEARED_RF_HEALTH_FLAGS", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "CLEARED_RF_HEALTH_FLAGS");
`endif
        check_eq("DECODE_CLEARED", rd_val & 32'h80, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "DECODE_CLEARED");
`endif
        bus_write(8'h24, 32'h1, {4{1'b1}}, err_flag);
        check_eq("SCRUB_ENABLE", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLE");
`endif
        bus_read(8'h24, rd_val, err_flag);
        check_eq("ENABLED_RF_SCRUB_CTRL", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ENABLED_RF_SCRUB_CTRL");
`endif
        check_eq("SCRUB_ENABLED", rd_val & 32'd1, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "SCRUB_ENABLED");
`endif
        @(negedge clk);
        tb_status_frame_err_set = '1;
        @(negedge clk);
        tb_status_frame_err_set = '0;
        bus_read(8'h8, rd_val, err_flag);
        check_eq("RD_OK_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_STATUS");
`endif
        check_eq("W1C_BEFORE_STATUS", rd_val & 32'h4, 32'h4);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_BEFORE_STATUS");
`endif
        bus_write(8'h8, 32'h4, {4{1'b1}}, err_flag);
        check_eq("WR_OK_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_STATUS");
`endif
        bus_read(8'h8, rd_val, err_flag);
        check_eq("RD_OK_STATUS", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_STATUS");
`endif
        check_eq("W1C_AFTER_STATUS", rd_val & 32'h4, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "W1C_AFTER_STATUS");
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
        reg [7:0] accepted_address;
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
        reg [7:0] accepted_address;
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
        reg [7:0] accepted_address;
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
        reg [7:0] accepted_address;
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
`endif
`ifdef WAVEFORGE_TAGS
    // Capture the accepted request before the requester can change it.
    // The core registers its response on that edge. Sample it after NBA
    // updates at the falling edge, including on consecutive transfers.
    generate if (1) begin : rf_word_cov
        `RF_WF_CHANNEL
        reg pending = 1'b0;
        reg writing;
        reg [7:0] address;
        reg [3:0] strobes;
        wire active = (rst_n === 1'b1);
        wire completed = active && pending && (u_dut.resp_valid === 1'b1);
        always @(posedge clk) begin
            pending <= active && (u_dut.req_valid === 1'b1) && (u_dut.req_ready === 1'b1);
            writing <= u_dut.req_write;
            address <= u_dut.req_addr;
            strobes <= u_dut.req_wstrb;
        end
        always @(negedge clk) begin
            if (completed) begin
                case ({writing, u_dut.resp_err})
                    2'b01: `WF_COVER(1, 1, "READ_ERR");
                    2'b11: `WF_COVER(1, 2, "WRITE_ERR");
                    2'b00: case (1'b1)
                        (address == 8'h0): `WF_COVER(1, 100, "READ_OK CTRL");
                        (address == 8'h4): `WF_COVER(1, 102, "READ_OK BAUD_DIV");
                        (address == 8'h8): `WF_COVER(1, 104, "READ_OK STATUS");
                        (address == 8'hC): `WF_COVER(1, 106, "READ_OK RF_MAGIC_ID");
                        (address == 8'h10): `WF_COVER(1, 108, "READ_OK RF_SCHEMA_HASH");
                        (address == 8'h14): `WF_COVER(1, 110, "READ_OK RF_HEALTH_FLAGS");
                        (address == 8'h18): `WF_COVER(1, 112, "READ_OK RF_FAULT_ADDR");
                        (address == 8'h1C): `WF_COVER(1, 114, "READ_OK RF_ERR_COUNTERS");
                        (address == 8'h20): `WF_COVER(1, 116, "READ_OK RF_SEC_COUNTERS");
                        (address == 8'h24): `WF_COVER(1, 118, "READ_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 8'h0): `WF_COVER(1, 101, "WRITE_OK CTRL");
                        (address == 8'h4): `WF_COVER(1, 103, "WRITE_OK BAUD_DIV");
                        (address == 8'h8): `WF_COVER(1, 105, "WRITE_OK STATUS");
                        (address == 8'h14): `WF_COVER(1, 111, "WRITE_OK RF_HEALTH_FLAGS");
                        (address == 8'h24): `WF_COVER(1, 119, "WRITE_OK RF_SCRUB_CTRL");
                        default: begin end
                    endcase
                    default: begin end
                endcase
            end
        end
    if (1) begin : lane_0
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[0] === 1'b1))
                `WF_COVER(1, 3, "WSTRB 0");
        end
    end
    if (1) begin : lane_1
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[1] === 1'b1))
                `WF_COVER(1, 4, "WSTRB 1");
        end
    end
    if (1) begin : lane_2
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[2] === 1'b1))
                `WF_COVER(1, 5, "WSTRB 2");
        end
    end
    if (1) begin : lane_3
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[3] === 1'b1))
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
// RF_WF_BIN 100 READ_OK CTRL
// RF_WF_SOURCE 100 05_uart_peripheral.yaml:11
// RF_WF_BIN 101 WRITE_OK CTRL
// RF_WF_SOURCE 101 05_uart_peripheral.yaml:11
// RF_WF_BIN 102 READ_OK BAUD_DIV
// RF_WF_SOURCE 102 05_uart_peripheral.yaml:33
// RF_WF_BIN 103 WRITE_OK BAUD_DIV
// RF_WF_SOURCE 103 05_uart_peripheral.yaml:33
// RF_WF_BIN 104 READ_OK STATUS
// RF_WF_SOURCE 104 05_uart_peripheral.yaml:44
// RF_WF_BIN 105 WRITE_OK STATUS
// RF_WF_SOURCE 105 05_uart_peripheral.yaml:44
// RF_WF_BIN 106 READ_OK RF_MAGIC_ID
// RF_WF_BIN 108 READ_OK RF_SCHEMA_HASH
// RF_WF_BIN 110 READ_OK RF_HEALTH_FLAGS
// RF_WF_BIN 111 WRITE_OK RF_HEALTH_FLAGS
// RF_WF_BIN 112 READ_OK RF_FAULT_ADDR
// RF_WF_BIN 114 READ_OK RF_ERR_COUNTERS
// RF_WF_BIN 116 READ_OK RF_SEC_COUNTERS
// RF_WF_BIN 118 READ_OK RF_SCRUB_CTRL
// RF_WF_BIN 119 WRITE_OK RF_SCRUB_CTRL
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
            wire [15:0] observed = 16'({u_dut.resp_valid, (u_dut.req_valid & u_dut.req_ready)});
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
                else if (!pending && (u_dut.resp_valid && u_dut.resp_err)) begin
                    `WF_COVER(1, 32'd11, "bus error");
                    pending <= 1'b1;
                end else if (pending && (u_dut.resp_valid && !u_dut.resp_err)) begin
                    `WF_CHECKPOINT(1, 32'd11, "bus success after error");
                    pending <= 1'b0;
                end
            end
        end
        // Fault bits 6:0 = lock, parity, SBE, DBE, TMR, shadow update, shadow storage.
        if (1) begin : rf_wf_faults
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_dut.any_lock_err, u_dut.any_parity_err, u_dut.any_sbe_err, u_dut.any_dbe_err, u_dut.any_tmr_err, u_dut.any_shd_upd_err, u_dut.any_shd_stg_err});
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
            wire [15:0] observed = 16'(u_dut.ecc_scrub_pulse_o);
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
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_tmr_ctrl
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_dut.reg_ctrl_tmr_err)) begin
                    `WF_COVER(1, 32'd15, "TMR disagreement");
                    pending <= 1'b1;
                end else if (pending && (!u_dut.reg_ctrl_tmr_err)) begin
                    `WF_CHECKPOINT(1, 32'd15, "TMR agreement restored");
                    pending <= 1'b0;
                end
            end
        end
        if (RF_WF_SELECTED_PAGE == 0) begin : rf_wf_parity_baud_div
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_dut.reg_baud_div_parity_err)) begin
                    `WF_COVER(1, 32'd12, "parity error");
                    pending <= 1'b1;
                end else if (pending && (!u_dut.reg_baud_div_parity_err)) begin
                    `WF_CHECKPOINT(1, 32'd12, "parity clear");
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
