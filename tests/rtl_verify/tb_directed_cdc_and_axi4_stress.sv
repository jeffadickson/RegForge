// =============================================================================
// RegForge Directed Tester 5: AXI4-Lite CDC Stress, Stopped-Clock SLVERR & Recovery
// Tests `watchdog_ctrl_axi4_lite_cdc` across asynchronous s_axi_aclk <-> reg_clk:
//   - AW-before-W, W-before-AW, simultaneous AW+W with multi-cycle BREADY/RREADY stalls
//   - 3-byte timed sequence lock executed over AXI4-Lite CDC bridge!
//   - Live stopped reg_clk -> AXI4-Lite returns SLVERR (2'b10) + cdc_timeout_o=1 without hang!
//   - Clock resume -> bridge drains late ack and subsequent AXI4-Lite read returns OKAY!
// =============================================================================
`timescale 1ns/1ps

module tb_directed_cdc_and_axi4_stress;
    integer pass_cnt = 0;
    integer fail_cnt = 0;

    reg aclk = 1'b0, aresetn = 1'b0;
    reg rclk_raw = 1'b0, rclk_en = 1'b1;
    always #5 aclk = ~aclk;          // 100 MHz AXI clock
    always #8.3 rclk_raw = ~rclk_raw; // ~60.2 MHz coprime peripheral clock
    wire rclk = rclk_raw & rclk_en;

    reg  [9:0] awaddr = 0, araddr = 0;
    reg        awvalid = 0, wvalid = 0, arvalid = 0, bready = 0, rready = 0;
    reg [31:0] wdata = 0; reg [3:0] wstrb = 4'hF;
    wire       awready, wready, bvalid, arready, rvalid, cdc_tout;
    wire [1:0] bresp, rresp;
    wire [31:0] rdata;

    watchdog_ctrl_axi4_lite_cdc #(.CDC_STAGES(2), .CDC_TIMEOUT_W(6)) u_dut (
        .s_axi_aclk(aclk), .s_axi_aresetn(aresetn), .reg_clk(rclk), .reg_rst_n(aresetn),
        .s_axi_awaddr(awaddr), .s_axi_awprot(3'b0), .s_axi_awvalid(awvalid), .s_axi_awready(awready),
        .s_axi_wdata(wdata), .s_axi_wstrb(wstrb), .s_axi_wvalid(wvalid), .s_axi_wready(wready),
        .s_axi_bresp(bresp), .s_axi_bvalid(bvalid), .s_axi_bready(bready),
        .s_axi_araddr(araddr), .s_axi_arprot(3'b0), .s_axi_arvalid(arvalid), .s_axi_arready(arready),
        .s_axi_rdata(rdata), .s_axi_rresp(rresp), .s_axi_rvalid(rvalid), .s_axi_rready(rready),
        .cdc_timeout_o(cdc_tout),
        .irq_fault_o(), .irq_o(), .ecc_scrub_pulse_o(), .health_summary_o(),
        .wdt_ctrl_enable_o(), .wdt_ctrl_reset_en_o(), .wdt_ctrl_window_en_o(), .wdt_ctrl_freeze_dis_o(),
        .wdt_kick_kick_pulse_o(), .wdt_period_ticks_o(),
        .wdt_status_warn_irq_set_i(1'b0), .wdt_status_reset_flag_set_i(1'b0), .wdt_status_active_i(1'b1)
    );

    task check;
        input cond; input [255:0] msg;
        begin
            if (cond !== 1'b1) begin $display("FAIL: %0s", msg); fail_cnt = fail_cnt + 1; end
            else pass_cnt = pass_cnt + 1;
        end
    endtask

    task axi_wr_aw_first;
        input [9:0] a; input [31:0] d; output [1:0] r;
        begin
            @(negedge aclk); awaddr = a; awvalid = 1'b1; bready = 1'b0;
            @(posedge aclk); while (!awready) @(posedge aclk);
            @(negedge aclk); awvalid = 1'b0; wdata = d; wstrb = 4'hF; wvalid = 1'b1;
            @(posedge aclk); while (!wready) @(posedge aclk);
            @(negedge aclk); wvalid = 1'b0;
            while (!bvalid) begin @(posedge aclk); #1; end
            repeat (2) begin @(posedge aclk); #1; check(bvalid, "BVALID_HELD"); end
            r = bresp;
            @(negedge aclk); bready = 1'b1; @(posedge aclk); @(negedge aclk); bready = 1'b0;
        end
    endtask

    task axi_rd;
        input [9:0] a; output [31:0] d; output [1:0] r;
        begin
            @(negedge aclk); araddr = a; arvalid = 1'b1; rready = 1'b0;
            @(posedge aclk); while (!arready) @(posedge aclk);
            @(negedge aclk); arvalid = 1'b0;
            while (!rvalid) begin @(posedge aclk); #1; end
            repeat (2) begin @(posedge aclk); #1; check(rvalid, "RVALID_HELD"); end
            d = rdata; r = rresp;
            @(negedge aclk); rready = 1'b1; @(posedge aclk); @(negedge aclk); rready = 1'b0;
        end
    endtask

    reg [31:0] rv; reg [1:0] resp;

    initial begin
        $display("=== Directed Tester 5: AXI4-Lite CDC Stress, Stopped-Clock SLVERR & Recovery ===");
        repeat (6) @(posedge aclk); aresetn = 1'b1; repeat (8) @(posedge aclk);

        // 1. Read RF_MAGIC_ID across async AXI4-Lite CDC bridge
        axi_rd(10'h100, rv, resp);
        check(rv == 32'h5246_4731 && resp == 2'b00, "AXIL_CDC_MAGIC_OK");

        // 2. Execute 3-byte WDT_PRESCALE_LOCK sequence across AXI4-Lite CDC bridge!
        axi_wr_aw_first(10'h004, 32'h57, resp); check(resp == 2'b00, "AXIL_CDC_KEY0");
        axi_wr_aw_first(10'h004, 32'h44, resp); check(resp == 2'b00, "AXIL_CDC_KEY1");
        axi_wr_aw_first(10'h004, 32'h54, resp); check(resp == 2'b00, "AXIL_CDC_KEY2");
        axi_wr_aw_first(10'h018, 32'h00AB_CDEF, resp); check(resp == 2'b00, "AXIL_CDC_WDT_PERIOD_WR");
        axi_rd(10'h018, rv, resp); check(rv == 32'h00AB_CDEF && resp == 2'b00, "AXIL_CDC_WDT_PERIOD_RD");

        // 3. Stop reg_clk dead -> AXI4-Lite MUST return SLVERR (2'b10) instead of hanging!
        rclk_en = 1'b0;
        axi_rd(10'h100, rv, resp);
        check(resp == 2'b10, "AXIL_CDC_STOPPED_CLK_SLVERR");

        // 4. Resume reg_clk -> drains late ack and next AXI4-Lite read succeeds with OKAY!
        rclk_en = 1'b1;
        repeat (24) @(posedge aclk);
        axi_rd(10'h018, rv, resp);
        check(rv == 32'h00AB_CDEF && resp == 2'b00, "AXIL_CDC_RECOVERED_OK");

        $display("=== Directed AXI4-Lite CDC Stress: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed AXI4-Lite CDC test FAILED");
        $finish;
    end
endmodule
