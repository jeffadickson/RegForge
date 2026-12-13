// Exercise either native example without assuming a solver-specific choice of free bit positions.
`timescale 1ns/1ps
module native_packing_tb;
    reg clk = 0, rst_n = 0, valid = 0, wr = 0;
    reg [9:0] addr = 0;
    reg [31:0] data = 0;
    wire [31:0] readback;
    wire done, err, enable;
    wire [7:0] version_id, gain, period_value, limit;
    wire [3:0] divider_value;
    wire [2:0] mode;

    always #5 clk = ~clk;
    sensor_regblock dut (
        .clk(clk), .rst_n(rst_n), .req_valid(valid), .req_write(wr),
        .req_addr(addr), .req_wdata(data), .req_wstrb(4'hf),
        .resp_valid(done), .resp_err(err), .resp_rdata(readback),
        .version_id_o(version_id), .endpoint_active_i(1'b1),
        .control_0_enable_o(enable), .control_0_mode_o(mode), .control_0_gain_o(gain),
        .control_0_period_o(period_value), .control_0_divider_o(divider_value),
        .control_1_limit_o(limit)
    );

    task automatic transfer(input bit write, input [9:0] offset, input [31:0] payload);
        @(negedge clk);
        valid = 1; wr = write; addr = offset; data = payload;
        @(posedge clk); #1;
        if (done !== 1 || err !== 0) $fatal(1, "transfer at %d", offset);
        valid = 0;
    endtask

    initial begin
        repeat (3) @(negedge clk);
        rst_n = 1;
        transfer(1, 4, 32'hffff_ffff);
        if ({enable,mode,gain,period_value,divider_value} !== 24'hff_ffff)
            $fatal(1, "packed controls or atomic group");
        transfer(0, 4, 0);
        if (readback[15:12] !== 0 || readback[0] !== 1 || version_id !== 1)
            $fatal(1, "reservation, pin or manual register");
        transfer(1, 8, 32'hffff_ffff);
        if (limit !== 0) $fatal(1, "early shadow commit");
        transfer(1, 8, 32'hffff_ffff);
        if (limit !== 8'hff) $fatal(1, "missing shadow commit");
        transfer(0, 12, 0);
        if (readback !== 1) $fatal(1, "manual endpoint");
        $display("PASS native packing");
        $finish;
    end
endmodule
