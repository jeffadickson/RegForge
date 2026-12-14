using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Model;

namespace RegForge.Core.Analysis;

/// <summary>Generate typed physical fields. The supplied bus driver owns locks, strobes and side effects.</summary>
internal static class SocBindings
{
    private sealed class Scope
    {
        internal readonly Dictionary<string, Scope> Children = [];
        internal readonly Dictionary<string, string> Fields = [];
        internal Scope Child(string id)
        {
            if (!Children.TryGetValue(id, out var node)) Children.Add(id, node = new());
            return node;
        }
    }

    private static string Id(string name)
    {
        string id = name.ToUpperInvariant();
        if (!Regex.IsMatch(id, @"\A[A-Z][A-Z0-9_]*\z") || id.Contains("__"))
            throw new InvalidDataException($"Unsupported binding identifier {name}.");
        return id;
    }

    internal static void Generate(string system, List<SocComposedInstance> instances, List<GeneratedFile> files)
    {
        var root = new Scope();
        string top = Id(system);
        foreach (var inst in instances)
        {
            var leaf = root;
            foreach (string part in inst.Spec.InstanceName.Split("__")) leaf = leaf.Child(Id(part));
            foreach (var reg in inst.Block.Registers)
            {
                var scope = leaf.Child(Id(reg.Name));
                ulong address = checked(inst.Spec.BaseAddress + reg.Offset);
                foreach (var field in reg.Fields)
                {
                    string access = field.Access.ToString().ToLowerInvariant();
                    int permissions = field.Access switch
                    {
                        FieldAccess.Ro or FieldAccess.RoConst or FieldAccess.Rc or FieldAccess.Rs => 1,
                        FieldAccess.Wo or FieldAccess.Wo1 or FieldAccess.W1p => 2,
                        _ => 3
                    };
                    // A generic masked write may read a clear-on-read neighbor or replay commands.
                    // Flag 4 requires a direct, zero-filled full-word write. Flag 8 rejects the
                    // generic path entirely for a sequenced or mixed-effect register.
                    if ((permissions & 2) != 0)
                    {
                        bool sequenced = reg.IsLockRegister || !string.IsNullOrEmpty(reg.LockName)
                            || reg.Hardening == HardeningKind.Shadow || reg.WriteMask != WriteMaskMode.ByteStrobe
                            || reg.CommitGroup != null || reg.SnapshotGroup != null || reg.WriteCondition != null
                            || reg.ReadCondition != null || reg.Indirect != null || reg.MailboxGroup != null
                            || reg.Kind != RegisterKind.Standard || reg.IsExternal;
                        bool plain = reg.Fields.All(x => x.Access is FieldAccess.Rw or FieldAccess.Ro or FieldAccess.RoConst);
                        bool pulse = reg.Fields.All(x => x.Access is FieldAccess.W1c or FieldAccess.W1s or FieldAccess.W1t
                            or FieldAccess.W1p or FieldAccess.Ro or FieldAccess.RoConst);
                        if (sequenced || (!plain && !pulse)) permissions |= 8;
                        else if (pulse) permissions |= 4;
                    }
                    // One literal representation across languages, including 64-bit masks.
                    string policy = $"{access}/{reg.WriteMask}/{reg.Hardening}/{reg.LockName}";
                    if (!Regex.IsMatch(policy, @"\A[a-zA-Z0-9_/]+\z")) throw new InvalidDataException("Invalid access metadata.");
                    scope.Fields.Add(Id(field.Name),
                        $"0x{address:X}, 0x{field.Mask:X}, {field.Lsb}, {inst.Block.ByteWidth}, {permissions}, \"{policy}\"");
                }
            }
        }

        var c = new StringBuilder(C).AppendLine();
        var cs = new StringBuilder(Cs).AppendLine().AppendLine($"public static class {top}").AppendLine("{");
        var cpp = new StringBuilder(Cpp).AppendLine().AppendLine($"namespace {top} {{");
        var rust = new StringBuilder(Rust).AppendLine().AppendLine($"#[allow(non_snake_case)] pub mod {top} {{");
        var py = new StringBuilder(Python).AppendLine().AppendLine($"class {top}:");
        int index = 0;
        void Emit(Scope scope, int depth, string path)
        {
            string pad = new(' ', depth * 4);
            string storage = depth == 1 ? "static " : "";
            if (scope.Children.Count == 0 && scope.Fields.Count == 0) py.AppendLine(pad + "pass");
            foreach (var (key, child) in scope.Children)
            {
                string type = "RfScope" + index++;
                cs.AppendLine($"{pad}public {storage}{type} {key} => default;");
                cs.AppendLine($"{pad}public readonly struct {type} {{");
                cpp.AppendLine($"{pad}namespace {key} {{");
                rust.AppendLine($"{pad}pub mod {key} {{");
                py.AppendLine($"{pad}class {key}:");
                Emit(child, depth + 1, path + "__" + key);
                cs.AppendLine(pad + "}");
                cpp.AppendLine(pad + "}");
                rust.AppendLine(pad + "}");
            }
            foreach (var (field, args) in scope.Fields)
            {
                c.AppendLine($"#define RF_{path}__{field} ((rf_field){{{args}}})");
                cs.AppendLine($"{pad}public RfField {field} => new({args});");
                cpp.AppendLine($"{pad}inline constexpr RfField {field}{{{args}}};");
                string up = string.Concat(Enumerable.Repeat("super::", depth));
                rust.AppendLine($"{pad}pub const {field}: {up}RfField = {up}RfField({args});");
                py.AppendLine($"{pad}{field} = RfField({args})");
            }
        }
        Emit(root, 1, top);
        string prefix = $"soc/{system.ToLowerInvariant()}_fields";
        files.Add(new(prefix + ".h", c.ToString(), "soc-c"));
        files.Add(new(prefix + ".cs", cs.AppendLine("}").ToString(), "soc-cs"));
        files.Add(new(prefix + ".hpp", cpp.AppendLine("}").ToString(), "soc-cpp"));
        files.Add(new(prefix + ".rs", rust.AppendLine("}").ToString(), "soc-rust"));
        files.Add(new(prefix + ".py", py.ToString(), "soc-python"));
    }

