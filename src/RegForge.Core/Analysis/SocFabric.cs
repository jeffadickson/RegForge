using System.Text;
using RegForge.Core.Validation;

namespace RegForge.Core.Analysis;

/// <summary>Single outstanding transfer. The direct register interface returns registered responses.</summary>
internal static class SocFabric
{
    internal static string Generate(string name, IReadOnlyList<SocComposedInstance> leaves)
    {
        int n = leaves.Count;
        var s = new StringBuilder($$"""
            `timescale 1ns/1ps
            // Slots are in ascending address order. Connect each leaf to the low lanes of its slice.
            // Hold the request stable until ready. A response is a pulse with no downstream throttle.
            module rf_{{name}}_fabric(
                input wire clk, rst_n, req_valid, req_write,
                input wire [63:0] req_addr, req_wdata,
                input wire [7:0] req_wstrb,
                output wire req_ready, resp_valid, resp_err,
                output reg [63:0] resp_rdata,
                output wire [{{n-1}}:0] leaf_valid,
                input wire [{{n-1}}:0] leaf_ready, leaf_resp_valid, leaf_resp_err,
                input wire [{{64*n-1}}:0] leaf_rdata,
                output wire [{{64*n-1}}:0] leaf_addr,
                output wire leaf_write,
                output wire [63:0] leaf_wdata,
                output wire [7:0] leaf_wstrb
            );
            wire [{{n-1}}:0] hit;
            reg [{{n-1}}:0] selected;
            reg busy;
            assign leaf_write = req_write;
            assign leaf_wdata = req_wdata;
            assign leaf_wstrb = req_wstrb;
            assign req_ready = rst_n && !busy && (!(|hit) || |(hit & leaf_ready));
            assign leaf_valid = { {{n}} {rst_n && req_valid && !busy} } & hit;
            assign resp_valid = rst_n && busy && (!(|selected) || |(selected & leaf_resp_valid));
            assign resp_err = resp_valid && (!(|selected) || |(selected & leaf_resp_err));
            always @(posedge clk or negedge rst_n) begin
                if (!rst_n) begin busy <= 0; selected <= 0; end
                else if (req_valid && req_ready) begin busy <= 1; selected <= hit; end
                else if (resp_valid) begin busy <= 0; selected <= 0; end
            end
            """).AppendLine();
        for (int i = 0; i < n; i++)
        {
            var leaf = leaves[i];
            ulong start = leaf.Spec.BaseAddress, size = leaf.SizeBytes, stride = leaf.Block.AddrStride;
            // Aligned power-of-two windows need only a masked equality comparison.
            string test = (size & (size - 1)) == 0 && start % size == 0
                ? $"(req_addr & 64'h{~(size - 1):X16}) == 64'h{start:X16}"
                : $"req_addr >= 64'h{start:X16} && req_addr <= 64'h{start + size - 1:X16}";
            s.AppendLine($"// {i}: {leaf.Spec.InstanceName}");
            s.AppendLine($"assign leaf_addr[{64*i} +: 64] = req_addr - 64'h{start:X16};");
            s.AppendLine($"assign hit[{i}] = ({test}) && (req_addr & 64'h{stride - 1:X}) == 0;");
        }
        s.AppendLine("always @* begin\n    resp_rdata = 64'b0;");
        for (int i = 0; i < n; i++)
            s.AppendLine($"    if (selected[{i}]) resp_rdata[{leaves[i].Block.DataWidth-1}:0] = leaf_rdata[{64*i} +: {leaves[i].Block.DataWidth}];");
        return s.AppendLine("end\nendmodule").ToString();
    }

