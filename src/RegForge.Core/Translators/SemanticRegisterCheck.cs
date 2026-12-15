using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>Checks physical leaves independently of source order and target serialization.</summary>
public static class SemanticRegisterCheck
{
    internal static string Identifier(string value)
    {
        if (!Regex.IsMatch(value, @"\A[A-Za-z_][A-Za-z0-9_]*\z"))
            throw new InvalidDataException($"Invalid register identifier '{value}'.");
        return value;
    }

    /// <summary>Check addresses in bytes, never array indices or addressable units.</summary>
    public static void Validate(ExchangeMap map)
    {
        var block = map.Block;
        Identifier(block.Name);
        if (block.DataWidth is < 4 or > 64 || block.Registers.Count is 0 or > 65536)
            throw new InvalidDataException("Missing registers or unsupported map dimensions.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var scopes = new Dictionary<string, MapScope>(StringComparer.OrdinalIgnoreCase);
        ulong end = 0;
        foreach (var r in block.Registers.OrderBy(x => x.Offset))
        {
            if (!names.Add(Identifier(r.Name)) || r.Offset < end || r.Width is < 1 or > 64 || r.Fields.Count == 0)
                throw new InvalidDataException($"Overlapping, duplicate, empty or oversized register '{r.Name}'.");
            end = checked(r.Offset + (ulong)((r.Width + 7) / 8));
            string parent = "";
            foreach (var scope in map.PathOf(r).Parents)
            {
                Identifier(scope.Name);
                parent += "." + scope.Name;
                if (scopes.TryGetValue(parent, out var previous) && previous != scope)
                    throw new InvalidDataException($"Conflicting scope {parent}.");
                if (scope.Range is { } n && (n == 0 || (UInt128)scope.Base + n > (UInt128)ulong.MaxValue + 1))
                    throw new InvalidDataException($"Invalid range for {parent}.");
                scopes[parent] = scope;
                if (scope.Base > r.Offset || scope.Range is { } range && end - scope.Base > range)
                    throw new InvalidDataException($"{r.Name} is outside {scope.Name}.");
            }
            ulong bits = 0;
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in r.Fields)
            {
                if (!fields.Add(Identifier(f.Name)) || f.Lsb < 0 || f.Msb < f.Lsb || f.Msb >= r.Width ||
                    (bits & f.Mask) != 0 || (f.ResetOrUnknown is ulong reset && (reset & ~f.RawMask) != 0))
                    throw new InvalidDataException($"Invalid field '{r.Name}.{f.Name}', overlap or reset.");
                bits |= f.Mask;
            }
        }
    }

    /// <summary>Compare a decoded map with the original. Names match case-insensitively.</summary>
    public static IReadOnlyList<TranslationLoss> Compare(ExchangeMap before, ExchangeMap after)
    {
        List<TranslationLoss> differences = [];
        void Check(string path, string property, object? source, object? target)
        {
            if (!Equals(source, target)) differences.Add(new(path, property, source?.ToString() ?? "<missing>", target?.ToString() ?? "<missing>"));
        }
        static string Path(ExchangeMap map, RegisterDef r)
        {
            var p = map.PathOf(r);
            return string.Join(".", p.Parents.Select(x => $"{x.Name}@{x.Base:X}").Append(p.Name));
        }
        var src = before.Block;
        var dst = after.Block;
        Check(src.Name, "data_width", src.DataWidth, dst.DataWidth);
        Check(src.Name, "endian", src.Endian, dst.Endian);
        Check(src.Name, "bus_endian", src.BusEndian, dst.BusEndian);
        Check(src.Name, "bit_order", src.BitOrder, dst.BitOrder);
        Check(src.Name, "auto_health", src.AutoHealth, dst.AutoHealth);
        Check(src.Name, "enums", src.Enums.Count, dst.Enums.Count);
        Check(src.Name, "locks", src.Locks.Count, dst.Locks.Count);
        Check(src.Name, "register_count", src.Registers.Count, dst.Registers.Count);
        var registers = dst.Registers.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var r in src.Registers)
        {
            if (!registers.TryGetValue(r.Name, out var other))
            {
                Check(r.Name, "register", r.Name, null);
                continue;
            }
            Check(r.Name, "path", Path(before, r), Path(after, other));
            Check(r.Name, "offset", r.Offset, other.Offset);
            Check(r.Name, "width", r.Width, other.Width);
            Check(r.Name, "kind", r.Kind, other.Kind);
            Check(r.Name, "external", r.IsExternal, other.IsExternal);
            Check(r.Name, "write_mask", r.WriteMask, other.WriteMask);
            Check(r.Name, "scrub", r.Scrub, other.Scrub);
            Check(r.Name, "alias", r.AliasOf, other.AliasOf);
            Check(r.Name, "read_when", r.ReadWhen, other.ReadWhen);
            Check(r.Name, "write_when", r.WriteWhen, other.WriteWhen);
            Check(r.Name, "indexed_bank", r.IndexedBank, other.IndexedBank);
            Check(r.Name, "index_by", r.IndexBy, other.IndexBy);
            Check(r.Name, "bank_name", r.BankName, other.BankName);
            Check(r.Name, "bank_index", r.BankIndex, other.BankIndex);
            Check(r.Name, "lock", r.LockName, other.LockName);
            Check(r.Name, "clock", r.ClockDomain, other.ClockDomain);
            Check(r.Name, "cdc", r.CdcKind, other.CdcKind);
            Check(r.Name, "hardening", r.Hardening, other.Hardening);
            Check(r.Name, "irq", r.IsIrqRegister, other.IsIrqRegister);
            Check(r.Name, "cdc_stages", r.CdcStages, other.CdcStages);
            Check(r.Name, "mailbox", r.MailboxGroup, other.MailboxGroup);
            Check(r.Name, "mailbox_commit", r.MailboxCommit, other.MailboxCommit);
            Check(r.Name, "memory_depth", r.MemDepth, other.MemDepth);
            Check(r.Name, "wide_group", r.WideGroup, other.WideGroup);
            Check(r.Name, "wide_bits", r.WideTotalBits, other.WideTotalBits);
            Check(r.Name, "wide_index", r.WideWordIndex, other.WideWordIndex);
            Check(r.Name, "commit_group", r.CommitGroup, other.CommitGroup);
            Check(r.Name, "snapshot_group", r.SnapshotGroup, other.SnapshotGroup);
            Check(r.Name, "field_count", r.Fields.Count, other.Fields.Count);
            var fields = other.Fields.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var f in r.Fields)
            {
                string path = r.Name + "." + f.Name;
                if (!fields.TryGetValue(f.Name, out var actual))
                {
                    Check(path, "field", f.Name, null);
                    continue;
                }
                Check(path, "mask", f.Mask, actual.Mask);
                Check(path, "reset", (object?)f.ResetOrUnknown ?? "x", (object?)actual.ResetOrUnknown ?? "x");
                Check(path, "sw", f.Access, actual.Access);
                Check(path, "hw", f.HwAccess, actual.HwAccess);
                Check(path, "strobe", f.SwStrobe, actual.SwStrobe);
                Check(path, "precedence", f.SwPrecedence, actual.SwPrecedence);
                Check(path, "enum", f.EnumType, actual.EnumType);
                Check(path, "conversion", f.CalibrationDescription(), actual.CalibrationDescription());
            }
        }
        return differences;
    }
}
