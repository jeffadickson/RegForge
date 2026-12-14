using System.Text;
using RegForge.Core.Validation;

namespace RegForge.Core.Analysis;

/// <summary>Stateless translation ahead of arbitration. The initiator identity is supplied by the integrator.</summary>
internal static class SocViewRtl
{
    internal static string Emit(string key, List<SocViewRoute> routes)
    {
        var rtl = new StringBuilder($$"""
            // Gate downstream valid with hit. Return a local error on a miss.
            module rf_{{key}}_views (
                input wire [31:0] master_id,
                input wire [63:0] logical_addr,
                output reg hit,
                output reg [63:0] physical_addr
            );
            always @* begin
                hit = 1'b0;
                physical_addr = 64'd0;
                case (master_id)
            """).AppendLine();
        foreach (var group in routes.GroupBy(r => r.Id))
        {
            rtl.AppendLine($"    32'd{group.Key}: begin");
            foreach (var route in group)
            {
                // Modular subtraction works for an aperture ending at the top byte.
                // Resolution already rejects intervals that would wrap around.
                string delta = $"(logical_addr - 64'h{route.Address:X16})";
                rtl.AppendLine($"        if ({delta} < 64'h{route.Size:X16}) begin");
                rtl.AppendLine($"            physical_addr = 64'h{route.Physical:X16} + {delta};");
                rtl.AppendLine("            hit = 1'b1;");
                rtl.AppendLine("        end");
            }
            rtl.AppendLine("    end");
        }
        return rtl.AppendLine("    default: ;\n    endcase\nend\nendmodule").ToString();
    }

    // Derive expected beats independently from the declarations and physical
    // window list. Include aliases hidden from a master and unknown identities.
    private static string Bench(string key, SocAddressViews declaration, SocLayout layout)
    {
        var bench = new StringBuilder($$"""
            module view_probe;
              reg [31:0] master_id;
              reg [63:0] logical_addr;
              wire hit;
              wire [63:0] physical_addr;
              rf_{{key}}_views dut(.*);
              task check(input [31:0] id, input [63:0] addr, input valid, input [63:0] expected);
                begin
                  master_id = id; logical_addr = addr; #1;
                  if (hit !== valid || physical_addr !== expected)
                    $fatal(1, "view mismatch id=%h logical=%h hit=%b physical=%h", id, addr, hit, physical_addr);
                end
              endtask
              initial begin
            """).AppendLine();
        var windows = layout.Windows.ToDictionary(w => w.Path);
        var probes = new SortedSet<ulong> { 0, ulong.MaxValue };
        foreach (var alias in declaration.Spaces.SelectMany(s => s.Aliases))
        {
            ulong size = alias.Size ?? windows[alias.Target].Size - alias.Offset;
            ulong end = alias.Address + (size - 1);
            probes.Add(alias.Address);
            probes.Add(alias.Address + size / 2);
            probes.Add(end);
            if (alias.Address > 0) probes.Add(alias.Address - 1);
            if (end < ulong.MaxValue) probes.Add(end + 1);
        }
        foreach (var master in declaration.Masters)
        {
            var space = declaration.Spaces.Single(s => s.Name.Equals(master.Space, StringComparison.OrdinalIgnoreCase));
            var visible = space.Aliases.Where(a => master.Allow.Contains(a.Name, StringComparer.OrdinalIgnoreCase)).ToArray();
            foreach (ulong address in probes)
            {
                ulong? expected = null;
                foreach (var alias in visible)
                {
                    var target = windows[alias.Target];
                    ulong size = alias.Size ?? target.Size - alias.Offset;
                    if (alias.Address <= address && address <= alias.Address + (size - 1))
                        expected = target.Base + alias.Offset + (address - alias.Address);
                }
                bench.AppendLine($"check(32'd{master.Id},64'h{address:X},1'b{(expected.HasValue ? 1 : 0)},64'h{expected ?? 0:X});");
            }
        }
        uint unused = 0;
        var ids = declaration.Masters.Select(m => m.Id).ToHashSet();
        while (ids.Contains(unused)) unused++;
        foreach (ulong address in probes)
            bench.AppendLine($"check(32'd{unused},64'h{address:X},1'b0,64'd0);");
        return bench.AppendLine("$display(\"VIEWS_OK\"); $finish;\nend\nendmodule").ToString();
    }

    internal static string Verify(string key, SocAddressViews views, SocLayout layout, string rtl)
    {
        var dir = Directory.CreateTempSubdirectory("regforge-views-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "views.sv"), rtl);
            File.WriteAllText(Path.Combine(dir.FullName, "view_probe.sv"), Bench(key, views, layout));
            var simulation = Task.Run(() =>
            {
                HardwareAudit.Run(dir.FullName, "iverilog", ["-g2012", "-Wall", "-s", "view_probe", "-o", "probe.vvp", "views.sv", "view_probe.sv"]);
                return HardwareAudit.Run(dir.FullName, "vvp", ["probe.vvp"]);
            });
            var synthesis = Task.Run(() => HardwareAudit.Run(dir.FullName, "yosys",
                ["-Q", "-T", "-p", $"read_verilog -sv views.sv; hierarchy -check -top rf_{key}_views; proc; opt; check -assert; select -assert-none t:$dlatch t:$adlatch"]));
            Task.WhenAll(simulation, synthesis).GetAwaiter().GetResult();
            if (!simulation.Result.Contains("VIEWS_OK")) throw new InvalidDataException("Incomplete view translation simulation.");
            return $"{views.Spaces.Count} address spaces, {views.Masters.Count} masters, translation boundaries and visibility checked";
        }
        finally { dir.Delete(true); }
    }
}
