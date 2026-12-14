using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>Elaborate selected SV plus required dependencies. Tool scripts contain only fixed filenames.</summary>
internal static class HardwareAudit
{
    internal static string Verify(RegisterBlock b, IReadOnlyList<GeneratedFile> files)
    {
        string name = b.Name;
        Require(Regex.IsMatch(name, @"\A[A-Za-z_][A-Za-z0-9_]*\z"), "Invalid RTL module identifier.");
        var rtl = files.Where(f => f.Category == "rtl").ToDictionary(f => Path.GetFileName(f.RelativePath), f => f.Content);
        // A wrapper-only request still needs the actual register core for elaboration.
        string core = rtl.GetValueOrDefault(name + "_regblock.sv") ?? VerilogGenerator.GenerateRegBlock(b);
        rtl[name + "_regblock.sv"] = core;
        string hard = name + "_hardening_prims.sv", cdc = name + "_cdc_prims.sv";
        if ((b.HasAnyShadow || b.HasAnyTmr || b.HasAnySecded || b.HasAnyParity) && !rtl.ContainsKey(hard))
            rtl[hard] = HardeningPrimitives.Generate(b);
        if ((b.HasAnyCdc || b.CdcBridge) && !rtl.ContainsKey(cdc)) rtl[cdc] = CdcPrimitives.Generate(b);
        CheckConnections(b, core);
        var dir = Directory.CreateTempSubdirectory("regforge-audit-");
        try
        {
            var all = new List<string>();
            var design = new List<string>();
            foreach (var (key, content) in rtl)
            {
                string path = $"unit{all.Count}.sv";
                File.WriteAllText(Path.Combine(dir.FullName, path), content);
                all.Add(path);
                if (key == hard || key == cdc || key == name + "_regblock.sv") design.Add(path);
            }
            File.WriteAllText(Path.Combine(dir.FullName, "proof.sv"), Harness(b, core));
            string units = string.Join(' ', design);
            string sat = b.HasAnyShadow ? "-seq 4 -set-at 1 reset 1 -set reset 0 -prove-skip 1" : "";
            string script = $"read_verilog -sv {units}; hierarchy -check -top {name}_regblock; proc; check -assert; " +
                $"select -assert-none t:$dlatch t:$adlatch; design -reset; read_verilog -sv {units} proof.sv; " +
                $"hierarchy -check -top rf_proof; proc; flatten; async2sync; opt; check -assert; " +
                $"sat -verify -timeout 30 {sat} -prove bad 0";
            var elab = Task.Run(() => Run(dir.FullName, "iverilog", ["-g2012", "-tnull", .. all]));
            var proof = Task.Run(() => Run(dir.FullName, "yosys", ["-Q", "-T", "-p", script]));
            Task.WhenAll(elab, proof).GetAwaiter().GetResult();
            Require(proof.Result.Contains("SUCCESS!"), "No SAT proof result from Yosys.");
            return $"Icarus elaborated {all.Count} SystemVerilog units. Yosys core driver, loop and latch checks. " +
                "SAT byte-lane mask identity" +
                (b.Registers.Any(r => r.AliasOf != null) ? ", alias selectors and protected writes" : "") +
                (b.HasAnyShadow ? " and four-step shadow protocol miter from reset." : ".");
        }
        finally { dir.Delete(true); }
    }

