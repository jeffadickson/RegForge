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
    [JsonPropertyName("description")] public string Description { get; set; } = "";

    public ulong RawMask => Width >= 64 ? ulong.MaxValue : (1UL << Width) - 1UL;
    public ulong Extract(ulong regVal) => (regVal >> Lsb) & RawMask;
    public ulong Insert(ulong regVal, ulong fieldVal) => (regVal & ~Mask) | ((fieldVal & RawMask) << Lsb);
}
