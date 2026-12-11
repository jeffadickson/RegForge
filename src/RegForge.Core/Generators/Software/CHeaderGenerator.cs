using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Software;

/// <summary>
/// Generates a clean, MISRA-C99-friendly header ({name}_regs.h) with Doxygen comments
/// for bare-metal C bootloaders, RTOS drivers, and legacy C toolchains.
/// </summary>
public static class CHeaderGenerator
{
    public static string Generate(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name.ToUpperInvariant();
        string guard = $"REGFORGE_{pfx}_REGS_H";
        string wordT = block.DataWidth <= 8 ? "uint8_t" : block.DataWidth <= 16 ? "uint16_t" : block.DataWidth <= 32 ? "uint32_t" : "uint64_t";
        string suf = block.DataWidth > 32 ? "ULL" : "U";
        ulong dataMask = block.DataWidth >= 64 ? ulong.MaxValue : (1UL << block.DataWidth) - 1UL;

        sb.AppendLine("/**");
        sb.AppendLine($" * @file {block.Name}_regs.h");
        sb.AppendLine($" * @brief Auto-generated C99 Register Map Header for `{block.Name}` (Schema 0x{block.SchemaHash:X8}).");
        sb.AppendLine(" */");
        sb.AppendLine($"#ifndef {guard}");
        sb.AppendLine($"#define {guard}");
        sb.AppendLine();
        sb.AppendLine("#include <stdint.h>");
        sb.AppendLine();
        sb.AppendLine($"#define {pfx}_MAGIC_ID     0x{Validation.DesignRuleChecker.MagicId:X8}U");
        sb.AppendLine($"#define {pfx}_SCHEMA_HASH  0x{block.SchemaHash:X8}U");
        sb.AppendLine($"#define {pfx}_DATA_WIDTH   {block.DataWidth}U");
        sb.AppendLine($"#define {pfx}_DATA_MASK    0x{dataMask:X}{suf}");
        sb.AppendLine($"#define {pfx}_ADDR_WIDTH   {block.AddrWidth}U");
        sb.AppendLine($"#define {pfx}_ADDR_STRIDE  {block.AddrStride}U");
        sb.AppendLine();

        foreach (var lk in block.Locks)
        {
            string lp = $"{pfx}_{lk.Name.ToUpperInvariant()}";
            sb.AppendLine($"/* Lock Sequence: {lk.Name} (mode={lk.Mode}, key_width={(lk.KeyWidth > 0 ? lk.KeyWidth : block.DataWidth)}) */");
            sb.AppendLine($"#define {lp}_KEY_COUNT {lk.Keys.Count}U");
            for (int i = 0; i < lk.Keys.Count; i++)
                sb.AppendLine($"#define {lp}_KEY_{i}     0x{lk.Keys[i]:X}{suf}");
            sb.AppendLine();
        }

        foreach (var r in block.Registers)
        {
            string rp = $"{pfx}_{r.Name.ToUpperInvariant()}";
            sb.AppendLine($"/* {r.Name} @ 0x{r.Offset:X} — {r.Description} */");
            sb.AppendLine($"#define {rp}_OFFSET  0x{r.Offset:X}U");
            sb.AppendLine($"#define {rp}_RESET   0x{r.ResetValue:X}{suf}");
            if (r.WriteMask == WriteMaskMode.UpperHalf)
            {
                int half = r.Width / 2;
                ulong loM = (1UL << half) - 1UL;
                sb.AppendLine($"#define {rp}_WMASK_PACK(mask, val) ((((({wordT})(mask)) & 0x{loM:X}{suf}) << {half}U) | ((({wordT})(val)) & ((({wordT})(mask)) & 0x{loM:X}{suf})))");
            }
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string fp = $"{rp}_{f.Name.ToUpperInvariant()}";
                sb.AppendLine($"#define {fp}_LSB    {f.Lsb}U");
                sb.AppendLine($"#define {fp}_WIDTH  {f.Width}U");
                sb.AppendLine($"#define {fp}_MASK   0x{f.Mask:X}{suf}");
                sb.AppendLine($"#define {fp}_GET(v) (((({wordT})(v)) >> {fp}_LSB) & 0x{f.RawMask:X}{suf})");
                sb.AppendLine($"#define {fp}_SET(v) ((((({wordT})(v)) & 0x{f.RawMask:X}{suf}) << {fp}_LSB))");
            }
            sb.AppendLine();
        }

        sb.AppendLine($"static inline {wordT} {block.Name.ToLowerInvariant()}_mmio_read(uintptr_t base, uintptr_t offset) {{");
        sb.AppendLine($"    return *(volatile const {wordT}*)(base + offset);");
        sb.AppendLine("}");
        sb.AppendLine($"static inline void {block.Name.ToLowerInvariant()}_mmio_write(uintptr_t base, uintptr_t offset, {wordT} val) {{");
        sb.AppendLine($"    *(volatile {wordT}*)(base + offset) = val;");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"#endif /* {guard} */");
        return sb.ToString();
    }
}
