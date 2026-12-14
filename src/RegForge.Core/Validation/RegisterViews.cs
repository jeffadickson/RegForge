using RegForge.Core.Model;

namespace RegForge.Core.Validation;

/// <summary>Resolve alternate addresses to one backing register before hashing and emission.</summary>
internal static class RegisterViews
{
    // Use a fixed grammar. Free-form HDL snippets or expressions with side effects
    // would give different semantics in software, VHDL and SystemVerilog.
    internal static void BindConditions(RegisterBlock block, List<Diagnostic> diagnostics)
    {
        const string number = @"(?:0[xX][a-fA-F0-9]+|[0-9]+)";
        const string grammar = @"\A\s*(\w+)\.(\w+)\s*(?:&\s*(" + number + @")\s*)?(==|!=)\s*(" + number + @")\s*\z";
        static bool Number(string value, out ulong n) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? ulong.TryParse(value.AsSpan(2), System.Globalization.NumberStyles.HexNumber, null, out n)
            : ulong.TryParse(value, out n);

        foreach (var reg in block.Registers)
        {
            AccessCondition? Resolve(string? expression)
            {
                if (expression == null) return null;
                var match = System.Text.RegularExpressions.Regex.Match(expression, grammar);
                var source = block.Registers.FirstOrDefault(r => r.Name.Equals(match.Groups[1].Value, StringComparison.OrdinalIgnoreCase));
                var field = source?.Fields.FirstOrDefault(f => f.Name.Equals(match.Groups[2].Value, StringComparison.OrdinalIgnoreCase));
                ulong mask = field?.RawMask ?? 0;
                // A plain, unguarded local RW word provides a stable, acyclic source.
                if (!match.Success || !Eligible(reg) || source == null || !Eligible(source) ||
                    source == reg || source.AliasOf != null || source.ReadWhen != null || source.WriteWhen != null ||
                    field == null || field.Access != FieldAccess.Rw || field.HwAccess != HwAccess.Read ||
                    match.Groups[3].Success && !Number(match.Groups[3].Value, out mask) ||
                    mask == 0 || mask > field.RawMask || !Number(match.Groups[5].Value, out ulong expected) ||
                    (expected & ~mask) != 0)
                {
                    diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "DRC085",
                        $"Invalid local access predicate '{expression}' on {reg.Name}. Use REGISTER.FIELD [& mask] == value or != value.",
                        reg.Span));
                    return null;
                }
                return new(source.Name, source.Offset, mask << field.Lsb, expected << field.Lsb, match.Groups[4].Value == "!=");
            }
            reg.ReadCondition = Resolve(reg.ReadWhen);
            reg.WriteCondition = Resolve(reg.WriteWhen);
        }
    }

    internal static void NormalizeAliases(RegisterBlock block, List<Diagnostic> diagnostics)
    {
        foreach (var view in block.Registers.Where(r => !string.IsNullOrEmpty(r.AliasOf)))
        {
            var target = block.Registers.FirstOrDefault(r => r.Name.Equals(view.AliasOf, StringComparison.OrdinalIgnoreCase));
            // DRC035 through DRC037 already identify absent targets, self references and chains.
            if (target == null || target.AliasOf != null) continue;
            if (!Eligible(target) || !Eligible(view) || target.Width != view.Width ||
                view.ReadWhen != null || view.WriteWhen != null ||
                view.IsIrqRegister || view.LockName != null && !string.Equals(view.LockName, target.LockName, StringComparison.OrdinalIgnoreCase) ||
                view.WriteMask != WriteMaskMode.ByteStrobe && view.WriteMask != target.WriteMask ||
                view.Hardening != HardeningKind.None && view.Hardening != target.Hardening ||
                view.Scrub && !target.Scrub ||
                !view.Fields.All(f => target.Fields.Any(t => Matches(f, t))))
            {
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "DRC084",
                    $"Alias {view.Name} must describe a compatible local standard register and inherit {target.Name}'s policy.",
                    view.Span));
                continue;
            }

            // Omitted fields are not a read or write mask. The full target word,
            // including pulse fields, is visible to every alias in hardware.
            view.AliasOf = target.Name;
            view.LockName = target.LockName;
            view.ReadCondition = target.ReadCondition;
            view.WriteCondition = target.WriteCondition;
            view.WriteMask = target.WriteMask;
            view.Hardening = target.Hardening;
            view.Scrub = target.Scrub;
            view.ScrubMode = target.ScrubMode;
            view.ScrubPeriod = target.ScrubPeriod;
            view.Fields.Clear();
            view.Fields.AddRange(target.Fields);
        }
    }

    // Each selection must be a one-to-one mapping to a plain stored RW word.
    // In particular, groups with multiple words per index cannot serve as a bank.
    internal static void BindBanks(RegisterBlock block, List<Diagnostic> diagnostics)
    {
        static bool Plain(RegisterDef word) => Local(word) && word.AliasOf == null &&
            word.LockName == null && word.ReadWhen == null && word.WriteWhen == null &&
            !word.IsIrqRegister && !word.Scrub && word.Hardening == HardeningKind.None &&
            word.WriteMask == WriteMaskMode.ByteStrobe && word.Fields.Count > 0 &&
            word.Fields.All(f => f.Access == FieldAccess.Rw && f.HwAccess == HwAccess.Read);

        foreach (var port in block.Registers)
        {
            port.Indirect = null;
            if (port.IndexBy == null && port.IndexedBank == null) continue;
            string[] path = (port.IndexBy ?? "").Split('.');
            var selector = block.Registers.FirstOrDefault(r => r.Name.Equals(path[0], StringComparison.OrdinalIgnoreCase));
            var field = selector?.Fields.FirstOrDefault();
            var bank = block.Registers.Where(r => r.BankName != null &&
                r.BankName.Equals(port.IndexedBank, StringComparison.OrdinalIgnoreCase)).OrderBy(r => r.BankIndex).ToArray();
            ulong stride = bank.Length > 1 && bank[1].Offset > bank[0].Offset ? bank[1].Offset - bank[0].Offset : 0;
            if (!Plain(port) || port.BankName != null || port.Width != block.DataWidth ||
                string.IsNullOrWhiteSpace(port.IndexedBank) || path.Length != 2 ||
                selector == null || !Plain(selector) || selector.BankName != null || selector.IndexedBank != null ||
                selector.Fields.Count != 1 || field == null || !field.Name.Equals(path[1], StringComparison.OrdinalIgnoreCase) ||
                stride == 0 || (ulong)(bank.Length - 1) > field.RawMask || field.ResetValue >= (ulong)bank.Length ||
                !bank.Select((word, i) => Plain(word) && word.BankIndex == i && word.Width == port.Width &&
                    !block.Registers.Any(r => word.Name.Equals(r.AliasOf, StringComparison.OrdinalIgnoreCase)) &&
                    (i == 0 || word.Offset > bank[i - 1].Offset && word.Offset - bank[i - 1].Offset == stride) &&
                    word.Fields.Count == port.Fields.Count && port.Fields.All(f => word.Fields.Any(t => Matches(f, t) && Matches(t, f))))
                    .All(valid => valid))
            {
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "DRC086",
                    $"Invalid indexed access {port.Name}. Require a dedicated RW selector and matching plain RW bank with consecutive indices.",
                    port.Span));
                continue;
            }
            port.Indirect = new(selector.Name, selector.Offset, field.RawMask << field.Lsb, field.Lsb,
                bank[0].Offset, stride, bank.Length);
        }
    }

    private static bool Eligible(RegisterDef r) =>
        r.IndexedBank == null && r.IndexBy == null && Local(r);

    private static bool Local(RegisterDef r) =>
        r.Kind == RegisterKind.Standard && !r.IsAutoGenerated && !r.IsLockRegister && !r.IsExternal &&
        r.ClockDomain == null && !r.UsesCdc && r.WideGroup == null && r.MailboxGroup == null &&
        r.CommitGroup == null && r.SnapshotGroup == null;

    private static bool Matches(FieldDef field, FieldDef target) =>
        field.Name.Equals(target.Name, StringComparison.OrdinalIgnoreCase) &&
        field.Lsb == target.Lsb && field.Msb == target.Msb && field.Access == target.Access &&
        field.HwAccess == target.HwAccess && field.ResetValue == target.ResetValue &&
        (field.EnumType == null || field.EnumType == target.EnumType) &&
        (!field.HasPhysicalConversion || field.CalibrationDescription() == target.CalibrationDescription());
}