    // Build the stimulus from inclusive byte intervals, independently of RTL mask decoding.
    private static string Bench(string name, IReadOnlyList<SocComposedInstance> leaves)
    {
        int n = leaves.Count;
        var s = new StringBuilder($$"""
            module probe;
            reg clk=0, rst_n=0, req_valid=0, req_write=1;
            reg [63:0] req_addr=0, req_wdata=64'hA5;
            reg [7:0] req_wstrb=1;
            wire req_ready, resp_valid, resp_err, leaf_write;
            wire [63:0] resp_rdata, leaf_wdata;
            wire [7:0] leaf_wstrb;
            wire [{{n-1}}:0] leaf_valid;
            reg [{{n-1}}:0] leaf_ready=0, leaf_resp_valid=0, leaf_resp_err=0;
            reg [{{64*n-1}}:0] leaf_rdata=0;
            wire [{{64*n-1}}:0] leaf_addr;
            rf_{{name}}_fabric dut(.*);
            always #5 clk = !clk;
            task automatic check(input [63:0] a, input integer slot, input [63:0] local_addr);
                reg [{{n-1}}:0] want;
                begin
                    want=0;
                    if (slot>=0) want[slot]=1;
                    @(negedge clk); req_valid=1; req_addr=a; leaf_ready=0; #1;
                    if (leaf_valid!==want || req_ready!==(slot<0)) $fatal(1,"stall or decode");
                    if (slot>=0) begin
                        if (leaf_addr[slot*64 +: 64]!==local_addr || leaf_write!==req_write ||
                            leaf_wdata!==req_wdata || leaf_wstrb!==req_wstrb) $fatal(1,"payload");
                        @(negedge clk); leaf_ready=want; #1;
                        if (req_ready!==1 || leaf_valid!==want) $fatal(1,"ready");
                    end
                    @(negedge clk); req_addr=~a; leaf_ready=~0; #1;
                    if (leaf_valid!==0 || req_ready!==0 || resp_valid!==(slot<0)) $fatal(1,"outstanding");
                    if (slot>=0) begin
                        leaf_resp_valid=~want; #1;
                        if (resp_valid!==0) $fatal(1,"foreign response");
                        @(negedge clk); leaf_resp_valid=want; leaf_rdata[slot*64 +: 64]=64'h5A;
                        leaf_resp_err=req_write ? want : 0; #1;
                        if (resp_rdata!==64'h5A || resp_err!==req_write) $fatal(1,"response");
                    end else if (resp_err!==1) $fatal(1,"unmapped");
                    if (resp_valid!==1) $fatal(1,"missing reply");
                    req_valid=0;
                    @(negedge clk); leaf_resp_valid=0; leaf_resp_err=0; leaf_rdata=0;
                    req_write=~req_write;
                    if (resp_valid!==0) $fatal(1,"duplicate reply");
                end
            endtask
            initial begin
                repeat(2) @(negedge clk); rst_n=1;
            """).AppendLine();
        ulong cursor = 0;
        for (int i = 0; i < n; i++)
        {
            var leaf = leaves[i];
            ulong start = leaf.Spec.BaseAddress, stride = leaf.Block.AddrStride;
            ulong last = (leaf.SizeBytes - 1) / stride * stride;
            if (cursor < start) s.AppendLine($"check(64'h{cursor:X}, -1, 0);");
            s.AppendLine($"check(64'h{start:X}, {i}, 0);");
            s.AppendLine($"check(64'h{start + last:X}, {i}, 64'h{last:X});");
            if (stride > 1) s.AppendLine($"check(64'h{start+1:X}, -1, 0);");
            cursor = checked(start + leaf.SizeBytes);
        }
        return s.AppendLine($"check(64'h{cursor:X}, -1, 0);").AppendLine("$display(\"ROUTES_OK\"); $finish; end\nendmodule").ToString();
    }

    internal static string Verify(string name, IReadOnlyList<SocComposedInstance> leaves, string rtl)
    {
        var dir = Directory.CreateTempSubdirectory("regforge-fabric-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "fabric.sv"), rtl);
            File.WriteAllText(Path.Combine(dir.FullName, "probe.sv"), Bench(name, leaves));
            var simulation = Task.Run(() =>
            {
                HardwareAudit.Run(dir.FullName, "iverilog", ["-g2012", "-Wall", "-s", "probe", "-o", "probe.vvp", "fabric.sv", "probe.sv"]);
                return HardwareAudit.Run(dir.FullName, "vvp", ["probe.vvp"]);
            });
            var synthesis = Task.Run(() => HardwareAudit.Run(dir.FullName, "yosys",
                ["-Q", "-T", "-p", $"read_verilog -sv fabric.sv; hierarchy -check -top rf_{name}_fabric; proc; opt; check -assert; select -assert-none t:$dlatch t:$adlatch"]));
            Task.WhenAll(simulation, synthesis).GetAwaiter().GetResult();
            if (!simulation.Result.Contains("ROUTES_OK")) throw new InvalidDataException("Incomplete fabric simulation.");
            return $"{leaves.Count} direct ports, Icarus boundary and stall checks, Yosys structural checks";
        }
        finally { dir.Delete(true); }
    }
}
