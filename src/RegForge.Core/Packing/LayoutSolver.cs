using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace RegForge.Core.Packing;

/// <summary>Independent policy classes cannot share words, so their exact minima add.</summary>
internal static class LayoutSolver
{
    internal sealed record Item(PackingField Field, int Word, int Bit);
    internal sealed record Layout(int Count, List<Item> Items);

    internal static Layout Solve(PackingRequest request, int capacity, CancellationToken token)
    {
        using var solver = Process.Start(new ProcessStartInfo("z3")
        {
            ArgumentList = { "-in", "-smt2" },
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        }) ?? throw new IOException("Cannot start Z3.");
        void Stop()
        {
            try { if (!solver.HasExited) solver.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { /* Already exited. */ }
        }
        using var registration = token.Register(Stop);
        var input = solver.StandardInput;
        string Read()
        {
            string? answer = solver.StandardOutput.ReadLine();
            token.ThrowIfCancellationRequested();
            return answer ?? throw new InvalidDataException("Unexpected end of Z3 output.");
        }
        int Number() => int.TryParse(Read(), NumberStyles.None, CultureInfo.InvariantCulture, out int n)
            ? n : throw new InvalidDataException("Invalid Z3 position.");

        var items = new List<Item>();
        int total = 0;
        try
        {
            foreach (var policy in request.Fields.GroupBy(f => f.Policy))
            {
                token.ThrowIfCancellationRequested();
                var fields = policy.ToArray();
                input.WriteLine(Constraints(request, fields, token));
                // All words have identical holes. Number occupied words densely,
                // in first-use order, without eliminating any distinct placement.
                int lower = (int)((fields.Sum(f => (long)f.Width) + capacity - 1) / capacity);
                for (int count = lower; ; count++)
                {
                    if (count > fields.Length)
                        throw new InvalidDataException($"No layout fits the group or reserved bits near {fields[0].Name}.");
                    input.WriteLine($"(push) (assert (< high{fields.Length - 1} {count})) (check-sat)");
                    input.Flush();
                    string status = Read();
                    if (status == "unsat")
                    {
                        input.WriteLine("(pop)");
                        continue;
                    }
                    if (status != "sat")
                        throw new InvalidDataException($"Minimum unresolved by Z3: {status}");
                    var occupied = new ulong[count];
                    var groups = new Dictionary<string, int>();
                    for (int i = 0; i < fields.Length; i++)
                    {
                        input.WriteLine($"(eval w{i}) (eval b{i})");
                        input.Flush();
                        int w = Number(), bit = Number();
                        var f = fields[i];
                        // Check the solution independently with physical bit masks.
                        if (w >= count || bit > request.DataWidth - f.Width || bit % f.Alignment != 0 ||
                            (f.Group != null && !groups.TryAdd(f.Group, w) && groups[f.Group] != w))
                            throw new InvalidDataException($"Invalid placement of {f.Name}.");
                        ulong mask = Mask(bit, f.Width);
                        if ((occupied[w] & mask) != 0 || request.Reserved!.Any(r => (Mask(r.Lsb, r.Width) & mask) != 0))
                            throw new InvalidDataException($"Overlap at {f.Name}.");
                        occupied[w] |= mask;
                        items.Add(new(f, total + w, bit));
                    }
                    if (occupied.Contains(0UL)) throw new InvalidDataException("Nonminimal layout with empty words.");
                    total += count;
                    break;
                }
            }
            input.WriteLine("(exit)");
            input.Close();
            string remainder = solver.StandardOutput.ReadToEnd();
            solver.WaitForExit();
            token.ThrowIfCancellationRequested();
            if (solver.ExitCode != 0 || !string.IsNullOrWhiteSpace(remainder))
                throw new InvalidDataException("Z3 failed or returned unexpected output.");
            return new(total, items);
        }
        catch (IOException) when (token.IsCancellationRequested)
        {
            throw new OperationCanceledException(token);
        }
        finally { Stop(); }
    }

    private static ulong Mask(int bit, int width) => (ulong.MaxValue >> (64 - width)) << bit;

    private static string Constraints(PackingRequest request, PackingField[] fields, CancellationToken token)
    {
        // Only integer indices and validated numeric constants enter SMT-LIB.
        var s = new StringBuilder("(reset)\n(set-logic QF_LIA)\n");
        for (int i = 0; i < fields.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var f = fields[i];
            s.AppendLine($"(declare-const w{i} Int) (declare-const b{i} Int) (declare-const high{i} Int)");
            s.AppendLine($"(assert (and (<= 0 b{i}) (<= b{i} {request.DataWidth - f.Width}) (= (mod b{i} {f.Alignment}) 0)))");
            if (i == 0) s.AppendLine("(assert (and (= w0 0) (= high0 0)))");
            else
            {
                s.AppendLine($"(assert (and (<= 0 w{i}) (<= w{i} (+ high{i-1} 1))))");
                s.AppendLine($"(assert (= high{i} (ite (> w{i} high{i-1}) w{i} high{i-1})))");
            }
            foreach (var r in request.Reserved!)
                s.AppendLine($"(assert (or (<= (+ b{i} {f.Width}) {r.Lsb}) (>= b{i} {r.Lsb+r.Width})))");
            for (int j = 0; j < i; j++)
            {
                if (f.Group != null && f.Group == fields[j].Group)
                    s.AppendLine($"(assert (= w{i} w{j}))");
                s.AppendLine($"(assert (or (distinct w{i} w{j}) (<= (+ b{i} {f.Width}) b{j}) (<= (+ b{j} {fields[j].Width}) b{i})))");
            }
        }
        return s.ToString();
    }
}
