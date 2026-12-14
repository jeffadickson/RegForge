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

        var cs = new StringBuilder(Cs).AppendLine().AppendLine($"public static class {top}").AppendLine("{");
        var cpp = new StringBuilder(Cpp).AppendLine().AppendLine($"namespace {top} {{");
        var rust = new StringBuilder(Rust).AppendLine().AppendLine($"#[allow(non_snake_case)] pub mod {top} {{");
        var py = new StringBuilder(Python).AppendLine().AppendLine($"class {top}:");
        int index = 0;
        void Emit(Scope scope, int depth)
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
                Emit(child, depth + 1);
                cs.AppendLine(pad + "}");
                cpp.AppendLine(pad + "}");
                rust.AppendLine(pad + "}");
            }
            foreach (var (field, args) in scope.Fields)
            {
                cs.AppendLine($"{pad}public RfField {field} => new({args});");
                cpp.AppendLine($"{pad}inline constexpr RfField {field}{{{args}}};");
                string up = string.Concat(Enumerable.Repeat("super::", depth));
                rust.AppendLine($"{pad}pub const {field}: {up}RfField = {up}RfField({args});");
                py.AppendLine($"{pad}{field} = RfField({args})");
            }
        }
        Emit(root, 1);
        string prefix = $"soc/{system.ToLowerInvariant()}_fields";
        files.Add(new(prefix + ".cs", cs.AppendLine("}").ToString(), "soc-cs"));
        files.Add(new(prefix + ".hpp", cpp.AppendLine("}").ToString(), "soc-cpp"));
        files.Add(new(prefix + ".rs", rust.AppendLine("}").ToString(), "soc-rust"));
        files.Add(new(prefix + ".py", py.ToString(), "soc-python"));
    }

    private const string Cs = """
        // Generated register fields. Addresses are bytes. Write receives positioned bits and metadata.
        using System;
        public readonly record struct RfField(ulong Address, ulong Mask, int Shift, int Bytes, int Permissions, string Policy)
        {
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
        impl RfField {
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
        class RfField(NamedTuple):
            address: int
            mask: int
            shift: int
            size: int
            permissions: int
            policy: str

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
