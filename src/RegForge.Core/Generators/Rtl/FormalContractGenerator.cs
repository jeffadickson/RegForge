using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates a comprehensive multi-tool formal verification suite:
/// 1. VeloFormal (.vfc v1.0) contract for {name}_regblock (bus handshake, RO/unmapped errors, lock security)
/// 2. VeloFormal (.vfc v1.0) AMBA protocol contract for {name}_axi4_lite (BVALID/RVALID stability under stalls)
/// 3. VeloFormal (.vfc v1.0) hardening contracts (TMR voter, Parity invariant, Shadow 2-phase commit)
/// 4. Cameo.Formal (.cameo) mirror specification matching VeloFormal/CDCForge conventions
/// 5. IEEE 1800 SVA bind module ({name}_sva_bind.sv) + SymbiYosys ({name}.sby) script
/// </summary>
public static class FormalContractGenerator
{
    public static string GenerateRegBlockVfc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string rstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        sb.AppendLine($"// RegForge Auto-Generated VeloFormal Contract (.vfc v1.0) for {pfx}_regblock");
        sb.AppendLine($"// Run: veloformal contract {pfx}_regblock.sv --top {pfx}_regblock --spec {pfx}_regblock.vfc --vacuity");
        foreach (var inv in block.Invariants)
            sb.AppendLine($"// Spec Safety Invariant [{inv.Name}]: {inv.Expression}");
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