    internal static string Run(string cwd, string tool, string[] args)
    {
        var info = new ProcessStartInfo(tool) { UseShellExecute = false, WorkingDirectory = cwd,
            RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException($"Cannot start {tool}.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(90000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException($"{tool} timed out.");
        }
        string output = stdout.GetAwaiter().GetResult(), error = stderr.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
        {
            string message = output + error;
            throw new InvalidDataException($"{tool} failed: {message[Math.Max(0, message.Length - 1100)..]}");
        }
        return output;
    }

    private static void CheckConnections(RegisterBlock b, string core)
    {
        var drivers = new HashSet<string>();
        foreach (var line in core.Split('\n').Select(x => x.Trim()))
        {
            if (!line.StartsWith("assign ", StringComparison.Ordinal)) continue;
            string lhs = line.Split('=', 2)[0].Trim();
            Require(drivers.Add(lhs), $"Duplicate continuous assignment: {lhs}.");
        }
        foreach (var r in b.Registers)
        {
            string rn = r.Name.ToLowerInvariant(), key = "ADDR_" + r.Name.ToUpperInvariant();
            Require(core.Contains($" {key} = {b.AddrWidth}'h{r.Offset:X};"), $"Incorrect RTL address for {rn}.");
            if (r.Indirect is { } route)
            {
                Require(core.Contains("case (view_addr)") && !core.Contains($"wire reg_{rn}_sel_"),
                    $"Unexpected private storage or absent bank mux for {rn}.");
                var members = b.Registers.Where(m => string.Equals(m.BankName, r.IndexedBank, StringComparison.OrdinalIgnoreCase));
                foreach (var member in members)
                {
                    ulong index = (ulong)member.BankIndex!.Value;
                    string arm = $"(req_addr == {key} && ((reg_{route.Source.ToLowerInvariant()}_rd & {b.DataWidth}'h{route.Mask:X})" +
                        $" == {b.DataWidth}'h{index << route.Shift:X})) ? {b.AddrWidth}'h{member.Offset:X} :";
                    Require(core.Contains(arm), $"Incorrect indexed route from {rn} to {member.Name}.");
                }
                continue;
            }
            if (r.AliasOf is { } backing)
            {
                var target = b.Registers.Single(x => x.Name == backing);
                string owner = backing.ToLowerInvariant();
                foreach (string kind in new[] { "wr", "rd" })
                {
                    string pin = $"wire reg_{owner}_sel_{kind} = ";
                    int at = core.IndexOf(pin, StringComparison.Ordinal);
                    Require(at >= 0 && core[at..core.IndexOf(';', at)].Contains($"req_addr == {key})"),
                        $"Alias {r.Name} does not select {backing} on {kind}.");
                }
                string arm = $"ADDR_{backing.ToUpperInvariant()}, ";
                int startArm = core.IndexOf(arm, StringComparison.Ordinal);
                Require(startArm >= 0 && core[startArm..core.IndexOf(':', startArm)].Split(", ").Contains(key),
                    $"Alias {r.Name} does not share the target response.");
                if (target.LockName is { } gate)
                {
                    string protect = $"lk_{gate.ToLowerInvariant()}_prot_wr";
                    int at = core.IndexOf(protect, StringComparison.Ordinal);
                    Require(at >= 0 && core[at..core.IndexOf(';', at)].Contains($"req_addr == {key})"),
                        $"Alias {r.Name} missing from lock controller.");
                }
                continue;
            }
            if (r.IsAutoGenerated || r.IsLockRegister) continue;
            string selector = $"wire reg_{rn}_sel_wr = bus_wr && ";
            int start = core.IndexOf(selector, StringComparison.Ordinal);
            Require(start >= 0, $"Missing write selector for {rn}.");
            string line = core[start..core.IndexOf(';', start)];
            string addressNet = r.BankName != null && b.Registers.Any(p => p.Indirect != null &&
                string.Equals(p.IndexedBank, r.BankName, StringComparison.OrdinalIgnoreCase)) ? "view_addr" : "req_addr";
            Require(line.Contains($"{addressNet} == {key})"), $"Unreachable write selector for {rn}.");
            if (r.LockName != null) Require(line.Contains($"lk_{r.LockName.ToLowerInvariant()}_unlocked"), $"Missing write lock for {rn}.");
            if (r.WriteCondition != null)
                Require(line.Contains($"allow_{rn}_wr") && core.Contains($"bus_wr && !allow_{rn}_wr"), $"Missing conditional write {rn}.");
            if (r.ReadCondition != null)
                Require(core.Contains($" && allow_{rn}_rd;") && core.Contains($"bus_rd && !allow_{rn}_rd"), $"Missing conditional read {rn}.");
            if (r.Hardening == HardeningKind.Shadow)
                Require(core.Contains($"u_shadow_{rn} (") &&
                    core.Contains($".we(reg_{rn}_we), .re(reg_{rn}_sel_rd), .d(reg_{rn}_next), .q(reg_{rn}_q)"),
                    $"Bypassed shadow path for {rn}.");
            if (r.UsesCdc)
            {
                string tag = r.CdcKind switch
                {
                    CdcKind.Gray => "gray", CdcKind.McpHandshake => "mcp", CdcKind.Mailbox => "mbox",
                    CdcKind.TogglePulse => "pulse", _ => "ff"
                };
                string instance = r.MailboxGroup == null ? $"u_cdc_{tag}_{rn}" : $"u_cdc_mbox_grp_{r.MailboxGroup.ToLowerInvariant()}";
                Require(core.Contains(instance) && core.Contains($".STAGES({r.CdcStages})") &&
                    core.Contains($"({r.ClockDomain})"), $"Missing CDC path for {rn}.");
            }
        }
    }

    // Prove the emitted mask assignments against independently indexed lanes. Compare
    // the actual shadow primitive with a small reference machine for all four-cycle traces.
    // Copy the actual generated selector equations into the SAT harness. Compare
    // each target and protected-write detector to independent model offsets. A
    // symbolic bus operation, address and lock state cover every possible alias.
    private static void AliasProof(RegisterBlock b, string core, StringBuilder s)
    {
        string[] lines = core.Split('\n');
        // The alias miter treats the predicates as independent control inputs.
        // Their truth table is checked against the emitted map in simulation.
        foreach (var owner in b.Registers.Where(r => r.AliasOf == null))
        {
            string id = owner.Name.ToLowerInvariant();
            if (owner.ReadCondition != null) s.AppendLine($"wire allow_{id}_rd = d[1];");
            if (owner.WriteCondition != null) s.AppendLine($"wire allow_{id}_wr = d[2];");
        }
        foreach (string line in lines.Where(x => x.Contains("localparam [") && x.Contains("] ADDR_")))
            s.AppendLine(line);
        s.AppendLine("wire bus_wr = we, bus_rd = re;");
        var errors = new List<string>();
        string Hit(RegisterDef r) => $"(req_addr == {b.AddrWidth}'h{r.Offset:X})";
        foreach (var lk in b.Locks)
        {
            var members = b.Registers.Where(r => !r.IsLockRegister &&
                string.Equals(r.LockName, lk.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (!members.Any(r => r.AliasOf != null)) continue;
            string ln = lk.Name.ToLowerInvariant();
            string signal = $"lk_{ln}_prot_wr";
            s.AppendLine($"wire lk_{ln}_unlocked = d[0];");
            s.AppendLine(lines.Single(x => x.Contains($" {signal} ") && x.TrimStart().StartsWith("wire ") &&
                x.IndexOf(signal, StringComparison.Ordinal) < x.IndexOf('=')));
            string Protected(RegisterDef r) => r.WriteCondition == null ? Hit(r) : $"({Hit(r)} && d[2])";
            errors.Add($"({signal} != (bus_wr && ({string.Join(" || ", members.Select(Protected))})))");
        }
        foreach (var group in b.Registers.Where(r => r.AliasOf != null).GroupBy(r => r.AliasOf))
        {
            var owner = b.Registers.Single(r => r.Name == group.Key);
            string rn = owner.Name.ToLowerInvariant();
            string addresses = "(" + string.Join(" || ", group.Append(owner).Select(Hit)) + ")";
            foreach (string op in new[] { "wr", "rd" })
            {
                string signal = $"reg_{rn}_sel_{op}";
                s.AppendLine(lines.Single(x => x.Contains($"wire {signal} = ")));
                string gate = owner.LockName != null && op == "wr" ? " && d[0]" : "";
                if (op == "rd" && owner.ReadCondition != null) gate += " && d[1]";
                if (op == "wr" && owner.WriteCondition != null) gate += " && d[2]";
                errors.Add($"({signal} != (bus_{op} && {addresses}{gate}))");
            }
        }
        s.AppendLine($"wire alias_bad = {string.Join(" || ", errors)};");
    }

    private static string Harness(RegisterBlock b, string core)
    {
        int width = b.DataWidth;
        bool aliases = b.Registers.Any(r => r.AliasOf != null);
        string address = aliases ? $"input [{b.AddrWidth-1}:0] req_addr, " : "";
        var s = new StringBuilder($"module rf_proof(input clk, reset, we, re, input [{width - 1}:0] d, input [{b.ByteWidth - 1}:0] wstrb_int, {address}output bad);\n");
        if (aliases) AliasProof(b, core, s);
        s.AppendLine($"wire [{width - 1}:0] wmask, expected;");
        foreach (string line in core.Split('\n').Where(x => x.TrimStart().StartsWith("assign wmask["))) s.AppendLine(line);
        for (int i = 0; i < width; i++) s.AppendLine($"assign expected[{i}] = wstrb_int[{i / 8}];");
        if (b.HasAnyShadow)
        {
            bool high = b.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh;
            s.AppendLine($$"""
                wire [{{width-1}}:0] q;
                wire err;
                {{b.Name}}_shadow_reg #(.WIDTH({{width}})) dut(.clk(clk), .{{(high ? "rst(reset)" : "rst_n(~reset)")}},
                    .we(we), .re(re), .d(d), .q(q), .upd_err(err));
                reg [{{width-1}}:0] first, committed;
                reg pending, mismatch;
                always @(posedge clk) begin
                    if (reset) begin pending <= 0; committed <= 0; mismatch <= 0; first <= 0; end
                    else begin
                        mismatch <= pending && !re && we && d != first;
                        if (pending && (re || we)) pending <= 0;
                        if (!pending && we) begin pending <= 1; first <= d; end
                        if (pending && !re && we && d == first) committed <= first;
                    end
                end
                assign bad = {{(aliases ? "alias_bad || " : "")}}(wmask != expected) || (q != committed) || (err != mismatch);
                """);
        }
        else s.AppendLine(aliases ? "assign bad = alias_bad || (wmask != expected);" : "assign bad = (wmask != expected);");
        return s.AppendLine("endmodule").ToString();
    }
}
