`timescale 1ns/1ps
// Deterministic registered leaf model. No hierarchical DUT access.
module network_test;
    reg clk=0,rst_n=0;
    always #5 clk=~clk;
    reg [1:0] m_valid=0,m_write=0,m_take=0;
    reg [127:0] m_addr=0,m_wdata=0;
    reg [15:0] m_strb=0,m_tag=0;
    reg [3:0] m_size=0;
    wire [1:0] m_ready,m_reply,m_err;
    wire [127:0] m_rdata;
    wire [15:0] m_rtag;
    wire [1:0] leaf_valid;
    reg [1:0] leaf_ready=3,leaf_resp_valid=0,leaf_resp_err=0;
    reg [127:0] leaf_rdata=0;
    wire [127:0] leaf_addr;
    wire leaf_write;
    wire [63:0] leaf_wdata;
    wire [7:0] leaf_wstrb;
    rf_bench_network dut(.*);
    rf_bench_network_checks monitor(.*);
    // A deliberately unsolicited response must trip the monitor before any request.
    initial if ($test$plusargs("BAD_TRACE")) begin
        wait(rst_n); @(negedge clk); force m_reply = 1;
        @(posedge clk); #1; $fatal(1,"fault escaped monitor");
    end
    integer cycle=0, countdown[0:1],delay[0:1],issued[0:1];
    reg [63:0] words[0:1];
    integer pulses=0;
    integer q,b;
    always @(posedge clk) begin
        cycle<=cycle+1;
        if(cycle>30000) $fatal(1,"deadlock");
        if(!rst_n) begin
            for(q=0;q<2;q=q+1) begin
                words[q]<=0; issued[q]<=0; countdown[q]<=0;
            end
            leaf_resp_valid<=0; leaf_resp_err<=0; pulses<=0;
        end else begin
            leaf_resp_valid<=0; leaf_resp_err<=0;
            if (leaf_valid===3) $fatal(1,"multiple grants");
            for(q=0;q<2;q=q+1) begin
                if (countdown[q]!=0) begin
                    countdown[q]<=countdown[q]-1;
                    if(countdown[q]==1) leaf_resp_valid[q]<=1;
                end
                if(leaf_valid[q] && leaf_ready[q]) begin
                    if (countdown[q]!=0 || leaf_resp_valid[q]) $fatal(1,"double allocation");
                    if (leaf_addr[64*q+:64]!==0 && leaf_addr[64*q+:64]!==(q==0?4:8))
                        $fatal(1,"bad local address");
                    issued[q]<=issued[q]+1;
                    if(delay[q]==0) leaf_resp_valid[q]<=1;
                    else countdown[q]<=delay[q];
                    leaf_rdata[64*q+:64]<=(q==0) ? {32'hBADBAAAD,words[q][31:0]} : words[q];
                    if(leaf_write && leaf_addr[64*q+:64]==0) begin
                        for(b=0;b<(q==0?4:8);b=b+1)
                            if(leaf_wstrb[b]) words[q][8*b+:8]<=leaf_wdata[8*b+:8];
                    end
                    if(leaf_write && leaf_addr[64*q+:64]==(q==0?4:8) && leaf_wstrb[0] && leaf_wdata[0])
                        pulses<=pulses+1;
                end
            end
        end
    end
    task automatic reset;
        begin
            @(negedge clk); rst_n=0; m_valid=0; m_take=0; leaf_ready=3;
            delay[0]=0; delay[1]=0;
            repeat(3) @(negedge clk); rst_n=1;
        end
    endtask
    task automatic put(input integer p,input [63:0] a,input [7:0] t,input bit we,
                       input [1:0] sz,input [63:0] d,input [7:0] be);
        begin
            @(negedge clk); m_valid[p]=1; m_tag[8*p+:8]=t; m_write[p]=we;
            m_size[2*p+:2]=sz; m_wdata[64*p+:64]=d; m_strb[8*p+:8]=be; m_addr[64*p+:64]=a;
            @(posedge clk); while(!m_ready[p]) @(posedge clk);
            @(negedge clk); m_valid[p]=0;
        end
    endtask
    task automatic get(input integer p,input [7:0] t,input bit bad,input [63:0] expected);
        begin
            @(negedge clk); while(!m_reply[p]) @(negedge clk);
            if(m_err[p]!==bad || m_rtag[p*8+:8]!==t || m_rdata[p*64+:64]!==expected)
                $fatal(1,"port %d tag %h got %h data %h expected %h error %d",p,t,m_rtag[p*8+:8],m_rdata[p*64+:64],expected,m_err[p]);
            m_take[p]=1; @(negedge clk); m_take[p]=0;
        end
    endtask
    integer i,prev_count;
    localparam OPS=96;
    integer sent[0:1],received[0:1],start[0:191],stalled,held,elapsed,port,idx;
    reg [31:0] seed;
    initial begin
        reset();
        put(0,'h1000,1,1,2,'h12345678,15); get(0,1,0,0);
        put(0,'h1002,2,1,1,'hABCD,2); get(0,2,0,'h1234);
        put(1,'h1000,3,0,2,0,0); get(1,3,0,'hAB345678);
        put(1,'h1001,4,0,0,0,0); get(1,4,0,'h56);
        prev_count=issued[0];
        put(1,'h1000,5,1,2,0,15); get(1,5,1,0);
        put(0,'h1001,6,1,1,0,3); get(0,6,1,0);
        put(0,'h1000,7,1,3,0,255); get(0,7,1,0);
        put(0,'h1000,8,1,0,0,2); get(0,8,1,0);
        put(0,'h1400,9,0,2,0,0); get(0,9,1,0);
        put(1,'h1100,10,0,2,0,0); get(1,10,1,0);
        if(issued[0]!=prev_count || issued[1]!=0 || words[0]!=='hAB345678) $fatal(1,"forbidden transfer");
        put(1,'h1108,11,1,2,1,15); get(1,11,0,0);
        if(pulses!=1) $fatal(1,"side effect count");

        // Delay older reply on leaf 0. Hold a later reply at the master for 60 clocks.
        delay[0]=14;
        put(0,'h1000,12,0,2,0,0);
        put(0,'h1100,13,0,2,0,0);
        repeat(6) @(negedge clk);
        if(m_reply[0] || issued[1]!=2 || countdown[0]==0) $fatal(1,"no out-of-order execution");
        while(!m_reply[0]) @(negedge clk);
        repeat(60) begin
            @(negedge clk);
            if(!m_reply[0] || m_err[0] || m_rtag[7:0]!=12 || m_rdata[63:0]!=='hAB345678)
                $fatal(1,"response stall");
        end
        get(0,12,0,'hAB345678); get(0,13,0,0);

        // Two trusted ports, different destination widths and independent replies.
        fork
            put(0,'h1000,21,0,2,0,0);
            put(1,'h1100,22,1,3,64'hF123456789ABCDEF,255);
        join
        get(1,22,0,0);
        if(m_reply[0] || countdown[0]==0) $fatal(1,"masters serialized");
        get(0,21,0,'hAB345678);
        put(0,'h1100,23,0,3,0,0); get(0,23,0,64'hF123456789ABCDEF);
        put(1,'h1106,24,1,1,'h55AA,1); get(1,24,0,'hF123);
        put(0,'h1104,25,0,2,0,0); get(0,25,0,'hF1AA4567);
        put(0,'h1100,26,0,3,0,0); get(0,26,0,64'hF1AA456789ABCDEF);

        // Watchdog after acceptance. A retry during quarantine fails without
        // dispatch; the late reply is discarded before a fresh read.
        delay[0]=60;
        put(0,'h1000,14,0,2,0,0); get(0,14,1,0);
        prev_count=issued[0]; delay[0]=0;
        put(0,'h1000,15,0,2,0,0); get(0,15,1,0);
        if(issued[0]!=prev_count) $fatal(1,"quarantine bypass");
        repeat(40) @(negedge clk);
        if(m_reply!=0) $fatal(1,"late response escaped");
        put(0,'h1000,16,0,2,0,0); get(0,16,0,'hAB345678);
        leaf_ready=2;
        put(0,'h1000,17,1,2,0,15); get(0,17,1,0);
        leaf_ready=3;
        if(words[0]!=='hAB345678) $fatal(1,"rejected request wrote data");

        // Saturate the response ring, then reset with replies and requests pending.
        reset();
        m_valid=1; m_addr='h1000; m_write=0; m_size=2; m_take=0;
        repeat(24) @(negedge clk);
        if(m_ready[0] || !m_reply[0] || issued[0]!=4) $fatal(1,"ring capacity");
        reset();
        repeat(5) @(negedge clk);
        if(m_reply!=0 || issued[0]!=0) $fatal(1,"reset ownership");

        // With both requesters continuously eligible and a single ready destination,
        // fixed priority grants only port 0 and rotating priority alternates exactly.
        // Read data inputs distinguish the request sources at the leaf interface.
        m_valid=3; m_write=0; m_take=3; m_addr={64'h1000,64'h1000};
        m_wdata={64'd1,64'd0}; m_size=4'b1010; i=0;
        while(i<64) begin
            @(posedge clk);
            if(leaf_valid[0] && leaf_ready[0]) begin
                if(leaf_wdata!==($test$plusargs("FIXED") ? 64'd0 : (i%2)))
                    $fatal(1,"service order at grant %d",i);
                i=i+1;
            end
        end
        reset();

        // 100 MHz direct bus, two saturated readers, one shared register.
        // Right after acceptance the next request is already waiting. Count
        // request and response stalls in port-cycles, elapsed in clock cycles.
        seed=32'h534F4334; stalled=0; held=0; elapsed=0;
        for(port=0;port<2;port=port+1) begin sent[port]=0; received[port]=0; end
        while(received[0]+received[1]<2*OPS) begin
            for(port=0;port<2;port=port+1) begin
                m_valid[port]=sent[port]<OPS;
                m_tag[8*port+:8]=port*OPS+sent[port];
                m_addr[64*port+:64]='h1000; m_size[2*port+:2]=2;
                m_take[port]=seed[port] || seed[port+2]; m_write[port]=0;
            end
            seed=seed^(seed<<13); seed=seed^(seed>>17); seed=seed^(seed<<5);
            @(posedge clk); elapsed=elapsed+1;
            for(port=0;port<2;port=port+1) begin
                if(m_valid[port] && m_ready[port]) begin
                    start[port*OPS+sent[port]]=elapsed;
                    sent[port]=sent[port]+1;
                end else if(m_valid[port]) stalled=stalled+1;
                if(m_reply[port] && m_take[port]) begin
                    idx=port*OPS+received[port];
                    if(received[port]>=sent[port] || m_rtag[8*port+:8]!==idx || m_err[port] ||
                       m_rdata[64*port+:64]!==0) $fatal(1,"ownership/order");
                    $display("LAT %0d %0d %0d",port,elapsed,elapsed-start[idx]);
                    received[port]=received[port]+1;
                end else if(m_reply[port]) held=held+1;
            end
            @(negedge clk);
        end
        if(issued[0]!=192 || issued[1]!=0) $fatal(1,"transfer count");
        $display("METRICS %0d %0d %0d %0d",elapsed,issued[0],stalled,held);
        $display("PASS"); $finish;
    end
endmodule
