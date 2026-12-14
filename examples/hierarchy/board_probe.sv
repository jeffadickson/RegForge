// One real generated ADC on slot 3. Other slots cannot reply or accept a transfer.
module board_probe;
    reg clk=0, rst_n=0, req_valid=0, req_write=0;
    reg [63:0] req_addr=0, req_wdata=0;
    reg [7:0] req_wstrb=1;
    wire req_ready, resp_valid, resp_err, leaf_write;
    wire [63:0] resp_rdata, leaf_wdata;
    wire [7:0] leaf_wstrb;
    wire [4:0] leaf_valid;
    wire [319:0] leaf_addr;
    wire ready, valid, err;
    wire [31:0] data;
    wire [4:0] leaf_ready={1'b0,ready,3'b000};
    wire [4:0] leaf_resp_valid={1'b0,valid,3'b000};
    wire [4:0] leaf_resp_err={1'b0,err,3'b000};
    wire [319:0] leaf_rdata={96'b0,data,192'b0};
    rf_board_fabric dut(.*);
    adc_regblock adc(.clk(clk),.rst_n(rst_n),.req_valid(leaf_valid[3]),.req_ready(ready),
        .req_write(leaf_write),.req_addr(leaf_addr[192 +: 10]),.req_wdata(leaf_wdata[31:0]),
        .req_wstrb(leaf_wstrb[3:0]),.resp_valid(valid),.resp_rdata(data),.resp_err(err),
        .result_value_i(16'hCAFE));
    always #5 clk = !clk;
    integer cycles=0;
    always @(posedge clk) begin
        cycles<=cycles+1;
        if(cycles>50) $fatal(1,"no completion");
    end
    task automatic transfer(input [63:0] address, input wr, input [63:0] value, input fault);
        begin
            @(negedge clk);
            req_addr=address; req_write=wr; req_wdata=wr ? value : 0; req_valid=1;
            #1;
            if(req_ready!==1) $fatal(1,"request blocked");
            @(negedge clk);
            req_valid=0;
            if(resp_valid!==1 || resp_err!==fault) $fatal(1,"bad status");
            if(!wr && !fault && resp_rdata!==value) $fatal(1,"read mismatch %h",resp_rdata);
        end
    endtask
    initial begin
        repeat(2) @(negedge clk); rst_n=1;
        transfer(64'h40002800,0,64'h50,0);
        transfer(64'h40002800,1,64'h71,0);
        transfer(64'h40002800,0,64'h71,0);
        transfer(64'h40002804,0,64'hCAFE,0);
        transfer(64'h40002400,0,0,1);
        transfer(64'h40002801,0,0,1);
        $display("BOARD_ADC_PASS"); $finish;
    end
endmodule
