using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Analysis;

/// <summary>Replay G85–G89 with the real generated designs. Every solver answer must match its polarity.</summary>
internal static class SystemProofs
{
    internal static void Run(string output)
    {
        string project = Path.GetFullPath("tests/RegForge.Proofs");
        output = Path.GetFullPath(output);
        if (!Directory.Exists(project) || !Directory.Exists(output)) throw new DirectoryNotFoundException("Proof inputs or outputs missing.");
        string Input(string file) => File.ReadAllText(Path.Combine(project, file));
        string Store(string file, string content)
        {
            File.WriteAllText(Path.Combine(output, file), content);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        }

        string Execute(string tag, string executable, params string[] args)
        {
            var start = new ProcessStartInfo(executable)
            {
                WorkingDirectory = output, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
            };
            foreach (string arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new IOException($"Could not start {executable}.");
            var log = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(120000))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                throw new TimeoutException(tag);
            }
            var text = log.GetAwaiter().GetResult();
            Store(tag + ".log", text + errors.GetAwaiter().GetResult());
            if (process.ExitCode != 0) throw new InvalidDataException($"See {tag}.log.");
            return text;
        }

        // Replay all eight three-word bound outcomes against the compiled Dafny reference.
        var rows = Execute("reference", "dotnet", "Allocation.dll").Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (rows.Length != 8) throw new InvalidDataException("Incomplete allocation reference.");
        for (int i = 0; i < 8; ++i)
        {
            int expected = Enumerable.Range(0, 3).FirstOrDefault(bit => (i & (1 << bit)) != 0, 3);
            if (rows[i] != $"{expected} {i % 2}") throw new InvalidDataException($"Allocation reference mismatch at {i}.");
        }

        // QF_LIA: one feasible nested byte, three excluded violations, three faulty rules with witnesses.
        Store("intervals.smt2", Input("intervals.smt2"));
        var answers = Execute("intervals", "z3", "-smt2", "intervals.smt2")
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line is "sat" or "unsat" or "unknown").ToArray();
        if (!answers.SequenceEqual(["sat", "unsat", "unsat", "unsat", "sat", "sat", "sat"]))
            throw new InvalidDataException("Missing or incorrect interval proof result.");
        Console.WriteLine("Intervals: 3 unsat, 1 nested witness, 3 fault witnesses.");

        // Each weakened rule also has an explicit witness. Unknown or missing responses
        // do not count toward the expected proof and counterexample totals.
        Store("groups.smt2", Input("groups.smt2"));
        var groups = Execute("groups", "z3", "-smt2", "groups.smt2")
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line is "sat" or "unsat" or "unknown").ToArray();
        if (!groups.SequenceEqual(["unsat", "unsat", "unsat", "sat", "sat", "sat", "sat", "sat", "sat"]))
            throw new InvalidDataException("Missing or incorrect group proof result.");
        Console.WriteLine("Group masks: 3 unsat, 1 legal witness, 5 fault witnesses.");

        var board = SocProject.Build(Path.GetFullPath("examples/hierarchy/system.soc.rfg"), 1);
        if (board.Audit?.Passed != true || board.Layout is not SocLayout layout)
            throw new InvalidDataException(string.Join(" ", board.Diagnostics));
        var fabric = board.Files.Single(f => f.Category == "fabric").Content;
        // Challenge actual checked arithmetic as well as the abstract proof. Each mutation
        // changes a different obligation. A sibling overlap must not disappear inside a parent.
        var west = layout.Windows.Single(w => w.Path == "WEST");
        var a = layout.Windows.Single(w => w.Path == "WEST.ADC0");
        var b = layout.Windows.Single(w => w.Path == "WEST.ADC1");
        foreach (var (original, change) in new[] {
            (west, west with { Size = b.Base - west.Base }),
            (b, b with { Base = a.Base, Requested = null }),
            (west, west with { Size = ulong.MaxValue }) })
        {
            var bad = layout with { Windows = layout.Windows.Select(w => w == original ? change : w).ToList() };
            try { bad.Audit(board.Instances); }
            catch (InvalidDataException) { continue; }
            throw new InvalidDataException($"Window mutation survived at {change.Path}.");
        }

        var source = File.ReadAllText("examples/coherent/wide.rfg");
        var wide = RegForgePipeline.RunFromSource(source, targets: EmitTargets.Verilog);
        if (wide.Audit?.Passed != true) throw new InvalidDataException(string.Join(" ", wide.Diagnostics));
        var block = wide.Files.Single(f => f.RelativePath.EndsWith("coherent_regblock.sv", StringComparison.Ordinal)).Content;
        var mutations = JsonSerializer.Deserialize<string[][]>(Input("Mutants.json"))!;
        if (mutations.Length != 7) throw new InvalidDataException("Incomplete RTL fault set.");
        Check("board", "rf_board_fabric", fabric, "BoardMonitor.svh", mutations[..3]);
        Check("atomic", "coherent_regblock", block, "AtomicMonitor.svh", mutations[3..]);

        static string Once(string text, string from, string to)
        {
            if (text.Split(from, StringSplitOptions.None).Length != 2 || from == to)
                throw new InvalidDataException($"Not a unique proof observation or mutation site: {from}");
            return text.Replace(from, to, StringComparison.Ordinal);
        }

        void Check(string label, string module, string rtl, string monitor, string[][] faults)
        {
            Console.WriteLine($"{module} UTF-8 SHA-256 {Store(label + ".sv", rtl)}");
            foreach (var fault in faults.Prepend(Array.Empty<string>()))
            {
                string tag = fault.Length == 0 ? label + "-proof" : fault[0];
                string target = fault.Length == 0 ? rtl : Once(rtl, fault[1], fault[2]);
                // The monitored source differs only by one observational output, reference logic
                // and (for negative cases) one mutation. Never rewrite published RTL.
                string header = $"module {module}";
                int pos = target.IndexOf(header, StringComparison.Ordinal);
                if (pos < 0) throw new InvalidDataException($"No module {module}.");
                int port = target.IndexOf('(', pos);
                target = target.Insert(port + 1, "output wire proof_ok,");
                Store(tag + ".sv", Once(target, "endmodule", Input(monitor) + "\nendmodule"));
                var script = $"read_verilog -sv {tag}.sv; prep -top {module}; async2sync; opt_clean; " +
                    $"sat -seq 2 -prove-skip 1 -prove proof_ok 1 -show-inputs -show-outputs -timeout 15 -dump_json {tag}.json";
                var log = Execute(tag, "yosys", "-Q", "-T", "-p", script);
                string expected = fault.Length == 0 ? "no model found: SUCCESS!" : "model found: FAIL!";
                if (!log.Contains("SAT proof finished - " + expected, StringComparison.Ordinal) ||
                    fault.Length != 0 && !File.Exists(Path.Combine(output, tag + ".json")))
                    throw new InvalidDataException($"Unresolved or unexpected result for {tag}.");
                Console.WriteLine($"{tag}: {expected}");
            }
        }
    }
}
