using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace RegForge.Core.Model;

/// <summary>An address-ordered same-clock sequence. Reads capture at index zero and writes commit at the last index.</summary>
internal sealed record WordSequence(string Name, bool Commit, RegisterDef[] Words)
{
    internal string Id => "seq_" + Name.ToLowerInvariant();
}

/// <summary>Lower logical registers to physical words using the same rules in both native frontends.</summary>
public static class WideRegisters
{
    /// <summary>Bound logical expansion. Bus width remains between four and 64 bits.</summary>
    public const int MaximumBits = 65536;

    /// <summary>Validate a logical register and slice fields and resets into address order before DRC.</summary>
    public static List<RegisterDef> Split(RegisterBlock block, RegisterDef source, List<Diagnostic> errors)
    {
        List<RegisterDef> Error(string detail)
        {
            errors.Add(new(DiagnosticSeverity.Error, "RF_WIDE", $"{source.Name}: {detail}", source.Span));
            return [];
        }
        int dw = block.DataWidth;
        if (dw is < 4 or > 64 || source.Width <= dw || source.Width > MaximumBits || source.Fields.Count == 0)
            return Error("Invalid logical width, bus width or missing fields.");
        if (source.ReadWhen != null || source.WriteWhen != null || source.IndexedBank != null || source.IndexBy != null)
            return Error("Guarded and indexed accesses require an ordinary single bus word.");
        if (source.IsExternal || source.IsIrqRegister || source.AliasOf != null || source.MailboxGroup != null ||
            source.Kind != RegisterKind.Standard || source.WriteMask != WriteMaskMode.ByteStrobe)
            return Error("Wide declarations require ordinary registers with byte strobes.");
        int words = (source.Width + dw - 1) / dw;
        if ((UInt128)source.Offset + (UInt128)words * block.AddrStride > ulong.MaxValue)
            return Error("Wide address span overflows.");

        var result = new List<RegisterDef>(words);
        for (int index = 0; index < words; index++)
        {
            int logical = block.Endian == Endianness.Big ? words - 1 - index : index;
            int low = logical * dw, high = Math.Min(source.Width - 1, low + dw - 1);
            result.Add(new RegisterDef
            {
                Name = $"{source.Name}_W{index}", Offset = source.Offset + (ulong)index * block.AddrStride, Width = dw,
                Description = $"{source.Description} (Wide {source.Width}-bit word {index}: bits [{high}:{low}])".Trim(),
                Hardening = source.Hardening, Scrub = source.Scrub, ScrubMode = source.ScrubMode,
                ScrubPeriod = source.ScrubPeriod, LockName = source.LockName, ClockDomain = source.ClockDomain,
                CdcKind = source.CdcKind, CdcStages = source.CdcStages, WideGroup = source.Name,
                WideWordIndex = index, WideTotalBits = source.Width, Span = source.Span,
                CommitGroup = source.CommitGroup, SnapshotGroup = source.SnapshotGroup
            });
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in source.Fields)
        {
            if (!names.Add(field.Name) || field.Lsb < 0 || field.Msb >= source.Width || field.Msb < field.Lsb)
                return Error($"Duplicate or out-of-range field {field.Name}.");
            if (field.HasPhysicalConversion || field.IsSigned || field.EnumType != null || field.MinValue != null ||
                field.MaxValue != null || field.SwStrobe || field.Units != null || field.CalibrationLut.Count != 0 ||
                field.PhysOffset != null || field.PhysMin != null || field.PhysMax != null)
                return Error($"Field {field.Name} has metadata which cannot be split safely.");
            BigInteger reset = field.ResetValue;
            if (field.WideResetHex is string hex)
            {
                string digits = hex.Replace("_", "");
                // BigInteger hex parsing uses two's complement. Prefix a sign-preserving zero.
                if (digits.Length < 3 || digits.Length > 2 + MaximumBits / 4 ||
                    !digits.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ||
                    !BigInteger.TryParse("0" + digits[2..], NumberStyles.AllowHexSpecifier,
                        CultureInfo.InvariantCulture, out reset))
                    return Error($"Invalid unsigned hexadecimal reset for {field.Name}.");
            }
            if (reset.GetBitLength() > field.Width)
                return Error($"Reset of {field.Name} exceeds its logical width.");
            for (int logical = field.Lsb / dw; logical <= field.Msb / dw; logical++)
            {
                int index = block.Endian == Endianness.Big ? words - 1 - logical : logical;
                int low = logical * dw, high = Math.Min(source.Width - 1, low + dw - 1);
                int first = Math.Max(low, field.Lsb), last = Math.Min(high, field.Msb);
                int lsb = first - low, msb = last - low;
                ulong slice = (ulong)((reset >> (first - field.Lsb)) & ((BigInteger.One << (msb - lsb + 1)) - 1));
                bool legacy = source.Fields.Count == 1 && field.Lsb == 0 && field.Msb == source.Width - 1;
                result[index].Fields.Add(new FieldDef
                {
                    Name = legacy ? $"WORD{index}" : field.Name,
                    Lsb = lsb, Msb = msb, DeclaredHigh = block.BitOrder == BitOrder.Msb0 ? dw - 1 - msb : msb,
                    DeclaredLow = block.BitOrder == BitOrder.Msb0 ? dw - 1 - lsb : lsb,
                    ResetValue = slice, Access = field.Access, HwAccess = field.HwAccess, Span = field.Span,
                    SwPrecedence = field.SwPrecedence, Format = field.Format,
                    Description = legacy ? $"Bits [{high}:{low}] of {source.Width}-bit register {source.Name}."
                        : $"{field.Description} (logical bits [{last}:{first}])".Trim()
                });
            }
        }
        if (result.Any(r => r.Fields.Count == 0)) return Error("Every word needs a field. Declare reserved words explicitly.");
        return result;
    }

