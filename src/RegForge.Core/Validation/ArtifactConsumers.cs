using System.Text.RegularExpressions;
using RegForge.Core.Model;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>Validate bus geometry, binding direction, register-local definitions and formal endpoints.</summary>
internal static partial class ArtifactChecks
{
    private static void Rust(RegisterBlock b, string text)
    {
        string type = b.DataWidth switch { <= 8 => "u8", <= 16 => "u16", <= 32 => "u32", _ => "u64" };
        Has(text, $"pub const SCHEMA_HASH: u32 = 0x{b.SchemaHash:X8};", b.Name);
        Has(text, $"pub const DATA_WIDTH: usize = {b.DataWidth};", b.Name);
        Has(text, $"pub const ADDR_STRIDE: usize = {b.AddrStride};", b.Name);
        Require(Regex.Matches(text, @"(?m)^pub mod reg_").Count == b.Registers.Count, "Rust register count mismatch.");
        foreach (var r in b.Registers)
        {
            string body = Section(text, $"pub mod reg_{Lower(r.Name)} {{", "\n}");
            Has(body, $"pub const OFFSET: usize = 0x{r.Offset:X};", r.Name);
            Has(body, $"pub const RESET: {type} = 0x{r.ResetValue:X};", r.Name);
            if (r.Kind == RegisterKind.MemWindow) Has(body, $"pub const DEPTH: usize = {r.MemDepth};", r.Name);
            foreach (var f in r.Fields)
            {
                Has(body, $"pub const {Upper(f.Name)}_LSB: u32 = {f.Lsb};", f.Name);
                Has(body, $"pub const {Upper(f.Name)}_MASK: {type} = 0x{Bits(f):X};", f.Name);
            }
        }
    }

    private static void Uvm(RegisterBlock b, string text)
    {
        Has(text, $"create_map(\"default_map\", 'h0, {b.AddrStride}, UVM_{Upper(b.Endian)}_ENDIAN);", b.Name);
        Require(Regex.Matches(text, @"(?m)^\s*default_map\.add_(reg|mem)\(").Count == b.Registers.Count, "UVM map size mismatch.");
        foreach (var r in b.Registers)
        {
            string id = Lower(r.Name);
            if (r.Kind == RegisterKind.MemWindow)
            {
                Has(text, $"{id} = new(\"{r.Name}\", {r.MemDepth}, {r.Width}, \"RW\");", id);
                Has(text, $"default_map.add_mem({id}, 'h{r.Offset:X}, \"RW\");", id);
                continue;
            }
            string rights = !r.HasSwWritableFields ? "RO" : r.HasSwReadableFields ? "RW" : "WO";
            Has(text, $"default_map.add_reg({id}, 'h{r.Offset:X}, \"{rights}\");", id);
            string body = Section(text, $"class {b.Name}_reg_{id} extends uvm_reg;", "endclass");
            Has(body, $"super.new(name, {r.Width}, UVM_NO_COVERAGE);", id);
            foreach (var f in r.Fields)
            {
                int changeable = f.HwAccess is HwAccess.Read or HwAccess.None ? 0 : 1;
                string access = f.Access switch { FieldAccess.RoConst => "RO", FieldAccess.W1p => "WO", _ => Upper(f.Access) };
                Has(body, $"{Lower(f.Name)}.configure(this, {f.Width}, {f.Lsb}, \"{access}\", {changeable}, {r.Width}'h{f.ResetValue:X}, 1, 1, 0);", f.Name);
            }
        }
    }

    private static string Normalized(string text) => Regex.Replace(text.ReplaceLineEndings("\n"), @"[ \t]+", " ");

    private static void ForeignBus(RegisterBlock b, string value, string target)
    {
        var text = Normalized(value);
        if (target == "clash")
        {
            Has(text, $"{b.Name}_regblock ~GENSYM[", target);
            Has(text, $"schemaHash = 0x{b.SchemaHash:X8}", target);
            Has(text, $"type RegAddr = BitVector {b.AddrWidth}\n", target);
            Has(text, $"type RegData = BitVector {b.DataWidth}\n", target);
            Has(text, $"type RegStrb = BitVector {b.ByteWidth}\n", target);
            Has(text, ".req_addr(~ARG[4]),", target);
            Has(text, ".req_wdata(~ARG[5]),", target);
            return;
        }
        if (target != "vhdl") Has(text, $"\"{b.Name}_regblock\"", target);
        foreach (var (name, width, output) in new[] { ("req_addr", b.AddrWidth, false), ("req_wdata", b.DataWidth, false),
            ("req_wstrb", b.ByteWidth, false), ("resp_rdata", b.DataWidth, true) })
        {
            string dir = output ? "out" : "in";
            string decl = target switch
            {
                "vhdl" => $"{name} : {dir} std_logic_vector({width - 1} downto 0)",
                "chisel" => $"val {name} = {(output ? "Output" : "Input")}(UInt({width}.W))",
                "spinal" => $"val {name} = {dir} {(name == "req_addr" ? "UInt" : "Bits")}({width} bits)",
                _ => $"self.{name} = Signal({width})"
            };
            Has(text, decl, target);
            if (target == "amaranth") Has(text, $"{dir[0]}_{name}=self.{name},", target);
        }
    }

    // Parse executable Tcl commands separately from descriptive banner comments.
    private static void Timing(RegisterBlock b, string text, bool vivado)
    {
        string[] commands = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();
        int count = b.HasAnyCdc ? 4 : 0;
        if (b.HasAnyCdc)
        {
            string[] fragments = vivado
                ? ["set_false_path -to", "*src_hold_reg*", "*msg_reg_reg*", "*src_gray_r_reg*"]
                : ["set_false_path -to", "set_max_delay 2.0", "*src_hold*", "*msg_reg*"];
            foreach (var token in fragments) Require(commands.Any(c => c.Contains(token, StringComparison.Ordinal)), $"Missing timing exception {token}.");
            Require(commands.Count(x => x.StartsWith("set_max_delay ", StringComparison.Ordinal) &&
                (vivado ? x.EndsWith(" 4.0", StringComparison.Ordinal) : x.StartsWith("set_max_delay 4.0 ", StringComparison.Ordinal))) ==
                (vivado ? 3 : 2), "Incorrect CDC delay bound.");
        }
        if (vivado)
        {
            string[] cells = [.. b.HasAnyTmr ? new[] { "q_a", "q_b", "q_c" } : Array.Empty<string>(),
                .. b.HasAnySecded ? new[] { "data_q", "cb_q" } : Array.Empty<string>()];
            foreach (var cell in cells)
                Require(commands.Any(x => x.StartsWith("set_property DONT_TOUCH true ", StringComparison.Ordinal) &&
                    x.Contains("/" + cell + "_reg*", StringComparison.Ordinal)), $"Missing preservation for {cell}.");
            count += cells.Length;
            if (b.UartDebug.Enabled)
            {
                count++;
                Require(commands.Any(x => x.StartsWith("set_false_path -to ", StringComparison.Ordinal) &&
                    x.Contains("rx_sync_reg[0]", StringComparison.Ordinal)), "Missing UART exception.");
            }
        }
        Require(commands.Length == count, "Timing command inventory mismatch.");
    }
}
