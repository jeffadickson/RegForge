using System.Diagnostics;
using System.Buffers.Binary;
using System.Text;
using RegForge.Core;
using RegForge.Core.Ecc;
using RegForge.Hse;

if (args is ["--system", var directory])
{
    SystemProofs.Run(directory);
    return;
}
// The standalone register check uses no elaborated system or external hardware.
// Each query asks for a counterexample. Reject unknown, errors and missing responses.
if (args.Length != 1 || !Directory.Exists(args[0]))
    throw new ArgumentException("Provide an existing proof output directory.");
// Consume the compiled Dafny reference, then compare the real CLI pipeline model
// and the signed 8-bit HSE encoder at exact binary quarter steps.
var oracle = Path.Combine(args[0], "RegisterMath.dll");
if (!File.Exists(oracle)) throw new FileNotFoundException("Run the verified Dafny reference first.", oracle);
using (var referenceRun = Process.Start(new ProcessStartInfo("dotnet")
{
    UseShellExecute = false, RedirectStandardOutput = true, ArgumentList = { oracle }
}) ?? throw new InvalidOperationException("Cannot execute the Dafny reference"))
{
    var lines = referenceRun.StandardOutput.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    referenceRun.WaitForExit();
    if (referenceRun.ExitCode != 0 || lines.Length != 1042 || lines[0] != "true false")
        throw new InvalidOperationException("Incomplete or incorrect address reference");
    foreach (var (start, depth, ok) in new[] { ("252", 1, true), ("0xFFFFFFFFFFFFFFFC", 2, false) })
    {
        var r = RegForgePipeline.RunFromSource($$"""
            @regblock(name = "bounds", data_width = 32, addr_width = 8, auto_health = false)
            block bounds {
              @mem_window(offset = {{start}}, depth = {{depth}})
              mem_window BUF;
            }
            """, targets: EmitTargets.RegMapJson);
        if (ok ? r.HasErrors || r.Files.Count != 1 : !r.Diagnostics.Any(d => d.Code == "DRC022") || r.Files.Any())
            throw new InvalidOperationException($"Bounds error at {start}");
    }
    var signed = new FieldManifest { Width = 8, IsSigned = true, Scale = 1 };
    for (int i = -520; i <= 520; i++)
    {
        var row = lines[i + 521].Split(' ');
        if (row.Length != 2 || row[0] != i.ToString(System.Globalization.CultureInfo.InvariantCulture) ||
            signed.PhysicalToRaw(i / 4d) != unchecked((byte)sbyte.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture)))
            throw new InvalidOperationException($"Quantizer mismatch at {i}/4");
    }
    Console.WriteLine("Dafny comparison: 2 address cases and 1041 signed quarter steps passed.");
}
var smt = new StringBuilder("(set-logic QF_BV)\n(set-option :timeout 30000)\n");
var claims = new List<string>();
void Check(string name, string predicate)
{
    claims.Add(name);
    smt.AppendLine($"; {name}").AppendLine("(push)")
       .AppendLine($"(assert (not {predicate}))").AppendLine("(check-sat)").AppendLine("(pop)");
}

// 1 <= width <= 64, lsb + width <= 64. Right shifting all ones avoids 1UL << 64.
smt.AppendLine("""
(declare-const word (_ BitVec 64))
(declare-const value (_ BitVec 64))
(declare-const lsb (_ BitVec 64))
(declare-const width (_ BitVec 64))
(assert (bvuge width (_ bv1 64)))
(assert (bvule width (_ bv64 64)))
(assert (bvule lsb (bvsub (_ bv64 64) width)))
(define-fun raw () (_ BitVec 64) (bvlshr (bvnot (_ bv0 64)) (bvsub (_ bv64 64) width)))
(define-fun mask () (_ BitVec 64) (bvshl raw lsb))
(define-fun updated () (_ BitVec 64)
  (bvor (bvand word (bvnot mask)) (bvshl (bvand value raw) lsb)))
""");
Check("field readback", "(= (bvand (bvlshr updated lsb) raw) (bvand value raw))");
Check("unselected bits", "(= (bvand updated (bvnot mask)) (bvand word (bvnot mask)))");

// Independent basis vectors through the actual C# field methods, including full width.
int layouts = 0;
for (int width = 1; width <= 64; width++)
for (int bit = 0; bit <= 64 - width; bit++)
{
    ulong raw = ulong.MaxValue >> (64 - width);
    var field = new FieldManifest { Width = width, Lsb = bit, Mask = raw << bit };
    for (int b = 0; b < 64; b++)
    {
        ulong v = 1UL << b;
        ulong expected = b < width ? 1UL << (bit + b) : 0;
        if (field.Insert(0, v) != expected || field.Extract(expected) != (v & raw) ||
            field.Insert(v, 0) != (v & ~field.Mask))
            throw new InvalidOperationException($"Field mismatch at {width}/{bit}/{b}");
    }
    layouts++;
}

