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

    public static string GenerateUvmRal(RegisterBlock block) => GenerateUvmRal(block, null);

    // Each hierarchical leaf has a unique package identifier, including repeated variants.
    // The root locks the complete model after attaching the last submap.
    internal static string GenerateUvmRal(RegisterBlock block, string? instanceName)
    {
        var sb = new StringBuilder();
        bool nested = instanceName != null;
        string pfx = instanceName ?? block.Name;
        string Field(string name) => (nested ? "f_" : "") + name.ToLowerInvariant();
        string Register(string name) => (nested ? "r_" : "") + name.ToLowerInvariant();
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
                sb.AppendLine($"        rand uvm_reg_field {Field(f.Name)};");
            if (nested)
            {
                sb.AppendLine("        int unsigned rf_reads=0, rf_writes=0;");
                sb.AppendLine("        covergroup rf_coverage with function sample(uvm_reg_data_t word, bit direction);");
                sb.AppendLine("            option.per_instance = 1;");
                sb.AppendLine("            op: coverpoint direction { bins rd={1}; bins wr={0}; }");
                foreach (var f in r.Fields.OrderBy(x => x.Lsb))
                {
                    string id = Field(f.Name);
                    sb.AppendLine($"            cp_{id}: coverpoint word[{f.Msb}:{f.Lsb}] {{ bins zero={{0}}; bins nonzero={{[1:$]}}; }}");
                    if (f.IsSwReadable && f.IsSwWritable)
                        sb.AppendLine($"            access_{id}: cross op, cp_{id};");
                }
                sb.AppendLine("        endgroup");
                sb.AppendLine("        protected virtual function void sample(uvm_reg_data_t data, uvm_reg_data_t byte_en, bit is_read, uvm_reg_map map);");
                sb.AppendLine("            if (is_read) rf_reads++; else rf_writes++;");
                sb.AppendLine("            rf_coverage.sample(data, is_read);");
                sb.AppendLine("        endfunction");
            }
            sb.AppendLine($"        function new(string name = \"{r.Name}\");");
            sb.AppendLine($"            super.new(name, {r.Width}, UVM_NO_COVERAGE);");
            if (nested) sb.AppendLine("            rf_coverage = new();");
            sb.AppendLine("        endfunction");
            sb.AppendLine("        virtual function void build();");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string fn = Field(f.Name);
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
                sb.AppendLine($"        rand uvm_mem {Register(r.Name)};");
            else
                sb.AppendLine($"        rand {pfx}_reg_{r.Name.ToLowerInvariant()} {Register(r.Name)};");
        }
        if (!nested) sb.AppendLine("        uvm_reg_map default_map;");
        sb.AppendLine();
        sb.AppendLine($"        function new(string name = \"{pfx}_reg_block\");");
        sb.AppendLine("            super.new(name, UVM_NO_COVERAGE);");
        sb.AppendLine("        endfunction");
        sb.AppendLine("        virtual function void build();");
        string uvmEnd = block.Endian == Endianness.Big ? "UVM_BIG_ENDIAN" : "UVM_LITTLE_ENDIAN";
        sb.AppendLine($"            default_map = create_map(\"default_map\", 'h0, {block.AddrStride}, {uvmEnd});");
        foreach (var r in block.Registers)
        {
            string rn = Register(r.Name);
            if (r.Kind == RegisterKind.MemWindow)
            {
                sb.AppendLine($"            {rn} = new(\"{r.Name}\", {r.MemDepth}, {r.Width}, \"RW\");");
                sb.AppendLine($"            {rn}.configure(this);");
                sb.AppendLine($"            default_map.add_mem({rn}, 'h{r.Offset:X}, \"RW\");");
            }
            else
            {
                string rAcc = r.HasSwWritableFields ? (r.HasSwReadableFields ? "RW" : "WO") : "RO";
                sb.AppendLine($"            {rn} = {pfx}_reg_{r.Name.ToLowerInvariant()}::type_id::create(\"{rn}\");");
                sb.AppendLine($"            {rn}.configure(this);");
                sb.AppendLine($"            {rn}.build();");
                sb.AppendLine($"            default_map.add_reg({rn}, 'h{r.Offset:X}, \"{rAcc}\");");
            }
        }
        if (!nested) sb.AppendLine("            lock_model();");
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
        sb.AppendLine($"//! Register modules use logical words. Device raw methods transfer unchanged {block.BusEndian} bus words.");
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
            sb.AppendLine("/// ```text");
            sb.Append(Docs.AsciiBitfieldRenderer.Render(r, "/// "));
            sb.AppendLine("/// ```");
            sb.AppendLine($"pub mod reg_{rMod} {{");
            sb.AppendLine($"    pub const OFFSET: usize = 0x{r.Offset:X};");
            sb.AppendLine($"    pub const RESET: {wordT} = 0x{r.ResetValue:X};");
            if (r.Kind == RegisterKind.MemWindow)
                sb.AppendLine($"    pub const DEPTH: usize = {r.MemDepth};");
            else
            {
                // Keep access in the register module. In particular, a register
                // named RAW must never override the Device wire-level methods.
                if (r.HasSwReadableFields)
                {
                    sb.AppendLine("    /// Read a logical word for use with the field getters.");
                    sb.AppendLine($"    #[inline] pub fn read(device: &super::Device) -> {wordT} {{ super::convert_order(device.read_raw(OFFSET)) }}");
                }
                if (r.HasSwWritableFields)
                {
                    sb.AppendLine("    /// Write a logical word including any required write-mask or command bits.");
                    sb.AppendLine($"    #[inline] pub fn write(device: &super::Device, value: {wordT}) {{");
                    sb.AppendLine("        let wire = super::convert_order(value);");
                    sb.AppendLine("        device.write_raw(OFFSET, wire);");
                    if (r.Hardening == HardeningKind.Shadow)
                        sb.AppendLine("        device.write_raw(OFFSET, wire); // Commit the same staged word.");
                    sb.AppendLine("    }");
                }
            }
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string fn = f.Name.ToUpperInvariant();
                string fl = f.Name.ToLowerInvariant();
                sb.AppendLine($"    pub const {fn}_LSB: u32 = {f.Lsb};");
                sb.AppendLine($"    pub const {fn}_MASK: {wordT} = 0x{f.Mask:X};");
                sb.AppendLine($"    #[inline] pub const fn get_{fl}(v: {wordT}) -> {wordT} {{ (v >> {f.Lsb}) & 0x{f.RawMask:X} }}");
                sb.AppendLine($"    #[inline] pub const fn set_{fl}(reg: {wordT}, v: {wordT}) -> {wordT} {{ (reg & !0x{f.Mask:X}) | ((v & 0x{f.RawMask:X}) << {f.Lsb}) }}");
                if (f.CalibrationLut.Count >= 2)
                {
                    PhysicalCode.EmitLut(sb, f, wordT, fl, rust: true);
                    continue;
                }
                if (f.HasPhysicalConversion && f.Scale is { } fSc && fSc != 0.0)
                {
                    string uSuf = f.UnitSuffix.ToLowerInvariant();
                    string sSc = fSc.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                    string sOff = (f.PhysOffset ?? 0.0).ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                    string sMin = (f.PhysMin ?? 0.0).ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                    string sMax = (f.PhysMax ?? 0.0).ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                    if (f.IsSigned)
                    {
                        sb.AppendLine($"    #[inline] pub fn {fl}_to_{uSuf}(raw: {wordT}) -> f64 {{ let u = (raw as u64) & 0x{f.RawMask:X}u64; let s = if (u & (1u64 << {f.Width - 1})) != 0 {{ (u | !0x{f.RawMask:X}u64) as i64 }} else {{ u as i64 }}; (s as f64) * ({sSc}f64) + ({sOff}f64) }}");
                    }
                    else
                    {
                        sb.AppendLine($"    #[inline] pub fn {fl}_to_{uSuf}(raw: {wordT}) -> f64 {{ (((raw as u64) & 0x{f.RawMask:X}u64) as f64) * ({sSc}f64) + ({sOff}f64) }}");
                    }
                    sb.AppendLine($"    #[inline] pub fn {fl}_from_{uSuf}(val: f64) -> {wordT} {{ let c = if val < ({sMin}f64) {{ {sMin}f64 }} else if val > ({sMax}f64) {{ {sMax}f64 }} else {{ val }}; let sc = (c - ({sOff}f64)) / ({sSc}f64);");
                    PhysicalCode.EmitRust(sb, f, wordT, f.IsSigned);
                    sb.AppendLine("    }");
                }
            }
            sb.AppendLine("}");
            sb.AppendLine();
        }

        sb.AppendLine("/// Conversion is its own inverse. Preserve any upper carrier padding supplied by the caller.");
        sb.AppendLine($"#[inline] fn convert_order(value: {wordT}) -> {wordT} {{");
        if (!block.NeedsByteSwap)
            sb.AppendLine("    value");
        else if (block.ByteWidth is 3 or 5 or 6 or 7)
        {
            sb.AppendLine("    let mut bytes = value.to_le_bytes();");
            sb.AppendLine($"    bytes[..{block.ByteWidth}].reverse();");
            sb.AppendLine($"    {wordT}::from_le_bytes(bytes)");
        }
        else
            sb.AppendLine("    value.swap_bytes()");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/// Zero-overhead volatile MMIO register block handle.");
        sb.AppendLine("pub struct Device { base: usize }");
        sb.AppendLine("impl Device {");
        sb.AppendLine("    /// # Safety");
        sb.AppendLine("    /// The caller must ensure every accessed byte offset resolves to a valid,");
        sb.AppendLine("    /// aligned MMIO word and prevent conflicting access for the lifetime of the device.");
        sb.AppendLine("    #[inline] pub const unsafe fn new(base: usize) -> Self { Self { base } }");
        sb.AppendLine("    /// Read one wire word at a byte offset without lane conversion.");
        sb.AppendLine($"    #[inline] pub fn read_raw(&self, offset: usize) -> {wordT} {{ unsafe {{ core::ptr::read_volatile((self.base + offset) as *const {wordT}) }} }}");
        sb.AppendLine("    /// Write one wire word at a byte offset without lane conversion or shadow sequencing.");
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

    /// <summary>
    /// Generates a SpinalHDL Scala integration package ({name}_spinal.scala) providing:
    /// - Object `{Name}Regs` with compile-time address offsets, reset values, and field masks
    /// - Typed `BlackBox` wrapper `{Name}RegBlockBlackBox` instantiating the verified SystemVerilog RTL
    ///   with `addRTLPath` and explicit clock/reset mapping.
    /// </summary>
    public static string GenerateSpinalHdlWrapper(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string cls = ToPascal(pfx);
        string rstPort = Rtl.HardeningPrimitives.ResetPortName(block.Reset);
        bool activeLow = block.Reset is ResetStyle.AsyncLow or ResetStyle.SyncLow;

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Auto-Generated SpinalHDL Integration Wrapper for `{pfx}`");
        sb.AppendLine($"// Schema Hash: 0x{block.SchemaHash:X8} | Data Width: {block.DataWidth} | Addr Width: {block.AddrWidth}");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"package regforge.{pfx}");
        sb.AppendLine();
        sb.AppendLine("import spinal.core._");
        sb.AppendLine();
        sb.AppendLine($"object {cls}Regs {{");
        sb.AppendLine("  val MagicId: BigInt    = BigInt(\"52464731\", 16)");
        sb.AppendLine($"  val SchemaHash: BigInt = BigInt(\"{block.SchemaHash:X8}\", 16)");
        sb.AppendLine($"  val AddrWidth: Int     = {block.AddrWidth}");
        sb.AppendLine($"  val DataWidth: Int     = {block.DataWidth}");
        sb.AppendLine($"  val ByteWidth: Int     = {block.ByteWidth}");
        foreach (var r in block.Registers)
            sb.AppendLine($"  val ADDR_{r.Name.ToUpperInvariant()}: BigInt = BigInt(\"{r.Offset:X}\", 16)");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"/** SpinalHDL BlackBox wrapping the formally verified `{pfx}_regblock` RTL. */");
        sb.AppendLine($"class {cls}RegBlockBlackBox extends BlackBox {{");
        sb.AppendLine($"  setBlackBoxName(\"{pfx}_regblock\")");
        sb.AppendLine("  val io = new Bundle {");
        sb.AppendLine("    val clk               = in Bool()");
        sb.AppendLine($"    val {rstPort,-17} = in Bool()");
        sb.AppendLine("    val req_valid         = in Bool()");
        sb.AppendLine("    val req_ready         = out Bool()");
        sb.AppendLine("    val req_write         = in Bool()");
        sb.AppendLine($"    val req_addr          = in UInt({block.AddrWidth} bits)");
        sb.AppendLine($"    val req_wdata         = in Bits({block.DataWidth} bits)");
        sb.AppendLine($"    val req_wstrb         = in Bits({block.ByteWidth} bits)");
        sb.AppendLine("    val resp_valid        = out Bool()");
        sb.AppendLine($"    val resp_rdata        = out Bits({block.DataWidth} bits)");
        sb.AppendLine("    val resp_err          = out Bool()");
        sb.AppendLine("    val irq_fault_o       = out Bool()");
        sb.AppendLine("    val irq_o             = out Bool()");
        sb.AppendLine("    val ecc_scrub_pulse_o = out Bool()");
        sb.AppendLine("    val health_summary_o  = out Bits(64 bits)");
        sb.AppendLine("  }");
        sb.AppendLine("  noIoPrefix()");
        sb.AppendLine($"  mapClockDomain(clock = io.clk, reset = io.{rstPort}, resetActiveLevel = {(activeLow ? "LOW" : "HIGH")})");
        sb.AppendLine($"  addRTLPath(\"../{pfx}_regblock.sv\")");
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>
    /// Generates an Amaranth / nMigen Python HDL integration module ({name}_amaranth.py) providing:
    /// - Class `{Name}Regs` with address offsets, reset values, and field masks
    /// - Typed `Elaboratable` wrapper `{Name}RegBlock` instantiating `{name}_regblock` via `Instance(...)`.
    /// </summary>
    public static string GenerateAmaranthWrapper(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string cls = ToPascal(pfx);
        string rstPort = Rtl.HardeningPrimitives.ResetPortName(block.Reset);
        bool activeLow = block.Reset is ResetStyle.AsyncLow or ResetStyle.SyncLow;

        sb.AppendLine($"\"\"\"RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `{pfx}`.");
        sb.AppendLine($"Schema Hash: 0x{block.SchemaHash:X8} | Data Width: {block.DataWidth} | Addr Width: {block.AddrWidth}");
        sb.AppendLine("\"\"\"");
        sb.AppendLine("from __future__ import annotations");
        sb.AppendLine();
        sb.AppendLine("try:");
        sb.AppendLine("    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal");
        sb.AppendLine("except ImportError:  # Fallback for legacy nMigen installations");
        sb.AppendLine("    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore");
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine($"class {cls}Regs:");
        sb.AppendLine("    \"\"\"Compile-time register map constants for Amaranth/nMigen testbenches & SoCs.\"\"\"");
        sb.AppendLine("    MAGIC_ID    = 0x52464731");
        sb.AppendLine($"    SCHEMA_HASH = 0x{block.SchemaHash:X8}");
        sb.AppendLine($"    ADDR_WIDTH  = {block.AddrWidth}");
        sb.AppendLine($"    DATA_WIDTH  = {block.DataWidth}");
        sb.AppendLine($"    BYTE_WIDTH  = {block.ByteWidth}");
        foreach (var r in block.Registers)
            sb.AppendLine($"    ADDR_{r.Name.ToUpperInvariant()} = 0x{r.Offset:X}");
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine($"class {cls}RegBlock(Elaboratable):");
        sb.AppendLine($"    \"\"\"Typed Amaranth/nMigen BlackBox Elaboratable wrapping `{pfx}_regblock.sv`.\"\"\"");
        sb.AppendLine();
        sb.AppendLine("    def __init__(self) -> None:");
        sb.AppendLine("        self.req_valid         = Signal()");
        sb.AppendLine("        self.req_ready         = Signal()");
        sb.AppendLine("        self.req_write         = Signal()");
        sb.AppendLine($"        self.req_addr          = Signal({block.AddrWidth})");
        sb.AppendLine($"        self.req_wdata         = Signal({block.DataWidth})");
        sb.AppendLine($"        self.req_wstrb         = Signal({block.ByteWidth})");
        sb.AppendLine("        self.resp_valid        = Signal()");
        sb.AppendLine($"        self.resp_rdata        = Signal({block.DataWidth})");
        sb.AppendLine("        self.resp_err          = Signal()");
        sb.AppendLine("        self.irq_fault_o       = Signal()");
        sb.AppendLine("        self.irq_o             = Signal()");
        sb.AppendLine("        self.ecc_scrub_pulse_o = Signal()");
        sb.AppendLine("        self.health_summary_o  = Signal(64)");
        sb.AppendLine();
        sb.AppendLine("    def elaborate(self, platform) -> Module:");
        sb.AppendLine("        m = Module()");
        sb.AppendLine("        rst_sig = ~ResetSignal(\"sync\")" + (activeLow ? "" : "  # active-high"));
        if (!activeLow)
        {
            sb.Length -= ("        rst_sig = ~ResetSignal(\"sync\")  # active-high" + Environment.NewLine).Length;
            sb.AppendLine("        rst_sig = ResetSignal(\"sync\")");
        }
        sb.AppendLine($"        m.submodules.{pfx}_inst = Instance(");
        sb.AppendLine($"            \"{pfx}_regblock\",");
        sb.AppendLine("            i_clk=ClockSignal(\"sync\"),");
        sb.AppendLine($"            i_{rstPort}=rst_sig,");
        sb.AppendLine("            i_req_valid=self.req_valid,");
        sb.AppendLine("            o_req_ready=self.req_ready,");
        sb.AppendLine("            i_req_write=self.req_write,");
        sb.AppendLine("            i_req_addr=self.req_addr,");
        sb.AppendLine("            i_req_wdata=self.req_wdata,");
        sb.AppendLine("            i_req_wstrb=self.req_wstrb,");
        sb.AppendLine("            o_resp_valid=self.resp_valid,");
        sb.AppendLine("            o_resp_rdata=self.resp_rdata,");
        sb.AppendLine("            o_resp_err=self.resp_err,");
        sb.AppendLine("            o_irq_fault_o=self.irq_fault_o,");
        sb.AppendLine("            o_irq_o=self.irq_o,");
        sb.AppendLine("            o_ecc_scrub_pulse_o=self.ecc_scrub_pulse_o,");
        sb.AppendLine("            o_health_summary_o=self.health_summary_o,");
        sb.AppendLine("        )");
        sb.AppendLine("        return m");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a Clash (Haskell HDL) integration module ({Name}RegBlock.hs) providing:
    /// - Strongly typed `BitVector` register address constants and bus request/response records
    /// - Clash Verilog BlackBox primitive annotation (`{-# ANN ... BlackBox #-}`) binding `{name}_regblock`.
    /// </summary>
    public static string GenerateClashWrapper(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        string cls = ToPascal(pfx);
        string rstPort = Rtl.HardeningPrimitives.ResetPortName(block.Reset);

        sb.AppendLine("-- =============================================================================");
        sb.AppendLine($"-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `{pfx}`");
        sb.AppendLine($"-- Schema Hash: 0x{block.SchemaHash:X8} | Data Width: {block.DataWidth} | Addr Width: {block.AddrWidth}");
        sb.AppendLine("-- =============================================================================");
        sb.AppendLine("{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}");
        sb.AppendLine($"module RegForge.{cls}RegBlock where");
        sb.AppendLine();
        sb.AppendLine("import Clash.Prelude");
        sb.AppendLine("import Clash.Annotations.Primitive");
        sb.AppendLine();
        sb.AppendLine($"type RegAddr = BitVector {block.AddrWidth}");
        sb.AppendLine($"type RegData = BitVector {block.DataWidth}");
        sb.AppendLine($"type RegStrb = BitVector {block.ByteWidth}");
        sb.AppendLine();
        sb.AppendLine("magicId :: BitVector 32");
        sb.AppendLine("magicId = 0x52464731");
        sb.AppendLine();
        sb.AppendLine("schemaHash :: BitVector 32");
        sb.AppendLine($"schemaHash = 0x{block.SchemaHash:X8}");
        sb.AppendLine();
        foreach (var r in block.Registers)
        {
            string fn = "addr" + ToPascal(r.Name);
            sb.AppendLine($"{fn} :: RegAddr");
            sb.AppendLine($"{fn} = 0x{r.Offset:X}");
        }
        sb.AppendLine();
        sb.AppendLine("data RegReq = RegReq");
        sb.AppendLine("  { reqValid :: Bool");
        sb.AppendLine("  , reqWrite :: Bool");
        sb.AppendLine("  , reqAddr  :: RegAddr");
        sb.AppendLine("  , reqWdata :: RegData");
        sb.AppendLine("  , reqWstrb :: RegStrb");
        sb.AppendLine("  } deriving (Generic, NFDataX, Show, Eq)");
        sb.AppendLine();
        sb.AppendLine("data RegResp = RegResp");
        sb.AppendLine("  { respValid :: Bool");
        sb.AppendLine("  , respRdata :: RegData");
        sb.AppendLine("  , respErr   :: Bool");
        sb.AppendLine("  , irqFault  :: Bool");
        sb.AppendLine("  , irqOut    :: Bool");
        sb.AppendLine("  } deriving (Generic, NFDataX, Show, Eq)");
        sb.AppendLine();
        sb.AppendLine($"-- | Clash Verilog BlackBox binding to `{pfx}_regblock` (clk, {rstPort}).");
        sb.AppendLine($"{{-# NOINLINE {pfx}RegBlockBB #-}}");
        sb.AppendLine($"{pfx}RegBlockBB");
        sb.AppendLine("  :: Clock dom -> Reset dom");
        sb.AppendLine("  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb");
        sb.AppendLine("  -> Signal dom (Bool, RegData, Bool, Bool, Bool)");
        sb.AppendLine($"{pfx}RegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)");
        sb.AppendLine($"{{-# ANN {pfx}RegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] \"\"\"");
        sb.AppendLine("BlackBox:");
        sb.AppendLine($"  name: RegForge.{cls}RegBlock.{pfx}RegBlockBB");
        sb.AppendLine("  kind: Declaration");
        sb.AppendLine("  template: |-");
        sb.AppendLine($"    {pfx}_regblock ~GENSYM[{pfx}_inst][0] (");
        sb.AppendLine("      .clk(~ARG[0]),");
        sb.AppendLine($"      .{rstPort}(~ARG[1]),");
        sb.AppendLine("      .req_valid(~ARG[2]),");
        sb.AppendLine("      .req_ready(),");
        sb.AppendLine("      .req_write(~ARG[3]),");
        sb.AppendLine("      .req_addr(~ARG[4]),");
        sb.AppendLine("      .req_wdata(~ARG[5]),");
        sb.AppendLine("      .req_wstrb(~ARG[6]),");
        sb.AppendLine("      .resp_valid(~RESULT[0]),");
        sb.AppendLine("      .resp_rdata(~RESULT[1]),");
        sb.AppendLine("      .resp_err(~RESULT[2]),");
        sb.AppendLine("      .irq_fault_o(~RESULT[3]),");
        sb.AppendLine("      .irq_o(~RESULT[4]),");
        sb.AppendLine("      .ecc_scrub_pulse_o(),");
        sb.AppendLine("      .health_summary_o()");
        sb.AppendLine("    );");
        sb.AppendLine("\"\"\") #-}}");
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