    private const string C = """
        /* Generated C99. Byte addresses. Nonzero transport codes pass through unchanged. */
        #pragma once
        #include <stdint.h>
        typedef struct { uint64_t address, mask; unsigned shift, bytes, permissions; const char *policy; } rf_field;
        typedef struct { int transport; enum { RF_OK, RF_MODE, RF_RANGE, RF_IO } status; uint64_t value; } rf_result;
        typedef int (*rf_read_fn)(void *, uint64_t, unsigned, uint64_t *);
        typedef int (*rf_write_fn)(void *, rf_field, uint64_t);
        static inline rf_result rf_read(void *ctx, rf_read_fn bus, rf_field field) {
            if (!(field.permissions & 1u)) return (rf_result){0, RF_MODE, 0};
            uint64_t word = 0;
            int code = bus(ctx, field.address, field.bytes, &word);
            if (code) return (rf_result){code, RF_IO, 0};
            return (rf_result){0, RF_OK, (word & field.mask) >> field.shift};
        }
        static inline rf_result rf_store(void *ctx, rf_write_fn bus, rf_field field, uint64_t value, unsigned mode) {
            if ((field.permissions & 14u) != mode) return (rf_result){0, RF_MODE, 0};
            if (value > (field.mask >> field.shift)) return (rf_result){0, RF_RANGE, 0};
            int code = bus(ctx, field, value << field.shift);
            return (rf_result){code, code ? RF_IO : RF_OK, 0};
        }
        static inline rf_result rf_write(void *ctx, rf_write_fn masked, rf_field field, uint64_t value) {
            return rf_store(ctx, masked, field, value, 2);
        }
        static inline rf_result rf_command(void *ctx, rf_write_fn word, rf_field field, uint64_t value) {
            return rf_store(ctx, word, field, value, 6);
        }
        """;

    private const string Cs = """
        // Generated register fields. Addresses are bytes. Write receives positioned bits and metadata.
        using System;
        public readonly record struct RfField(ulong Address, ulong Mask, int Shift, int Bytes, int Permissions, string Policy)
        {
            public readonly record struct Result(string Code, int Transport, ulong Value);
            public Result TryRead(Func<ulong, int, (int Code, ulong Word)> bus)
            {
                if ((Permissions & 1) == 0) return new("denied", 0, 0);
                var reply = bus(Address, Bytes);
                return reply.Code == 0 ? new("ok", 0, (reply.Word & Mask) >> Shift) : new("io", reply.Code, 0);
            }
            public Result TryWrite(Func<RfField, ulong, int> bus, ulong value, bool direct = false)
            {
                if ((Permissions & 14) != (direct ? 6 : 2)) return new("denied", 0, 0);
                if (value > (Mask >> Shift)) return new("range", 0, 0);
                int code = bus(this, value << Shift);
                return new(code == 0 ? "ok" : "io", code, 0);
            }
            public ulong Read(Func<ulong, int, ulong> read) => (Permissions & 1) == 0
                ? throw new InvalidOperationException("Write-only field") : (read(Address, Bytes) & Mask) >> Shift;
            public void Command(Action<ulong, int, ulong> writeWord, ulong value)
            {
                if ((Permissions & 14) != 6) throw new InvalidOperationException("Not a direct command field");
                if (value > (Mask >> Shift)) throw new ArgumentOutOfRangeException(nameof(value));
                writeWord(Address, Bytes, value << Shift);
            }
            public void Write(Action<RfField, ulong> write, ulong value)
            {
                if ((Permissions & 14) != 2) throw new InvalidOperationException("Requires direct command, dedicated sequence or read-only access");
                if (value > (Mask >> Shift)) throw new ArgumentOutOfRangeException(nameof(value));
                write(this, value << Shift);
            }
        }
        """;

