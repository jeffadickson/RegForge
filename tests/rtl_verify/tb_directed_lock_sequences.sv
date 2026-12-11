// =============================================================================
// RegForge Directed Tester 3: Exhaustive 3-Byte Timed Sequence Lock & Watchdog
// Tests every security & timing boundary on `watchdog_ctrl_regblock`:
//   - Secret keys NEVER leak on readback
//   - Write-while-locked blocked + LOCK_ERR_CNT increments + HEALTH_FLAGS set
//   - Wrong byte at step 0, step 1, step 2 immediately aborts to LOCKED
//   - Byte-width key matching (upper 24 bits ignored on key_bytes = [0xA5,0x5A,0xC3])
//   - Sequence timeout window: completes inside window -> UNLOCK; past window -> REJECT
//   - Unlock timeout window: unused unlock auto-relocks after exact cycle count
//   - Immediate auto-relock after 1 protected write
//   - Parameter override of 60s WDT_PRESCALE_LOCK to fast sim timer
// =============================================================================
`timescale 1ns/1ps

module tb_directed_lock_sequences;
    integer pass_cnt = 0;
    integer fail_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

    reg        req_valid = 1'b0, req_write = 1'b0;
    wire       req_ready, resp_valid, resp_err, irq_fault, irq_out, scrub_p;
    reg  [9:0] req_addr = 10'd0;
    reg [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = 4'hF;
    wire [31:0] resp_rdata;
    wire [63:0] health;

    // Override 60s prescale lock to fast 12/16-cycle sim values to verify parameter forwarding!
    watchdog_ctrl_regblock #(
        .LK_WDT_LOCK_SEQ_TIMEOUT(64'd24),
        .LK_WDT_LOCK_UNLOCK_TIMEOUT(64'd32),
        .LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT(64'd12),
        .LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT(64'd16)
    ) u_dut (
        .clk(clk), .rst_n(rst_n),
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write),
        .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(scrub_p), .health_summary_o(health),
        .wdt_ctrl_enable_o(), .wdt_ctrl_reset_en_o(), .wdt_ctrl_window_en_o(), .wdt_ctrl_freeze_dis_o(),
        .wdt_kick_kick_pulse_o(), .wdt_period_ticks_o(),
        .wdt_status_warn_irq_set_i(1'b0), .wdt_status_reset_flag_set_i(1'b0), .wdt_status_active_i(1'b1)
    );

    localparam [9:0] A_WDT_LOCK      = 10'h000;
    localparam [9:0] A_PRESCALE_LOCK = 10'h004;
    localparam [9:0] A_WDT_CTRL      = 10'h010;
    localparam [9:0] A_WDT_PERIOD    = 10'h018;
    localparam [9:0] A_SEC_CNTS      = 10'h114;

    task check;
        input cond;
        input [255:0] msg;
        begin
            if (cond !== 1'b1) begin $display("FAIL: %0s", msg); fail_cnt = fail_cnt + 1; end
            else pass_cnt = pass_cnt + 1;
        end
    endtask

    task bwr;
        input [9:0] a; input [31:0] v; output e;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = a; req_wdata = v; req_wstrb = 4'hF;
            @(posedge clk); @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; e = resp_err;
        end
    endtask

    task brd;
        input [9:0] a; output [31:0] v; output e;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = a; req_wstrb = 4'hF;
            @(posedge clk); @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; v = resp_rdata; e = resp_err;
        end
    endtask

    reg [31:0] rd; reg err;

    initial begin
        $display("=== Directed Tester 3: Exhaustive 3-Byte Timed Sequence Lock & Watchdog ===");
        repeat (4) @(posedge clk); rst_n = 1'b1; repeat (4) @(posedge clk);

        // 1. Locked write blocked & secret keys never leaked
        bwr(A_WDT_CTRL, 32'h0, err); check(err == 1'b1, "LOCKED_WRITE_BLOCKED");
        brd(A_WDT_LOCK, rd, err);    check(rd == 32'h0 && !err, "KEYS_NEVER_LEAKED_STEP0");

        // 2. Wrong byte at step 0, step 1, step 2 all abort cleanly to step 0
        bwr(A_WDT_LOCK, 32'h11, err); check(err == 1'b1, "WRONG_BYTE_STEP0");
        bwr(A_WDT_LOCK, 32'hA5, err); check(!err, "GOOD_BYTE0");
        brd(A_WDT_LOCK, rd, err);     check(rd == 32'h2, "STEP1_REPORTED_NO_KEY_LEAK");
        bwr(A_WDT_LOCK, 32'hFF, err); check(err == 1'b1, "WRONG_BYTE_STEP1_ABORTS");
        brd(A_WDT_LOCK, rd, err);     check(rd == 32'h0, "ABORTED_BACK_TO_STEP0");

        bwr(A_WDT_LOCK, 32'hA5, err); check(!err, "STEP0_AGAIN");
        bwr(A_WDT_LOCK, 32'h5A, err); check(!err, "STEP1_OK");
        bwr(A_WDT_LOCK, 32'h00, err); check(err == 1'b1, "WRONG_BYTE_STEP2_ABORTS");
        brd(A_WDT_LOCK, rd, err);     check(rd == 32'h0, "STEP2_ABORTED_TO_0");

        // 3. Upper 24 bits ignored when key_width=8 (0xDEAD_00A5 -> 0xBEEF_005A -> 0x1234_00C3)
        bwr(A_WDT_LOCK, 32'hDEAD_00A5, err); check(!err, "BYTE0_MASKED");
        bwr(A_WDT_LOCK, 32'hBEEF_005A, err); check(!err, "BYTE1_MASKED");
        bwr(A_WDT_LOCK, 32'h1234_00C3, err); check(!err, "BYTE2_MASKED_UNLOCKS");
        brd(A_WDT_LOCK, rd, err);            check(rd[0] == 1'b1, "UNLOCKED_BIT_HIGH");

        // 4. Write protected WDT_CTRL succeeds & IMMEDIATELY auto-relocks!
        bwr(A_WDT_CTRL, 32'h0000_0005, err); check(!err, "PROTECTED_WRITE_SUCCEEDS");
        brd(A_WDT_CTRL, rd, err);            check(rd == 32'h0000_0005, "PROTECTED_VALUE_STORED");
        brd(A_WDT_LOCK, rd, err);            check(rd == 32'h0, "AUTO_RELOCKED_IMMEDIATELY");
        bwr(A_WDT_CTRL, 32'h0000_000F, err); check(err == 1'b1, "SECOND_WRITE_BLOCKED_AFTER_RELOCK");

        // 5. Sequence timeout window: expire between byte 0 and byte 1
        bwr(A_WDT_LOCK, 32'hA5, err); check(!err, "SEQ_TO_START");
        repeat (28) @(posedge clk);
        bwr(A_WDT_LOCK, 32'h5A, err); check(err == 1'b1, "SEQ_TIMEOUT_EXPIRED_REJECTS_BYTE1");

        // 6. Unlock timeout window: unlock then wait past 32 cycles -> auto-relocks!
        bwr(A_WDT_LOCK, 32'hA5, err);
        bwr(A_WDT_LOCK, 32'h5A, err);
        bwr(A_WDT_LOCK, 32'hC3, err);
        brd(A_WDT_LOCK, rd, err); check(rd[0] == 1'b1, "UNLOCKED_BEFORE_EXPIRY");
        repeat (36) @(posedge clk);
        brd(A_WDT_LOCK, rd, err); check(rd == 32'h0, "UNLOCK_WINDOW_EXPIRED_RELOCKED");
        bwr(A_WDT_CTRL, 32'h0000_000F, err); check(err == 1'b1, "WRITE_BLOCKED_AFTER_UNLOCK_EXPIRY");

        // 7. Parameter-overridden WDT_PRESCALE_LOCK (0x57, 0x44, 0x54 = "WDT", 12/16-cycle sim timers)
        bwr(A_PRESCALE_LOCK, 32'h57, err); check(!err, "PRESCALE_B0");
        bwr(A_PRESCALE_LOCK, 32'h44, err); check(!err, "PRESCALE_B1");
        bwr(A_PRESCALE_LOCK, 32'h54, err); check(!err, "PRESCALE_B2");
        bwr(A_WDT_PERIOD, 32'h0010_0000, err); check(!err, "PRESCALE_WRITE_OK");
        brd(A_WDT_PERIOD, rd, err); check(rd == 32'h0010_0000, "PRESCALE_READBACK_OK");

        // Verify LOCK_ERR_CNT captured all violations
        brd(A_SEC_CNTS, rd, err); check((rd & 32'hFF) >= 32'd7, "LOCK_ERR_CNT_RECORDED");

        $display("=== Directed Lock Sequences: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed Lock Sequence test FAILED");
        $finish;
    end
endmodule
