using System.Text;

namespace RegForge.Core.Analysis;

/// <summary>Byte-addressed protocol front ends. One native command may be outstanding per bridge.</summary>
internal static class NetworkBridges
{
    // Each protocol uses identical native pins. Generate the subsystem top and the
    // corresponding standalone bridge from one pin list to keep them in sync.
    internal static readonly string[] Protocols = ["axi_lite", "apb4", "wishbone", "ahb_lite", "avalon_mm"];

    internal static string[] Pins(string protocol) => protocol switch
    {
        "axi_lite" => [
            "input wire [63:0] awaddr", "input wire awvalid", "output wire awready",
            "input wire [31:0] wdata", "input wire [3:0] wstrb", "input wire wvalid", "output wire wready",
            "output wire bvalid", "output wire [1:0] bresp", "input wire bready",
            "input wire [63:0] araddr", "input wire arvalid", "output wire arready",
            "output wire [31:0] rdata", "output wire [1:0] rresp", "output wire rvalid", "input wire rready"],
        "apb4" => [
            "input wire psel", "input wire penable", "input wire pwrite", "input wire [63:0] paddr",
            "input wire [31:0] pwdata", "input wire [3:0] pstrb", "output wire [31:0] prdata",
            "output wire pready", "output wire pslverr"],
        "wishbone" => [
            "input wire cyc", "input wire stb", "input wire we", "input wire [63:0] adr",
            "input wire [31:0] dat_i", "input wire [3:0] sel", "output wire [31:0] dat_o",
            "output wire ack", "output wire err"],
        "ahb_lite" => [
            "input wire hsel", "input wire [1:0] htrans", "input wire hready", "input wire hwrite",
            "input wire [2:0] hsize", "input wire [63:0] haddr", "input wire [31:0] hwdata",
            "output wire [31:0] hrdata", "output wire hreadyout", "output wire hresp"],
        "avalon_mm" => [
            "input wire read", "input wire write", "input wire [63:0] address", "input wire [31:0] writedata",
            "input wire [3:0] byteenable", "output wire waitrequest", "output wire readdatavalid",
            "output wire writeresponsevalid", "output wire [31:0] readdata", "output wire [1:0] response"],
        _ => throw new ArgumentOutOfRangeException(nameof(protocol))
    };

    internal static void Attach(string key, int count, string protocol, List<string> ports, StringBuilder body)
    {
        foreach (string declaration in NetworkRtl.Pins(count).Skip(1))
            body.AppendLine("    " + declaration[declaration.IndexOf("wire", StringComparison.Ordinal)..] + ";");
        for (int i = 0; i < count; i++)
        {
            var conns = new List<string> { ".clk(clk)", ".rst_n(rst_n)" };
            foreach (string pin in Pins(protocol))
            {
                int pos = pin.LastIndexOf(' ') + 1;
                string id = pin[pos..];
                ports.Add($"{pin[..pos]}bus{i}_{id}");
                conns.Add($".{id}(bus{i}_{id})");
            }
            foreach (string id in new[] { "valid", "write", "take", "ready", "reply", "err", "addr",
                         "wdata", "strb", "size", "tag", "rdata", "rtag" })
            {
                int width = id switch
                {
                    "addr" or "wdata" or "rdata" => 64,
                    "tag" or "rtag" or "strb" => 8,
                    "size" => 2, _ => 1
                };
                conns.Add($".m_{id}(m_{id}[{i*width} +: {width}])");
            }
            body.AppendLine($"    rf_{key}_{protocol}_bridge bridge_{i}({string.Join(", ", conns)});");
        }
    }

    internal static string Generate(string key)
    {
        var s = new StringBuilder("`timescale 1ns/1ps\n");
        foreach (string p in Protocols)
        {
            s.AppendLine($$"""
                module rf_{{key}}_{{p}}_bridge(
                    input wire clk, rst_n,
                    {{string.Join(",\n    ", Pins(p))}},
                    output wire m_valid, m_write, m_take,
                    output wire [63:0] m_addr, m_wdata,
                    output wire [7:0] m_strb, m_tag,
                    output wire [1:0] m_size,
                    input wire m_ready, m_reply, m_err,
                    input wire [63:0] m_rdata,
                    input wire [7:0] m_rtag
                );
                localparam [1:0] IDLE=0, ISSUE=1, WAITING=2, ERROR_END=3;
                reg [1:0] state;
                reg [63:0] addr;
                reg writing;
                assign m_valid=rst_n && state==ISSUE;
                assign m_tag=0;
                assign m_addr=addr;
                assign m_write=writing;
                """);
            if (p != "ahb_lite") s.AppendLine("assign m_size=2;");
            s.AppendLine(p switch
            {
                "axi_lite" => Axi,
                "apb4" => Apb,
                "wishbone" => Wishbone,
                "ahb_lite" => Ahb,
                _ => Avalon
            });
            s.AppendLine("endmodule");
        }
        return s.ToString();
    }

