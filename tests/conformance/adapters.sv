`timescale 1ns/1ps
// Four paths share the same expected register values. Drive on falling edges
// and sample only at rising-edge handshakes, including back-to-back APB setup.
module adapters #(parameter MODE=0);
    reg clk=0, slow=0, rst=0;
    always #5 clk=!clk;
    always #7 slow=!slow;
    reg [7:0] aw, ar, addr;
    reg [31:0] wd, data, expected;
    reg [3:0] ws, strb;
    reg av=0, wv=0, rv=0, br=0, rr=0, sel=0, en=0, wr, err;
    wire aok, wok, rok, bv, valid, ready, fault;
    wire [1:0] bcode, rcode;
    wire [31:0] rd, pr;
    integer row=0, skew, stall, fd, cycles=0;
    always @(posedge clk) begin
        cycles<=cycles+1;
        if (cycles>250000) $fatal(1,"mode %0d timeout row %0d",MODE,row);
    end

`define AXI_PORTS .s_axi_awaddr(aw),.s_axi_awprot(3'b0),.s_axi_awvalid(av),.s_axi_awready(aok), \
        .s_axi_wvalid(wv),.s_axi_wready(wok),.s_axi_wstrb(ws),.s_axi_wdata(wd), \
        .s_axi_bresp(bcode),.s_axi_bvalid(bv),.s_axi_bready(br), \
        .s_axi_araddr(ar),.s_axi_arprot(3'b0),.s_axi_arvalid(rv),.s_axi_arready(rok), \
        .s_axi_rdata(rd),.s_axi_rresp(rcode),.s_axi_rvalid(valid),.s_axi_rready(rr)
    if (MODE==0) begin : direct
        adapter_probe_axi4_lite dut(.s_axi_aclk(clk),.s_axi_aresetn(rst),`AXI_PORTS);
    end else if (MODE==1) begin : crossing
        adapter_probe_axi4_lite_cdc dut(.s_axi_aclk(clk),.s_axi_aresetn(rst),
            .reg_clk(slow),.reg_rst_n(rst),`AXI_PORTS);
    end else if (MODE==2) begin : bridge
        wire req, grant, write, response, error;
        wire [7:0] address;
        wire [3:0] be;
        wire [31:0] dout, din;
        // A grant delay must not change an already presented native request.
        wire allow = cycles % 4 == 0;
        adapter_probe_axi_to_risc dut(.clk(clk),.rst_n(rst),`AXI_PORTS,
            .risc_req_o(req),.risc_gnt_i(grant && allow),.risc_we_o(write),
            .risc_be_o(be),.risc_addr_o(address),.risc_wdata_o(dout),
            .risc_rvalid_i(response),.risc_rdata_i(din),.risc_err_i(error));
        adapter_probe_risc_slave bank(.clk(clk),.rst_n(rst),
            .risc_req_i(req && allow),.risc_gnt_o(grant),.risc_we_i(write),
            .risc_be_i(be),.risc_addr_i(address),.risc_wdata_i(dout),
            .risc_rvalid_o(response),.risc_rdata_o(din),.risc_err_o(error));
        reg held=0;
        reg [7:0] last;
        reg last_write;
        always @(posedge clk) begin
            if (rst && held && {req,write,address} !== {1'b1,last_write,last})
                $fatal(1,"native request changed before grant");
            held <= rst && req && !allow;
            last <= address;
            last_write <= write;
        end
    end else begin : apb
        adapter_probe_apb4 dut(.pclk(clk),.presetn(rst),.psel(sel),.penable(en),
            .paddr(addr),.pwrite(wr),.pwdata(data),.pstrb(strb),.prdata(pr),
            .pready(ready),.pslverr(fault));
    end
`undef AXI_PORTS

    // Count accepted channels independently. A response may not precede its
    // request or reappear after consumption, even with a matching payload.
    integer addresses=0, words=0, reads=0, writes_done=0, reads_done=0;
    always @(posedge clk) begin
        if (!rst) begin
            addresses<=0; words<=0; reads<=0; writes_done<=0; reads_done<=0;
        end else if (MODE!=3) begin
            if (av && aok) addresses<=addresses+1;
            if (wv && wok) words<=words+1;
            if (rv && rok) reads<=reads+1;
            if (bv && (addresses<=writes_done || words<=writes_done))
                $fatal(1,"unsolicited write response");
            if (valid && reads<=reads_done) $fatal(1,"unsolicited read response");
            if (bv && br) writes_done<=writes_done+1;
            if (valid && rr) reads_done<=reads_done+1;
        end
    end

    task send_aw;
        input [7:0] a;
        begin
            aw=a; av=1;
            do @(posedge clk); while (aok!==1);
            @(negedge clk); av=0; aw='x;
        end
    endtask
    task send_w;
        begin
            wd=data; ws=strb; wv=1;
            do @(posedge clk); while (wok!==1);
            @(negedge clk); wv=0; wd='x; ws='x;
        end
    endtask
    task send_ar;
        input [7:0] a;
        begin
            ar=a; rv=1;
            do @(posedge clk); while (rok!==1);
            @(negedge clk); rv=0; ar='x;
        end
    endtask
    task take_b;
        begin
            while (bv!==1) @(negedge clk);
            repeat (stall) begin
                if (bv!==1 || bcode!=={err,1'b0}) $fatal(1,"B response row %0d",row);
                @(negedge clk);
            end
            br=1; @(posedge clk);
            if (bv!==1 || bcode!=={err,1'b0}) $fatal(1,"B handshake row %0d",row);
            @(negedge clk); br=0;
            if (bv!==0) $fatal(1,"duplicate B response");
        end
    endtask
    task take_r;
        begin
            while (valid!==1) @(negedge clk);
            repeat (stall) begin
                if (valid!==1 || rcode!=={err,1'b0} || (!err && rd!==expected))
                    $fatal(1,"R response row %0d data %h expected %h",row,rd,expected);
                @(negedge clk);
            end
            rr=1; @(posedge clk);
            if (valid!==1 || rcode!=={err,1'b0} || (!err && rd!==expected))
                $fatal(1,"R handshake row %0d",row);
            @(negedge clk); rr=0;
            if (valid!==0) $fatal(1,"duplicate R response");
        end
    endtask

    // Keep independent read and write sources saturated. The two addresses
    // never alias, so response order across channels cannot affect the oracle.
    // Alternating invalid requests expose duplicate or reordered responses.
    task contention;
        integer na, nw, nr, nb, nd, start_cycle;
        begin
            na=0; nw=0; nr=0; nb=0; nd=0; start_cycle=cycles;
            while (nb<64 || nd<64) begin
                av=na<64; aw=na[0] ? 8 : 0;
                wv=nw<64; wd=32'h12345678; ws=15;
                rv=nr<64; ar=nr[0] ? 8 : 4;
                br=cycles%5>=2; rr=cycles%7>=3;
                @(posedge clk);
                if (av && aok) na=na+1;
                if (wv && wok) nw=nw+1;
                if (rv && rok) nr=nr+1;
                if (bv && bcode!=={nb[0],1'b0}) $fatal(1,"burst B %0d",nb);
                if (valid && (rcode!=={nd[0],1'b0} || (!nd[0] && rd!==32'habcdef01)))
                    $fatal(1,"burst R %0d",nd);
                if (bv && br) nb=nb+1;
                if (valid && rr) nd=nd+1;
                @(negedge clk);
            end
            av=0; wv=0; rv=0; br=0; rr=0;
            if (na!=64 || nw!=64 || nr!=64) $fatal(1,"lost burst request");
            $display("Mode %0d contention: 64 reads, 64 writes in %0d cycles",MODE,cycles-start_cycle);
        end
    endtask

    initial begin
        repeat (5) @(negedge clk);
        rst=1;
        repeat (5) @(negedge clk);
        if (MODE!=3) begin
            // READY must reflect capacity, independent of present-cycle VALID.
            if (rok!==1) $fatal(1,"idle read slot not advertised, mode %0d",MODE);
            // A partial write must not survive reset.
            send_aw(8'h08);
            rst=0; repeat (4) @(negedge clk); rst=1; repeat (4) @(negedge clk);
            if (aok!==1 || bv!==0 || valid!==0) $fatal(1,"reset did not flush");
            // Submit independent addresses together. Hold both responses stalled.
            data=32'h12345678; strb=15; expected=32'habcdef01; stall=3; err=0;
            fork
                send_aw(0);
                send_w();
                send_ar(4);
                begin
                    #1;
                    if ({aok,wok,rok}!==3'b111) $fatal(1,"combinational READY dependency");
                end
            join
            while (bv!==1 || valid!==1) @(negedge clk);
            fork take_r(); take_b(); join
            if (MODE==2) begin
                // At phase one the slave cannot grant for three cycles. Present
                // a write in phase two, after the native read is already visible.
                while (cycles%4!=1) @(negedge clk);
                send_ar(4);
                fork send_aw(0); send_w(); join
                fork take_r(); take_b(); join
            end
            contention();
        end
        fd=$fopen("adapters.txt","r");
        if (!fd) $fatal(1,"missing adapter trace");
        while ($fscanf(fd,"%d %h %h %h %d %h %d %d",wr,addr,data,strb,err,expected,skew,stall)==8) begin
            row=row+1;
            if (MODE==3) begin
                sel=1; en=0; @(negedge clk); en=1;
                do @(posedge clk); while (ready!==1);
                if (fault!==err || (!err && !wr && pr!==expected)) $fatal(1,"APB row %0d",row);
                @(negedge clk); en=0;
            end else if (wr) begin
                fork
                    begin if (skew>0) repeat(skew) @(negedge clk); send_aw(addr); end
                    begin if (skew<0) repeat(-skew) @(negedge clk); send_w(); end
                join
                take_b();
            end else begin
                send_ar(addr);
                take_r();
            end
        end
        sel=0;
        if (MODE!=3 && (addresses!=writes_done || words!=writes_done || reads!=reads_done))
            $fatal(1,"incomplete handshakes");
        if (row!=2053) $fatal(1,"incomplete trace %0d",row);
        $display("Adapter mode %0d: %0d trace requests passed in %0d clocks including setup",MODE,row,cycles);
        $finish;
    end
endmodule
