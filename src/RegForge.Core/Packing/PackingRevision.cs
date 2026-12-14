using RegForge.Core.Analysis;
using RegForge.Core.Model;

namespace RegForge.Core.Packing;

/// <summary>Translate a reviewed register model into physical positions. New packed fields
/// are identified by region and field, independently of a previous register number.</summary>
internal sealed class PackingRevision(RegisterBlock original, bool preserve)
{
    internal bool Preserve => preserve;
    internal int Matches { get; private set; }

    internal PriorField[]? Prior(PackingRequest request, ulong start, ulong stride)
    {
        if (original.DataWidth != request.DataWidth || original.AddrStride != stride)
            throw new ArgumentException("Previous map must use the same bus width and stride.");
        var positions = new List<PriorField>();
        string prefix = request.Name + "_";
        foreach (var row in original.Registers.Where(r => r.Name.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(r.Name.AsSpan(prefix.Length), out int index) && index >= 0))
        {
            int? address = null;
            if (row.Offset >= start && (row.Offset - start) % stride == 0 &&
                (row.Offset - start) / stride <= (ulong)request.LastWord)
                address = checked((int)((row.Offset - start) / stride));
            foreach (var field in row.Fields)
            {
                if (!request.Fields.Any(f => f.Name == field.Name)) continue;
                positions.Add(new(field.Name, address, field.Lsb, field.Width));
                Matches++;
            }
        }
        return positions.Count == 0 ? null : positions.ToArray();
    }

    internal string? Check(RegisterBlock updated)
    {
        if (Matches == 0 || original.Name != updated.Name)
            return "Baseline block or packed region identities do not match.";
        if (!Preserve) return null;
        var difference = SpecDiffAnalyzer.Compare(original, updated);
        var changed = difference.Changes.FirstOrDefault(c => c.Severity != ChangeSeverity.NonBreaking);
        if (changed != null) return $"ABI preservation failed at {changed.Target}: {changed.Message}";
        if (original.AddrWidth != updated.AddrWidth || original.Reset != updated.Reset)
            return "Address width or reset changed.";
        foreach (var clock in original.ClockDomains)
            if (!updated.ClockDomains.Any(d => d.Name == clock.Name && d.ResetName == clock.ResetName &&
                d.FreqMhz == clock.FreqMhz)) return $"Clock contract changed at {clock.Name}.";
        foreach (var reg in original.Registers)
        {
            var next = updated.Registers.FirstOrDefault(r => r.Name == reg.Name);
            if (next == null || reg.Offset != next.Offset || reg.Width != next.Width || reg.Kind != next.Kind ||
                reg.ClockDomain != next.ClockDomain || reg.CdcKind != next.CdcKind || reg.CdcStages != next.CdcStages ||
                reg.MemDepth != next.MemDepth || reg.AliasOf != next.AliasOf || reg.IsExternal != next.IsExternal ||
                reg.MailboxGroup != next.MailboxGroup || reg.IsIrqRegister != next.IsIrqRegister ||
                reg.Hardening != next.Hardening || reg.WriteMask != next.WriteMask)
                return $"Register contract changed at {reg.Name}.";
            foreach (var field in reg.Fields)
            {
                var current = next.Fields.FirstOrDefault(f => f.Name == field.Name);
                if (current == null || field.HwAccess != current.HwAccess || field.Access != current.Access ||
                    field.Width != current.Width || field.Lsb != current.Lsb || field.ResetValue != current.ResetValue ||
                    field.EnumType != current.EnumType || field.SwStrobe != current.SwStrobe)
                    return $"Field contract changed at {reg.Name}.{field.Name}.";
            }
        }
        return null;
    }
}
