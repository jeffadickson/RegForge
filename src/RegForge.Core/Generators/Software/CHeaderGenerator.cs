using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Software;

/// <summary>
/// Generates a clean, MISRA-C99-friendly header ({name}_regs.h) with Doxygen comments
/// for bare-metal C bootloaders, RTOS drivers, and legacy C toolchains.
/// </summary>
public static class CHeaderGenerator
{
    // Both MMIO adapters transfer a native integer once. Reverse only payload
    // bytes, never the extra lane in e.g. the uint32_t carrier of a 24-bit bus.
    // Pass through the caller's padding without reading a write-only register.
    internal static string ReversePayloadBytes(int bytes)
    {
        List<string> terms = [];
        if (bytes is 3 or 5 or 6 or 7)
        {
            ulong padding = (ulong.MaxValue << (8 * bytes)) & (bytes == 3 ? uint.MaxValue : ulong.MaxValue);
            terms.Add($"(v & 0x{padding:X}ULL)");
        }
        for (int lane = 0; lane < bytes; lane++)
        {
            int shift = (bytes - 1 - 2 * lane) * 8;
            string part = $"(v & 0x{0xFFUL << (8 * lane):X}ULL)";
            terms.Add(shift == 0 ? part : $"({part} {(shift > 0 ? "<<" : ">>")} {Math.Abs(shift)}U)");
        }
        return string.Join(" | ", terms);
    }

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
            sb.AppendLine($"/* {r.Name} @ 0x{r.Offset:X} — {r.Description}");
            sb.Append(Docs.AsciiBitfieldRenderer.Render(r, " * "));
            sb.AppendLine(" */");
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
                if (f.CalibrationLut.Count >= 2)
                {
                    PhysicalCode.EmitLut(sb, f, wordT, $"{block.Name.ToLowerInvariant()}_{r.Name.ToLowerInvariant()}_{f.Name.ToLowerInvariant()}", rust: false);
                    continue;
                }
                if (f.HasPhysicalConversion && f.Scale is { } fSc && fSc != 0.0)
                {
                    string uSuf = f.UnitSuffix;
                    string fnPfx = $"{block.Name.ToLowerInvariant()}_{r.Name.ToLowerInvariant()}_{f.Name.ToLowerInvariant()}";
                    string sSc = PhysicalCode.Literal(fSc);
                    string sOff = PhysicalCode.Literal((f.PhysOffset ?? 0.0));
                    string sMin = PhysicalCode.Literal((f.PhysMin ?? 0.0));
                    string sMax = PhysicalCode.Literal((f.PhysMax ?? 0.0));
                    sb.AppendLine($"static inline double {fnPfx}_to_{uSuf}({wordT} raw) {{");
                    if (f.IsSigned)
                    {
                        sb.AppendLine($"    uint64_t u = ((uint64_t)(raw) & 0x{f.RawMask:X}ULL);");
                        sb.AppendLine($"    int64_t s = (u & (1ULL << {f.Width - 1}U)) ? (int64_t)(u | ~0x{f.RawMask:X}ULL) : (int64_t)u;");
                        sb.AppendLine($"    return ((double)s) * ({sSc}) + ({sOff});");
                    }
                    else
                    {
                        sb.AppendLine($"    return ((double)((raw) & 0x{f.RawMask:X}{suf})) * ({sSc}) + ({sOff});");
                    }
                    sb.AppendLine("}");
                    sb.AppendLine($"static inline {wordT} {fnPfx}_from_{uSuf}(double phys_val) {{");
                    sb.AppendLine($"    double c = (phys_val < ({sMin})) ? ({sMin}) : ((phys_val > ({sMax})) ? ({sMax}) : phys_val);");
                    sb.AppendLine($"    double sc = (c - ({sOff})) / ({sSc});");
                    PhysicalCode.EmitC(sb, f, wordT, "sc", "    ", f.IsSigned);
                    sb.AppendLine("}");
                }
            }
            sb.AppendLine();
        }

        string io = block.Name.ToLowerInvariant();
        if (block.NeedsByteSwap)
        {
            sb.AppendLine("/* MMIO accepts logical words. Reverse active bus lanes only, passing through carrier padding. */");
            sb.AppendLine($"static inline {wordT} {io}_swap_payload({wordT} v) {{");
            sb.AppendLine($"    return ({wordT})({ReversePayloadBytes(block.ByteWidth)});");
            sb.AppendLine("}");
        }
        string ConvertWord(string value) => block.NeedsByteSwap ? $"{io}_swap_payload({value})" : value;
        sb.AppendLine($"static inline {wordT} {io}_mmio_read(uintptr_t base, uintptr_t offset) {{");
        sb.AppendLine($"    return {ConvertWord($"*(volatile const {wordT}*)(base + offset)")};");
        sb.AppendLine("}");
        sb.AppendLine($"static inline void {io}_mmio_write(uintptr_t base, uintptr_t offset, {wordT} val) {{");
        sb.AppendLine($"    *(volatile {wordT}*)(base + offset) = {ConvertWord("val")};");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"#endif /* {guard} */");
        return sb.ToString();
    }
}
