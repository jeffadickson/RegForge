// =============================================================================
// RegForge Directed Tester 1: Exhaustive Hsiao (39,32) SECDED Fault Injection
// Tests:
//   - All 39 single-bit flips (32 data bits + 7 check bits): exact correction,
//     sbe_err==1, dbe_err==0, and 1-cycle auto-scrub healing + scrub_pulse!
//   - All 741 (39 choose 2) double-bit error pairs: dbe_err==1, sbe_err==0!
//   - Periodic background scrubbing (SCRUB_PERIOD=8) & on-demand scrub_req!
// =============================================================================
`timescale 1ns/1ps

module tb_directed_secded_exhaustive;
    integer pass_cnt = 0;
    integer fail_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

    reg         we = 1'b0;
    reg         scrub_en = 1'b1;
    reg         scrub_req = 1'b0;
    reg  [31:0] d = 32'h0;
    wire [31:0] q_auto, q_per;
    wire        sbe_auto, dbe_auto, sp_auto;
    wire        sbe_per,  dbe_per,  sp_per;

    // Instance A: Immediate Auto-Scrub (SCRUB=1, SCRUB_PERIOD=0)
    spacecraft_ctrl_secded_reg #(.RESET_VAL(32'hA5C3_5A96), .SCRUB(1), .SCRUB_PERIOD(0)) u_auto (
        .clk(clk), .rst_n(rst_n), .we(we), .scrub_en(scrub_en), .scrub_req(scrub_req),
        .d(d), .q(q_auto), .sbe_err(sbe_auto), .dbe_err(dbe_auto), .scrub_pulse(sp_auto)
    );

    // Instance B: Periodic Scrubber (SCRUB=1, SCRUB_PERIOD=8)
    spacecraft_ctrl_secded_reg #(.RESET_VAL(32'h1234_5678), .SCRUB(1), .SCRUB_PERIOD(8)) u_per (
        .clk(clk), .rst_n(rst_n), .we(we), .scrub_en(scrub_en), .scrub_req(scrub_req),
        .d(d), .q(q_per), .sbe_err(sbe_per), .dbe_err(dbe_per), .scrub_pulse(sp_per)
    );

    task check;
        input cond;
        input [255:0] msg;
        begin
            if (cond !== 1'b1) begin
                $display("FAIL: %0s", msg);
                fail_cnt = fail_cnt + 1;
            end else begin
                pass_cnt = pass_cnt + 1;
            end
        end
    endtask

    integer i, j;
    reg [31:0] gold_d;
    reg [6:0]  gold_c;

    initial begin
        $display("=== Directed Tester 1: Exhaustive Hsiao (39,32) SECDED Fault Injection ===");
        repeat (4) @(posedge clk);
        rst_n = 1'b1;
        repeat (2) @(posedge clk);

        // Write reference pattern
        @(negedge clk); we = 1'b1; d = 32'hCAFE_BABE;
        @(posedge clk); @(negedge clk); we = 1'b0;
        @(posedge clk); #1;
        gold_d = u_auto.data_q;
        gold_c = u_auto.cb_q;
        check((q_auto === 32'hCAFE_BABE) && !sbe_auto && !dbe_auto, "SECDED_INIT_CLEAN");

        // 1. Exhaustive 1-bit SEU across ALL 39 bits (32 data + 7 check) + auto-scrub verification
        for (i = 0; i < 39; i = i + 1) begin
            @(negedge clk);
            if (i < 32) u_auto.data_q = gold_d ^ (32'h1 << i);
            else        u_auto.cb_q   = gold_c ^ (7'h1  << (i - 32));
            #1;
            if (q_auto !== 32'hCAFE_BABE || !sbe_auto || dbe_auto) begin
                $display("FAIL [SBE bit %0d]: q=0x%08h sbe=%b dbe=%b", i, q_auto, sbe_auto, dbe_auto);
                fail_cnt = fail_cnt + 1;
            end else begin
                pass_cnt = pass_cnt + 1;
            end
            // Next clock edge MUST auto-scrub back to clean codeword & assert scrub_pulse
            @(posedge clk); #1;
            if (u_auto.data_q !== gold_d || u_auto.cb_q !== gold_c || !sp_auto || sbe_auto || dbe_auto) begin
                $display("FAIL [AUTO_SCRUB bit %0d]: data_q=0x%08h cb_q=0x%02h sp=%b", i, u_auto.data_q, u_auto.cb_q, sp_auto);
                fail_cnt = fail_cnt + 1;
            end else begin
                pass_cnt = pass_cnt + 1;
            end
        end

        // 2. Exhaustive 2-bit MBU across ALL (39 choose 2) = 741 bit pairs!
        scrub_en = 1'b0; // disable scrub while sweeping pure combinational DBE detection
        for (i = 0; i < 39; i = i + 1) begin
            for (j = i + 1; j < 39; j = j + 1) begin
                u_auto.data_q = gold_d;
                u_auto.cb_q   = gold_c;
                if (i < 32) u_auto.data_q = u_auto.data_q ^ (32'h1 << i);
                else        u_auto.cb_q   = u_auto.cb_q   ^ (7'h1  << (i - 32));
                if (j < 32) u_auto.data_q = u_auto.data_q ^ (32'h1 << j);
                else        u_auto.cb_q   = u_auto.cb_q   ^ (7'h1  << (j - 32));
                #1;
                if (!dbe_auto || sbe_auto) begin
                    $display("FAIL [DBE pair (%0d,%0d)]: sbe=%b dbe=%b", i, j, sbe_auto, dbe_auto);
                    fail_cnt = fail_cnt + 1;
                end else begin
                    pass_cnt = pass_cnt + 1;
                end
            end
        end
        u_auto.data_q = gold_d; u_auto.cb_q = gold_c;

        // 3. Periodic Scrubber (SCRUB_PERIOD=8) + On-Demand scrub_req while scrub_en=0
        scrub_en = 1'b1;
        @(negedge clk); u_per.data_q = u_per.data_q ^ 32'h0001_0000;
        repeat (10) @(posedge clk); #1;
        check((u_per.data_q === 32'hCAFE_BABE) && !sbe_per, "PERIODIC_SCRUB_HEALED");

        // Disable background scrubbing, inject fault, verify it stays upset, then force on-demand scrub!
        scrub_en = 1'b0;
        @(negedge clk); u_per.data_q = u_per.data_q ^ 32'h0000_0080;
        repeat (10) @(posedge clk); #1;
        check((u_per.data_q !== 32'hCAFE_BABE) && (q_per === 32'hCAFE_BABE) && sbe_per, "SCRUB_DISABLED_STILL_CORRECTS_OUT");
        @(negedge clk); scrub_req = 1'b1;
        @(posedge clk); @(negedge clk); scrub_req = 1'b0; #1;
        check((u_per.data_q === 32'hCAFE_BABE) && !sbe_per, "ON_DEMAND_SCRUB_REQ_HEALED");

        $display("=== Directed SECDED Exhaustive: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed SECDED test FAILED");
        $finish;
    end
endmodule
