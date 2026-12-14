// Independent direct-bus oracle. Sample one cycle per transfer, without idle cycles.
`timescale 1ns/1ps
module wide_probe;
    reg clk=0, rst_n=0, req_valid=0, req_write=0;
    reg [11:0] req_addr;
    reg [31:0] req_wdata;
    reg [3:0] req_wstrb;
    wire req_ready,resp_valid,resp_err;
    wire [31:0] resp_rdata;
    wire [31:0] target_w0_word0_o,target_w1_word1_o,target_w2_word2_o,target_w3_word3_o;
    wire [31:0] lower_value_o,upper_value_o;
    reg [31:0] timebase_w0_word0_i,timebase_w1_word1_i,timebase_w2_word2_i;
    reg [31:0] count_total_i,rate_hz_i;
    coherent_regblock dut(
        .clk(clk),.rst_n(rst_n),.req_valid(req_valid),.req_write(req_write),
        .req_addr(req_addr),.req_wdata(req_wdata),.req_wstrb(req_wstrb),
        .req_ready(req_ready),.resp_valid(resp_valid),.resp_err(resp_err),.resp_rdata(resp_rdata),
        .target_w0_word0_o(target_w0_word0_o),.target_w1_word1_o(target_w1_word1_o),
        .target_w2_word2_o(target_w2_word2_o),.target_w3_word3_o(target_w3_word3_o),
        .lower_value_o(lower_value_o),.upper_value_o(upper_value_o),
        .timebase_w0_word0_i(timebase_w0_word0_i),.timebase_w1_word1_i(timebase_w1_word1_i),
        .timebase_w2_word2_i(timebase_w2_word2_i),.count_total_i(count_total_i),.rate_hz_i(rate_hz_i));
    always #5 clk = !clk;
    task beat(input bit wr,input [11:0] addr,input [31:0] data,input [3:0] strobe,input bit error);
        begin
            req_valid=1; req_write=wr; req_addr=addr; req_wdata=data; req_wstrb=strobe;
            @(posedge clk); #1;
            if(req_ready !== 1 || resp_valid !== 1 || resp_err !== error)
                $fatal(1,"response at %h, expected err %d got %d",addr,error,resp_err);
            if(!wr && !error && resp_rdata !== data)
                $fatal(1,"read at %h, expected %h got %h",addr,data,resp_rdata);
            req_valid=0;
        end
    endtask
    wire [127:0] active_value={target_w3_word3_o,target_w2_word2_o,target_w1_word1_o,target_w0_word0_o};
    initial begin
        #1; timebase_w0_word0_i=51; timebase_w1_word1_i=52; timebase_w2_word2_i=53;
        count_total_i=101; rate_hz_i=102;
        repeat (2) @(posedge clk); #1; rst_n=1;
        beat(1,12,77,15,1);
        beat(1,0,1,15,0); beat(1,4,2,15,0); beat(1,8,3,15,0);
        if(active_value !== 128'hfedcba98765432100123456789abcdef) $fatal(1,"premature update");
        beat(0,0,32'h89abcdef,0,0);
        beat(1,12,4,15,0);
        if(active_value !== 128'h00000004000000030000000200000001) $fatal(1,"commit");
        beat(1,32,99,15,0); beat(1,40,98,3,1); beat(1,40,98,15,1);
        beat(1,32,33,15,0); beat(1,32,44,15,0);
        if(lower_value_o !== 1 || upper_value_o !== 9) $fatal(1,"partial write leaked");
        beat(1,40,55,15,0);
        if(lower_value_o !== 44 || upper_value_o !== 55) $fatal(1,"limits commit");
        beat(0,20,0,0,1); beat(0,16,51,0,0);
        timebase_w1_word1_i=62; timebase_w2_word2_i=63;
        beat(0,48,101,0,0); rate_hz_i=202;
        beat(0,20,52,0,0); beat(0,56,102,0,0); beat(0,24,53,0,0);
        beat(0,24,0,0,1); beat(0,16,51,0,0); beat(0,20,62,0,0);
        beat(1,32,73,15,0);
        rst_n=0; @(posedge clk); #1; rst_n=1;
        beat(1,40,93,15,1); beat(0,24,0,0,1);
        $display("wide probe passed"); $finish;
    end
endmodule