    internal static IEnumerable<WordSequence> Groups(RegisterBlock block) =>
        block.Registers.Where(r => r.CommitGroup != null || r.SnapshotGroup != null)
            .GroupBy(r => r.CommitGroup ?? r.SnapshotGroup!, StringComparer.OrdinalIgnoreCase)
            .Select(g => new WordSequence(g.Key, g.First().CommitGroup != null, g.OrderBy(r => r.Offset).ToArray()));

    internal static void Validate(RegisterBlock block, List<Diagnostic> errors)
    {
        foreach (var sequence in Groups(block))
        {
            if (sequence.Words.Length < 2 || !Regex.IsMatch(sequence.Name, @"\A[A-Za-z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*\z"))
                errors.Add(new(DiagnosticSeverity.Error, "DRC190", "Sequence groups need a legal name and at least two words."));
            foreach (var r in sequence.Words)
            {
                bool unsupported = r.IsExternal || r.IsIrqRegister || r.AliasOf != null ||
                    r.ClockDomain != null || r.CdcKind != CdcKind.None || r.MailboxGroup != null || r.LockName != null ||
                    r.BankName != null || r.Kind != RegisterKind.Standard || r.Hardening != HardeningKind.None ||
                    r.WriteMask != WriteMaskMode.ByteStrobe || r.IsAutoGenerated ||
                    (r.CommitGroup != null) == (r.SnapshotGroup != null) || (r.CommitGroup != null) != sequence.Commit ||
                    block.Registers.Any(a => r.Name.Equals(a.AliasOf, StringComparison.OrdinalIgnoreCase));
                if (unsupported || r.Fields.Any(f => f.SwStrobe || f.HasPhysicalConversion || (sequence.Commit
                    ? f.Access != FieldAccess.Rw || f.HwAccess is not (HwAccess.Read or HwAccess.None)
                    : f.Access != FieldAccess.Ro || f.HwAccess != HwAccess.Write)))
                    errors.Add(new(DiagnosticSeverity.Error, "DRC191",
                        $"Invalid sequence member {r.Name}. Use ordinary same-clock RW storage for commits or live RO inputs for snapshots.", r.Span));
            }
        }
    }
}
