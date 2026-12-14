// Run against the generated DUAL top. The clock periods are 10, 26 and 6 ns.
// Change source data immediately after acceptance to expose a torn request.
`timescale 1ns/1ps
module dual_probe;
    reg clk=0, slow=0, fast=0, run_slow=1, rst_n=1;
    always #5 clk=~clk;
    always #13 if (run_slow) slow=~slow;
    always #3 fast=~fast;
    reg valid=0, wr=0;
    reg [63:0] addr=0, data=0;
    reg [7:0] strobes=0;
    wire ready, reply, err, irq, fault;
    wire [63:0] value;
    wire [3:0] lines;

    rf_dual_top dut(
        .clk(clk), .rst_n(rst_n), .bus_slow_clk(slow), .bus_fast_clk(fast),
        .req_valid(valid), .req_write(wr), .req_addr(addr), .req_wdata(data),
        .req_wstrb(strobes), .req_ready(ready), .resp_valid(reply),
        .resp_rdata(value), .resp_err(err), .leaf_irq_o(lines),
        .irq_routes_i(4'b1010), .irq_fault_routes_i(4'b1111),
        .irq_o(irq), .irq_fault_o(fault));

    integer accepted=0, completed=0, slow_count=0, fast_count=0;
    always @(posedge clk) if (rst_n) begin
        if (valid && ready) accepted=accepted+1;
        if (reply) completed=completed+1;
        if (completed > accepted) $fatal(1, "Duplicate response");
    end
    always @(posedge slow) if (dut.cross_1_valid && dut.cross_1_ready) slow_count=slow_count+1;
    always @(posedge fast) if (dut.cross_3_valid && dut.cross_3_ready) fast_count=fast_count+1;

    task automatic issue(input write, input [63:0] address, input [31:0] payload, input [3:0] enable);
        begin
            @(negedge clk);
            valid=1; wr=write; addr=address; data={32'd0,payload}; strobes={4'd0,enable};
            do @(posedge clk); while (!ready);
            @(negedge clk);
            valid=0; wr=~write; addr=~address; data={2{~payload}}; strobes=0;
        end
    endtask

    task automatic result(input verify, input [31:0] expected, input bad);
        begin
            do @(posedge clk); while (!reply);
            if (err !== bad || (verify && value !== {32'd0, expected}))
                $fatal(1, "Unexpected response err=%b data=%h expected=%h", err, value, expected);
        end
    endtask

    task automatic put(input [63:0] address, input [31:0] payload, input [3:0] enable);
        begin
            issue(1, address, payload, enable); result(0, 0, 0);
        end
    endtask

    task automatic readback(input [63:0] address, input [31:0] expected);
        begin
            issue(0, address, 0, 0); result(1, expected, 0);
        end
    endtask

    initial begin #300000; $fatal(1, "Timeout"); end
    integer k;
    reg [31:0] seed;
    initial begin
        #1 rst_n=0;
        repeat (4) @(negedge clk);
        rst_n=1;
        readback('h104,0);
        for (k=0; k<32; k=k+1) begin
            seed=32'hA5821DC7 + k * 32'h31234567;
            put('h104,seed,15); put('h304,~seed,15);
            readback('h104,seed); readback('h304,~seed);
        end
        if (slow_count!=65 || fast_count!=64) $fatal(1, "Lost or repeated leaf request");
        put('h204,32'h12345678,15); put('h204,32'hAABBCCDD,5);
        readback('h204,32'h12BB56DD);
        put(4,32'h13572468,15); readback(4,32'h13572468);
        issue(0,'h108,0,0); result(0,0,1);

        // Each IRQ bit is a persistent level. Slots 1 and 3 route to target 0.
        put('h200,1,1); repeat (8) @(posedge clk);
        if (lines!==4'b0100 || irq!==0 || fault!==0) $fatal(1,"Masked IRQ");
        put('h100,1,1); repeat (8) @(posedge clk);
        if (lines!==4'b0110 || irq!==1) $fatal(1,"Routed IRQ");
        put('h100,0,1); repeat (8) @(posedge clk);
        if (irq!==0) $fatal(1,"IRQ clear");

        // Pausing a destination clock must neither complete nor repeat the write.
        @(negedge slow); run_slow=0;
        issue(1,'h104,32'hCAFEBABE,15);
        repeat (20) begin @(posedge clk); if (reply || ready) $fatal(1,"Premature reply"); end
        run_slow=1; result(0,0,0);
        readback('h104,32'hCAFEBABE);
        if (accepted!=completed) $fatal(1,"Unexpected response count");

        // Cancel a pending request with shared reset while the source clock runs.
        @(negedge slow); run_slow=0;
        issue(1,'h104,32'hFFFFFFFF,15);
        repeat (4) @(negedge clk);
        rst_n=0; repeat (5) @(negedge clk);
        rst_n=1; run_slow=1;
        repeat (20) begin @(posedge clk); if (reply) $fatal(1,"Stale reply after reset"); end
        readback('h104,0); readback('h204,0); readback('h304,0);
        if (accepted!=completed+1 || lines!==0) $fatal(1,"Reset recovery");
        $display("DUAL_CDC_PASS accepted=%0d completed=%0d cancelled=1",accepted,completed);
        $finish;
    end
endmodule
