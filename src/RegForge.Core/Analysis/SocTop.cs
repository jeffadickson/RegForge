using System.Text;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Wire the common synchronous direct bus to the leaf instances in address order.</summary>
internal static class SocTop
{
    internal static string Generate(string name, IReadOnlyList<SocComposedInstance> leaves, string[] modules,
        int masters = 0, string? protocol = null)
    {
        int count = leaves.Count;
        var ports = new List<string>
        {
            "input wire clk, rst_n, req_valid, req_write",
            "input wire [63:0] req_addr, req_wdata",
            "input wire [7:0] req_wstrb",
            "output wire req_ready, resp_valid, resp_err",
            "output wire [63:0] resp_rdata",
            $"output wire [{count - 1}:0] leaf_irq_o, leaf_irq_fault_o",
            $"input wire [{count}*IRQ_TARGETS-1:0] irq_routes_i, irq_fault_routes_i",
            "output wire [IRQ_TARGETS-1:0] irq_o, irq_fault_o"
        };
        var names = new HashSet<string>(StringComparer.Ordinal);
        var domains = new Dictionary<string, (double Frequency, string Reset, ResetStyle Style)>(StringComparer.Ordinal);
        var resets = new Dictionary<string, ResetStyle>(StringComparer.Ordinal);
        var body = new StringBuilder($$"""
                wire [{{count - 1}}:0] leaf_valid, leaf_ready, leaf_resp_valid, leaf_resp_err;
                wire [{{64 * count - 1}}:0] leaf_addr, leaf_rdata;
                wire leaf_write;
                wire [63:0] leaf_wdata;
                wire [7:0] leaf_wstrb;

            """);
        if (masters == 0)
        {
            body.AppendLine().AppendLine($$"""
                rf_{{name}}_fabric fabric(
                    .clk(clk), .rst_n(rst_n), .req_valid(req_valid), .req_ready(req_ready),
                    .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
                    .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
            """);
        }
        else
        {
            ports.RemoveRange(0, 5);
            if (protocol == null) ports.InsertRange(0, NetworkRtl.Pins(masters));
            else
            {
                ports.Insert(0, "input wire clk, rst_n");
                NetworkBridges.Attach(name, masters, protocol, ports, body);
            }
            body.AppendLine($$"""
                rf_{{name}}_network fabric(
                    .clk(clk), .rst_n(rst_n), .m_valid(m_valid), .m_ready(m_ready), .m_write(m_write),
                    .m_addr(m_addr), .m_wdata(m_wdata), .m_strb(m_strb), .m_size(m_size), .m_tag(m_tag),
                    .m_take(m_take), .m_reply(m_reply), .m_rtag(m_rtag), .m_rdata(m_rdata), .m_err(m_err),
            """);
        }
        body.AppendLine($$"""
                    .leaf_valid(leaf_valid), .leaf_ready(leaf_ready), .leaf_resp_valid(leaf_resp_valid),
                    .leaf_resp_err(leaf_resp_err), .leaf_addr(leaf_addr), .leaf_rdata(leaf_rdata),
                    .leaf_write(leaf_write), .leaf_wdata(leaf_wdata), .leaf_wstrb(leaf_wstrb));
                // Each target owns one mask per line type. Bit i corresponds to slot i.
                for (genvar target=0; target<IRQ_TARGETS; target=target+1) begin : route
                    assign irq_o[target] = |(leaf_irq_o & irq_routes_i[target*{{count}} +: {{count}}]);
                    assign irq_fault_o[target] = |(leaf_irq_fault_o & irq_fault_routes_i[target*{{count}} +: {{count}}]);
                end
            """).AppendLine();
        for (int i = 0; i < count; i++)
        {
            var leaf = leaves[i];
            var b = leaf.Block;
            int start = i * 64;
            string instance = leaf.Spec.InstanceName;
            string reset = HardeningPrimitives.ResetPortName(b.Reset);
            var pins = new List<string>();
            if (!SocBusCrossing.Add(name, leaf, i, ports, body, pins))
            {
                pins.AddRange([
                    ".clk(clk)", reset == "rst_n" ? ".rst_n(rst_n)" : ".rst(~rst_n)",
                    $".req_valid(leaf_valid[{i}])", $".req_ready(leaf_ready[{i}])",
                    ".req_write(leaf_write)", $".req_addr(leaf_addr[{start} +: {b.AddrWidth}])",
                    $".req_wdata(leaf_wdata[{b.DataWidth - 1}:0])", $".req_wstrb(leaf_wstrb[{b.ByteWidth - 1}:0])",
                    $".resp_valid(leaf_resp_valid[{i}])", $".resp_err(leaf_resp_err[{i}])",
                    $".resp_rdata(leaf_rdata[{start} +: {b.DataWidth}])",
                    $".irq_o(leaf_irq_o[{i}])", $".irq_fault_o(leaf_irq_fault_o[{i}])"
                ]);
            }
            void Pin(string declaration, string id)
            {
                string port = $"p_{instance}__{id}";
                if (!names.Add(port)) throw new InvalidDataException($"Duplicate top-level port {port}.");
                ports.Add($"{declaration} {port}");
                pins.Add($".{id}({port})");
            }
            Pin("output wire", "ecc_scrub_pulse_o");
            Pin("output wire [63:0]", "health_summary_o");
            foreach (var domain in b.ClockDomains)
            {
                // Identical named clocks represent the same physical input. Sharing also
                // requires agreement about the reset signal, reset style and exact MHz.
                var contract = (domain.FreqMhz, domain.ResetName, b.Reset);
                if (!double.IsFinite(domain.FreqMhz) || domain.FreqMhz <= 0 ||
                    domains.TryGetValue(domain.Name, out var existing) && existing != contract ||
                    resets.TryGetValue(domain.ResetName, out var style) && style != b.Reset ||
                    resets.ContainsKey(domain.Name) || domains.ContainsKey(domain.ResetName) ||
                    domain.Name == domain.ResetName)
                    throw new InvalidDataException($"Conflicting clock or reset at {instance}.{domain.Name}.");
                if (domains.TryAdd(domain.Name, contract))
                    ports.Add($"input wire domain_{domain.Name}");
                if (resets.TryAdd(domain.ResetName, b.Reset))
                    ports.Add($"input wire domain_{domain.ResetName}");
                pins.Add($".{domain.Name}(domain_{domain.Name})");
                pins.Add($".{domain.ResetName}(domain_{domain.ResetName})");
            }

            // Use precisely the native adapter's hardware pin list, including strobes,
            // memories, FIFOs, external registers and group mailboxes. Cross-check its
            // named connection before changing only the outer wire identifier.
            var declarations = new List<string>();
            var connections = new List<string>();
            VerilogGenerator.AddHwPassthroughPorts(b, declarations, connections);
            if (declarations.Count != connections.Count)
                throw new InvalidDataException($"Inconsistent hardware pin list for {instance}.");
            for (int p = 0; p < declarations.Count; p++)
            {
                string line = declarations[p];
                int split = line.LastIndexOf(' ');
                string id = line[(split + 1)..];
                if (split <= 0 || connections[p] != $".{id}({id})")
                    throw new InvalidDataException($"Invalid hardware port {instance}.{id}.");
                Pin(line[..split].TrimEnd(), id);
            }
            if (b.DataWidth < 64)
                body.AppendLine($"    assign leaf_rdata[{start + b.DataWidth} +: {64 - b.DataWidth}] = {64 - b.DataWidth}'b0;");
            body.AppendLine($"    {modules[i]} u_{instance} (")
                .AppendLine("        " + string.Join(",\n        ", pins))
                .AppendLine("    );");
        }

        // Preserve hierarchy as raw subsystem summaries even when all destinations are masked.
        var groups = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            string path = leaves[i].Spec.InstanceName;
            for (int end = path.IndexOf("__", StringComparison.Ordinal); end >= 0;
                end = path.IndexOf("__", end + 2, StringComparison.Ordinal))
            {
                string prefix = path[..end];
                if (!groups.TryGetValue(prefix, out var members))
                    groups.Add(prefix, members = []);
                members.Add(i);
            }
        }
        foreach (var (prefix, members) in groups)
        {
            foreach (string type in new[] { "irq", "irq_fault" })
            {
                string output = $"group_{prefix}_{type}_o";
                ports.Add($"output wire {output}");
                string terms = string.Join(" | ", members.Select(slot => $"leaf_{type}_o[{slot}]"));
                body.AppendLine($"    assign {output} = {terms};");
            }
        }
        string suffix = masters == 0 ? "" : "_" + (protocol ?? "network");
        return new StringBuilder().AppendLine("`timescale 1ns/1ps")
            .AppendLine("// Slot numbers follow the rtl.json index. Compatible named clock domains share inputs.")
            .AppendLine($"module rf_{name}{suffix}_top #(parameter integer IRQ_TARGETS = 1) (")
            .AppendLine("    " + string.Join(",\n    ", ports)).AppendLine(");")
            .Append(body).AppendLine("endmodule")
            .Append(masters == 0 ? SocBusCrossing.Primitives(name, leaves) : "").ToString();
    }
}
