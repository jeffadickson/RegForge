// =============================================================================
// RegForge Directed Tester 2: Exhaustive TMR Self-Refresh, Parity & Shadow Faults
// Tests:
//   - TMR: All 32 bits x 3 replicas (96 flips) + full-word inversion + back-to-back
//     continuous radiation hits across A -> B -> C proving every-cycle self-refresh!
//   - Parity: Even & Odd parity across all 32 data bits + parity flop (66 flips)!
//   - Shadow: 1-write non-commit, read-abort, mismatched 2nd write upd_err, matching
//     commit, and storage replica SEU stg_err!
// =============================================================================
`timescale 1ns/1ps

module tb_directed_tmr_and_parity_faults;
    integer pass_cnt = 0;
    integer fail_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

    reg         we = 1'b0;
    reg         re = 1'b0;
    reg         scrub_en = 1'b1;
    reg         scrub_req = 1'b0;
    reg  [31:0] d = 32'h0;

    wire [31:0] q_tmr; wire tmr_err, tmr_sp;
    spacecraft_ctrl_tmr_reg #(.WIDTH(32), .RESET_VAL(32'h1122_3344), .SCRUB(1)) u_tmr (
        .clk(clk), .rst_n(rst_n), .we(we), .scrub_en(scrub_en), .scrub_req(scrub_req),
        .d(d), .q(q_tmr), .tmr_err(tmr_err), .scrub_pulse(tmr_sp)
    );

    wire [31:0] q_pe, q_po; wire err_pe, err_po;
    spacecraft_ctrl_parity_reg #(.WIDTH(32), .ODD(0), .RESET_VAL(32'hA55A_0001)) u_par_even (
        .clk(clk), .rst_n(rst_n), .we(we), .d(d), .q(q_pe), .parity_err(err_pe)
    );
    spacecraft_ctrl_parity_reg #(.WIDTH(32), .ODD(1), .RESET_VAL(32'hA55A_0001)) u_par_odd (
        .clk(clk), .rst_n(rst_n), .we(we), .d(d), .q(q_po), .parity_err(err_po)
    );

    wire [31:0] q_sh; wire sh_upd_err, sh_stg_err;
    spacecraft_ctrl_shadow_reg #(.WIDTH(32), .RESET_VAL(32'h0000_0000)) u_shd (
        .clk(clk), .rst_n(rst_n), .we(we), .re(re), .d(d), .q(q_sh), .upd_err(sh_upd_err), .stg_err(sh_stg_err)
    );

    task check;
        input cond;
        input [255:0] msg;
        begin
            if (cond !== 1'b1) begin $display("FAIL: %0s", msg); fail_cnt = fail_cnt + 1; end
            else pass_cnt = pass_cnt + 1;
        end
    endtask

    integer b, r;
    localparam [31:0] PAT = 32'h5A3C_96F1;

    initial begin
        $display("=== Directed Tester 2: Exhaustive TMR Self-Refresh, Parity & Shadow Faults ===");
        repeat (4) @(posedge clk);
        rst_n = 1'b1;
        repeat (2) @(posedge clk);

        // Load reference pattern
        @(negedge clk); we = 1'b1; d = PAT;
        @(posedge clk); @(negedge clk); we = 1'b0;
        @(posedge clk); #1;

        // 1. TMR: Sweep ALL 32 bits x 3 replicas (96 single-bit upsets) + verify 1-cycle self-refresh!
        for (r = 0; r < 3; r = r + 1) begin
            for (b = 0; b < 32; b = b + 1) begin
                @(negedge clk);
                if (r == 0)      u_tmr.q_a = PAT ^ (32'h1 << b);
                else if (r == 1) u_tmr.q_b = PAT ^ (32'h1 << b);
                else             u_tmr.q_c = PAT ^ (32'h1 << b);
                #1;
                check((q_tmr === PAT) && tmr_err, "TMR_VOTE_MASKED");
                // Next rising edge MUST unconditionally self-refresh replica back to PAT!
                @(posedge clk); #1;
                check((u_tmr.q_a === PAT) && (u_tmr.q_b === PAT) && (u_tmr.q_c === PAT) && !tmr_err && tmr_sp, "TMR_1CYCLE_SELF_REFRESH");
            end
        end

        // 2. TMR: Continuous back-to-back full-word hits across A -> B -> C on consecutive cycles!
        @(negedge clk); u_tmr.q_a = ~PAT; #1; check(q_tmr === PAT && tmr_err, "TMR_HIT_A");
        @(posedge clk); #1; check(u_tmr.q_a === PAT && !tmr_err, "TMR_HEAL_A");
        @(negedge clk); u_tmr.q_b = ~PAT; #1; check(q_tmr === PAT && tmr_err, "TMR_HIT_B");
        @(posedge clk); #1; check(u_tmr.q_b === PAT && !tmr_err, "TMR_HEAL_B");
        @(negedge clk); u_tmr.q_c = ~PAT; #1; check(q_tmr === PAT && tmr_err, "TMR_HIT_C");
        @(posedge clk); #1; check(u_tmr.q_c === PAT && !tmr_err, "TMR_HEAL_C");

        // 3. Parity: Sweep ALL 32 data bits + parity flop for BOTH Even & Odd parity (66 flips)!
        for (b = 0; b < 33; b = b + 1) begin
            if (b < 32) begin
                u_par_even.q_r = PAT ^ (32'h1 << b);
                u_par_odd.q_r  = PAT ^ (32'h1 << b);
            end else begin
                u_par_even.q_r = PAT; u_par_even.p_r = ~u_par_even.p_r;
                u_par_odd.q_r  = PAT; u_par_odd.p_r  = ~u_par_odd.p_r;
            end
            #1;
            check(err_pe && err_po, "PARITY_FLIP_DETECTED");
            if (b == 32) begin u_par_even.p_r = ~u_par_even.p_r; u_par_odd.p_r = ~u_par_odd.p_r; end
        end
        u_par_even.q_r = PAT; u_par_odd.q_r = PAT; #1;
        check(!err_pe && !err_po, "PARITY_CLEAN_RESTORED");

        // 4. Shadowed dual-write: 1st write stages only, read cancels, mismatch triggers upd_err, match commits, SEU triggers stg_err!
        // Reset shadow reg cleanly
        @(negedge clk); rst_n = 1'b0; @(posedge clk); @(negedge clk); rst_n = 1'b1; @(posedge clk);
        // 1st write
        @(negedge clk); we = 1'b1; d = 32'h1111_2222; @(posedge clk); @(negedge clk); we = 1'b0; #1;
        check(q_sh === 32'h0000_0000 && !sh_upd_err && !sh_stg_err, "SHD_1ST_NO_COMMIT");
        // Read cancels staged write
        @(negedge clk); re = 1'b1; @(posedge clk); @(negedge clk); re = 1'b0; #1;
        check(q_sh === 32'h0000_0000 && u_shd.q_shadow === 32'h0000_0000, "SHD_READ_CANCELS");
        // Mismatched 2nd write
        @(negedge clk); we = 1'b1; d = 32'hAAAA_BBBB; @(posedge clk);
        @(negedge clk); we = 1'b1; d = 32'hCCCC_DDDD; @(posedge clk); @(negedge clk); we = 1'b0; #1;
        check(q_sh === 32'h0000_0000 && sh_upd_err, "SHD_MISMATCH_UPD_ERR");
        // Matching dual-write commits
        @(negedge clk); we = 1'b1; d = 32'hBEEF_4321; @(posedge clk);
        @(negedge clk); we = 1'b1; d = 32'hBEEF_4321; @(posedge clk); @(negedge clk); we = 1'b0; #1;
        check(q_sh === 32'hBEEF_4321 && !sh_upd_err && !sh_stg_err, "SHD_MATCH_COMMITS");
        // Storage SEU in q_shadow triggers stg_err immediately
        u_shd.q_shadow = u_shd.q_shadow ^ 32'h1; #1;
        check(sh_stg_err, "SHD_SEU_STG_ERR");
        // An ordinary matching pair cannot clear an idle replica mismatch.
        @(negedge clk); we = 1'b1; d = 32'h1111_2222;
        repeat (2) begin
            @(posedge clk); #1;
            check(sh_stg_err && !u_shd.staged_q && q_sh === 32'hBEEF_4321, "SHD_FAULT_BLOCKS_WRITE");
        end
        @(negedge clk); we = 1'b0; rst_n = 1'b0;
        @(posedge clk); #1;
        check(!sh_stg_err && q_sh === 32'h0000_0000, "SHD_FAULT_RESET");

        $display("=== Directed TMR/Parity/Shadow Faults: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "Directed TMR/Parity/Shadow test FAILED");
        $finish;
    end
endmodule