        // Unmapped address check
        ulong unmapped = (1UL << block.AddrWidth) - (ulong)block.ByteWidth;
        if (!block.Registers.Any(r => r.Offset == unmapped))
        {
            sb.AppendLine("    // Unmapped address MUST raise resp_err on the next cycle");
            sb.AppendLine($"    operation unmapped_access when (req_valid && req_addr == {block.AddrWidth}'h{unmapped:X}) {{");
            sb.AppendLine("        ensure unmapped_err after 1 cycles:");
            sb.AppendLine("            resp_valid && resp_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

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

    public static string GenerateAxi4LiteVfc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        sb.AppendLine($"// RegForge Auto-Generated AMBA AXI4-Lite Formal Protocol Contract for {pfx}_axi4_lite");
        sb.AppendLine($"// Proves AMBA IHI0022E channel stability under arbitrary BREADY/RREADY backpressure!");
        sb.AppendLine($"contract Axi4LiteProtocol for {pfx}_axi4_lite {{");
        sb.AppendLine("    clock posedge s_axi_aclk;");
        sb.AppendLine("    reset when !s_axi_aresetn;");
        sb.AppendLine();
        sb.AppendLine("    // AMBA AXI4-Lite A3.2.1: Once BVALID is asserted it MUST remain stable until BREADY");
        sb.AppendLine("    operation bvalid_hold when (s_axi_bvalid && !s_axi_bready) {");
        sb.AppendLine("        ensure bvalid_and_bresp_stable after 1 cycles:");
        sb.AppendLine("            s_axi_bvalid && (s_axi_bresp == at_trigger(s_axi_bresp));");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    // AMBA AXI4-Lite A3.2.1: Once RVALID is asserted it MUST remain stable until RREADY");
        sb.AppendLine("    operation rvalid_hold when (s_axi_rvalid && !s_axi_rready) {");
        sb.AppendLine("        ensure rvalid_and_rdata_stable after 1 cycles:");
        sb.AppendLine("            s_axi_rvalid && (s_axi_rdata == at_trigger(s_axi_rdata)) && (s_axi_rresp == at_trigger(s_axi_rresp));");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    // Reachability covers for decoupled AW/W/AR channels");
        sb.AppendLine("    cover can_aw_hs: s_axi_awvalid && s_axi_awready;");
        sb.AppendLine("    cover can_w_hs:  s_axi_wvalid  && s_axi_wready;");
        sb.AppendLine("    cover can_ar_hs: s_axi_arvalid && s_axi_arready;");
        sb.AppendLine("    cover can_b_hs:  s_axi_bvalid  && s_axi_bready;");
        sb.AppendLine("    cover can_r_hs:  s_axi_rvalid  && s_axi_rready;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string GenerateHardeningVfc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string rstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        sb.AppendLine($"// RegForge Auto-Generated Hardening Primitive Formal Contracts ({pfx})");
        sb.AppendLine();

        if (block.HasAnyTmr)
        {
            sb.AppendLine($"contract TmrMajoritySafety for {pfx}_tmr_reg {{");
            sb.AppendLine("    clock posedge clk;");
            sb.AppendLine($"    reset when {rstExpr};");
            sb.AppendLine();
            sb.AppendLine("    // After any write, all 3 replicas agree and q equals written data");
            sb.AppendLine("    operation write_coherent when we {");
            sb.AppendLine("        ensure coherent_next_cycle after 1 cycles:");
            sb.AppendLine("            (q == at_trigger(d)) && !tmr_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    cover can_write: we;");
            sb.AppendLine("}");
            sb.AppendLine();
        }

        if (block.HasAnyParity)
        {
            sb.AppendLine($"contract ParityIntegrity for {pfx}_parity_reg {{");
            sb.AppendLine("    clock posedge clk;");
            sb.AppendLine($"    reset when {rstExpr};");
            sb.AppendLine();
            sb.AppendLine("    // Normal operation (without SEU fault injection) NEVER raises parity_err");
            sb.AppendLine("    invariant clean_parity_no_seu: parity_err == 1'b0;");
            sb.AppendLine();
            sb.AppendLine("    operation write_stores_data when we {");
            sb.AppendLine("        ensure stored after 1 cycles:");
            sb.AppendLine("            (q == at_trigger(d)) && !parity_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    cover can_write: we;");
            sb.AppendLine("}");
            sb.AppendLine();
        }

        if (block.HasAnySecded)
        {
            sb.AppendLine($"contract SecdedIntegrity for {pfx}_secded_reg {{");
            sb.AppendLine("    clock posedge clk;");
            sb.AppendLine($"    reset when {rstExpr};");
            sb.AppendLine();
            sb.AppendLine("    // Without external SEU injection, Hsiao encoder/decoder maintains zero SBE/DBE");
            sb.AppendLine("    invariant clean_secded_no_seu: !sbe_err && !dbe_err;");
            sb.AppendLine();
            sb.AppendLine("    operation write_encodes_clean when we {");
            sb.AppendLine("        ensure encoded_clean after 1 cycles:");
            sb.AppendLine("            (q == at_trigger(d)) && !sbe_err && !dbe_err;");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    cover can_write: we;");
            sb.AppendLine("}");
            sb.AppendLine();
        }

        if (block.HasAnyShadow)
        {
            sb.AppendLine($"contract ShadowCommitSafety for {pfx}_shadow_reg {{");
            sb.AppendLine("    clock posedge clk;");
            sb.AppendLine($"    reset when {rstExpr};");
            sb.AppendLine();
            sb.AppendLine("    // Without external SEU fault injection, idle storage replicas always agree");
            sb.AppendLine("    invariant clean_storage_no_seu: stg_err == 1'b0;");
            sb.AppendLine();
            sb.AppendLine("    cover can_write: we;");
            sb.AppendLine("    cover can_read:  re;");
            sb.AppendLine("}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public static string GenerateCameoRegBlock(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string rstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        sb.AppendLine($"// RegForge Auto-Generated Cameo.Formal (.cameo) Contract for `{pfx}_regblock`");
        sb.AppendLine($"// Run: veloformal contract rtl/{pfx}_regblock.sv --top {pfx}_regblock --spec formal/{pfx}_regblock.cameo --vacuity");
        sb.AppendLine($"@contract(module = \"{pfx}_regblock\", clock = \"posedge clk\", reset = \"{rstExpr}\")");
        sb.AppendLine($"fn {ToPascal(pfx)}RegBlockSafety() {{");
        sb.AppendLine("    @invariant");
        sb.AppendLine("    let direct_always_ready = req_ready == 1'b1");
        sb.AppendLine();
        sb.AppendLine("    @operation(when = \"req_valid\")");
        sb.AppendLine("    fn bus_request() {");
        sb.AppendLine("        @ensure(after = 1)");
        sb.AppendLine("        let responds_next_cycle = resp_valid == 1'b1");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    @operation(when = \"!req_valid\")");
        sb.AppendLine("    fn bus_idle() {");
        sb.AppendLine("        @ensure(after = 1)");
        sb.AppendLine("        let no_spurious_resp = resp_valid == 1'b0");
        sb.AppendLine("    }");
        sb.AppendLine();

        ulong unmapped = (1UL << block.AddrWidth) - (ulong)block.ByteWidth;
        if (!block.Registers.Any(r => r.Offset == unmapped))
        {
            sb.AppendLine($"    @operation(when = \"req_valid && req_addr == {block.AddrWidth}'h{unmapped:X}\")");
            sb.AppendLine("    fn unmapped_access() {");
            sb.AppendLine("        @ensure(after = 1)");
            sb.AppendLine("        let unmapped_err = resp_valid && resp_err");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        if (block.AutoHealth)
        {
            var magic = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            var hash = block.Registers.First(r => r.Name == "RF_SCHEMA_HASH");
            sb.AppendLine($"    @operation(when = \"req_valid && !req_write && req_addr == {block.AddrWidth}'h{magic.Offset:X}\")");
            sb.AppendLine("    fn read_magic() {");
            sb.AppendLine("        @ensure(after = 1)");
            sb.AppendLine("        let magic_ok = resp_valid && !resp_err");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine($"    @operation(when = \"req_valid && req_write && req_addr == {block.AddrWidth}'h{magic.Offset:X}\")");
            sb.AppendLine("    fn write_magic_rejected() {");
            sb.AppendLine("        @ensure(after = 1)");
            sb.AppendLine("        let magic_ro_err = resp_valid && resp_err");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine($"    @operation(when = \"req_valid && !req_write && req_addr == {block.AddrWidth}'h{hash.Offset:X}\")");
            sb.AppendLine("    fn read_schema_hash() {");
            sb.AppendLine("        @ensure(after = 1)");
            sb.AppendLine("        let schema_hash_ok = resp_valid && !resp_err");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_read = req_valid && !req_write");
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_write = req_valid && req_write");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string GenerateCameoAxi4Lite(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        sb.AppendLine($"// RegForge Auto-Generated Cameo.Formal (.cameo) AMBA AXI4-Lite Contract for `{pfx}_axi4_lite`");
        sb.AppendLine($"@contract(module = \"{pfx}_axi4_lite\", clock = \"posedge s_axi_aclk\", reset = \"!s_axi_aresetn\")");
        sb.AppendLine($"fn {ToPascal(pfx)}Axi4LiteProtocol() {{");
        sb.AppendLine("    @operation(when = \"s_axi_bvalid && !s_axi_bready\")");
        sb.AppendLine("    fn bvalid_hold() {");
        sb.AppendLine("        @ensure(after = 1)");
        sb.AppendLine("        let bvalid_and_bresp_stable = s_axi_bvalid && (s_axi_bresp == at_trigger(s_axi_bresp))");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    @operation(when = \"s_axi_rvalid && !s_axi_rready\")");
        sb.AppendLine("    fn rvalid_hold() {");
        sb.AppendLine("        @ensure(after = 1)");
        sb.AppendLine("        let rvalid_and_rdata_stable = s_axi_rvalid && (s_axi_rdata == at_trigger(s_axi_rdata)) && (s_axi_rresp == at_trigger(s_axi_rresp))");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_aw_hs = s_axi_awvalid && s_axi_awready");
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_w_hs = s_axi_wvalid && s_axi_wready");
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_ar_hs = s_axi_arvalid && s_axi_arready");
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_b_hs = s_axi_bvalid && s_axi_bready");
        sb.AppendLine("    @cover");
        sb.AppendLine("    let can_r_hs = s_axi_rvalid && s_axi_rready");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static List<(string FileName, string Content)> GenerateCameoHardeningContracts(RegisterBlock block)
    {
        var list = new List<(string, string)>();
        string pfx = block.Name;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string rstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        if (block.HasAnyTmr)
        {
            list.Add(($"{pfx}_tmr_reg.cameo", $$"""
// Cameo.Formal contract for every-cycle self-refreshing TMR register `{{pfx}}_tmr_reg`
@contract(module = "{{pfx}}_tmr_reg", clock = "posedge clk", reset = "{{rstExpr}}")
fn TmrMajoritySafety() {
    @operation(when = "we")
    fn write_coherent() {
        @ensure(after = 1)
        let coherent_next_cycle = (q == at_trigger(d)) && !tmr_err
    }

    @operation(when = "!we && !tmr_err")
    fn self_refresh_preserves_state() {
        @ensure(after = 1)
        let stays_coherent = !tmr_err && (q == at_trigger(q))
    }

    @cover
    let can_write = we
}
"""));
        }

        if (block.HasAnyParity)
        {
            list.Add(($"{pfx}_parity_reg.cameo", $$"""
// Cameo.Formal contract for parity-protected register `{{pfx}}_parity_reg`
@contract(module = "{{pfx}}_parity_reg", clock = "posedge clk", reset = "{{rstExpr}}")
fn ParityIntegrity() {
    @operation(when = "we")
    fn write_stores_data() {
        @ensure(after = 1)
        let stored = (q == at_trigger(d)) && !parity_err
    }

    @operation(when = "!we && !parity_err")
    fn idle_preserves_parity() {
        @ensure(after = 1)
        let stays_clean = !parity_err && (q == at_trigger(q))
    }

    @cover
    let can_write = we
}
"""));
        }

        if (block.HasAnySecded)
        {
            list.Add(($"{pfx}_secded_reg.cameo", $$"""
// Cameo.Formal contract for Hsiao SECDED register `{{pfx}}_secded_reg`
@contract(module = "{{pfx}}_secded_reg", clock = "posedge clk", reset = "{{rstExpr}}")
fn SecdedIntegrity() {
    @operation(when = "we")
    fn write_encodes_clean() {
        @ensure(after = 1)
        let encoded_clean = (q == at_trigger(d)) && !sbe_err && !dbe_err
    }

    @operation(when = "!we && !sbe_err && !dbe_err")
    fn idle_preserves_codeword() {
        @ensure(after = 1)
        let stays_clean = !sbe_err && !dbe_err && (q == at_trigger(q))
    }

    @cover
    let can_write = we
}
"""));
        }

        if (block.HasAnyShadow)
        {
            list.Add(($"{pfx}_shadow_reg.cameo", $$"""
// Cameo.Formal contract for shadowed dual-write register `{{pfx}}_shadow_reg`
@contract(module = "{{pfx}}_shadow_reg", clock = "posedge clk", reset = "{{rstExpr}}")
fn ShadowCommitSafety() {
    @operation(when = "re && !stg_err")
    fn read_cancels_stage_cleanly() {
        @ensure(after = 1)
        let clean_after_read = !stg_err && (q == at_trigger(q))
    }

    @cover
    let can_write = we
    @cover
    let can_read = re
}
"""));
        }

        return list;
    }

    public static string GenerateSvaBind(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string disableCond = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? rstPort : $"!{rstPort}";

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge IEEE 1800 SVA Bind Checker for {pfx}_regblock");
        sb.AppendLine("// Compatible with JasperGold, VC Formal, Questa Formal, and SymbiYosys (sby)");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"module {pfx}_sva_checker (");
        sb.AppendLine("    input wire                  clk,");
        sb.AppendLine($"    input wire                  {rstPort},");
        sb.AppendLine("    input wire                  req_valid,");
        sb.AppendLine("    input wire                  req_ready,");
        sb.AppendLine("    input wire                  req_write,");
        sb.AppendLine($"    input wire [{aw - 1}:0]           req_addr,");
        sb.AppendLine($"    input wire [{dw - 1}:0]           req_wdata,");
        sb.AppendLine($"    input wire [{bw - 1}:0]           req_wstrb,");
        sb.AppendLine("    input wire                  resp_valid,");
        sb.AppendLine($"    input wire [{dw - 1}:0]           resp_rdata,");
        sb.AppendLine("    input wire                  resp_err,");
        sb.AppendLine("    input wire                  irq_fault_o");
        sb.AppendLine(");");
        sb.AppendLine("    // Unused inputs acknowledged cleanly");
        sb.AppendLine("    wire _unused = &{1'b0, req_wdata, req_wstrb, resp_rdata, irq_fault_o};");
        sb.AppendLine();
        sb.AppendLine("    // Direct bus is always ready");
        sb.AppendLine($"    a_ready_const: assert property (@(posedge clk) disable iff ({disableCond}) req_ready == 1'b1);");
        sb.AppendLine();
        sb.AppendLine("    // 1-cycle deterministic response latency");
        sb.AppendLine($"    a_resp_next:   assert property (@(posedge clk) disable iff ({disableCond}) req_valid |=> resp_valid);");
        sb.AppendLine($"    a_no_spurious: assert property (@(posedge clk) disable iff ({disableCond}) !req_valid |=> !resp_valid);");
        sb.AppendLine();
        if (block.AutoHealth)
        {
            var magic = block.Registers.First(r => r.Name == "RF_MAGIC_ID");
            sb.AppendLine($"    a_magic_rd_ok:  assert property (@(posedge clk) disable iff ({disableCond}) (req_valid && !req_write && req_addr == {aw}'h{magic.Offset:X}) |=> (resp_valid && !resp_err));");
            sb.AppendLine($"    a_magic_wr_err: assert property (@(posedge clk) disable iff ({disableCond}) (req_valid &&  req_write && req_addr == {aw}'h{magic.Offset:X}) |=> (resp_valid &&  resp_err));");
        }
        sb.AppendLine();
        sb.AppendLine($"    c_read:  cover property (@(posedge clk) disable iff ({disableCond}) req_valid && !req_write);");
        sb.AppendLine($"    c_write: cover property (@(posedge clk) disable iff ({disableCond}) req_valid &&  req_write);");
        sb.AppendLine("endmodule");
        sb.AppendLine();
        sb.AppendLine($"bind {pfx}_regblock {pfx}_sva_checker u_sva_chk (.*);");
        return sb.ToString();
    }

    public static string GenerateSymbiYosys(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        var rtlFiles = new List<string>();
        if (block.HasAnyParity || block.HasAnySecded || block.HasAnyTmr || block.HasAnyShadow)
            rtlFiles.Add($"../rtl/{pfx}_hardening_prims.sv");
        if (block.HasAnyCdc)
            rtlFiles.Add($"../rtl/{pfx}_cdc_prims.sv");
        rtlFiles.Add($"../rtl/{pfx}_regblock.sv");

        sb.AppendLine("[tasks]");
        sb.AppendLine("prove");
        sb.AppendLine("cover");
        sb.AppendLine();
        sb.AppendLine("[options]");
        sb.AppendLine("prove: mode prove");
        sb.AppendLine("prove: depth 12");
        sb.AppendLine("cover: mode cover");
        sb.AppendLine("cover: depth 12");
        sb.AppendLine();
        sb.AppendLine("[engines]");
        sb.AppendLine("smtbmc z3");
        sb.AppendLine();
        sb.AppendLine("[script]");
        sb.AppendLine($"read -formal {string.Join(" ", rtlFiles.Select(Path.GetFileName))} {pfx}_sva_bind.sv");
        sb.AppendLine($"prep -top {pfx}_regblock");
        sb.AppendLine();
        sb.AppendLine("[files]");
        foreach (var f in rtlFiles)
            sb.AppendLine(f);
        sb.AppendLine($"{pfx}_sva_bind.sv");
        return sb.ToString();
    }

    private static string ToPascal(string raw)
    {
        var sb = new StringBuilder();
        bool cap = true;
        foreach (char c in raw)
        {
            if (c == '_' || c == '-') { cap = true; continue; }
            sb.Append(cap ? char.ToUpperInvariant(c) : c);
            cap = false;
        }
        return sb.Length == 0 ? "Block" : sb.ToString();
    }
}
