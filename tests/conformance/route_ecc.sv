`timescale 1ns/1ps
// RF-ROUTE-ECC. Read the reset word from the independent bus trace.
// Inject into storage between edges and inspect correction before scrubbing.
module route_ecc;
    reg clk=0, rst_n=0, valid=0;
    always #5 clk = !clk;
    wire ready, response, error, scrub;
    wire [31:0] route, result;
    spacewire_dsp_regblock dut(
        .clk(clk), .rst_n(rst_n), .req_valid(valid), .req_write(1'b0),
        .req_addr(10'd8), .req_wstrb(4'd0), .req_wdata(32'd0),
        .link_status_tx_cred_i(8'd0), .link_status_state_i(4'd0),
        .link_status_rx_err_set_i(1'b0), .route_key_key_word_o(route),
        .req_ready(ready), .resp_valid(response), .resp_err(error),
        .resp_rdata(result), .ecc_scrub_pulse_o(scrub));

    reg [31:0] expected;
    reg [63:0] pins;
    wire [38:0] stored = {dut.u_secded_route_key.cb_q, dut.u_secded_route_key.data_q};
    task automatic inject(input [38:0] mask, input bit pair);
        reg [38:0] before_fault;
        begin
            @(negedge clk); valid=0; rst_n=0;
            @(negedge clk); rst_n=1; valid=1;
            before_fault=stored;
            if (route!==pins[31:0] || scrub!==0 || ^stored===1'bx)
                $fatal(1,"route reset failed");
            {dut.u_secded_route_key.cb_q, dut.u_secded_route_key.data_q}=before_fault ^ mask;
            #1;
            if ({dut.reg_route_key_dbe_err,dut.reg_route_key_sbe_err}!=={pair,!pair})
                $fatal(1,"route classification failed mask=%h",mask);
            if (!pair && route!==pins[31:0]) $fatal(1,"uncorrected pin mask=%h",mask);
            @(posedge clk); #1;
            if ({ready,response,error,scrub}!=={2'b11,pair,!pair})
                $fatal(1,"route response failed mask=%h",mask);
            // A double fault is reported, never silently rewritten.
            if (stored!==(pair ? (before_fault ^ mask) : before_fault))
                $fatal(1,"route storage failed mask=%h",mask);
            if (!pair && result!==expected) $fatal(1,"route read failed mask=%h",mask);
            @(posedge clk); #1;
            if (scrub!==0 || error!==pair || (!pair && result!==expected))
                $fatal(1,"route follow-up failed mask=%h",mask);
        end
    endtask

    integer fd, wr, addr, data, strobe, status, bad;
    initial begin
        fd=$fopen("spacewire.txt","r");
        if (!fd) $fatal(1,"Missing SpaceWire model");
        // Row two is the initial ROUTE_KEY read.
        repeat (2)
            if ($fscanf(fd,"%d %h %h %h %h %d %h %h",wr,addr,data,strobe,status,bad,expected,pins)!=8)
                $fatal(1,"Malformed reference");
        $fclose(fd);
        if (wr!==0 || addr!==8 || bad!==0 || ^{pins,expected}===1'bx)
            $fatal(1,"Missing known route read");
        for (integer i=0;i<39;i=i+1) begin
            inject(39'b1<<i,0);
            for (integer j=i+1;j<39;j=j+1)
                inject((39'b1<<i)|(39'b1<<j),1);
        end
        $display("SpaceWire SECDED passed 39 single and 741 double faults");
        $finish;
    end
endmodule
