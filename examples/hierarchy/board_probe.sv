`timescale 1ns/1ps
// Exercise all five slots in one library. Each ADC variant is instantiated twice,
// so the same module must support distinct hardware inputs and independent storage.
module board_probe;
    reg clk=0, rst_n=0, req_valid=0, req_write=0;
    reg [63:0] req_addr=0, req_wdata=0;
    reg [7:0] req_wstrb=1;
    wire req_ready, resp_valid, resp_err, leaf_write;
    wire [63:0] resp_rdata, leaf_wdata;
    wire [7:0] leaf_wstrb;
    wire [4:0] leaf_valid, leaf_ready, leaf_resp_valid, leaf_resp_err;
    wire [319:0] leaf_addr, leaf_rdata;
    rf_board_fabric dut(.*);

    for (genvar i=0; i<4; i=i+1) begin : sensors
        wire [15:0] sample = 16'hCAFB + i;
        assign leaf_rdata[i*64+32 +: 32] = 32'b0;
        if ((i%2)==0) begin : first
            rfv_WEST__ADC0_regblock adc(
                .clk(clk),.rst_n(rst_n),.req_valid(leaf_valid[i]),.req_ready(leaf_ready[i]),
                .req_write(leaf_write),.req_addr(leaf_addr[i*64 +: 10]),.req_wdata(leaf_wdata[31:0]),
                .req_wstrb(leaf_wstrb[3:0]),.resp_valid(leaf_resp_valid[i]),
                .resp_rdata(leaf_rdata[i*64 +: 32]),.resp_err(leaf_resp_err[i]),.result_value_i(sample));
        end else begin : second
            rfv_WEST__ADC1_regblock adc(
                .clk(clk),.rst_n(rst_n),.req_valid(leaf_valid[i]),.req_ready(leaf_ready[i]),
                .req_write(leaf_write),.req_addr(leaf_addr[i*64 +: 10]),.req_wdata(leaf_wdata[31:0]),
                .req_wstrb(leaf_wstrb[3:0]),.resp_valid(leaf_resp_valid[i]),
                .resp_rdata(leaf_rdata[i*64 +: 32]),.resp_err(leaf_resp_err[i]),.result_value_i(sample));
        end
    end
    assign leaf_rdata[288 +: 32] = 32'b0;
    rfv_IO_regblock gpio(.clk(clk),.rst_n(rst_n),.req_valid(leaf_valid[4]),.req_ready(leaf_ready[4]),
        .req_write(leaf_write),.req_addr(leaf_addr[256 +: 8]),.req_wdata(leaf_wdata[31:0]),
        .req_wstrb(leaf_wstrb[3:0]),.resp_valid(leaf_resp_valid[4]),.resp_rdata(leaf_rdata[256 +: 32]),
        .resp_err(leaf_resp_err[4]),.gpio_in_pins_i(16'hA55A));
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
            if(resp_valid!==1 || resp_err!==fault) $fatal(1,"bad status at %h",address);
            if(!wr && !fault && resp_rdata!==value) $fatal(1,"read mismatch at %h, got %h",address,resp_rdata);
        end
    endtask
    initial begin
        repeat(2) @(negedge clk); rst_n=1;
        transfer(64'h40000000,0,64'h20,0);
        transfer(64'h40000800,0,64'h50,0);
        transfer(64'h40002000,0,64'h20,0);
        transfer(64'h40002800,0,64'h50,0);
        transfer(64'h40002800,1,64'h71,0);
        transfer(64'h40002800,0,64'h71,0);
        transfer(64'h40000800,0,64'h50,0);
        transfer(64'h40000004,0,64'hCAFB,0);
        transfer(64'h40000804,0,64'hCAFC,0);
        transfer(64'h40002004,0,64'hCAFD,0);
        transfer(64'h40002804,0,64'hCAFE,0);
        transfer(64'h40003008,0,64'hA55A,0);
        transfer(64'h40002400,0,0,1);
        transfer(64'h40002801,0,0,1);
        $display("BOARD_ADC_PASS"); $finish;
    end
endmodule
