using System.Security;
using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Software;

/// <summary>
/// Industry-standard ecosystem gap-fill exporters:
/// 1. CMSIS-SVD XML ({name}.svd) — ARM/RISC-V GDB, OpenOCD, PyOCD, VS Code Cortex-Debug, svd2rust
/// 2. IEEE 1800 UVM RAL ({name}_uvm_ral.sv) — ASIC/SoC Universal Verification Methodology register model
/// 3. Rust #![no_std] Embedded Driver ({name}_regs.rs) — Zero-dependency volatile MMIO + typed bitfields
/// </summary>
public static class EcosystemGenerators
{
    public static string GenerateCmsisSvd(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""<?xml version="1.0" encoding="utf-8"?>""");
        sb.AppendLine("""<device schemaVersion="1.3" xmlns:xs="http://www.w3.org/2001/XMLSchema-instance">""");
        sb.AppendLine($"  <name>{Xml(block.Name)}</name>");
        sb.AppendLine($"  <version>{Xml(block.Version)}</version>");
        sb.AppendLine($"  <description>{Xml(string.IsNullOrWhiteSpace(block.Description) ? $"RegForge CMSIS-SVD for {block.Name}" : block.Description)}</description>");
        sb.AppendLine($"  <addressUnitBits>8</addressUnitBits>");
        sb.AppendLine($"  <width>{block.DataWidth}</width>");
        sb.AppendLine($"  <size>{block.DataWidth}</size>");
        sb.AppendLine("  <resetValue>0x00000000</resetValue>");
        sb.AppendLine("  <resetMask>0xFFFFFFFF</resetMask>");
        sb.AppendLine("  <peripherals>");
        sb.AppendLine("    <peripheral>");
        sb.AppendLine($"      <name>{Xml(block.Name.ToUpperInvariant())}</name>");
        sb.AppendLine($"      <description>{Xml(block.Description)}</description>");
        sb.AppendLine("      <baseAddress>0x40000000</baseAddress>");
        sb.AppendLine("      <addressBlock>");
        sb.AppendLine("        <offset>0x0</offset>");
        sb.AppendLine($"        <size>0x{1UL << block.AddrWidth:X}</size>");
        sb.AppendLine("        <usage>registers</usage>");
        sb.AppendLine("      </addressBlock>");
        sb.AppendLine("      <registers>");
        foreach (var r in block.Registers)
        {
            sb.AppendLine("        <register>");
            sb.AppendLine($"          <name>{Xml(r.Name)}{(r.Kind == RegisterKind.MemWindow ? "[%s]" : "")}</name>");
            if (r.Kind == RegisterKind.MemWindow)
            {
                sb.AppendLine($"          <dim>{r.MemDepth}</dim>");
                sb.AppendLine($"          <dimIncrement>0x{block.AddrStride:X}</dimIncrement>");
            }
            sb.AppendLine($"          <description>{Xml(r.Description)}</description>");
            sb.AppendLine($"          <addressOffset>0x{r.Offset:X}</addressOffset>");
            sb.AppendLine($"          <size>{r.Width}</size>");
            sb.AppendLine($"          <resetValue>0x{r.ResetValue:X}</resetValue>");
            sb.AppendLine("          <fields>");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string acc = f.Access switch
                {
                    FieldAccess.Ro or FieldAccess.RoConst or FieldAccess.Rc or FieldAccess.Rs => "read-only",
                    FieldAccess.Wo or FieldAccess.W1p => "write-only",
                    FieldAccess.Wo1 => "writeOnce",
                    _ => "read-write"
                };
                sb.AppendLine("            <field>");
                sb.AppendLine($"              <name>{Xml(f.Name)}</name>");
                sb.AppendLine($"              <description>{Xml(f.Description)}</description>");
                sb.AppendLine($"              <bitOffset>{f.Lsb}</bitOffset>");
                sb.AppendLine($"              <bitWidth>{f.Width}</bitWidth>");
                sb.AppendLine($"              <access>{acc}</access>");
                sb.AppendLine("            </field>");
            }
            sb.AppendLine("          </fields>");
            sb.AppendLine("        </register>");
        }
        sb.AppendLine("      </registers>");
        sb.AppendLine("    </peripheral>");
        sb.AppendLine("  </peripherals>");
        sb.AppendLine("</device>");
        return sb.ToString();
    }

    public static string GenerateUvmRal(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer ({pfx}_ral_pkg)");
        sb.AppendLine($"// Schema Hash: 0x{block.SchemaHash:X8} | Data Width: {block.DataWidth} | Endian: {block.Endian}");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"package {pfx}_ral_pkg;");
        sb.AppendLine("    import uvm_pkg::*;");
        sb.AppendLine("    `include \"uvm_macros.svh\"");
        sb.AppendLine();

        foreach (var r in block.Registers)
        {
            if (r.Kind == RegisterKind.MemWindow) continue;
            string cls = $"{pfx}_reg_{r.Name.ToLowerInvariant()}";
            sb.AppendLine($"    class {cls} extends uvm_reg;");
            sb.AppendLine($"        `uvm_object_utils({cls})");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
                sb.AppendLine($"        rand uvm_reg_field {f.Name.ToLowerInvariant()};");
            sb.AppendLine($"        function new(string name = \"{r.Name}\");");
            sb.AppendLine($"            super.new(name, {r.Width}, UVM_NO_COVERAGE);");
            sb.AppendLine("        endfunction");
            sb.AppendLine("        virtual function void build();");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string fn = f.Name.ToLowerInvariant();
                string uvmAcc = f.Access.ToString().ToUpperInvariant() switch
                {
                    "ROCONST" => "RO",
                    "W1P" => "WO",
                    var s => s
                };
                int isVolatile = (f.HwAccess is HwAccess.Write or HwAccess.ReadWrite or HwAccess.Set or HwAccess.Clear) ? 1 : 0;
                sb.AppendLine($"            {fn} = uvm_reg_field::type_id::create(\"{fn}\");");
                sb.AppendLine($"            {fn}.configure(this, {f.Width}, {f.Lsb}, \"{uvmAcc}\", {isVolatile}, {r.Width}'h{f.ResetValue:X}, 1, 1, 0);");
            }
            sb.AppendLine("        endfunction");
            sb.AppendLine("    endclass");
            sb.AppendLine();
        }

        sb.AppendLine($"    class {pfx}_reg_block extends uvm_reg_block;");
        sb.AppendLine($"        `uvm_object_utils({pfx}_reg_block)");
        foreach (var r in block.Registers)
        {
            if (r.Kind == RegisterKind.MemWindow)
                sb.AppendLine($"        rand uvm_mem {r.Name.ToLowerInvariant()};");
            else
                sb.AppendLine($"        rand {pfx}_reg_{r.Name.ToLowerInvariant()} {r.Name.ToLowerInvariant()};");
        }
        sb.AppendLine("        uvm_reg_map default_map;");
        sb.AppendLine();
        sb.AppendLine($"        function new(string name = \"{pfx}_reg_block\");");
        sb.AppendLine("            super.new(name, UVM_NO_COVERAGE);");
        sb.AppendLine("        endfunction");
        sb.AppendLine("        virtual function void build();");
        string uvmEnd = block.Endian == Endianness.Big ? "UVM_BIG_ENDIAN" : "UVM_LITTLE_ENDIAN";
        sb.AppendLine($"            default_map = create_map(\"default_map\", 'h0, {block.AddrStride}, {uvmEnd});");
        foreach (var r in block.Registers)
        {
            string rn = r.Name.ToLowerInvariant();
            if (r.Kind == RegisterKind.MemWindow)
            {
                sb.AppendLine($"            {rn} = new(\"{r.Name}\", {r.MemDepth}, {r.Width}, \"RW\");");
                sb.AppendLine($"            {rn}.configure(this);");
                sb.AppendLine($"            default_map.add_mem({rn}, 'h{r.Offset:X}, \"RW\");");
            }
            else
            {
                string rAcc = r.HasSwWritableFields ? (r.HasSwReadableFields ? "RW" : "WO") : "RO";
                sb.AppendLine($"            {rn} = {pfx}_reg_{rn}::type_id::create(\"{rn}\");");
                sb.AppendLine($"            {rn}.configure(this);");
                sb.AppendLine($"            {rn}.build();");
                sb.AppendLine($"            default_map.add_reg({rn}, 'h{r.Offset:X}, \"{rAcc}\");");
            }
        }
        sb.AppendLine("            lock_model();");
        sb.AppendLine("        endfunction");
        sb.AppendLine("    endclass");
        sb.AppendLine($"endpackage : {pfx}_ral_pkg");
        return sb.ToString();
    }

    public static string GenerateRustNoStd(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string wordT = block.DataWidth <= 8 ? "u8" : block.DataWidth <= 16 ? "u16" : block.DataWidth <= 32 ? "u32" : "u64";
        ulong dataMask = block.DataWidth >= 64 ? ulong.MaxValue : (1UL << block.DataWidth) - 1UL;

        sb.AppendLine($"//! Auto-generated `#![no_std]` Rust Register HAL for `{block.Name}`.");
        sb.AppendLine($"//! Version: {block.Version} | Schema Hash: 0x{block.SchemaHash:X8} | Width: {block.DataWidth}-bit ({block.Endian})");
        sb.AppendLine("#![allow(dead_code, non_camel_case_types)]");
        sb.AppendLine();
        sb.AppendLine($"pub const MAGIC_ID: u32 = 0x{Validation.DesignRuleChecker.MagicId:X8};");
        sb.AppendLine($"pub const SCHEMA_HASH: u32 = 0x{block.SchemaHash:X8};");
        sb.AppendLine($"pub const DATA_WIDTH: usize = {block.DataWidth};");
        sb.AppendLine($"pub const DATA_MASK: {wordT} = 0x{dataMask:X};");
        sb.AppendLine($"pub const ADDR_STRIDE: usize = {block.AddrStride};");
        sb.AppendLine();

        foreach (var r in block.Registers)
        {
            string rMod = r.Name.ToLowerInvariant();
            sb.AppendLine($"/// Register `{r.Name}` @ `0x{r.Offset:X}` — {r.Description}");
            sb.AppendLine($"pub mod reg_{rMod} {{");
            sb.AppendLine($"    pub const OFFSET: usize = 0x{r.Offset:X};");
            sb.AppendLine($"    pub const RESET: {wordT} = 0x{r.ResetValue:X};");
            if (r.Kind == RegisterKind.MemWindow)
                sb.AppendLine($"    pub const DEPTH: usize = {r.MemDepth};");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string fn = f.Name.ToUpperInvariant();
                sb.AppendLine($"    pub const {fn}_LSB: u32 = {f.Lsb};");
                sb.AppendLine($"    pub const {fn}_MASK: {wordT} = 0x{f.Mask:X};");
                sb.AppendLine($"    #[inline] pub const fn get_{f.Name.ToLowerInvariant()}(v: {wordT}) -> {wordT} {{ (v >> {f.Lsb}) & 0x{f.RawMask:X} }}");
                sb.AppendLine($"    #[inline] pub const fn set_{f.Name.ToLowerInvariant()}(reg: {wordT}, v: {wordT}) -> {wordT} {{ (reg & !0x{f.Mask:X}) | ((v & 0x{f.RawMask:X}) << {f.Lsb}) }}");
            }
            sb.AppendLine("}");
            sb.AppendLine();
        }

        sb.AppendLine("/// Zero-overhead volatile MMIO register block handle.");
        sb.AppendLine("pub struct Device { base: usize }");
        sb.AppendLine("impl Device {");
        sb.AppendLine("    #[inline] pub const unsafe fn new(base: usize) -> Self { Self { base } }");
        sb.AppendLine($"    #[inline] pub fn read_raw(&self, offset: usize) -> {wordT} {{ unsafe {{ core::ptr::read_volatile((self.base + offset) as *const {wordT}) }} }}");
        sb.AppendLine($"    #[inline] pub fn write_raw(&self, offset: usize, val: {wordT}) {{ unsafe {{ core::ptr::write_volatile((self.base + offset) as *mut {wordT}, val) }} }}");
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a Chisel 3/6 Scala integration package ({name}_chisel.scala) providing:
    /// - Object `{Name}Regs` with compile-time address offsets, reset values, and field masks
    /// - Typed `BlackBox` wrapper `{Name}RegBlockBlackBox` instantiating the verified SystemVerilog RTL
    ///   directly inside RocketChip / Chipyard / Chisel SoCs!
    /// </summary>
    public static string GenerateChiselWrapper(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string cls = ToPascal(pfx);
        string rstPort = Rtl.HardeningPrimitives.ResetPortName(block.Reset);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `{pfx}`");
        sb.AppendLine($"// Schema Hash: 0x{block.SchemaHash:X8} | Data Width: {block.DataWidth} | Addr Width: {block.AddrWidth}");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"package regforge.{pfx}");
        sb.AppendLine();
        sb.AppendLine("import chisel3._");
        sb.AppendLine("import chisel3.util._");
        sb.AppendLine();
        sb.AppendLine($"object {cls}Regs {{");
        sb.AppendLine($"  val MagicId: BigInt    = BigInt(\"52464731\", 16)");
        sb.AppendLine($"  val SchemaHash: BigInt = BigInt(\"{block.SchemaHash:X8}\", 16)");
        sb.AppendLine($"  val AddrWidth: Int     = {block.AddrWidth}");
        sb.AppendLine($"  val DataWidth: Int     = {block.DataWidth}");
        sb.AppendLine($"  val ByteWidth: Int     = {block.ByteWidth}");
        foreach (var r in block.Registers)
            sb.AppendLine($"  val ADDR_{r.Name.ToUpperInvariant()}: BigInt = BigInt(\"{r.Offset:X}\", 16)");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"/** Chisel BlackBox wrapping the verified `{pfx}_regblock` SystemVerilog module. */");
        sb.AppendLine($"class {cls}RegBlockBlackBox extends BlackBox with HasBlackBoxResource {{");
        sb.AppendLine($"  override def desiredName: String = \"{pfx}_regblock\"");
        sb.AppendLine("  val io = IO(new Bundle {");
        sb.AppendLine("    val clk              = Input(Clock())");
        sb.AppendLine($"    val {rstPort,-16} = Input(Bool())");
        sb.AppendLine("    val req_valid        = Input(Bool())");
        sb.AppendLine("    val req_ready        = Output(Bool())");
        sb.AppendLine("    val req_write        = Input(Bool())");
        sb.AppendLine($"    val req_addr         = Input(UInt({block.AddrWidth}.W))");
        sb.AppendLine($"    val req_wdata        = Input(UInt({block.DataWidth}.W))");
        sb.AppendLine($"    val req_wstrb        = Input(UInt({block.ByteWidth}.W))");
        sb.AppendLine("    val resp_valid       = Output(Bool())");
        sb.AppendLine($"    val resp_rdata       = Output(UInt({block.DataWidth}.W))");
        sb.AppendLine("    val resp_err         = Output(Bool())");
        sb.AppendLine("    val irq_fault_o      = Output(Bool())");
        sb.AppendLine("    val irq_o            = Output(Bool())");
        sb.AppendLine("    val ecc_scrub_pulse_o = Output(Bool())");
        sb.AppendLine("    val health_summary_o = Output(UInt(64.W))");
        sb.AppendLine("  })");
        sb.AppendLine($"  addResource(\"/{pfx}_regblock.sv\")");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string ToPascal(string raw)
    {
        var sb = new StringBuilder();
        bool cap = true;
        foreach (char c in raw)
        {
            if (c is '_' or '-') { cap = true; continue; }
            sb.Append(cap ? char.ToUpperInvariant(c) : c);
            cap = false;
        }
        return sb.Length == 0 ? "RegBlock" : sb.ToString();
    }

    private static string Xml(string s) => SecurityElement.Escape(s) ?? "";
}
