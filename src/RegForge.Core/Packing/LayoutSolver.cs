using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace RegForge.Core.Packing;

/// <summary>Independent policy classes cannot share words, so their exact minima add.</summary>
internal static class LayoutSolver
{
    internal sealed record Item(PackingField Field, int Word, int Bit);
    internal sealed record Layout(int Count, List<Item> Items)
    {
        internal long Probes { get; init; }
    }

    internal static Layout Solve(PackingRequest request, int capacity, CancellationToken token, Layout? incumbent = null)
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
        int total = 0, next = 0;
        // Pinned addresses belong to their policy even before that policy is solved.
        var fixedWords = request.Fields.Select(f => f.Word).OfType<int>().ToHashSet();
        try
        {
            if (incumbent != null)
            {
                // First validate the proposed assignment, then ask if a strictly
                // smaller lexicographic score exists anywhere in the physical domain.
                var labels = PhysicalPacking.Words(request);
                input.WriteLine(Constraints(request, request.Fields, labels, token, physical: true));
                string sum = string.Join(" ", labels.Select(w => $"(ite (or {string.Join(" ", Enumerable.Range(0, request.Fields.Length).Select(i => $"(= w{i} {w})"))}) 1 0)"));
                input.WriteLine($"(define-fun used () Int (+ 0 {sum}))");
                var penalties = new List<string>();
                int moved = 0;
                foreach (var old in request.Previous ?? [])
                {
                    int i = Array.FindIndex(request.Fields, f => f.Name == old.Name);
                    var item = incumbent.Items[i];
                    if (old.Word != item.Word || old.Bit != item.Bit || old.Width != item.Field.Width) moved++;
                    penalties.Add(old.Width != request.Fields[i].Width || old.Word == null
                        ? "1" : $"(ite (and (= w{i} {old.Word}) (= b{i} {old.Bit})) 0 1)");
                }
                input.WriteLine($"(define-fun moved () Int (+ 0 0 {string.Join(" ", penalties)}))");
                if (request.Preserve) input.WriteLine("(assert (= moved 0))");
                int splits = incumbent.Items.Where(x => x.Field.Soft).GroupBy(x => (x.Field.Policy, x.Field.Group))
                    .Count(g => g.Select(x => x.Word).Distinct().Count() > 1);
                input.WriteLine("(push)");
                for (int i = 0; i < incumbent.Items.Count; i++)
                {
                    var point = incumbent.Items[i];
                    input.WriteLine($"(assert (and (= w{i} {point.Word}) (= b{i} {point.Bit})))");
                }
                input.WriteLine($"(assert (and (= moved {moved}) (= used {incumbent.Count}) (= splits {splits}))) (check-sat)");
                input.Flush();
                if (Read() != "sat") throw new InvalidDataException("Z3 rejected the physical assignment or score.");
                input.WriteLine($"(pop) (assert (or (< moved {moved}) (and (= moved {moved}) (< used {incumbent.Count})) " +
                    $"(and (= moved {moved}) (= used {incumbent.Count}) (< splits {splits})))) (check-sat)");
                input.Flush();
                if (Read() != "unsat") throw new InvalidDataException("Z3 did not confirm the physical minimum.");
                input.WriteLine("(exit)");
                input.Close();
                string tail = solver.StandardOutput.ReadToEnd();
                solver.WaitForExit();
                token.ThrowIfCancellationRequested();
                if (solver.ExitCode != 0 || !string.IsNullOrWhiteSpace(tail))
                    throw new InvalidDataException("Unexpected physical verification result.");
                return incumbent;
            }
            foreach (var policy in request.Fields.GroupBy(f => f.Policy))
            {
                token.ThrowIfCancellationRequested();
                var fields = policy.ToArray();
                var anchors = fields.Select(f => f.Word).OfType<int>().Distinct().Order().ToArray();
                input.WriteLine(Constraints(request, fields, anchors, token));
                // Anchor labels are fixed. Only interchangeable free labels follow first-use order.
                int lower = LowerBound(fields, capacity);
                int preferences = fields.Where(f => f.Soft).Select(f => f.Group).Distinct().Count();
                int count = lower;
                for (int splits = 0; ; splits++)
                {
                    if (splits > preferences) { count++; splits = 0; }
                    if (count > fields.Length)
                        throw new InvalidDataException($"No layout fits the group or reserved bits near {fields[0].Name}.");
                    input.WriteLine($"(push) (assert (< high{fields.Length - 1} {count})) (assert (<= splits {splits})) (check-sat)");
                    input.Flush();
                    string status = Read();
                    if (status == "unsat")
                    {
                        input.WriteLine("(pop)");
                        continue;
                    }
                    if (status != "sat")
                        throw new InvalidDataException($"Minimum unresolved by Z3: {status}");
                    var physical = anchors.ToList();
                    while (physical.Count < count)
                    {
                        while (fixedWords.Contains(next)) next++;
                        physical.Add(next++);
                    }
                    var occupied = new ulong[count];
                    var groups = new Dictionary<string, int>();
                    for (int i = 0; i < fields.Length; i++)
                    {
                        input.WriteLine($"(eval w{i}) (eval b{i})");
                        input.Flush();
                        int w = Number(), bit = Number();
                        var f = fields[i];
                        // Check the solution independently with physical bit masks.
                        if (w >= count || (f.Word.HasValue && physical[w] != f.Word) ||
                            (f.Bit.HasValue && bit != f.Bit) || bit > request.DataWidth - f.Width || bit % f.Alignment != 0 ||
                            (f.Atomic != null && !groups.TryAdd(f.Atomic, w) && groups[f.Atomic] != w))
                            throw new InvalidDataException($"Invalid placement of {f.Name}.");
                        ulong mask = Mask(bit, f.Width);
                        if ((occupied[w] & mask) != 0 || request.Reserved!.Any(r => (Mask(r.Lsb, r.Width) & mask) != 0))
                            throw new InvalidDataException($"Overlap at {f.Name}.");
                        occupied[w] |= mask;
                        items.Add(new(f, physical[w], bit));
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

    internal static int LowerBound(PackingField[] fields, int capacity) =>
        Math.Max(fields.Select(f => f.Word).OfType<int>().Distinct().Count(),
            (int)((fields.Sum(f => (long)f.Width) + capacity - 1) / capacity));

    internal static ulong Mask(int bit, int width) => (ulong.MaxValue >> (64 - width)) << bit;

    private static string Constraints(PackingRequest request, PackingField[] fields, int[] anchors, CancellationToken token, bool physical = false)
    {
        // Only integer indices and validated numeric constants enter SMT-LIB.
        var s = new StringBuilder("(reset)\n(set-logic QF_LIA)\n");
        for (int i = 0; i < fields.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var f = fields[i];
            s.AppendLine($"(declare-const w{i} Int) (declare-const b{i} Int) (declare-const high{i} Int)");
            s.AppendLine($"(assert (and (<= 0 b{i}) (<= b{i} {request.DataWidth - f.Width}) (= (mod b{i} {f.Alignment}) 0)))");
            if (f.Bit is int bit) s.AppendLine($"(assert (= b{i} {bit}))");
            if (f.Word is int word) s.AppendLine($"(assert (= w{i} {(physical ? word : Array.IndexOf(anchors, word))}))");
            if (physical)
                s.AppendLine($"(assert (or {string.Join(" ", anchors.Select(n => $"(= w{i} {n})"))}))");
            else if (i == 0)
            {
                int n = anchors.Length;
                s.AppendLine($"(assert (and (<= 0 w0) (<= w0 {n}) (= high0 (ite (= w0 {n}) {n} {Math.Max(0, n-1)}))))");
            }
            else
            {
                s.AppendLine($"(assert (and (<= 0 w{i}) (<= w{i} (+ high{i-1} 1))))");
                s.AppendLine($"(assert (= high{i} (ite (> w{i} high{i-1}) w{i} high{i-1})))");
            }
            foreach (var r in request.Reserved!)
            {
                string other = r.Word == null ? "" : $"(distinct w{i} {r.Word}) ";
                s.AppendLine($"(assert (or {other}(<= (+ b{i} {f.Width}) {r.Lsb}) (>= b{i} {r.Lsb+r.Width})))");
            }
            for (int j = 0; j < i; j++)
            {
                if (f.Atomic != null && f.Atomic == fields[j].Atomic)
                {
                    s.AppendLine($"(assert (= w{i} w{j}))");
                    if (f.Rules?.Ordered == true) s.AppendLine($"(assert (< b{j} b{i}))");
                }
                else if (f.Policy != fields[j].Policy || f.Rules?.Exclusive == true || fields[j].Rules?.Exclusive == true)
                    s.AppendLine($"(assert (distinct w{i} w{j}))");
                s.AppendLine($"(assert (or (distinct w{i} w{j}) (<= (+ b{i} {f.Width}) b{j}) (<= (+ b{j} {fields[j].Width}) b{i})))");
            }
        }
        // One envelope per gapless group. Non-overlap and total width force exact coverage.
        var penalties = new List<string>();
        foreach (var g in Enumerable.Range(0, fields.Length).Where(i => fields[i].Group != null)
            .GroupBy(i => (fields[i].Policy, fields[i].Group)))
        {
            int first = g.First();
            if (fields[first].Rules?.Contiguous == true)
            {
                int width = g.Sum(i => fields[i].Width);
                s.AppendLine($"(declare-const lo{first} Int)");
                foreach (int i in g)
                    s.AppendLine($"(assert (and (<= lo{first} b{i}) (<= (+ b{i} {fields[i].Width}) (+ lo{first} {width}))))");
            }
            if (fields[first].Soft && g.Count() > 1)
                penalties.Add($"(ite (= {string.Join(" ", g.Select(i => $"w{i}"))}) 0 1)");
        }
        string cost = penalties.Count == 0 ? "0" : $"(+ 0 {string.Join(" ", penalties)})";
        s.AppendLine($"(define-fun splits () Int {cost})");
        return s.ToString();
    }
}
