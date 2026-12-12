`timescale 1ns/1ps
// Replay the independent F# model at one accepted request per clock.
module contract;
    reg clk=0, rst_n=0, valid=0, wr;
    reg [7:0] addr;
    reg [31:0] data, expected;
    reg [15:0] pins;
    reg [3:0] strobe;
    reg expected_error;
    wire ready, response, error;
    wire [31:0] result;
    always #5 clk = !clk;
    minimal_gpio_regblock dut(.clk(clk), .rst_n(rst_n), .req_valid(valid),
        .req_ready(ready), .req_write(wr), .req_addr(addr), .req_wdata(data),
        .req_wstrb(strobe), .gpio_in_pins_i(pins), .resp_valid(response),
        .resp_err(error), .resp_rdata(result));
    integer fd, count=0;
    initial begin
        fd=$fopen("transactions.txt","r");
        if (!fd) $fatal(1,"Missing trace");
        repeat (2) @(negedge clk);
        rst_n=1;
        while ($fscanf(fd,"%d %h %h %h %h %d %h",wr,addr,data,strobe,pins,expected_error,expected)==7) begin
            valid=1;
            @(posedge clk); #1;
            count=count+1;
            if (ready!==1 || response!==1 || error!==expected_error ||
                (!wr && !expected_error && result!==expected))
                $fatal(1,"row %0d addr=%h got=%h expected=%h error=%b expected=%b",count,addr,result,expected,error,expected_error);
            @(negedge clk);
        end
        if (count!=8197) $fatal(1,"Incomplete replay");
        $display("SystemVerilog: %0d transactions passed",count);
        $finish;
    end
endmodule
