`timescale 1ns/1ps
// RF-CDC-STRESS. Exercise example 06 on two independently phased clocks.
// Simultaneous complete writes have priority. With either write half missing,
// the read must issue first. Both responses must survive independent stalls.
module cdc_contention #(
    parameter integer STAGES = 2,
    parameter integer HALF = 7,
    parameter integer PHASE = 0
);
    reg aclk = 0, reset_n = 0, rclk = 0, running = 1;
    always #5 aclk = !aclk;
    initial begin
        #(PHASE);
        forever begin
            #(HALF);
            if (running) rclk = !rclk;
        end
    end

    reg [9:0] awaddr = 0, araddr = 0;
    reg [31:0] wdata = 0;
    reg [3:0] wstrb = 0;
    reg awvalid = 0, wvalid = 0, arvalid = 0, bready = 0, rready = 0;
    wire awready, wready, arready, bvalid, rvalid, timeout_seen, kick;
    wire [1:0] bresp, rresp;
    wire [31:0] rdata;
    watchdog_ctrl_axi4_lite_cdc #(.CDC_STAGES(STAGES), .CDC_TIMEOUT_W(7)) dut (
        .s_axi_aclk(aclk), .s_axi_aresetn(reset_n), .reg_clk(rclk), .reg_rst_n(reset_n),
        .s_axi_awaddr(awaddr), .s_axi_awprot(3'b0), .s_axi_awvalid(awvalid), .s_axi_awready(awready),
        .s_axi_wdata(wdata), .s_axi_wstrb(wstrb), .s_axi_wvalid(wvalid), .s_axi_wready(wready),
        .s_axi_bresp(bresp), .s_axi_bvalid(bvalid), .s_axi_bready(bready),
        .s_axi_araddr(araddr), .s_axi_arprot(3'b0), .s_axi_arvalid(arvalid), .s_axi_arready(arready),
        .s_axi_rdata(rdata), .s_axi_rresp(rresp), .s_axi_rvalid(rvalid), .s_axi_rready(rready),
        .cdc_timeout_o(timeout_seen), .wdt_kick_kick_pulse_o(kick),
        .wdt_status_warn_irq_set_i(1'b0), .wdt_status_reset_flag_set_i(1'b0), .wdt_status_active_i(1'b1)
    );

    integer step = 0, deliveries = 0, pulses = 0, timeouts = 0, overlap = 0;
    integer b_count = 0, r_count = 0;
    reg [9:0] rd, wr;
    reg [31:0] payload;
    reg [3:0] mask;
    wire write_first = step % 3 == 0;
    wire dst_write = dut.u_cdc_regblock.dst_req_write;
    wire [9:0] dst_addr = dut.u_cdc_regblock.dst_req_addr;
    // Independently check actual transfers, including a read delivered after timeout.
    always @(posedge rclk) if (reset_n) begin
        if (kick === 1'b1) pulses = pulses + 1;
        if (dut.u_cdc_regblock.dst_req_valid && dut.u_cdc_regblock.dst_req_ready) begin
            if (step < 48) begin
                if (dst_write !== (deliveries % 2 == 0 ? write_first : !write_first))
                    $fatal(1, "order at pair %0d", step);
                if (dst_addr !== (dst_write ? wr : rd)) $fatal(1, "stale address");
                if (dst_write && {dut.u_cdc_regblock.dst_req_wdata,dut.u_cdc_regblock.dst_req_wstrb}
                              !== {payload,mask}) $fatal(1, "stale write payload");
            end else if (deliveries > 97 || dst_write !== 0 ||
                         dst_addr !== (deliveries == 96 ? 10'h100 : 10'h01c))
                $fatal(1, "recovery ordering");
            deliveries = deliveries + 1;
        end
    end

    reg b_stalled = 0, r_stalled = 0;
    reg [1:0] previous_b;
    reg [33:0] previous_r;
    always @(posedge aclk) if (reset_n) begin
        if (b_stalled && {bvalid,bresp} !== {1'b1,previous_b}) $fatal(1, "B changed under stall");
        if (r_stalled && {rvalid,rresp,rdata} !== {1'b1,previous_r}) $fatal(1, "R changed under stall");
        previous_b = bresp;
        previous_r = {rresp,rdata};
        b_stalled = bvalid && !bready;
        r_stalled = rvalid && !rready;
        if (b_stalled && r_stalled) overlap = overlap + 1;
        if (bvalid && bready) b_count = b_count + 1;
        if (rvalid && rready) r_count = r_count + 1;
        if (timeout_seen) timeouts = timeouts + 1;
    end

    // Poison inputs immediately after acceptance so dropped holding registers fail.
    task automatic send_aw(input integer delay_cycles);
        begin
            repeat (delay_cycles) @(negedge aclk);
            awaddr = wr; awvalid = 1;
            do @(posedge aclk); while (awready !== 1'b1);
            @(negedge aclk); awvalid = 0; awaddr = 'x;
        end
    endtask
    task automatic send_w(input integer delay_cycles);
        begin
            repeat (delay_cycles) @(negedge aclk);
            wdata = payload; wstrb = mask; wvalid = 1;
            do @(posedge aclk); while (wready !== 1'b1);
            @(negedge aclk); wvalid = 0; wdata = 'x; wstrb = 'x;
        end
    endtask
    task automatic send_ar(input [9:0] addr);
        begin
            araddr = addr; arvalid = 1;
            do @(posedge aclk); while (arready !== 1'b1);
            @(negedge aclk); arvalid = 0; araddr = 'x;
        end
    endtask
    task automatic take_r(input integer stall);
        begin
            repeat (stall) @(negedge aclk);
            rready = 1; @(negedge aclk); rready = 0;
        end
    endtask
    task automatic take_b(input integer stall);
        begin
            repeat (stall) @(negedge aclk);
            bready = 1; @(negedge aclk); bready = 0;
        end
    endtask

    initial #200000 $fatal(1, "bounded liveness failure at pair %0d", step);
    integer expected_pulses = 0;
    initial begin
        repeat (8) @(negedge rclk);
        @(negedge aclk); reset_n = 1;
        repeat (12) @(negedge aclk);
        for (step = 0; step < 48; step = step + 1) begin
            // 3 write arrival orders x 16 physical byte masks.
            rd = step[1] ? 10'h100 : 10'h01c;
            wr = step[2] ? 10'h3fc : 10'h014;
            mask = step[3:0];
            payload = 32'hacad0001 ^ (step << 8);
            if (!step[2] && mask[0]) expected_pulses = expected_pulses + 1;
            fork
                send_aw(step % 3 == 2 ? 1 + step % 5 : 0);
                send_w(step % 3 == 1 ? 1 + step % 5 : 0);
                send_ar(rd);
            join
            while ({bvalid,rvalid} !== 2'b11) @(negedge aclk);
            if (bresp !== (step[2] ? 2'b10 : 2'b00) || rresp !== 0 ||
                rdata !== (step[1] ? 32'h52464731 : 32'd4)) $fatal(1, "response pair %0d", step);
            fork
                take_b(1 + step % 7);
                take_r(1 + (step * 3) % 11);
            join
            if (deliveries != 2 * (step + 1) || pulses != expected_pulses ||
                r_count != step + 1 || b_count != step + 1 || timeouts != 0)
                $fatal(1, "transfer accounting at pair %0d", step);
        end

        // Stop at a safe edge, then queue a different read before the clock
        // resumes. The late magic response must never satisfy the status read.
        @(negedge rclk); running = 0;
        @(negedge aclk); send_ar(10'h100);
        while (rvalid !== 1) @(negedge aclk);
        if (rresp !== 2'b10 || timeouts != 1) $fatal(1, "stopped clock error");
        take_r(4);
        send_ar(10'h01c);
        repeat (3) @(negedge aclk);
        if (rvalid !== 0) $fatal(1, "early recovery");
        running = 1;
        while (rvalid !== 1) @(negedge aclk);
        if ({rresp,rdata} !== {2'b00,32'd4}) $fatal(1, "late response leaked");
        take_r(7);
        repeat (30) @(negedge aclk);
        if (rvalid !== 0 || bvalid !== 0 || r_count != 50 || b_count != 48 ||
            timeouts != 1 || deliveries != 98 || pulses != 12 || overlap < 48)
            $fatal(1, "final accounting");
        $display("CDC PASS pairs=48 reads=50 writes=48 pulses=12 timeouts=1 overlap=%0d", overlap);
        $finish;
    end
endmodule
