using System.Text;

namespace RegForge.Core.Analysis;

/// <summary>Simulation-only pin monitors for the generated network and its five front ends.</summary>
internal static class NetworkAssertions
{
    internal static string Emit(string key, int masters, int capacity)
    {
        static string Inputs(IEnumerable<string> pins) =>
            string.Join(",\n    ", pins.Select(p => p.Replace("output wire", "input wire", StringComparison.Ordinal)));

        var s = new StringBuilder($$"""
            `timescale 1ns/1ps
            // Instantiate alongside the selected top. Connect the public pins only.
            // Errors use stable labels so a failing negative test identifies its monitor.
            module rf_{{key}}_network_checks(
                {{Inputs(NetworkRtl.Pins(masters))}}
            );
                localparam integer CAP={{capacity}};
                for(genvar p=0;p<{{masters}};p=p+1) begin : client
                    integer used, head, tail;
                    reg [7:0] tags [0:CAP-1];
                    reg waiting, blocked;
                    wire push=m_valid[p] && m_ready[p];
                    wire pop=m_reply[p] && m_take[p];
                    wire [146:0] command={m_write[p],m_addr[64*p+:64],m_wdata[64*p+:64],
                        m_strb[8*p+:8],m_tag[8*p+:8],m_size[2*p+:2]};
                    wire [72:0] response={m_err[p],m_rtag[8*p+:8],m_rdata[64*p+:64]};
                    reg [146:0] last_command;
                    reg [72:0] last_response;
                    always @(posedge clk or negedge rst_n) begin
                        if (!rst_n) begin used<=0; head<=0; tail<=0; waiting<=0; blocked<=0; end
                        else begin
                            if(waiting && (m_valid[p]!==1 || command!==last_command))
                                $fatal(1,"RF_PROTOCOL network request stall port %0d",p);
                            if(blocked && (m_reply[p]!==1 || response!==last_response))
                                $fatal(1,"RF_PROTOCOL network reply stall port %0d",p);
                            if(m_reply[p] && (used==0 || m_rtag[8*p+:8]!==tags[head]))
                                $fatal(1,"RF_PROTOCOL network owner port %0d",p);
                            if(push && used==CAP && !pop) $fatal(1,"RF_PROTOCOL network overflow port %0d",p);
                            if(push) begin tags[tail]<=m_tag[8*p+:8]; tail<=(tail+1)%CAP; end
                            if(pop) head<=(head+1)%CAP;
                            used<=used+push-pop;
                            waiting<=m_valid[p] && !m_ready[p]; last_command<=command;
                            blocked<=m_reply[p] && !m_take[p]; last_response<=response;
                        end
                    end
                end
            endmodule
            """).AppendLine();
        foreach (string p in NetworkBridges.Protocols)
        {
            s.AppendLine($"module rf_{key}_{p}_checks(input wire clk,rst_n,\n    {Inputs(NetworkBridges.Pins(p))});");
            s.AppendLine(p switch
            {
                "axi_lite" => Axi, "apb4" => Apb, "wishbone" => Wishbone,
                "ahb_lite" => Ahb, _ => Avalon
            });
            s.AppendLine("endmodule");
        }
        return s.ToString();
    }

    private const string Axi = """
        reg aw,w,ar,bs,rs;
        reg [1:0] prev_b;
        reg [33:0] prev_r;
        always @(posedge clk or negedge rst_n)
            if(!rst_n) begin aw<=0; w<=0; ar<=0; bs<=0; rs<=0; end
            else begin
                if(bvalid && (!aw || !w)) $fatal(1,"RF_PROTOCOL AXI write ownership");
                if(rvalid && !ar) $fatal(1,"RF_PROTOCOL AXI read ownership");
                if(bs && (!bvalid || bresp!==prev_b)) $fatal(1,"RF_PROTOCOL AXI B stall");
                if(rs && (!rvalid || {rresp,rdata}!==prev_r)) $fatal(1,"RF_PROTOCOL AXI R stall");
                if(awvalid && awready) aw<=1;
                if(wvalid && wready) w<=1;
                if(arvalid && arready) ar<=1;
                if(bvalid && bready) begin aw<=0; w<=0; end
                if(rvalid && rready) ar<=0;
                bs<=bvalid && !bready; rs<=rvalid && !rready;
                prev_b<=bresp; prev_r<={rresp,rdata};
            end
        """;

    private const string Apb = """
        reg active;
        reg [100:0] request;
        always @(posedge clk or negedge rst_n)
            if(!rst_n) active<=0;
            else begin
                if((pready || pslverr) && !(active && psel && penable))
                    $fatal(1,"RF_PROTOCOL APB completion");
                if(pslverr && !pready) $fatal(1,"RF_PROTOCOL APB error phase");
                if(active && (!psel || !penable || {paddr,pwrite,pwdata,pstrb}!==request))
                    $fatal(1,"RF_PROTOCOL APB stable access");
                if(psel && !penable) begin active<=1; request<={paddr,pwrite,pwdata,pstrb}; end
                if(pready) active<=0;
            end
        """;

    private const string Wishbone = """
        reg waiting;
        reg [100:0] request;
        always @(posedge clk or negedge rst_n)
            if(!rst_n) waiting<=0;
            else begin
                if((ack && err) || ((ack || err) && !(cyc && stb))) $fatal(1,"RF_PROTOCOL WB completion");
                if(waiting && cyc && (!stb || {adr,we,dat_i,sel}!==request))
                    $fatal(1,"RF_PROTOCOL WB request changed");
                waiting<=cyc && stb && !ack && !err; request<={adr,we,dat_i,sel};
            end
        """;

    private const string Ahb = """
        reg error_start,active;
        always @(posedge clk or negedge rst_n)
            if(!rst_n) begin error_start<=0; active<=0; end
            else begin
                if(hresp && !active) $fatal(1,"RF_PROTOCOL AHB unsolicited error");
                if(error_start !== (hresp && hreadyout)) $fatal(1,"RF_PROTOCOL AHB two-cycle error");
                error_start<=hresp && !hreadyout;
                if(hready && hreadyout) active<=hsel && htrans[1];
            end
        """;

    private const string Avalon = """
        reg pending,writing;
        always @(posedge clk or negedge rst_n)
            if(!rst_n) begin pending<=0; writing<=0; end
            else begin
                if((read || write) && !waitrequest) begin
                    if(pending || (read && write)) $fatal(1,"RF_PROTOCOL Avalon acceptance");
                    pending<=1; writing<=write;
                end
                if(readdatavalid || writeresponsevalid) begin
                    if(!pending || (readdatavalid && writeresponsevalid) || writeresponsevalid!==writing)
                        $fatal(1,"RF_PROTOCOL Avalon response");
                    pending<=0;
                end
            end
        """;
}
