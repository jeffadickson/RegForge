`timescale 1ns/1ps
// Independent bus checks for examples/packing/sensor.json. Equal-cost bit
// placements can vary, so drive all lanes and check semantic pins.
module packing_tb;
    reg clk = 0, adc_clk = 0, rst_n = 0;
    always #5 clk = !clk;
    always #7 adc_clk = !adc_clk;

    reg valid = 0, wr = 0;
    reg [31:0] addr = 0;
    reg [15:0] data = 0;
    wire ready, response, error, delivered;
    wire [15:0] readback;
    wire [7:0] period;
    wire [3:0] divider, committed;

    packed_sensor_regblock dut(
        .clk(clk), .rst_n(rst_n), .adc_clk(adc_clk), .adc_rst_n(rst_n),
        .req_valid(valid), .req_ready(ready), .req_addr(addr), .req_write(wr),
        .req_wdata(data), .req_wstrb(2'b11), .resp_valid(response),
        .resp_err(error), .resp_rdata(readback), .packed_3_ready_i(1'b1),
        .packed_2_period_o(period), .packed_2_divider_o(divider),
        .packed_2_cdc_valid_o(delivered), .packed_4_config_o(committed));

    task automatic transfer(input [31:0] offset, input write_enable, input [15:0] payload);
        begin
            @(negedge clk);
            addr = offset; wr = write_enable; data = payload; valid = 1;
            @(posedge clk);
            if (ready !== 1) $fatal(1, "request stalled");
            @(negedge clk);
            valid = 0;
            if (response !== 1 || error !== 0) $fatal(1, "bad response at %h", offset);
        end
    endtask

    initial begin
        #5000 $fatal(1, "timing group was never delivered");
    end
    initial begin
        repeat (5) @(negedge clk);
        rst_n = 1;
        repeat (8) @(posedge adc_clk);
        transfer(0, 1, '1);
        transfer(0, 0, 0);
        if (readback !== 16'h0fff) $fatal(1, "reserved bits changed");
        transfer(2, 0, 0);
        if (readback !== 0) $fatal(1, "adjacent word changed");
        transfer(4, 1, '1);
        @(posedge adc_clk);
        while (delivered !== 1 || period !== 8'hff || divider !== 4'hf) @(posedge adc_clk);
        transfer(6, 0, 0);
        if ($countones(readback) != 1 || $isunknown(readback)) $fatal(1, "live input");
        transfer(8, 1, '1);
        if (committed !== 0) $fatal(1, "first write committed");
        transfer(8, 1, '1);
        if (committed !== 4'hf) $fatal(1, "second write lost");
        $display("PASS reserved bits, isolation, timing group, live input and shadow commit");
        $finish;
    end
endmodule
