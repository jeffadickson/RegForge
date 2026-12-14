using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegForge.Hse;

public sealed class RegMapManifest
{
    [JsonPropertyName("schema")] public string Schema { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("version")] public string Version { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("magic_id")] public string MagicIdHex { get; set; } = "";
    [JsonPropertyName("schema_hash")] public string SchemaHashHex { get; set; } = "";
    [JsonPropertyName("schema_hash_u32")] public uint SchemaHash { get; set; }
    [JsonPropertyName("addr_width")] public int AddrWidth { get; set; } = 12;
    [JsonPropertyName("data_width")] public int DataWidth { get; set; } = 32;
    [JsonPropertyName("byte_width")] public int ByteWidth { get; set; } = 4;
    [JsonPropertyName("endian")] public string Endian { get; set; } = "little";
    [JsonPropertyName("bus_endian")] public string BusEndian { get; set; } = "little";
    [JsonPropertyName("bit_order")] public string BitOrder { get; set; } = "lsb0";
    [JsonPropertyName("bit_packing")] public string BitPacking { get; set; } = "packedviews";
    [JsonPropertyName("locks")] public List<LockManifest> Locks { get; set; } = [];
    [JsonPropertyName("enums")] public List<EnumManifest> Enums { get; set; } = [];
    [JsonPropertyName("registers")] public List<RegisterManifest> Registers { get; set; } = [];

    public bool IsBigEndian => Endian.Equals("big", StringComparison.OrdinalIgnoreCase);

    public RegisterManifest GetRegister(string name) =>
        Registers.FirstOrDefault(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Register '{name}' not found in manifest '{Name}'.");

    public LockManifest GetLock(string name) =>
        Locks.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Lock '{name}' not found in manifest '{Name}'.");

    public EnumManifest? FindEnum(string? name) =>
        string.IsNullOrEmpty(name) ? null : Enums.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public static RegMapManifest LoadFromFile(string path) => LoadFromJson(File.ReadAllText(path));

    public static RegMapManifest LoadFromJson(string json) =>
        JsonSerializer.Deserialize<RegMapManifest>(json)
        ?? throw new InvalidDataException("Failed to deserialize RegForge .regmap.json manifest.");
}

public sealed class LockManifest
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("offset")] public ulong Offset { get; set; }
    [JsonPropertyName("mode")] public string Mode { get; set; } = "";
    [JsonPropertyName("keys")] public List<ulong> Keys { get; set; } = [];
    [JsonPropertyName("key_width")] public int KeyWidth { get; set; }
    [JsonPropertyName("seq_timeout_cycles")] public ulong SeqTimeoutCycles { get; set; }
    [JsonPropertyName("timeout_cycles")] public ulong TimeoutCycles { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; } = "";
}

public sealed class EnumManifest
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("width")] public int Width { get; set; }
    [JsonPropertyName("entries")] public List<EnumEntryManifest> Entries { get; set; } = [];
}

public sealed class EnumEntryManifest
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("value")] public ulong Value { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; } = "";
}

/// <summary>Byte-address route of an indexed data register.</summary>
public sealed record BankRoute(
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("offset")] ulong Offset,
    [property: JsonPropertyName("mask")] ulong Mask,
    [property: JsonPropertyName("shift")] int Shift,
    [property: JsonPropertyName("start")] ulong Start,
    [property: JsonPropertyName("stride")] ulong Stride,
    [property: JsonPropertyName("count")] int Count);

/// <summary>Word-level comparison performed at request acceptance.</summary>
public sealed record AccessPredicate(
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("offset")] ulong Offset,
    [property: JsonPropertyName("mask")] ulong Mask,
    [property: JsonPropertyName("expected")] ulong Expected,
    [property: JsonPropertyName("invert")] bool Invert)
{
    /// <summary>Evaluate a previously bound condition on its canonical backing word.</summary>
    public bool Allows(ulong word) => ((word & Mask) == Expected) != Invert;
}

