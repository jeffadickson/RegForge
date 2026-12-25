`timescale 1ns/1ps
// RF-FIELD-CROSS. Use REVERSE=1 exactly when register and bus byte order
// differ. The stimulus and scoreboard always refer to logical field bits.
module field_cross_tb #(parameter bit REVERSE = 0);
    reg clk = 0, rst_n = 0, valid = 0, wr = 0;
    reg [7:0] addr = 0, hw_set = 0;
    reg [31:0] data = 0;
    reg [3:0] lanes = 0;
    wire ready, done, err;
    wire [31:0] response;
    wire [7:0] normal_pin, masked_pin;
    field_cross_regblock dut(
        .clk(clk), .rst_n(rst_n), .req_valid(valid), .req_ready(ready),
        .req_addr(addr), .req_write(wr), .req_wdata(data), .req_wstrb(lanes),
        .resp_valid(done), .resp_err(err), .resp_rdata(response),
        .normal_value_o(normal_pin), .masked_value_o(masked_pin),
        .events_flags_set_i(hw_set)
    );
    always #5 clk = ~clk;

    function automatic [31:0] physical(input [31:0] word);
        physical = REVERSE ? {word[7:0],word[15:8],word[23:16],word[31:24]} : word;
    endfunction

    // All requests are back-to-back. Check the response after registered
    // updates and use case inequality so X and Z cannot pass a comparison.
    task automatic transfer(input bit write_op, input [7:0] offset,
            input [31:0] word, input [3:0] strobes, input [7:0] inject,
            input bit expect_error, input [7:0] readback);
        begin
            @(negedge clk);
            valid = 1; wr = write_op; addr = offset;
            data = physical(word); lanes = strobes; hw_set = inject;
            @(posedge clk);
            if (ready !== 1'b1) $fatal(1, "unexpected stall");
            #1;
            if (done !== 1'b1 || err !== expect_error)
                $fatal(1, "response addr=%h write=%b strb=%h err=%b expected=%b", addr, wr, lanes, err, expect_error);
            if (!wr && response !== physical({20'd0,readback,4'd0}))
                $fatal(1, "read addr=%h got=%h expected field=%h", addr, response, readback);
        end
    endtask

    integer unlocked, strobe, value, hits = 0;
    reg [7:0] normal = 8'h56, masked = 8'h92, flags, enable_bits, simultaneous;
    reg [3:0] logical_lanes;
    initial begin
        repeat (3) @(posedge clk);
        @(negedge clk); rst_n = 1;
        for (unlocked = 0; unlocked < 2; unlocked = unlocked + 1) begin
            if (unlocked) transfer(1,0,32'h5231A769,15,0,0,0);
            for (strobe = 0; strobe < 16; strobe = strobe + 1) begin
                // Each nibble occupies a different byte of the 32-bit word.
                logical_lanes = REVERSE ? {strobe[0],strobe[1],strobe[2],strobe[3]} : strobe[3:0];
                for (value = 0; value < 256; value = value + 1) begin
                    enable_bits = {value[3:0],value[7:4]} ^ 8'hA5;
                    simultaneous = value[7:0] & 8'h5A;
                    transfer(1,4,{20'hFFFFF,value[7:0],4'hF},strobe,0,!unlocked,0);
                    if (unlocked && logical_lanes[0]) normal[3:0] = value[3:0];
                    if (unlocked && logical_lanes[1]) normal[7:4] = value[7:4];
                    if (normal_pin !== normal) $fatal(1,"RW strobe=%h data=%h",lanes,data);
                    transfer(0,4,0,0,0,0,normal);

                    transfer(1,8,{4'hF,enable_bits,8'hFF,value[7:0],4'hF},strobe,0,!unlocked,0);
                    if (unlocked && logical_lanes[0] && logical_lanes[2])
                        masked[3:0] = (masked[3:0] & ~enable_bits[3:0]) | (value[3:0] & enable_bits[3:0]);
                    if (unlocked && logical_lanes[1] && logical_lanes[3])
                        masked[7:4] = (masked[7:4] & ~enable_bits[7:4]) | (value[7:4] & enable_bits[7:4]);
                    if (masked_pin !== masked) $fatal(1,"mask strobe=%h data=%h",lanes,data);
                    // Seed every status bit on the preceding read. Reassert a
                    // subset on the write edge to test hardware set priority.
                    transfer(0,8,0,0,8'hFF,0,masked);
                    transfer(1,12,{20'd0,value[7:0],4'd0},strobe,simultaneous,!unlocked,0);
                    flags = 8'hFF;
                    if (unlocked && logical_lanes[0]) flags[3:0] = ~value[3:0];
                    if (unlocked && logical_lanes[1]) flags[7:4] = ~value[7:4];
                    transfer(0,12,0,0,0,0,flags | simultaneous);
                    hits = hits + 3;
                end
            end
        end
        if (hits != 24576) $fatal(1,"incomplete cross");
        $display("FIELD_CROSS_PASS %0d",hits);
        $finish;
    end
endmodule