    private const string Cpp = """
        // Generated register fields. Callbacks receive byte addresses or the field and positioned data.
        #pragma once
        #include <cstdint>
        struct RfField {
            std::uint64_t address, mask;
            unsigned shift, bytes, permissions;
            const char* policy;
            struct result {
                enum class status { ok, denied, range, io };
                status state;
                int transport;
                std::uint64_t value;
            };
            // The driver returns zero on success and its own error code on failure.
            template<class Read> result try_read(Read bus) const {
                if (!(permissions & 1u)) return {result::status::denied, 0, 0};
                std::uint64_t word{};
                int code = bus(address, bytes, word);
                if (code) return {result::status::io, code, 0};
                return {result::status::ok, 0, (word & mask) >> shift};
            }
            template<class Write> result try_write(Write bus, std::uint64_t value, bool direct = false) const {
                if ((permissions & 14u) != (direct ? 6u : 2u)) return {result::status::denied, 0, 0};
                if (value > (mask >> shift)) return {result::status::range, 0, 0};
                int code = bus(*this, value << shift);
                return {code ? result::status::io : result::status::ok, code, 0};
            }
            template<class Read> bool read(Read bus, std::uint64_t& result) const {
                if (!(permissions & 1u)) return false;
                result = (bus(address, bytes) & mask) >> shift;
                return true;
            }
            template<class Write> bool command(Write word, std::uint64_t value) const {
                return (permissions & 14u) == 6u && value <= (mask >> shift) && word(address, bytes, value << shift);
            }
            template<class Write> bool write(Write bus, std::uint64_t value) const {
                if ((permissions & 14u) != 2u || value > (mask >> shift)) return false;
                return bus(*this, value << shift);
            }
        };
        """;

    private const string Rust = """
        // Byte address, mask, shift, byte width, read/write flags, policy.
        #[derive(Clone, Copy)]
        pub struct RfField(pub u64, pub u64, pub u32, pub u32, pub u8, pub &'static str);
        #[derive(Debug, PartialEq)]
        pub enum RfError<E> { Denied, Range, Transport(E) }
        impl RfField {
            pub fn try_read<E>(self, bus: impl FnOnce(u64, u32) -> Result<u64, E>) -> Result<u64, RfError<E>> {
                if self.4 & 1 == 0 { return Err(RfError::Denied); }
                bus(self.0, self.3).map(|word| (word & self.1) >> self.2).map_err(RfError::Transport)
            }
            pub fn try_write<E>(self, bus: impl FnOnce(Self, u64) -> Result<(), E>, value: u64, direct: bool) -> Result<(), RfError<E>> {
                if self.4 & 14 != (if direct {6} else {2}) { return Err(RfError::Denied); }
                if value > (self.1 >> self.2) { return Err(RfError::Range); }
                bus(self, value << self.2).map_err(RfError::Transport)
            }
            pub fn read(self, bus: impl FnOnce(u64, u32) -> u64) -> Option<u64> {
                (self.4 & 1 != 0).then(|| (bus(self.0, self.3) & self.1) >> self.2)
            }
            pub fn command(self, word: impl FnOnce(u64, u32, u64) -> bool, value: u64) -> bool {
                self.4 & 14 == 6 && value <= (self.1 >> self.2) && word(self.0, self.3, value << self.2)
            }
            pub fn write(self, bus: impl FnOnce(Self, u64) -> bool, value: u64) -> bool {
                self.4 & 14 == 2 && value <= (self.1 >> self.2) && bus(self, value << self.2)
            }
        }
        """;

    private const string Python = """
        # Generated field descriptors. Bus callbacks handle register-specific write policy.
        from typing import NamedTuple
        class RfResult(NamedTuple):
            code: str
            transport: int
            value: object

        class RfField(NamedTuple):
            address: int
            mask: int
            shift: int
            size: int
            permissions: int
            policy: str

            def try_read(self, bus):
                if not self.permissions & 1:
                    return RfResult("denied", 0, None)
                code, word = bus(self.address, self.size)
                if code:
                    return RfResult("io", code, None)
                return RfResult("ok", 0, (word & self.mask) >> self.shift)

            def try_write(self, bus, value, direct=False):
                if self.permissions & 14 != (6 if direct else 2):
                    return RfResult("denied", 0, None)
                if not 0 <= value <= (self.mask >> self.shift):
                    return RfResult("range", 0, None)
                code = bus(self, value << self.shift)
                return RfResult("io" if code else "ok", code, None)

            def read(self, bus):
                if not self.permissions & 1:
                    raise PermissionError("Write-only field")
                return (bus(self.address, self.size) & self.mask) >> self.shift

            def command(self, word, value):
                if self.permissions & 14 != 6:
                    raise PermissionError("Not a direct command field")
                if not 0 <= value <= (self.mask >> self.shift):
                    raise ValueError("Value outside field")
                return word(self.address, self.size, value << self.shift)

            def write(self, bus, value):
                if self.permissions & 14 != 2:
                    raise PermissionError("Generic writes disabled for this field")
                if not 0 <= value <= (self.mask >> self.shift):
                    raise ValueError("Value outside field")
                return bus(self, value << self.shift)
        """;
}
