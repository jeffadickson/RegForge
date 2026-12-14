using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Bridge a direct register port into its explicitly selected clock domain.</summary>
internal static class SocBusCrossing
{
    // One primitive library per system. Prefix it independently of leaf specializations
    // so an IP block and its parent do not have to agree on reset polarity or vendor.
    internal static string Primitives(string name, IReadOnlyList<SocComposedInstance> leaves) =>
        leaves.Any(x => x.Spec.BusDomain != null)
            ? CdcPrimitives.Generate(new RegisterBlock { Name = $"rfc_{name}", Reset = ResetStyle.AsyncLow })
            : "";

    internal static bool Add(string name, SocComposedInstance leaf, int i, List<string> ports,
        StringBuilder body, List<string> pins)
    {
        if (leaf.Spec.BusDomain is not { } domain) return false;
        if (!Regex.IsMatch(domain, @"\A[A-Za-z][A-Za-z0-9_]*\z"))
            throw new InvalidDataException($"Invalid bus clock name on {leaf.Spec.InstanceName}.");

        string prefix = $"rfc_{name}", clock = $"bus_{domain}_clk", reset = $"bus_{domain}_rst_n";
        string port = $"input wire {clock}";
        // All crossings share reset assertion with the fabric. The bus clock is
        // already running when rst_n is released. Each leaf clock releases locally.
        if (!ports.Contains(port))
        {
            ports.Add(port);
            body.AppendLine($"    wire {reset};")
                .AppendLine($"    {prefix}_rst_sync reset_bus_{domain} (.clk({clock}), .arst_n(rst_n), .srst_n({reset}));");
        }

        var b = leaf.Block;
        int a = b.AddrWidth, d = b.DataWidth, w = b.ByteWidth, start = 64 * i;
        int stages = b.CdcBridgeStages;
        if (stages is < 2 or > 4)
            throw new InvalidDataException($"Invalid CDC stage count for {leaf.Spec.InstanceName}.");
        string s = $"cross_{i}";
        // Crossing one coherent request and one coherent response keeps the byte
        // strobes, error status and payload associated during arbitrary clock skew.
        // The common fabric has no response backpressure. Leave timeouts disabled
        // so a late write cannot take effect after a reported timeout.
        body.AppendLine($$"""
                wire {{s}}_valid, {{s}}_ready, {{s}}_write, {{s}}_reply, {{s}}_err;
                wire [{{a-1}}:0] {{s}}_addr;
                wire [{{d-1}}:0] {{s}}_wdata, {{s}}_rdata;
                wire [{{w-1}}:0] {{s}}_strb;
                {{prefix}}_req_resp_cdc #(.REQ_W({{1+a+d+w}}), .RESP_W({{1+d}}), .STAGES({{stages}}), .TIMEOUT_W(0)) {{s}}_bridge(
                    .src_clk(clk), .src_rst_n(rst_n),
                    .src_req_valid(leaf_valid[{{i}}]), .src_req_ready(leaf_ready[{{i}}]),
                    .src_req_data({leaf_write, leaf_addr[{{start}} +: {{a}}], leaf_wdata[{{d-1}}:0], leaf_wstrb[{{w-1}}:0]}),
                    .src_resp_valid(leaf_resp_valid[{{i}}]), .src_resp_ready(1'b1), .src_timeout(),
                    .src_resp_data({leaf_resp_err[{{i}}], leaf_rdata[{{start}} +: {{d}}]}),
                    .dst_clk({{clock}}), .dst_rst_n({{reset}}),
                    .dst_req_valid({{s}}_valid), .dst_req_ready({{s}}_ready),
                    .dst_req_data({ {{s}}_write, {{s}}_addr, {{s}}_wdata, {{s}}_strb }),
                    .dst_resp_valid({{s}}_reply), .dst_resp_ready(),
                    .dst_resp_data({ {{s}}_err, {{s}}_rdata }));
                // Register interrupt levels locally before synchronizing them back.
                wire {{s}}_irq, {{s}}_fault;
                reg [1:0] {{s}}_status;
                always @(posedge {{clock}} or negedge {{reset}})
                    if (!{{reset}}) {{s}}_status <= 2'b0;
                    else {{s}}_status <= { {{s}}_irq, {{s}}_fault };
                {{prefix}}_sync_ff #(.WIDTH(2), .STAGES({{stages}})) {{s}}_irq_sync(
                    .dst_clk(clk), .dst_rst_n(rst_n), .d_in({{s}}_status),
                    .q_out({leaf_irq_o[{{i}}], leaf_irq_fault_o[{{i}}]}));
            """);

        string rst = HardeningPrimitives.ResetPortName(b.Reset);
        pins.AddRange([
            $".clk({clock})", rst == "rst_n" ? $".rst_n({reset})" : $".rst(~{reset})",
            $".req_valid({s}_valid)", $".req_ready({s}_ready)", $".req_write({s}_write)",
            $".req_addr({s}_addr)", $".req_wdata({s}_wdata)", $".req_wstrb({s}_strb)",
            $".resp_valid({s}_reply)", $".resp_err({s}_err)", $".resp_rdata({s}_rdata)",
            $".irq_o({s}_irq)", $".irq_fault_o({s}_fault)"
        ]);
        return true;
    }
}
