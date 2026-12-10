using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Docs;

/// <summary>
/// Generates a clean GitHub-Flavored Markdown datasheet ({name}_datasheet.md)
/// linking standalone SVG bitfield diagrams and providing full memory map, lock, CDC, and field tables.
/// </summary>
public static class MarkdownDocGenerator
{
    public static string Generate(RegisterBlock block, bool includeSvgLinks = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# `{block.Name}` — Hardware Register Datasheet");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(block.Description))
        {
            sb.AppendLine(block.Description);
            sb.AppendLine();
        }

        sb.AppendLine("## Block Configuration");
        sb.AppendLine();
        sb.AppendLine("| Property | Value |");
        sb.AppendLine("| :--- | :--- |");
        sb.AppendLine($"| Version | `{block.Version}` |");
        sb.AppendLine($"| Schema Hash (CRC-32) | `0x{block.SchemaHash:X8}` |");
        sb.AppendLine($"| Address / Data Width | `{block.AddrWidth}`-bit / `{block.DataWidth}`-bit |");
        sb.AppendLine($"| Bus Interfaces | `{string.Join(", ", block.Buses)}` |");
        sb.AppendLine($"| Endianness / Bit Order | Logical `{block.Endian}`, Bus `{block.BusEndian}`, BitOrder `{block.BitOrder}` |");
        sb.AppendLine($"| Bit Packing / Vendor | `{block.BitPacking}` / `{block.Vendor}` |");
        sb.AppendLine($"| Debug UART (RFGP v1) | {(block.UartDebug.Enabled ? $"Enabled (`{block.UartDebug.BaudRate}` baud @ `{block.UartDebug.ClockHz:N0}` Hz)" : "Disabled")} |");
        sb.AppendLine();

        sb.AppendLine("## Memory Map");
        sb.AppendLine();
        sb.AppendLine("| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |");
        sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |");
        foreach (var reg in block.Registers)
        {
            string hard = reg.Hardening == HardeningKind.None ? "—" : (reg.Scrub ? $"{reg.Hardening}+Scrub" : reg.Hardening.ToString());
            string dom = reg.UsesCdc ? $"`{reg.ClockDomain}` ({reg.CdcKind})" : "`bus_clk`";
            sb.AppendLine($"| `0x{reg.Offset:X}` | [`{reg.Name}`](#{reg.Name.ToLowerInvariant()}) | `0x{reg.ResetValue:X}` | {hard} | `{reg.WriteMask}` | {reg.LockName ?? "—"} | {dom} | {reg.Description} |");
        }
        sb.AppendLine();

        if (block.Locks.Count > 0)
        {
            sb.AppendLine("## Lock Sequence Controllers");
            sb.AppendLine();
            sb.AppendLine("| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |");
            sb.AppendLine("| :--- | :--- | :--- | :--- | :--- |");
            foreach (var lk in block.Locks)
            {
                string keys = lk.Keys.Count > 0 ? string.Join(" → ", lk.Keys.Select(k => $"`0x{k:X}`")) : "Write `0` to lock permanently";
                sb.AppendLine($"| `{lk.Name}` | `0x{lk.Offset:X}` | `{lk.Mode}` | {keys} | {lk.TimeoutCycles} |");
            }
            sb.AppendLine();
        }

        sb.AppendLine("## Register Definitions");
        sb.AppendLine();
        foreach (var reg in block.Registers)
        {
            sb.AppendLine($"### `{reg.Name}`");
            sb.AppendLine();
            sb.AppendLine($"- **Offset:** `0x{reg.Offset:X}` | **Reset:** `0x{reg.ResetValue:X}` | **Hardening:** `{reg.Hardening}`{(reg.Scrub ? " (Auto-Scrub)" : "")} | **Write Mask:** `{reg.WriteMask}`");
            if (!string.IsNullOrEmpty(reg.LockName)) sb.AppendLine($"- **Lock Protection:** `{reg.LockName}`");
            if (reg.UsesCdc) sb.AppendLine($"- **Clock Domain Crossing:** `{reg.ClockDomain}` via `{reg.CdcKind}` ({reg.CdcStages} stages)");
            if (!string.IsNullOrWhiteSpace(reg.Description)) sb.AppendLine($"\n{reg.Description}");
            sb.AppendLine();

            if (includeSvgLinks)
            {
                sb.AppendLine($"![{reg.Name} Bitfield](svg/{reg.Name.ToLowerInvariant()}.svg)");
                sb.AppendLine();
            }

            sb.AppendLine("| Bits | Field | SW | HW | Reset | Description |");
            sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- |");
            foreach (var f in reg.Fields.OrderByDescending(x => x.Msb))
            {
                string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                string desc = f.Description;
                if (!string.IsNullOrEmpty(f.EnumType) && block.FindEnum(f.EnumType) is { } ed)
                {
                    desc += " Values: " + string.Join(", ", ed.Entries.Select(e => $"`{e.Value}`={e.Name}"));
                }
                sb.AppendLine($"| `{bits}` | `{f.Name}` | `{f.Access.ToString().ToUpperInvariant()}` | `{f.HwAccess.ToString().ToUpperInvariant()}` | `0x{f.ResetValue:X}` | {desc} |");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