var bytes = new byte[8];
for (int n = 1; n <= 8; n++)
{
    // Model pack as a byte permutation, then unpack by shifting the individual bytes.
    foreach (bool big in new[] { false, true })
    {
        string unpacked = "(_ bv0 64)";
        for (int i = 0; i < n; i++)
        {
            int shift = 8 * (big ? n - 1 - i : i);
            string lane = $"((_ zero_extend 56) ((_ extract {shift+7} {shift}) word))";
            unpacked = $"(bvor {unpacked} (bvshl {lane} (_ bv{shift} 64)))";
        }
        ulong valid = ulong.MaxValue >> (64 - 8*n);
        Check($"wire {n} bytes big={big}", $"(= {unpacked} (bvand word (_ bv{valid} 64)))");
        for (int bit = 0; bit < 64; bit++)
        {
            ulong v = 1UL << bit;
            RfgpProtocol.PackWord(v, bytes, n, big);
            var reference = new byte[8].AsSpan();
            BinaryPrimitives.WriteUInt64LittleEndian(reference, v);
            reference = reference[..n];
            if (big) reference.Reverse();
            if (!reference.SequenceEqual(bytes.AsSpan(0, n)) || RfgpProtocol.UnpackWord(bytes, n, big) != (v & valid))
                throw new InvalidOperationException($"Wire mismatch at {n}/{big}/{bit}");
        }
    }
}

// A single fault contributes its column. Two faults contribute their XOR.
// The parity lemma plus distinct odd columns covers all pairs for linear encoding.
static string Odd(string v) => Enumerable.Range(0, 8).Select(i => $"((_ extract {i} {i}) {v})")
    .Aggregate((x, y) => $"(bvxor {x} {y})");
smt.AppendLine("(declare-const x (_ BitVec 8)) (declare-const y (_ BitVec 8))");
Check("distinct odd columns give nonzero even syndrome",
    $"(=> (and (distinct x y) (= {Odd("x")} #b1) (= {Odd("y")} #b1)) (and (distinct (bvxor x y) #x00) (= {Odd("(bvxor x y)")} #b0)))");
int faults = 0;
for (int width = 4; width <= 64; width++)
{
    var code = HsiaoCode.Create(width);
    if (code.CheckBits > 8) throw new InvalidOperationException("Syndrome exceeds proof width.");
    var columns = code.DataColumns.Concat(Enumerable.Range(0, code.CheckBits).Select(i => 1u << i)).ToArray();
    // Each basis syndrome must agree with the row masks used by EncodeCheckBits.
    for (int i = 0; i < width; i++)
        if (code.EncodeCheckBits(1UL << i) != columns[i]) throw new InvalidOperationException("Wrong matrix transpose");
    var terms = columns.Select(c => $"#x{c:X2}").ToArray();
    Check($"Hsiao {width}", $"(and (distinct {string.Join(" ", terms)}) {string.Join(" ", terms.Select(t => $"(= {Odd(t)} #b1)"))})");
    for (int i = 0; i < code.TotalBits; i++)
    for (int j = i; j < code.TotalBits; j++)
    {
        // Equal indices designate one flip. OR avoids cancelling that flip.
        ulong data = (i < width ? 1UL << i : 0) | (j < width ? 1UL << j : 0);
        uint parity = (i >= width ? 1u << (i-width) : 0) | (j >= width ? 1u << (j-width) : 0);
        var d = code.Decode(data, parity);
        if (i == j ? (!d.SingleBitError || d.DoubleBitError || d.CorrectedData != 0 || d.CorrectedCheckBits != 0)
                   : (d.SingleBitError || !d.DoubleBitError))
            throw new InvalidOperationException($"Decoder mismatch at {width}/{i}/{j}");
        faults++;
    }
}
var path = Path.Combine(args[0], "registers.smt2");
File.WriteAllText(path, smt.ToString());
using var solver = Process.Start(new ProcessStartInfo("z3")
{
    UseShellExecute = false, RedirectStandardOutput = true, ArgumentList = { "-smt2", path }
}) ?? throw new InvalidOperationException("Cannot start Z3");
var answers = solver.StandardOutput.ReadToEnd().Split(['\r','\n'], StringSplitOptions.RemoveEmptyEntries);
solver.WaitForExit();
for (int i = 0; i < Math.Min(answers.Length, claims.Count); i++)
    if (answers[i] != "unsat") throw new InvalidOperationException($"{claims[i]}: {answers[i]} in {path}");
if (solver.ExitCode != 0 || answers.Length != claims.Count)
    throw new InvalidOperationException($"Incomplete Z3 results: {answers.Length} for {claims.Count}");
Console.WriteLine($"{claims.Count} unsat, {layouts} C# layouts, {faults} decoder fault patterns.");
