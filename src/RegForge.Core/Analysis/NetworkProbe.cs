using System.Text;

namespace RegForge.Core.Analysis;

/// <summary>Derive byte transactions from resolved physical intervals independently of the RTL decoder.</summary>
internal static class NetworkProbe
{
    internal static string Generate(string key, List<SocViewRoute> routes, List<SocComposedInstance> leaves, SocNetwork options)
    {
        var ids = routes.Select(r => r.Id).Distinct().Order().ToArray();
        int m = ids.Length, n = leaves.Count;
        var s = new StringBuilder($$"""
            `timescale 1ns/1ps
            module probe;
              localparam M={{m}}, N={{n}}, LIMIT={{options.Stages + 12}};
              reg clk=0, rst_n=0;
              always #5 clk=~clk;
              reg [M-1:0] m_valid=0,m_write=0,m_take=0;
              reg [M*64-1:0] m_addr=0,m_wdata=0;
              reg [M*8-1:0] m_tag=0,m_strb=0;
              reg [M*2-1:0] m_size=0;
              wire [M-1:0] m_ready,m_reply,m_err;
              wire [M*8-1:0] m_rtag;
              wire [M*64-1:0] m_rdata;
              wire [N-1:0] leaf_valid;
              reg [N-1:0] leaf_ready='1,leaf_resp_valid=0,leaf_resp_err=0;
              reg [N*64-1:0] leaf_rdata=0;
              wire [N*64-1:0] leaf_addr;
              wire leaf_write;
              wire [63:0] leaf_wdata;
              wire [7:0] leaf_wstrb;
              rf_{{key}}_network dut(.*);
              integer serial=0;
              task automatic send(input integer p,input [63:0] a,input integer q,input [63:0] offset,input bit w,input bit denied);
                integer cycles;
                reg [M-1:0] want;
                reg [N-1:0] dest;
                bit sent,issued;
                begin
                  want=0; want[p]=1; dest=0; if(!denied) dest[q]=1;
                  @(negedge clk); serial=serial+1; sent=0; issued=0;
                  m_valid=want; m_write[p]=w; m_strb[8*p+:8]=1;
                  m_addr[64*p+:64]=a; m_wdata[64*p+:64]=8'h51;
                  m_tag[8*p+:8]=serial;
                  for(cycles=0;cycles<LIMIT;cycles=cycles+1) begin
                    @(posedge clk);
                    if (m_reply!='0) begin
                      if (!sent || (!denied && !issued) || m_reply!==want || m_err[p]!==denied ||
                          m_rtag[8*p+:8]!==serial[7:0] || m_rdata[p*64+:64] !== (denied?0:8'h26))
                          $fatal(1,"response, tag or routing error");
                      if (leaf_valid!=='0) $fatal(1,"second dispatch");
                      cycles=LIMIT;
                    end else begin
                      if (m_ready[p] && m_valid[p]) sent=1;
                      if (leaf_valid!='0) begin
                        if (issued || denied || leaf_valid!==dest || leaf_addr[64*q+:64]!==offset ||
                            leaf_wdata!==64'h51 || leaf_write!==w || leaf_wstrb!==1)
                            $fatal(1,"wrong destination, lane, address or permission");
                        issued=1;
                      end
                      @(negedge clk);
                      if(sent) m_valid=0;
                      leaf_resp_valid=issued ? dest : 0;
                      leaf_rdata[q*64+:64]=8'h26;
                    end
                  end
                  if (m_reply!==want) $fatal(1,"network stalled");
                  @(negedge clk); leaf_resp_valid=0;
                  repeat(3) begin
                    @(posedge clk);
                    if(m_reply!==want || m_err[p]!==denied || m_rtag[8*p+:8]!==serial[7:0] ||
                       m_rdata[64*p+:64] !== (denied?0:8'h26) || leaf_valid!=='0)
                        $fatal(1,"reply changed under stall");
                  end
                  @(negedge clk); m_take=want;
                  @(negedge clk); m_take=0;
                  if(m_reply!=='0) $fatal(1,"reply retired twice");
                end
              endtask
              initial begin
                repeat(3) @(negedge clk); rst_n=1;
            """).AppendLine();
        foreach (var route in routes)
        {
            for (int q = 0; q < n; q++)
            {
                var leaf = leaves[q];
                ulong origin = leaf.Spec.BaseAddress;
                ulong address = Math.Max(origin, route.Physical);
                if (address - origin >= leaf.SizeBytes || address - route.Physical >= route.Size) continue;
                ulong logical = checked(route.Address + (address - route.Physical));
                if (!route.TryTranslate(logical, out ulong physical) || physical != address)
                    throw new InvalidDataException("Unexpected network view translation.");
                string permission = options.Permission(route);
                foreach (int write in new[] { 0, 1 })
                {
                    int denied = permission == (write == 1 ? "read" : "write") ? 1 : 0;
                    s.AppendLine($"    send({Array.IndexOf(ids, route.Id)},64'h{logical:X},{q},64'h{physical-origin:X},{write},{denied});");
                }
            }
        }
        return s.AppendLine("    $display(\"NETWORK_OK\"); $finish; end\nendmodule").ToString();
    }
}
