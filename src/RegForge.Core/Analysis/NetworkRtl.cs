using System.Text;

namespace RegForge.Core.Analysis;

/// <summary>Single issue per clock, independent leaf ownership, ordered retirement by physical master port.</summary>
internal static class NetworkRtl
{
    internal static string[] Pins(int m) =>
    [
        "input wire clk, rst_n",
        $"input wire [{m - 1}:0] m_valid, m_write, m_take",
        $"input wire [{64*m - 1}:0] m_addr, m_wdata",
        $"input wire [{8*m - 1}:0] m_strb, m_tag",
        $"input wire [{2*m - 1}:0] m_size",
        $"output wire [{m - 1}:0] m_ready, m_reply, m_err",
        $"output wire [{64*m - 1}:0] m_rdata",
        $"output wire [{8*m - 1}:0] m_rtag"
    ];

    internal static string Emit(string key, List<SocViewRoute> routes, List<SocComposedInstance> leaves, SocNetwork options)
    {
        uint[] masters = routes.Select(r => r.Id).Distinct().Order().ToArray();
        int m = masters.Length, n = leaves.Count;
        var sb = new StringBuilder($$"""
            `timescale 1ns/1ps
            // Port index follows ascending master ID. Data and strobes are right justified.
            // m_size is log2(bytes). m_tag is opaque. Replies retire in acceptance order.
            module rf_{{key}}_network(
                {{string.Join(",\n    ", Pins(m))}},
                output wire [{{n-1}}:0] leaf_valid,
                input wire [{{n-1}}:0] leaf_ready, leaf_resp_valid, leaf_resp_err,
                input wire [{{64*n-1}}:0] leaf_rdata,
                output wire [{{64*n-1}}:0] leaf_addr,
                output wire leaf_write,
                output wire [63:0] leaf_wdata,
                output wire [7:0] leaf_wstrb
            );
            localparam integer M={{m}}, N={{n}}, D={{options.Depth}}, S={{options.Stages}}, T={{options.Timeout}};
            localparam integer TOTAL=M*D, PAYLOAD=150+N;
            localparam integer MW=(M>1)?$clog2(M):1, DW=(D>1)?$clog2(D):1;
            localparam integer IW=(TOTAL>1)?$clog2(TOTAL):1;
            localparam integer TW=(T>1)?$clog2(T+1):1;
            wire [M-1:0] pending, eligible, issue;
            wire [N-1:0] dest [0:M-1];
            wire [63:0] local_addr [0:M-1], data [0:M-1];
            wire [7:0] enables [0:M-1], tag [0:M-1];
            wire [2:0] lane [0:M-1];
            wire [1:0] size [0:M-1];
            wire [M-1:0] wr;
            reg [N-1:0] busy, draining;
            reg [DW-1:0] head [0:M-1], tail [0:M-1];
            reg [DW:0] used [0:M-1];
            reg [TOTAL-1:0] done, failed;
            reg [63:0] values [0:TOTAL-1];
            reg [7:0] tickets [0:TOTAL-1];
            reg [IW-1:0] owner [0:N-1];
            reg [2:0] lane_q [0:N-1];
            reg [1:0] size_q [0:N-1];
            reg [TW-1:0] age [0:N-1], waiting;
            reg [MW-1:0] first, held, grant;
            reg valid, paused;
            function automatic [63:0] narrow(input [63:0] word, input [2:0] offset, input [1:0] count);
                reg [63:0] shifted;
                begin
                    shifted = word >> (offset * 8);
                    case (count)
                        0: narrow = shifted & 64'hFF;
                        1: narrow = shifted & 64'hFFFF;
                        2: narrow = shifted & 64'hFFFFFFFF;
                        default: narrow = shifted;
                    endcase
                end
            endfunction
            """).AppendLine();
        for (int master = 0; master < m; master++)
        {
            uint id = masters[master];
            sb.AppendLine($$"""
                // Trusted physical port {{master}}, master ID {{id}}.
                if (1) begin : ingress_{{master}}
                    localparam integer P={{master}};
                    wire [63:0] a=m_addr[64*P +: 64];
                    wire [1:0] sz=m_size[2*P +: 2];
                    wire [7:0] mask=m_strb[8*P +: 8];
                    wire [7:0] allowed=8'hFF >> (8-(1 << sz));
                    reg [N-1:0] target;
                    reg [63:0] offset;
                    reg [2:0] shift;
                    always @* begin
                        target=0; offset=0; shift=0;
                        if ((a & ((64'd1 << sz)-1)) == 0 && (!m_write[P] || !(|(mask & ~allowed)))) begin
                """);
            foreach (var route in routes.Where(r => r.Id == id))
            {
                string permission = options.Permission(route) switch
                {
                    "read" => "!m_write[P]", "write" => "m_write[P]", _ => "1'b1"
                };
                for (int i = 0; i < n; i++)
                {
                    var leaf = leaves[i];
                    ulong start = leaf.Spec.BaseAddress;
                    ulong low = Math.Max(start, route.Physical);
                    ulong high = Math.Min(checked(start + (leaf.SizeBytes - 1)), checked(route.Physical + (route.Size - 1)));
                    if (low > high) continue;
                    ulong lo = checked(route.Address + (low - route.Physical));
                    ulong hi = checked(route.Address + (high - route.Physical));
                    ulong stride = leaf.Block.AddrStride;
                    int bytes = leaf.Block.ByteWidth;
                    // Subtraction and relative bounds avoid overflow at the top byte.
                    sb.AppendLine($$"""
                                if ({{permission}} && a>=64'h{{lo:X}} && a<=64'h{{hi:X}} &&
                                    (64'h{{hi:X}} - a) >= ((64'd1 << sz)-1) &&
                                    ((a & 64'h{{stride-1:X}}) + (64'd1 << sz)) <= 64'd{{bytes}}) begin
                                    target[{{i}}]=1;
                                    offset=(a - 64'h{{lo:X}} + 64'h{{low-start:X}}) & 64'h{{~(stride-1):X}};
                                    shift=a[2:0] & 3'd{{bytes-1}};
                                end
                        """);
                }
            }
            sb.AppendLine("""
                        end
                    end
                    // Optional elastic registers carry the decoded destination and every
                    // payload bit together. Capacity upstream of the reorder ring is S.
                    wire [S:0] full, advance;
                    wire [PAYLOAD-1:0] packet [0:S];
                    assign full[0]=m_valid[P];
                    assign packet[0]={target,offset,m_wdata[64*P +: 64],mask,shift,sz,m_tag[8*P +: 8],m_write[P]};
                    for (genvar stage=0;stage<S;stage=stage+1) begin : pipeline
                        reg occupied;
                        reg [PAYLOAD-1:0] saved;
                        assign advance[stage]=!occupied || advance[stage+1];
                        assign full[stage+1]=occupied;
                        assign packet[stage+1]=saved;
                        always @(posedge clk or negedge rst_n)
                            if (!rst_n) begin occupied<=0; saved<=0; end
                            else if (advance[stage]) begin occupied<=full[stage]; saved<=packet[stage]; end
                    end
                    assign m_ready[P]=rst_n && advance[0];
                    assign advance[S]=issue[P];
                    assign pending[P]=full[S];
                    assign {dest[P],local_addr[P],data[P],enables[P],lane[P],size[P],tag[P],wr[P]}=packet[S];
                    assign eligible[P]=pending[P] && used[P]<D && !(|(dest[P] & busy));
                    wire [IW-1:0] retiring=P*D+head[P];
                    assign m_reply[P]=rst_n && used[P]!=0 && done[retiring];
                    assign m_rtag[8*P +: 8]=tickets[retiring];
                    assign m_rdata[64*P +: 64]=values[retiring];
                    assign m_err[P]=failed[retiring];
                end
                """);
        }
        sb.AppendLine("""
            // A downstream stall freezes arbitration and the selected payload. Busy
            // leaves are ineligible until their outstanding transfer completes.
            integer k, candidate;
            always @* begin
                valid=paused; grant=paused ? held : 0; candidate=0;
                for (k=0;k<M;k=k+1) begin
                    candidate=first+k;
                    if (candidate>=M) candidate=candidate-M;
                    if (!valid && eligible[candidate]) begin valid=1; grant=candidate[MW-1:0]; end
                end
            end
            wire [N-1:0] selected=dest[grant];
            wire denied=!(|selected) || |(selected & draining);
            wire accepted=|(selected & leaf_ready);
            wire expired=(T!=0) && (waiting==T-1);
            wire dispatch=rst_n && valid && (denied || accepted || expired);
            wire [IW-1:0] position=grant*D+tail[grant];
            assign leaf_valid=(rst_n && valid && !denied) ? selected : 0;
            assign leaf_write=wr[grant];
            assign leaf_wdata=data[grant] << (lane[grant]*8);
            assign leaf_wstrb=enables[grant] << lane[grant];
            for (genvar p=0;p<M;p=p+1) assign issue[p]=dispatch && grant==p;
            for (genvar q=0;q<N;q=q+1) assign leaf_addr[q*64 +: 64]=local_addr[grant];
            integer i;
            always @(posedge clk or negedge rst_n) begin
                if (!rst_n) begin
                    first<=0; held<=0; paused<=0; waiting<=0;
                    busy<=0; draining<=0; failed<=0; done<=0;
                    for (i=0;i<M;i=i+1) begin head[i]<=0; tail[i]<=0; used[i]<=0; end
                    for (i=0;i<TOTAL;i=i+1) begin values[i]<=0; tickets[i]<=0; end
                    for (i=0;i<N;i=i+1) begin owner[i]<=0; age[i]<=0; lane_q[i]<=0; size_q[i]<=0; end
                end else begin
                    paused<=valid && !dispatch;
                    if (valid && !dispatch) begin held<=grant; waiting<=waiting+1'b1; end
                    else waiting<=0;
                    if (dispatch) begin
                        tickets[position]<=tag[grant];
                        values[position]<=0;
                        done[position]<=denied || !accepted;
                        failed[position]<=denied || !accepted;
            """);
        if (options.Arbitration == "round_robin")
            sb.AppendLine("            first<=(grant==M-1) ? 0 : grant+1'b1;");
        return sb.AppendLine("""
                    end
                    for (i=0;i<M;i=i+1) begin
                        if (issue[i]) tail[i]<=(tail[i]==D-1) ? 0 : tail[i]+1'b1;
                        if (m_reply[i] && m_take[i]) head[i]<=(head[i]==D-1) ? 0 : head[i]+1'b1;
                        case ({issue[i],m_reply[i] && m_take[i]})
                            2'b10: used[i]<=used[i]+1'b1;
                            2'b01: used[i]<=used[i]-1'b1;
                            default: used[i]<=used[i];
                        endcase
                    end
                    for (i=0;i<N;i=i+1) begin
                        if (draining[i]) begin
                            // Replies are untagged. Do not reuse this leaf until the
                            // orphan response is observed or all endpoints reset.
                            if (leaf_resp_valid[i]) draining[i]<=0;
                        end else if (busy[i]) begin
                            if (leaf_resp_valid[i] || (T!=0 && age[i]==T-1)) begin
                                busy[i]<=0;
                                draining[i]<=!leaf_resp_valid[i];
                                done[owner[i]]<=1;
                                failed[owner[i]]<=!leaf_resp_valid[i] || leaf_resp_err[i];
                                values[owner[i]]<=(!leaf_resp_valid[i] || leaf_resp_err[i]) ? 0 :
                                    narrow(leaf_rdata[i*64 +: 64],lane_q[i],size_q[i]);
                            end else age[i]<=age[i]+1'b1;
                        end else if (leaf_valid[i] && leaf_ready[i]) begin
                            busy[i]<=1; age[i]<=0; owner[i]<=position;
                            lane_q[i]<=lane[grant]; size_q[i]<=size[grant];
                        end
                    end
                end
            end
            endmodule
            """).ToString();
    }
}
