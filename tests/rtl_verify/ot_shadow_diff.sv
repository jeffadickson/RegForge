// Compare full-word, software-only RW transactions. OpenTitan's update signal is
// combinational before acceptance. RegForge reports that event after the edge.
module ot_shadow_diff;
    localparam logic [31:0] Reset = 32'h6c3a_95f0;
    bit clk, rst_n, we, re, inject, faulted;
    logic [31:0] wd, actual, expected, sw_read;
    logic actual_update, actual_storage, expected_update, expected_storage, phase;
    int unsigned cycles, commits, mismatches, cancellations, resets, holds;
    logic [31:0] seed = 32'h8dad_734b;

    prim_subreg_shadow #(.DW(32), .SwAccess(prim_subreg_pkg::SwAccessRW), .RESVAL(Reset)) oracle (
        .clk_i(clk), .rst_ni(rst_n), .rst_shadowed_ni(rst_n),
        .we(we), .re(re), .wd(wd), .de(1'b0), .d('0),
        .q(expected), .qs(sw_read), .qe(), .ds(), .phase(phase),
        .err_update(expected_update), .err_storage(expected_storage));

    // The negative control corrupts only RegForge's second accepted write.
    effects_shadow_reg #(.WIDTH(32), .RESET_VAL(Reset)) dut (
        .clk(clk), .rst_n(rst_n), .we(we), .re(re),
        .d(wd ^ ((inject && cycles == 3) ? 32'd1 : 32'd0)),
        .q(actual), .upd_err(actual_update), .stg_err(actual_storage));

    task automatic step(input bit active, input bit write_en, input bit read_en, input logic [31:0] data);
        bit update;
        rst_n = active;
        we = write_en;
        re = read_en;
        wd = data;
        #2;
        update = expected_update;
        if (!active) resets++;
        else if (phase && we) begin
            if (update) mismatches++;
            else commits++;
        end else if (phase && re) cancellations++;
        else if (phase) holds++;
        clk = 1;
        #2;
        if (expected !== actual || sw_read !== actual || update !== actual_update ||
            phase !== dut.staged_q || actual_storage !== faulted || expected_storage !== faulted ||
            (!active && actual !== Reset))
            $fatal(1, "RF_OT_DIFF step=%0d we=%b re=%b data=%h expected=%h/%b/%b/%b actual=%h/%b/%b/%b",
                   cycles, we, re, wd, expected, phase, update, expected_storage,
                   actual, dut.staged_q, actual_update, actual_storage);
        clk = 0;
        cycles++;
        #2;
    endtask

    initial begin
        inject = $test$plusargs("RF_INJECT");
        step(0,0,0,0);
        step(1,1,0,'1);
        step(1,0,0,0);
        step(1,1,0,'1);
        step(1,1,0,0);
        step(1,1,0,1);
        step(1,1,0,2);
        step(1,0,1,0);
        step(1,1,0,2);
        step(0,0,0,0);
        // Vary data, reset during staging, read cancellation and gaps. Xorshift32
        // gives a deterministic stimulus stream independent of simulator RNGs.
        repeat (4096) begin
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            case (seed[3:0])
                0: step(0,0,0,0);
                1,2,3: step(1,0,1,seed);
                4,5,6: step(1,0,0,seed);
                7,8,9,10: step(1,1,0,wd);
                default: step(1,1,0,seed);
            endcase
        end
        if (commits == 0 || mismatches == 0 || cancellations == 0 || holds == 0 || resets == 0)
            $fatal(1, "Missing required transactions");
        // Flip the same replica bit at rest. OpenTitan stores its replica
        // inverted. Release both flops before writes so the test cannot
        // accidentally mask an unwanted repair by holding the force active.
        step(0,0,0,0);
        step(1,0,0,0);
        force oracle.shadow_q = (~Reset ^ 32'd1);
        force dut.q_shadow = (Reset ^ 32'd1);
        #1;
        release oracle.shadow_q;
        release dut.q_shadow;
        #1;
        if (!actual_storage || !expected_storage) $fatal(1, "Replica upset did not persist");
        faulted = 1;
        step(1,1,0,'1);
        step(1,1,0,'1);
        step(1,0,1,0);
        if (actual !== Reset || phase) $fatal(1, "Write accepted while faulted");
        faulted = 0;
        step(0,0,0,0);
        step(1,1,0,'1);
        step(1,1,0,'1);
        if (actual !== '1) $fatal(1, "Reset did not restore commit");
        $display("RF_OT_STORAGE_PASS");
        $display("RF_OT_PASS cycles=%0d commits=%0d mismatches=%0d cancellations=%0d holds=%0d resets=%0d",
                 cycles, commits, mismatches, cancellations, holds, resets);
        $finish;
    end
endmodule