public sealed class RegisterManifest
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("offset")] public ulong Offset { get; set; }
    [JsonPropertyName("offset_hex")] public string OffsetHex { get; set; } = "";
    [JsonPropertyName("width")] public int Width { get; set; } = 32;
    [JsonPropertyName("reset_value")] public ulong ResetValue { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("hardening")] public string Hardening { get; set; } = "none";
    [JsonPropertyName("scrub")] public bool Scrub { get; set; }
    [JsonPropertyName("write_mask")] public string WriteMask { get; set; } = "bytestrobe";
    [JsonPropertyName("lock")] public string? Lock { get; set; }
    /// <summary>Canonical backing register for a full-word alias.</summary>
    [JsonPropertyName("alias_of")] public string? AliasOf { get; set; }
    /// <summary>Optional mapping from selector values to ordinary bank members.</summary>
    [JsonPropertyName("indirect")] public BankRoute? Indirect { get; set; }
    /// <summary>Optional condition for a successful software read.</summary>
    [JsonPropertyName("read_when")] public AccessPredicate? ReadWhen { get; set; }
    /// <summary>Optional condition for a successful software write.</summary>
    [JsonPropertyName("write_when")] public AccessPredicate? WriteWhen { get; set; }
    [JsonPropertyName("clock_domain")] public string ClockDomain { get; set; } = "bus_clk";
    [JsonPropertyName("cdc")] public string Cdc { get; set; } = "none";
    [JsonPropertyName("mailbox_group")] public string? MailboxGroup { get; set; }
    [JsonPropertyName("mailbox_commit")] public bool MailboxCommit { get; set; }
    [JsonPropertyName("is_lock_register")] public bool IsLockRegister { get; set; }
    [JsonPropertyName("auto_generated")] public bool AutoGenerated { get; set; }
    [JsonPropertyName("fields")] public List<FieldManifest> Fields { get; set; } = [];

    public bool UsesUpperHalfWriteMask => WriteMask.Equals("upperhalf", StringComparison.OrdinalIgnoreCase);

    public FieldManifest GetField(string name) =>
        Fields.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Field '{name}' not found in register '{Name}'.");
}

public sealed class LutPointManifest
{
    [JsonPropertyName("raw")] public ulong Raw { get; set; }
    [JsonPropertyName("phys")] public double Phys { get; set; }
}

