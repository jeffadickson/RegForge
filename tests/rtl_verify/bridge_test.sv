`timescale 1ns/1ps
// Compile once per protocol. Each BFM drives the same physical system via
// address view CORE. Delayed ready and delayed replies are independent.
module bridge_test;
    reg clk=0,rst_n=0;
    always #5 clk=~clk;
    integer cycles=0,accepted=0;
`ifdef REAL_SYSTEM
    // Use the same external transactions on the generated top. Observe actual
    // downstream handshakes, including the reset with a leaf reply pending.
    integer pulses=0;
    always @(posedge clk)
        if (!rst_n) pulses<=0;
        else if (dut.p_FAST__doorbell_ring_pulse_o) pulses<=pulses+1;
    wire m_valid=dut.m_valid[0], m_reply=dut.m_reply[0];
    always @(posedge clk) begin
        cycles<=cycles+1;
        if(cycles>2000) $fatal(1,"system timeout");
        if(!rst_n) accepted<=0;
        else if(|(dut.leaf_valid & dut.leaf_ready)) accepted<=accepted+1;
    end
`else
    wire m_valid,m_write,m_take;
    wire [63:0] m_addr,m_wdata;
    wire [7:0] m_strb,m_tag;
    wire [1:0] m_size;
    wire [1:0] ready,reply,fault;
    wire [127:0] data;
    wire [15:0] tags;
    wire m_ready=ready[0], m_reply=reply[0], m_err=fault[0];
    wire [63:0] m_rdata=data[63:0];
    wire [7:0] m_rtag=tags[7:0];
    wire [1:0] fire;
    wire [127:0] local_addr;
    wire wr;
    wire [63:0] payload;
    wire [7:0] strobes;
    reg [1:0] valid=0,err_bits=0;
    reg [127:0] rd=0;
    reg [31:0] words[0:1];
    integer countdown=0,q,b;
    reg [1:0] owed=0;
    wire [1:0] allow=(cycles%5<2) ? 2'b11:0;
    rf_bench_network net(
        .clk(clk),.rst_n(rst_n),.m_valid({1'b0,m_valid}),.m_write({1'b0,m_write}),
        .m_take({1'b0,m_take}),.m_addr({64'd0,m_addr}),.m_wdata({64'd0,m_wdata}),
        .m_tag({8'd0,m_tag}),.m_strb({8'd0,m_strb}),.m_size({2'd0,m_size}),
        .m_reply(reply),.m_ready(ready),.m_err(fault),.m_rdata(data),.m_rtag(tags),
        .leaf_valid(fire),.leaf_ready(allow),.leaf_addr(local_addr),
        .leaf_write(wr),.leaf_wdata(payload),.leaf_wstrb(strobes),
        .leaf_resp_valid(valid),.leaf_resp_err(err_bits),.leaf_rdata(rd));
    always @(posedge clk) begin
        cycles<=cycles+1;
        if(cycles>2000) $fatal(1,"protocol timeout");
        if(!rst_n) begin
            valid<=0; owed<=0; countdown<=0; accepted<=0; words[0]<=0; words[1]<=0;
        end else begin
            valid<=0;
            if (countdown!=0) begin
                countdown<=countdown-1;
                if(countdown==1) valid<=owed;
            end
            for(q=0;q<2;q=q+1) if(fire[q] && allow[q]) begin
                if(countdown!=0) $fatal(1,"duplicate");
                countdown<=3; owed<=fire; accepted<=accepted+1;
                rd[64*q+:64]<={32'b0,words[q]};
                err_bits[q]<=local_addr[64*q+:64]!=0;
                if(wr && local_addr[64*q+:64]==0)
                    for(b=0;b<4;b=b+1) if(strobes[b])
                        words[q][8*b+:8]<=payload[8*b+:8];
            end
        end
    end
`endif
`ifdef AXI
    reg [63:0] awaddr=0,araddr=0;
    reg [31:0] wdata=0;
    reg [3:0] wstrb=0;
    reg awvalid=0,wvalid=0,arvalid=0,bready=0,rready=0;
    wire awready,wready,arready,bvalid,rvalid;
    wire [31:0] rdata;
    wire [1:0] bresp,rresp;
`ifdef REAL_SYSTEM
    rf_bench_axi_lite_top dut(
        .clk(clk), .rst_n(rst_n), .irq_routes_i(2'b0), .irq_fault_routes_i(2'b0),
        .bus0_awaddr(awaddr), .bus0_awvalid(awvalid), .bus0_awready(awready),
        .bus0_wdata(wdata), .bus0_wstrb(wstrb), .bus0_wvalid(wvalid),
        .bus0_wready(wready), .bus0_bvalid(bvalid), .bus0_bresp(bresp),
        .bus0_bready(bready), .bus0_araddr(araddr), .bus0_arvalid(arvalid),
        .bus0_arready(arready), .bus0_rdata(rdata), .bus0_rresp(rresp),
        .bus0_rvalid(rvalid), .bus0_rready(rready), .bus1_awaddr(64'b0),
        .bus1_awvalid(1'b0), .bus1_wdata(32'b0), .bus1_wstrb(4'b0),
        .bus1_wvalid(1'b0), .bus1_bready(1'b0), .bus1_araddr(64'b0),
        .bus1_arvalid(1'b0), .bus1_rready(1'b0));
`else
    rf_bench_axi_lite_bridge dut(.*);
`endif
    rf_bench_axi_lite_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force bvalid = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
`elsif APB
    reg psel=0,penable=0,pwrite=0;
    reg [63:0] paddr=0;
    reg [31:0] pwdata=0;
    reg [3:0] pstrb=0;
    wire [31:0] prdata;
    wire pready,pslverr;
`ifdef REAL_SYSTEM
    rf_bench_apb4_top dut(
        .clk(clk), .rst_n(rst_n), .irq_routes_i(2'b0), .irq_fault_routes_i(2'b0),
        .bus0_psel(psel), .bus0_penable(penable), .bus0_pwrite(pwrite),
        .bus0_paddr(paddr), .bus0_pwdata(pwdata), .bus0_pstrb(pstrb),
        .bus0_prdata(prdata), .bus0_pready(pready), .bus0_pslverr(pslverr),
        .bus1_psel(1'b0), .bus1_penable(1'b0), .bus1_pwrite(1'b0),
        .bus1_paddr(64'b0), .bus1_pwdata(32'b0), .bus1_pstrb(4'b0));
`else
    rf_bench_apb4_bridge dut(.*);
`endif
    rf_bench_apb4_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force pslverr = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
`elsif WB
    reg cyc=0,stb=0,we=0;
    reg [63:0] adr=0;
    reg [31:0] dat_i=0;
    reg [3:0] sel=0;
    wire [31:0] dat_o;
    wire ack,err;
`ifdef REAL_SYSTEM
    rf_bench_wishbone_top dut(
        .clk(clk), .rst_n(rst_n), .irq_routes_i(2'b0), .irq_fault_routes_i(2'b0),
        .bus0_cyc(cyc), .bus0_stb(stb), .bus0_we(we),
        .bus0_adr(adr), .bus0_dat_i(dat_i), .bus0_sel(sel),
        .bus0_dat_o(dat_o), .bus0_ack(ack), .bus0_err(err),
        .bus1_cyc(1'b0), .bus1_stb(1'b0), .bus1_we(1'b0),
        .bus1_adr(64'b0), .bus1_dat_i(32'b0), .bus1_sel(4'b0));
`else
    rf_bench_wishbone_bridge dut(.*);
`endif
    rf_bench_wishbone_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force ack = 1; force err = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
`elsif AHB
    reg hsel=0,hwrite=0;
    reg [1:0] htrans=0;
    reg [2:0] hsize=2;
    reg [63:0] haddr=0;
    reg [31:0] hwdata=0;
    wire [31:0] hrdata;
    wire hreadyout,hresp;
    wire hready=hreadyout;
`ifdef REAL_SYSTEM
    rf_bench_ahb_lite_top dut(
        .clk(clk), .rst_n(rst_n), .irq_routes_i(2'b0), .irq_fault_routes_i(2'b0),
        .bus0_hsel(hsel), .bus0_htrans(htrans), .bus0_hready(hready),
        .bus0_hwrite(hwrite), .bus0_hsize(hsize), .bus0_haddr(haddr),
        .bus0_hwdata(hwdata), .bus0_hrdata(hrdata), .bus0_hreadyout(hreadyout),
        .bus0_hresp(hresp), .bus1_hsel(1'b0), .bus1_htrans(2'b0),
        .bus1_hready(1'b0), .bus1_hwrite(1'b0), .bus1_hsize(3'b0),
        .bus1_haddr(64'b0), .bus1_hwdata(32'b0));
`else
    rf_bench_ahb_lite_bridge dut(.*);
`endif
    rf_bench_ahb_lite_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force hresp = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
`else
    reg read=0,write=0;
    reg [63:0] address=0;
    reg [31:0] writedata=0;
    reg [3:0] byteenable=0;
    wire waitrequest,readdatavalid,writeresponsevalid;
    wire [31:0] readdata;
    wire [1:0] response;
`ifdef REAL_SYSTEM
    rf_bench_avalon_mm_top dut(
        .clk(clk), .rst_n(rst_n), .irq_routes_i(2'b0), .irq_fault_routes_i(2'b0),
        .bus0_read(read), .bus0_write(write), .bus0_address(address),
        .bus0_writedata(writedata), .bus0_byteenable(byteenable), .bus0_waitrequest(waitrequest),
        .bus0_readdatavalid(readdatavalid), .bus0_writeresponsevalid(writeresponsevalid), .bus0_readdata(readdata),
        .bus0_response(response), .bus1_read(1'b0), .bus1_write(1'b0),
        .bus1_address(64'b0), .bus1_writedata(32'b0), .bus1_byteenable(4'b0));
`else
    rf_bench_avalon_mm_bridge dut(.*);
`endif
    rf_bench_avalon_mm_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force writeresponsevalid = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
`endif

    task automatic access_bus(input bit w,input [63:0] a,input [31:0] d,input [3:0] be,input bit bad);
        integer taken,errors;
        begin
            @(negedge clk);
`ifdef AXI
            if (w) begin
                awaddr=a; wdata=d; wstrb=be;
                if(a=='h1100) begin
                    awvalid=1; @(posedge clk); while(!awready) @(posedge clk);
                    @(negedge clk); awvalid=0; repeat(2) @(negedge clk);
                    wvalid=1; @(posedge clk); while(!wready) @(posedge clk);
                    @(negedge clk); wvalid=0;
                end else begin
                    wvalid=1; @(posedge clk); while(!wready) @(posedge clk);
                    @(negedge clk); wvalid=0; repeat(2) @(negedge clk);
                    awvalid=1; @(posedge clk); while(!awready) @(posedge clk);
                    @(negedge clk); awvalid=0;
                end
                while(!bvalid) @(negedge clk);
                repeat(7) begin
                    @(negedge clk);
                    if(!bvalid || bresp!=={bad,1'b0}) $fatal(1,"B stall");
                end
                bready=1; @(negedge clk); bready=0;
            end else begin
                araddr=a; arvalid=1; @(posedge clk); while(!arready) @(posedge clk);
                @(negedge clk); arvalid=0;
                while(!rvalid) @(negedge clk);
                repeat(5) begin
                    @(negedge clk);
                    if(!rvalid || rresp!=={bad,1'b0} || rdata!==d) $fatal(1,"R stall");
                end
                rready=1; @(negedge clk); rready=0;
            end
`elsif APB
            paddr=a; psel=1; pwrite=w; pwdata=d; pstrb=w?be:0;
            @(negedge clk); if(pready) $fatal(1,"setup");
            penable=1;
            @(posedge clk); while(!pready) @(posedge clk);
            if(pslverr!==bad || (!w && prdata!==d)) $fatal(1,"APB");
            @(negedge clk); psel=0; penable=0;
`elsif WB
            cyc=1; stb=1; we=w; adr=a; dat_i=d; sel=be;
            @(posedge clk); while(!ack && !err) @(posedge clk);
            if(err!==bad || ack===bad || (!w && dat_o!==d)) $fatal(1,"WB");
            @(negedge clk); cyc=0; stb=0;
`elsif AHB
            hsel=1; htrans=2; haddr=a; hwrite=w; hsize=2;
            if(be==2) begin hsize=0; haddr=a+1; end
            @(posedge clk); if(!hready) $fatal(1,"address");
            @(negedge clk); hwdata=d; hsel=0; htrans=0; errors=0;
            @(posedge clk);
            while(!hready) begin
                if(hresp) errors=errors+1;
                @(posedge clk);
            end
            if(hresp!==bad || errors!=bad || (!w && hrdata!==d)) $fatal(1,"AHB a=%h hresp=%b bad=%b errors=%d d=%h observed=%h",a,hresp,bad,errors,d,hrdata);
`else
            address=a; write=w; read=!w; writedata=d; byteenable=be;
            @(posedge clk); while(waitrequest) @(posedge clk);
            @(negedge clk); write=0; read=0;
            if(!waitrequest) $fatal(1,"missing waitrequest");
            @(posedge clk); while(!readdatavalid && !writeresponsevalid) @(posedge clk);
            if(response!=={bad,1'b0} || readdatavalid===w || writeresponsevalid!==w ||
                (!w && readdata!==d)) $fatal(1,"Avalon");
`endif
        end
    endtask

    initial begin
        repeat(3) @(negedge clk); rst_n=1;
        // Reset the whole subsystem while an actual leaf reply is pending.
        fork : interrupted
            access_bus(0,'h1000,0,15,0);
            begin
`ifdef REAL_SYSTEM
                wait(accepted==1);
`else
                wait(countdown==2);
`endif
                @(negedge clk); rst_n=0;
            end
        join_any
        disable interrupted;
`ifdef APB
        psel=0; penable=0;
`elsif WB
        cyc=0; stb=0;
`endif
        repeat(4) @(negedge clk); rst_n=1;
        repeat(3) @(negedge clk);
        if(m_valid || m_reply) $fatal(1,"stale handshake");
        access_bus(1,'h1000,'h12345678,15,0);
        access_bus(1,'h1100,'hABCDEF00,15,0);
        access_bus(1,'h1000,'h0000AA00,2,0);
        access_bus(0,'h1100,'hABCDEF00,15,0);
        access_bus(0,'h1000,'h1234AA78,15,0);
        access_bus(0,'h1008,0,15,1);
        access_bus(1,'h1500,0,15,1);
        if(accepted!=6) $fatal(1,"leaf transfer count %d",accepted);
`ifdef REAL_SYSTEM
        // An upper byte write must not trigger the low-byte W1P field.
        access_bus(1,'h1004,'h00000001,2,0);
        if(pulses!=0) $fatal(1,"unselected pulse byte");
        access_bus(1,'h1004,'h00000001,15,0);
        if(pulses!=1 || accepted!=8) $fatal(1,"repeated or missing pulse");
`endif
`ifdef AHB
        // A NONSEQ read immediately follows a completed data phase with no idle clock.
        @(negedge clk); hsel=1; htrans=2; hwrite=0; haddr='h1100; hsize=2;
        @(negedge clk); haddr='h1000;
        @(posedge clk); while(!hready) @(posedge clk);
        if(hresp || hrdata!=='hABCDEF00) $fatal(1,"first AHB read");
        @(negedge clk); htrans=0; hsel=0;
        @(posedge clk); while(!hready) @(posedge clk);
        if(hresp || hrdata!=='h1234AA78) $fatal(1,"second AHB read");
`endif
        $display("BRIDGE_PASS"); $finish;
    end
endmodule
