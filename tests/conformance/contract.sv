`timescale 1ns/1ps
// Replay the independent F# model at one accepted request per clock.
module contract #(parameter DUT=0);
    reg clk=0, rst_n=0, valid=0, wr;
    reg [7:0] addr;
    reg [31:0] data, expected;
    wire [15:0] gpio_out, gpio_dir, period;
    wire [7:0] duty;
    wire enable;
    wire [31:0] route;
    wire [15:0] tag;
    wire [7:0] divisor;
    wire start_link, auto_start, disable_link;
    reg [63:0] expected_pins;
    reg [15:0] pins;
    reg [3:0] strobe;
    reg expected_error;
    wire ready, response, error;
    wire [31:0] result;
    always #5 clk = !clk;
    if (DUT==2) begin : events
        masked_events_regblock dut(.clk(clk), .rst_n(rst_n), .req_valid(valid),
            .req_ready(ready), .req_write(wr), .req_addr(addr), .req_wdata(data),
            .req_wstrb(strobe), .status_flags_set_i(pins), .resp_valid(response),
            .resp_err(error), .resp_rdata(result));
    end else if (DUT==1) begin : spacewire
        spacewire_dsp_regblock dut(.clk(clk), .rst_n(rst_n), .req_valid(valid),
            .req_ready(ready), .req_write(wr), .req_addr({2'b0,addr}), .req_wdata(data),
            .link_ctrl_link_start_o(start_link), .link_ctrl_auto_start_o(auto_start),
            .link_ctrl_link_dis_o(disable_link), .link_ctrl_tx_div_o(divisor),
            .link_ctrl_pkt_tag_o(tag), .route_key_key_word_o(route),
            .req_wstrb(strobe), .link_status_tx_cred_i(pins[7:0]), .link_status_state_i(pins[11:8]),
            .link_status_rx_err_set_i(pins[12]), .resp_valid(response), .resp_err(error), .resp_rdata(result));
    end else begin : gpio
        minimal_gpio_regblock dut(.clk(clk), .rst_n(rst_n), .req_valid(valid),
            .req_ready(ready), .req_write(wr), .req_addr(addr), .req_wdata(data),
            .req_wstrb(strobe), .gpio_in_pins_i(pins),
            .gpio_out_pins_o(gpio_out), .gpio_dir_dir_o(gpio_dir),
            .pwm_cfg_enable_o(enable), .pwm_cfg_duty_o(duty), .pwm_cfg_period_o(period), .resp_valid(response),
            .resp_err(error), .resp_rdata(result));
    end
    integer fd, count=0;
    initial begin
        if (DUT==2) fd=$fopen("events.txt","r");
        else if (DUT==1) fd=$fopen("spacewire.txt","r");
        else fd=$fopen("transactions.txt","r");
        if (!fd) $fatal(1,"Missing trace");
        repeat (2) @(negedge clk);
        rst_n=1;
        while ($fscanf(fd,"%d %h %h %h %h %d %h",wr,addr,data,strobe,pins,expected_error,expected)==7) begin
            if (DUT!=2 && $fscanf(fd,"%h",expected_pins)!=1) $fatal(1,"Missing pin reference");
            valid=1;
            @(posedge clk); #1;
            count=count+1;
            if (ready!==1 || response!==1 || error!==expected_error ||
                (!wr && !expected_error && result!==expected))
                $fatal(1,"row %0d addr=%h got=%h expected=%h error=%b expected=%b",count,addr,result,expected,error,expected_error);
            if (DUT==0 && {gpio_out,gpio_dir,period,duty,7'b0,enable}!==expected_pins)
                $fatal(1,"pin mismatch row %0d expected=%h",count,expected_pins);
            if (DUT==1 && {start_link,auto_start,disable_link,5'b0,divisor,tag,route}!==expected_pins)
                $fatal(1,"SpaceWire pin mismatch row %0d expected=%h",count,expected_pins);
            @(negedge clk);
        end
        if (count!=(DUT==2 ? 1025 : DUT==1 ? 8215 : 8197)) $fatal(1,"Incomplete replay");
        $display("SystemVerilog: %0d transactions passed",count);
        $finish;
    end
endmodule