public sealed class FieldManifest
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("lsb")] public int Lsb { get; set; }
    [JsonPropertyName("msb")] public int Msb { get; set; }
    [JsonPropertyName("width")] public int Width { get; set; }
    [JsonPropertyName("mask")] public ulong Mask { get; set; }
    [JsonPropertyName("access")] public string Access { get; set; } = "rw";
    [JsonPropertyName("hw_access")] public string HwAccess { get; set; } = "read";
    [JsonPropertyName("reset_value")] public ulong ResetValue { get; set; }
    [JsonPropertyName("enum_type")] public string? EnumType { get; set; }
    [JsonPropertyName("units")] public string? Units { get; set; }
    [JsonPropertyName("unit_suffix")] public string? UnitSuffix { get; set; }
    [JsonPropertyName("scale")] public double? Scale { get; set; }
    [JsonPropertyName("phys_offset")] public double? PhysOffset { get; set; }
    [JsonPropertyName("phys_min")] public double? PhysMin { get; set; }
    [JsonPropertyName("phys_max")] public double? PhysMax { get; set; }
    [JsonPropertyName("signed")] public bool IsSigned { get; set; }
    [JsonPropertyName("lut")] public List<LutPointManifest>? Lut { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; } = "";

    public ulong RawMask => Width >= 64 ? ulong.MaxValue : (1UL << Width) - 1UL;
    public ulong Extract(ulong regVal) => (regVal >> Lsb) & RawMask;
    public ulong Insert(ulong regVal, ulong fieldVal) => (regVal & ~Mask) | ((fieldVal & RawMask) << Lsb);

    private static (string BaseUnit, double Mult) ParseSiUnit(string unit)
    {
        string u = unit.Trim().Replace('/', '_');
        string[] bases = ["deg_s", "Ohm", "Hz", "deg", "V", "A", "s", "W", "C", "dBm", "dB"];
        (string Pfx, double M)[] pfxs = [("n", 1e-9), ("u", 1e-6), ("m", 1e-3), ("k", 1e3), ("M", 1e6), ("G", 1e9)];
        foreach (string b in bases)
        {
            if (u == b) return (b, 1.0);
            foreach (var (p, m) in pfxs)
                if (u == p + b) return (b, m);
        }
        return (u, 1.0);
    }

    /// <summary>Convert compatible SI-prefixed units without quantizing a field value.</summary>
    public double ConvertUnit(double value, string fromUnit, string toUnit)
    {
        var (bf, mf) = ParseSiUnit(fromUnit);
        var (bt, mt) = ParseSiUnit(toUnit);
        if (!string.Equals(bf, bt, StringComparison.Ordinal))
            throw new ArgumentException($"Dimensional mismatch on field '{Name}': cannot convert '{fromUnit}' to '{toUnit}'.");
        return value * (mf / mt);
    }

    public double RawToPhysical(ulong rawVal, string? targetUnit = null)
    {
        double pv;
        if (Lut is { Count: >= 2 })
        {
            ulong r = rawVal & RawMask;
            if (r <= Lut[0].Raw) pv = Lut[0].Phys;
            else if (r >= Lut[^1].Raw) pv = Lut[^1].Phys;
            else
            {
                pv = Lut[^1].Phys;
                for (int i = 0; i + 1 < Lut.Count; i++)
                {
                    // At a knot, interpolating from a much larger reading can
                    // erase the stored value through cancellation. Still convert units below.
                    if (r == Lut[i + 1].Raw)
                    {
                        pv = Lut[i + 1].Phys;
                        break;
                    }
                    if (r < Lut[i + 1].Raw)
                    {
                        double t = (double)(r - Lut[i].Raw) / (double)(Lut[i + 1].Raw - Lut[i].Raw);
                        pv = Lut[i].Phys + t * (Lut[i + 1].Phys - Lut[i].Phys);
                        break;
                    }
                }
            }
        }
        else
        {
            if (Scale is not { } sc || sc == 0.0)
                throw new InvalidOperationException($"Field '{Name}' does not define a physical conversion scale.");
            ulong u = rawVal & RawMask;
            double numeric = (IsSigned && Width > 1 && (u & (1UL << (Width - 1))) != 0)
                ? (double)(long)(u | ~RawMask)
                : (double)u;
            pv = numeric * sc + (PhysOffset ?? 0.0);
        }
        if (!string.IsNullOrEmpty(targetUnit) && !string.IsNullOrEmpty(Units))
            pv = ConvertUnit(pv, Units, targetUnit);
        return pv;
    }

    public ulong PhysicalToRaw(double physVal, string? sourceUnit = null)
    {
        if (!double.IsFinite(physVal))
            throw new ArgumentOutOfRangeException(nameof(physVal), "Expected a finite physical value.");
        double c = physVal;
        if (!string.IsNullOrEmpty(sourceUnit) && !string.IsNullOrEmpty(Units))
            c = ConvertUnit(c, sourceUnit, Units);
        if (Lut is { Count: >= 2 })
        {
            for (int i = 0; i + 1 < Lut.Count; i++)
            {
                double y0 = Lut[i].Phys, y1 = Lut[i + 1].Phys;
                if ((c >= y0 && c <= y1) || (c <= y0 && c >= y1))
                {
                    double t = y1 == y0 ? 0.0 : (c - y0) / (y1 - y0);
                    if (c == y0) return Lut[i].Raw;
                    if (c == y1) return Lut[i + 1].Raw;
                    return Quantize(Lut[i].Raw + t * (Lut[i + 1].Raw - Lut[i].Raw), false);
                }
            }
            bool inc = Lut[^1].Phys >= Lut[0].Phys;
            return ((c < Lut[0].Phys) == inc ? Lut[0].Raw : Lut[^1].Raw) & RawMask;
        }
        if (Scale is not { } sc || sc == 0.0)
            throw new InvalidOperationException($"Field '{Name}' does not define a physical conversion scale.");
        if (PhysMin is { } mn && c < mn) c = mn;
        if (PhysMax is { } mx && c > mx) c = mx;
        double scaled = (c - (PhysOffset ?? 0.0)) / sc;
        return Quantize(scaled, IsSigned);
    }

    // Binary64 rounds ulong.MaxValue to 2^64. Compare before casting and return
    // exact edge bit patterns, including signed two's complement extrema.
    private ulong Quantize(double scaled, bool signed)
    {
        double q = Math.Round(scaled, MidpointRounding.AwayFromZero);
        if (!signed) return q <= 0 ? 0 : q >= RawMask ? RawMask : (ulong)q;
        ulong sign = 1UL << (Width - 1);
        if (q <= -(double)sign) return sign;
        if (q >= sign - 1) return sign - 1;
        return unchecked((ulong)(long)q) & RawMask;
    }
}
