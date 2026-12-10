using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates a non-invasive VeloFormal (.vfc v1.0) formal verification contract for the register block
/// so teams can run unbounded PDR safety proofs, non-vacuity checks, and 4-gate trust audits.
/// </summary>
public static class FormalContractGenerator
{
    public static string Generate(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string rstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        sb.AppendLine($"// RegForge Auto-Generated VeloFormal Contract (.vfc v1.0) for {pfx}_regblock");
        sb.AppendLine($"// Run: veloformal contract {pfx}_regblock.sv --top {pfx}_regblock --spec {pfx}.vfc --vacuity");
        sb.AppendLine($"contract RegForgeSafety for {pfx}_regblock {{");
        sb.AppendLine("    clock posedge clk;");
        sb.AppendLine($"    reset when {rstExpr};");
        sb.AppendLine();
        sb.AppendLine("    // Direct register bus is always ready (single-cycle non-blocking acceptance)");
        sb.AppendLine("    invariant direct_always_ready: req_ready == 1'b1;");
        sb.AppendLine();
        sb.AppendLine("    // Every accepted bus transaction returns resp_valid on the very next cycle");
        sb.AppendLine("    operation bus_request when req_valid {");
        sb.AppendLine("        ensure responds_next_cycle after 1 cycles:");
        sb.AppendLine("            resp_valid == 1'b1;");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    // No spurious responses when bus is idle");
        sb.AppendLine("    operation bus_idle when !req_valid {");
        sb.AppendLine("        ensure no_spurious_resp after 1 cycles:");
        sb.AppendLine("            resp_valid == 1'b0;");
        sb.AppendLine("    }");
        sb.AppendLine();

        if (block.AutoHealth)
        {
            var magic = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            var hash = block.Registers.First(r => r.Name == "RF_SCHEMA_HASH");
            sb.AppendLine("    // Magic ID and Schema Hash are immutable read-only constants");
            sb.AppendLine($"    operation read_magic when (req_valid && !req_write && req_addr == {block.AddrWidth}'h{magic.Offset:X}) {{");
            sb.AppendLine("        ensure magic_ok after 1 cycles:");
            sb.AppendLine("            resp_valid && !resp_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine($"    operation write_magic_rejected when (req_valid && req_write && req_addr == {block.AddrWidth}'h{magic.Offset:X}) {{");
            sb.AppendLine("        ensure magic_ro_err after 1 cycles:");
            sb.AppendLine("            resp_valid && resp_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine($"    operation read_schema_hash when (req_valid && !req_write && req_addr == {block.AddrWidth}'h{hash.Offset:X}) {{");
            sb.AppendLine("        ensure schema_hash_ok after 1 cycles:");
            sb.AppendLine("            resp_valid && !resp_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        sb.AppendLine("    // Reachability covers (non-vacuity witness)");
        sb.AppendLine("    cover can_read:  req_valid && !req_write;");
        sb.AppendLine("    cover can_write: req_valid && req_write;");
        sb.AppendLine("}");
        return sb.ToString();
    }
}