    private const string Axi = """
        reg have_aw, have_w, have_ar;
        reg [63:0] wa, ra;
        reg [31:0] wd;
        reg [3:0] ws;
        // A response stall owns its channel. The other address may arrive while
        // waiting for a partial write, including W before AW.
        assign awready=rst_n && !have_aw;
        assign wready=rst_n && !have_w;
        assign arready=rst_n && !have_ar;
        assign m_wdata={32'b0,wd};
        assign m_strb={4'b0,ws};
        assign bvalid=state==WAITING && writing && m_reply;
        assign rvalid=state==WAITING && !writing && m_reply;
        assign bresp=m_err ? 2'b10 : 2'b00;
        assign rresp=bresp;
        assign rdata=m_rdata[31:0];
        assign m_take=state==WAITING && (writing ? bready : rready);
        always @(posedge clk or negedge rst_n) begin
            if (!rst_n) begin
                have_aw<=0; have_w<=0; have_ar<=0; state<=IDLE;
                wa<=0; ra<=0; wd<=0; ws<=0; addr<=0; writing<=0;
            end else begin
                if (awready && awvalid) begin wa<=awaddr; have_aw<=1; end
                if (wready && wvalid) begin wd<=wdata; ws<=wstrb; have_w<=1; end
                if (arready && arvalid) begin ra<=araddr; have_ar<=1; end
                case (state)
                    IDLE: if (have_aw && have_w) begin addr<=wa; writing<=1; state<=ISSUE; end
                          else if (have_ar) begin addr<=ra; writing<=0; state<=ISSUE; end
                    ISSUE: if (m_ready) state<=WAITING;
                    default: if (m_reply && m_take) begin
                        if (writing) begin have_aw<=0; have_w<=0; end
                        else have_ar<=0;
                        state<=IDLE;
                    end
                endcase
            end
        end
        """;

    private const string Apb = """
        reg [31:0] wd;
        reg [3:0] ws;
        assign m_wdata={32'b0,wd};
        assign m_strb={4'b0,ws};
        assign m_take=state==WAITING && psel && penable;
        assign pready=m_take && m_reply;
        assign pslverr=pready && m_err;
        assign prdata=m_rdata[31:0];
        always @(posedge clk or negedge rst_n) begin
            if (!rst_n) begin state<=IDLE; writing<=0; addr<=0; wd<=0; ws<=0; end
            else case (state)
                IDLE: if (psel && !penable) begin
                    addr<=paddr; writing<=pwrite; wd<=pwdata; ws<=pstrb; state<=ISSUE;
                end
                ISSUE: if (m_ready) state<=WAITING;
                default: if (pready) state<=IDLE;
            endcase
        end
        """;

    private const string Wishbone = """
        reg [31:0] wd;
        reg [3:0] ws;
        reg aborted;
        assign m_wdata={32'b0,wd};
        assign m_strb={4'b0,ws};
        assign m_take=state==WAITING;
        wire terminal=m_take && m_reply && !aborted && cyc && stb;
        assign ack=terminal && !m_err;
        assign err=terminal && m_err;
        assign dat_o=m_rdata[31:0];
        // A dropped CYC cannot retract an accepted write. Drain the orphan
        // without acknowledging it in a later cycle.
        always @(posedge clk or negedge rst_n) begin
            if (!rst_n) begin state<=IDLE; writing<=0; addr<=0; wd<=0; ws<=0; aborted<=0; end
            else begin
                if (!cyc) aborted<=1;
                case (state)
                    IDLE: if (cyc && stb) begin
                        addr<=adr; wd<=dat_i; ws<=sel; writing<=we; aborted<=0; state<=ISSUE;
                    end
                    ISSUE: if (m_ready) state<=WAITING;
                    default: if (m_reply) state<=IDLE;
                endcase
            end
        end
        """;

    private const string Ahb = """
        reg [2:0] bytes_log;
        reg bad_size;
        wire [4:0] bit_shift={addr[1:0],3'b000};
        assign m_size=bytes_log[1:0];
        assign m_strb=(bytes_log==0) ? 1 : (bytes_log==1) ? 3 : 15;
        assign m_wdata={32'b0,hwdata >> bit_shift};
        assign hrdata=hresp ? 0 : (m_rdata[31:0] << bit_shift);
        assign m_take=state==WAITING && !bad_size;
        wire response_phase=state==WAITING && (bad_size || m_reply);
        // An error is signalled with HREADYOUT low, then high on the last cycle.
        assign hresp=state==ERROR_END || (response_phase && (bad_size || m_err));
        assign hreadyout=state==IDLE || state==ERROR_END || (response_phase && !hresp);
        always @(posedge clk or negedge rst_n) begin
            if (!rst_n) begin state<=IDLE; writing<=0; addr<=0; bytes_log<=0; bad_size<=0; end
            else if (hreadyout && hready) begin
                // The current data phase and the next address share this edge.
                if (hsel && htrans[1]) begin
                    addr<=haddr; writing<=hwrite; bytes_log<=hsize;
                    bad_size<=hsize>2;
                    state<=(hsize>2) ? WAITING : ISSUE;
                end else state<=IDLE;
            end else if (state==ISSUE && m_ready) state<=WAITING;
            else if (response_phase && hresp) state<=ERROR_END;
        end
        """;

    private const string Avalon = """
        reg [31:0] wd;
        reg [3:0] ws;
        assign m_wdata={32'b0,wd};
        assign m_strb={4'b0,ws};
        assign waitrequest=!rst_n || state!=IDLE || (read && write);
        assign m_take=state==WAITING;
        assign readdatavalid=m_take && m_reply && !writing;
        assign writeresponsevalid=m_take && m_reply && writing;
        assign readdata=m_rdata[31:0];
        assign response=m_err ? 2'b10 : 2'b00;
        always @(posedge clk or negedge rst_n) begin
            if (!rst_n) begin state<=IDLE; writing<=0; addr<=0; wd<=0; ws<=0; end
            else case (state)
                IDLE: if (!waitrequest && (read || write)) begin
                    addr<=address; writing<=write; wd<=writedata; ws<=byteenable; state<=ISSUE;
                end
                ISSUE: if (m_ready) state<=WAITING;
                default: if (m_reply) state<=IDLE;
            endcase
        end
        """;
}
