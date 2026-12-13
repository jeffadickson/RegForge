#:project ../src/RegForge.Core/RegForge.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;
using RegForge.Core.Packing;

// Independent oracle for one class: enumerate physical words directly, without symmetry
// rules, capacity pruning, preprocessing, or the production SMT emitter.
const int seed = 26593;
var random = new Random(seed);
using var z3 = Process.Start(new ProcessStartInfo("z3", "-in -smt2")
{
    UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true
})!;
var input = z3.StandardInput;
int feasible = 0;
long probes = 0;
try
{
    for (int trial = 0; trial < 2048; trial++)
    {
        int width = trial % 2 == 0 ? 8 : 16;
        int hole = random.Next(width);
        var fields = Enumerable.Range(0, 5).Select(i => new PackingField($"F{i}", random.Next(1, 5),
            "rw", 1 << random.Next(3), Group: i < 2 && trial % 3 == 0 ? "G" : null,
            Bit: i == 2 && trial % 4 == 0 ? 0 : null, Word: i == 3 && trial % 5 == 0 ? 0 : null)).ToArray();
        var request = new PackingRequest("probe", fields, width, [new(hole, 1)]);
        var result = RegisterPacker.Pack(request);
        probes += result.Probes;
        input.WriteLine("(reset) (set-logic QF_LIA) (set-option :timeout 5000)");
        for (int i = 0; i < fields.Length; i++)
        {
            var f = fields[i];
            input.WriteLine($"(declare-const b{i} Int) (declare-const w{i} Int)");
            input.WriteLine($"(assert (and (>= w{i} 0) (>= b{i} 0) (<= (+ b{i} {f.Width}) {width}) (= (mod b{i} {f.Alignment}) 0)))");
            input.WriteLine($"(assert (or (> b{i} {hole}) (<= (+ b{i} {f.Width}) {hole})))");
            if (f.Bit.HasValue) input.WriteLine($"(assert (= b{i} {f.Bit}))");
            if (f.Word.HasValue) input.WriteLine($"(assert (= w{i} {f.Word}))");
            for (int j = 0; j < i; j++)
            {
                if (f.Group != null && f.Group == fields[j].Group) input.WriteLine($"(assert (= w{i} w{j}))");
                input.WriteLine($"(assert (or (distinct w{i} w{j}) (>= b{i} (+ b{j} {fields[j].Width})) (>= b{j} (+ b{i} {f.Width}))))");
            }
        }
        bool Fits(int words)
        {
            input.WriteLine("(push)");
            for (int i = 0; i < fields.Length; i++) input.WriteLine($"(assert (< w{i} {words}))");
            input.WriteLine("(check-sat) (pop)");
            input.Flush();
            return z3.StandardOutput.ReadLine() switch
            {
                "sat" => true, "unsat" => false,
                var other => throw new Exception($"Unresolved trial {trial}: {other}")
            };
        }
        // All pins here are to word zero. Hence dense labels suffice even with pins.
        bool valid = result.Success ? Fits(result.RegisterCount) && !Fits(result.RegisterCount - 1)
            : result.Error!.Contains("No layout") || result.Error.Contains("exceeds capacity");
        if (!valid || (!result.Success && Fits(fields.Length)))
            throw new Exception($"seed={seed} trial={trial} {JsonSerializer.Serialize(request)} {result}");
        if (result.Success) feasible++;
    }
    input.WriteLine("(exit)");
    input.Close();
    z3.WaitForExit();
    if (z3.ExitCode != 0) throw new Exception("Z3 failed.");
    Console.WriteLine($"seed={seed} feasible={feasible} infeasible={2048-feasible} probes={probes}");
}
finally { if (!z3.HasExited) z3.Kill(true); }

// Same end-to-end entry point, including compiler validation and process startup in verified mode.
var inventory = File.ReadAllText("examples/packing/sensor.json");
foreach (var mode in new[] { PackingMode.Optimal, PackingMode.Verified, PackingMode.Fast })
{
    const int repetitions = 25;
    var warm = RegisterPacker.Pack(inventory, mode);
    if (!warm.Success) throw new Exception(warm.Error);
    var watch = Stopwatch.StartNew();
    for (int i = 0; i < repetitions; i++)
    {
        var result = RegisterPacker.Pack(inventory, mode);
        if (result.Source != warm.Source) throw new Exception("Unstable result.");
    }
    Console.WriteLine($"{mode} {warm.RegisterCount} words, {warm.Probes} probes, {repetitions} runs {watch.Elapsed.TotalMilliseconds:F1} ms");
}
