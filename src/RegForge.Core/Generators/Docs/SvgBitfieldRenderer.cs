using System.Security;
using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Docs;

/// <summary>
/// Renders publication-grade, zero-dependency vector SVG bitfield diagrams for every register,
/// plus architectural diagrams for RFGP v1 UART packets and CDC/Hardening topology.
/// </summary>
public static class SvgBitfieldRenderer
{
    public static string RenderRegisterBitfield(RegisterBlock block, RegisterDef reg)
    {
        int width = reg.Width;
        int lanes = width > 32 ? 2 : 1;
        int bitsPerLane = (width + lanes - 1) / lanes;
        int bitW = bitsPerLane <= 8 ? 64 : bitsPerLane <= 16 ? 44 : bitsPerLane <= 24 ? 34 : 26;
        int padL = 56;
        int padR = 20;
        int padT = 36;
        int boxH = 54;
        int lanePitch = 128;
        int svgW = padL + bitsPerLane * bitW + padR;
        int svgH = padT + lanes * lanePitch + 34;

        var sb = new StringBuilder();
        sb.AppendLine($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {svgW} {svgH}" width="{svgW}" height="{svgH}" font-family="'Segoe UI', Inter, system-ui, sans-serif">""");
        sb.AppendLine("""  <defs>""");
        sb.AppendLine("""    <pattern id="rsvdHatch" width="6" height="6" patternTransform="rotate(45 0 0)" patternUnits="userSpaceOnUse">""");
        sb.AppendLine("""      <rect width="6" height="6" fill="#1e293b"/>""");
        sb.AppendLine("""      <line x1="0" y1="0" x2="0" y2="6" stroke="#334155" stroke-width="2"/>""");
        sb.AppendLine("""    </pattern>""");
        sb.AppendLine("""    <pattern id="wmaskHatch" width="6" height="6" patternTransform="rotate(-45 0 0)" patternUnits="userSpaceOnUse">""");
        sb.AppendLine("""      <rect width="6" height="6" fill="#312e81"/>""");
        sb.AppendLine("""      <line x1="0" y1="0" x2="0" y2="6" stroke="#4f46e5" stroke-width="1.5"/>""");
        sb.AppendLine("""    </pattern>""");
        sb.AppendLine("""  </defs>""");
        sb.AppendLine($"""  <rect x="0" y="0" width="{svgW}" height="{svgH}" rx="8" fill="#0f172a" stroke="#334155" stroke-width="1"/>""");

        // Header line
        string badges = BuildHeaderBadges(block, reg);
        sb.AppendLine($"""  <text x="14" y="22" fill="#f8fafc" font-size="13" font-weight="700">{Esc(reg.Name)} @ 0x{reg.Offset:X} ({width}-bit, Reset 0x{reg.ResetValue:X})</text>""");
        sb.AppendLine($"""  <text x="{svgW - 14}" y="22" fill="#94a3b8" font-size="11" text-anchor="end">{Esc(badges)}</text>""");

        // Build per-bit ownership map (index = physical LSB0 bit [0..width-1])
        var bitField = new FieldDef?[width];
        foreach (var f in reg.Fields)
        {
            for (int b = f.Lsb; b <= f.Msb && b < width; b++)
                bitField[b] = f;
        }

        int upperMaskStart = reg.WriteMask == WriteMaskMode.UpperHalf ? width / 2 : width;

        for (int lane = 0; lane < lanes; lane++)
        {
            // Top lane is higher bits (e.g. 63..32 or 47..24), bottom lane is lower bits (31..0 or 23..0)
            int laneHi = width - 1 - lane * bitsPerLane;
            int laneLo = Math.Max(0, laneHi - bitsPerLane + 1);
            int laneBits = laneHi - laneLo + 1;
            int yTop = padT + lane * lanePitch + 18;

            // Lane label on left
            sb.AppendLine($"""  <text x="{padL - 8}" y="{yTop + boxH / 2 + 4}" fill="#64748b" font-size="10" text-anchor="end" font-family="monospace">[{laneHi}:{laneLo}]</text>""");

            // Draw bit index ticks & reset bit values
            for (int col = 0; col < laneBits; col++)
            {
                int physBit = laneHi - col;
                int dispBit = block.BitOrder == BitOrder.Msb0 ? (width - 1 - physBit) : physBit;
                int x = padL + col * bitW;
                int cx = x + bitW / 2;

                // Byte-lane vertical guide every 8 bits
                if (col > 0 && col % 8 == 0)
                    sb.AppendLine($"""  <line x1="{x}" y1="{yTop - 14}" x2="{x}" y2="{yTop + boxH + 18}" stroke="#475569" stroke-width="1" stroke-dasharray="3,2"/>""");

                sb.AppendLine($"""  <text x="{cx}" y="{yTop - 5}" fill="#94a3b8" font-size="9.5" text-anchor="middle" font-family="monospace">{dispBit}</text>""");
                ulong rbit = (reg.ResetValue >> physBit) & 1UL;
                sb.AppendLine($"""  <text x="{cx}" y="{yTop + boxH + 13}" fill="{(rbit == 1 ? "#38bdf8" : "#64748b")}" font-size="9.5" text-anchor="middle" font-family="monospace">{rbit}</text>""");
            }
            sb.AppendLine($"""  <text x="{padL - 8}" y="{yTop + boxH + 13}" fill="#64748b" font-size="9" text-anchor="end">RST:</text>""");

            // Group contiguous runs of identical field (or reserved / upper write-mask)
            int c = 0;
            while (c < laneBits)
            {
                int physStart = laneHi - c;
                var owner = bitField[physStart];
                bool isWmask = owner is null && physStart >= upperMaskStart;
                int run = 1;
                while (c + run < laneBits)
                {
                    int pb = laneHi - (c + run);
                    var nextOwner = bitField[pb];
                    bool nextWmask = nextOwner is null && pb >= upperMaskStart;
                    if (nextOwner == owner && nextWmask == isWmask) run++;
                    else break;
                }

                int rx = padL + c * bitW;
                int rw = run * bitW;
                int rcx = rx + rw / 2;
                int rcy = yTop + boxH / 2;

                string fill = owner is not null ? AccessFill(owner.Access, reg.IsLockRegister)
                    : isWmask ? "url(#wmaskHatch)"
                    : "url(#rsvdHatch)";
                string stroke = owner is not null ? AccessStroke(owner.Access, reg.IsLockRegister)
                    : isWmask ? "#6366f1" : "#334155";

                sb.AppendLine($"""  <rect x="{rx + 0.5:0.0}" y="{yTop}" width="{rw - 1:0.0}" height="{boxH}" rx="3" fill="{fill}" stroke="{stroke}" stroke-width="1.2"/>""");

                // Internal bit sub-ticks inside wide fields
                for (int k = 1; k < run; k++)
                {
                    int tx = rx + k * bitW;
                    sb.AppendLine($"""  <line x1="{tx}" y1="{yTop}" x2="{tx}" y2="{yTop + 6}" stroke="{stroke}" stroke-opacity="0.45" stroke-width="1"/>""");
                    sb.AppendLine($"""  <line x1="{tx}" y1="{yTop + boxH - 6}" x2="{tx}" y2="{yTop + boxH}" stroke="{stroke}" stroke-opacity="0.45" stroke-width="1"/>""");
                }

                string label = owner?.Name ?? (isWmask ? "WRITE_MASK (bit-enable for [15:0])" : "RSVD");
                string accessTag = owner is not null ? owner.Access.ToString().ToUpperInvariant() : (isWmask ? "WO-MASK" : "—");
                string textColor = owner is not null ? "#f8fafc" : (isWmask ? "#c7d2fe" : "#64748b");

                if (rw < 54 && label.Length > 3)
                {
                    // Rotate narrow 1-2 bit field labels cleanly so they NEVER overlap!
                    string shortLbl = label.Length > 10 ? label[..9] + "…" : label;
                    sb.AppendLine($"""  <text x="{rcx}" y="{rcy + 2}" fill="{textColor}" font-size="9.5" font-weight="600" text-anchor="middle" transform="rotate(-65 {rcx} {rcy})">{Esc(shortLbl)}</text>""");
                }
                else
                {
                    int maxChars = Math.Max(4, rw / 7);
                    string shown = label.Length > maxChars ? label[..(maxChars - 1)] + "…" : label;
                    sb.AppendLine($"""  <text x="{rcx}" y="{rcy - 2}" fill="{textColor}" font-size="11" font-weight="600" text-anchor="middle">{Esc(shown)}</text>""");
                    sb.AppendLine($"""  <text x="{rcx}" y="{rcy + 13}" fill="#cbd5e1" font-size="9" text-anchor="middle" opacity="0.85">{Esc(accessTag)}</text>""");
                }

                c += run;
            }
        }

        // Compact legend at bottom
        int ly = svgH - 12;
        var legend = new (string Label, string Fill, string Stroke)[]
        {
            ("RW", "#1d4ed8", "#60a5fa"),
            ("RO / CONST", "#047857", "#34d399"),
            ("W1C / W1S / RC", "#b45309", "#fbbf24"),
            ("WO / W1P", "#7e22ce", "#c084fc"),
            ("LOCK", "#be123c", "#fb7185"),
            ("RESERVED", "#1e293b", "#475569")
        };
        int lx = 14;
        foreach (var item in legend)
        {
            sb.AppendLine($"""  <rect x="{lx}" y="{ly - 9}" width="10" height="10" rx="2" fill="{item.Fill}" stroke="{item.Stroke}" stroke-width="1"/>""");
            sb.AppendLine($"""  <text x="{lx + 14}" y="{ly}" fill="#94a3b8" font-size="9.5">{item.Label}</text>""");
            lx += 26 + item.Label.Length * 6;
        }

        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    public static string RenderRfgpPacketSvg()
    {
        var sb = new StringBuilder();
        const int svgW = 860, svgH = 128;
        sb.AppendLine($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {svgW} {svgH}" width="{svgW}" height="{svgH}" font-family="'Segoe UI', Inter, system-ui, sans-serif">""");
        sb.AppendLine($"""  <rect x="0" y="0" width="{svgW}" height="{svgH}" rx="8" fill="#0f172a" stroke="#334155"/>""");
        sb.AppendLine("""  <text x="16" y="22" fill="#f8fafc" font-size="13" font-weight="700">RFGP v1 Checked Debug UART Packet Frame (CRC-16/CCITT-FALSE)</text>""");

        var segments = new (string Name, string Sub, int W, string Fill, string Stroke)[]
        {
            ("SOF0", "0xA5 (1B)", 70, "#334155", "#64748b"),
            ("SOF1", "0x5A (1B)", 70, "#334155", "#64748b"),
            ("VER_FLAGS", "0x01 / 0x81", 95, "#1e3a8a", "#60a5fa"),
            ("SEQ", "0..255 (1B)", 75, "#1e3a8a", "#60a5fa"),
            ("CMD", "0x01..0x07", 85, "#065f46", "#34d399"),
            ("LEN", "uint16 LE (2B)", 100, "#1e3a8a", "#60a5fa"),
            ("PAYLOAD", "0..72 bytes (Addr, Mask, Data, Status)", 230, "#4c1d95", "#a78bfa"),
            ("CRC-16", "CCITT (2B BE)", 105, "#9f1239", "#fb7185")
        };

        int x = 15, y = 40, h = 50;
        int crcStart = 0, crcEnd = 0;
        foreach (var s in segments)
        {
            if (s.Name == "VER_FLAGS") crcStart = x;
            if (s.Name == "PAYLOAD") crcEnd = x + s.W;
            sb.AppendLine($"""  <rect x="{x}" y="{y}" width="{s.W - 2}" height="{h}" rx="4" fill="{s.Fill}" stroke="{s.Stroke}" stroke-width="1.2"/>""");
            sb.AppendLine($"""  <text x="{x + s.W / 2}" y="{y + 22}" fill="#f8fafc" font-size="11" font-weight="700" text-anchor="middle">{Esc(s.Name)}</text>""");
            sb.AppendLine($"""  <text x="{x + s.W / 2}" y="{y + 38}" fill="#cbd5e1" font-size="9.5" text-anchor="middle">{Esc(s.Sub)}</text>""");
            x += s.W;
        }

        // CRC coverage bracket
        sb.AppendLine($"""  <path d="M {crcStart} {y + h + 6} L {crcStart} {y + h + 14} L {crcEnd - 2} {y + h + 14} L {crcEnd - 2} {y + h + 6}" fill="none" stroke="#fb7185" stroke-width="1.5"/>""");
        sb.AppendLine($"""  <text x="{(crcStart + crcEnd) / 2}" y="{y + h + 27}" fill="#fda4af" font-size="10" text-anchor="middle">Covered by CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF)</text>""");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    /// <summary>Renders an architectural block diagram SVG showing Host Buses, Debug UART Arbiter, Hardening Engines, and CDC Clock Domains.</summary>
    public static string RenderArchitectureSvg(RegisterBlock block)
    {
        var sb = new StringBuilder();
        const int svgW = 860, svgH = 260;
        sb.AppendLine($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {svgW} {svgH}" width="{svgW}" height="{svgH}" font-family="'Segoe UI', Inter, system-ui, sans-serif">""");
        sb.AppendLine($"""  <rect x="0" y="0" width="{svgW}" height="{svgH}" rx="8" fill="#0f172a" stroke="#334155"/>""");
        sb.AppendLine($"""  <text x="16" y="24" fill="#f8fafc" font-size="13.5" font-weight="700">{Esc(block.Name)} — Hardware Architecture, Hardening &amp; CDC Topology</text>""");

        // Left: Host Bus & Debug UART
        sb.AppendLine("""  <rect x="18" y="46" width="165" height="68" rx="6" fill="#1e3a8a" stroke="#60a5fa" stroke-width="1.3"/>""");
        sb.AppendLine("""  <text x="100" y="72" fill="#f8fafc" font-size="11.5" font-weight="700" text-anchor="middle">Primary Host Bus</text>""");
        sb.AppendLine($"""  <text x="100" y="92" fill="#bfdbfe" font-size="10" text-anchor="middle">{Esc(string.Join(" / ", block.Buses))}</text>""");

        if (block.UartDebug.Enabled)
        {
            sb.AppendLine("""  <rect x="18" y="136" width="165" height="68" rx="6" fill="#4c1d95" stroke="#a78bfa" stroke-width="1.3"/>""");
            sb.AppendLine("""  <text x="100" y="162" fill="#f8fafc" font-size="11.5" font-weight="700" text-anchor="middle">Debug UART Bridge</text>""");
            sb.AppendLine($"""  <text x="100" y="182" fill="#ddd6fe" font-size="10" text-anchor="middle">RFGP v1 ({block.UartDebug.BaudRate} 8N1)</text>""");
            sb.AppendLine("""  <rect x="210" y="88" width="76" height="72" rx="6" fill="#334155" stroke="#94a3b8"/>""");
            sb.AppendLine("""  <text x="248" y="120" fill="#f8fafc" font-size="10.5" font-weight="700" text-anchor="middle">2:1 Bus</text>""");
            sb.AppendLine("""  <text x="248" y="136" fill="#cbd5e1" font-size="10" text-anchor="middle">Arbiter</text>""");
            sb.AppendLine("""  <line x1="183" y1="80" x2="210" y2="112" stroke="#60a5fa" stroke-width="1.5"/>""");
            sb.AppendLine("""  <line x1="183" y1="170" x2="210" y2="138" stroke="#a78bfa" stroke-width="1.5"/>""");
            sb.AppendLine("""  <line x1="286" y1="124" x2="318" y2="124" stroke="#38bdf8" stroke-width="2"/>""");
        }
        else
        {
            sb.AppendLine("""  <line x1="183" y1="80" x2="318" y2="124" stroke="#38bdf8" stroke-width="2"/>""");
        }

        // Center: Core RegBlock + Safety Suite
        sb.AppendLine("""  <rect x="318" y="42" width="286" height="196" rx="8" fill="#0b1222" stroke="#38bdf8" stroke-width="1.5"/>""");
        sb.AppendLine($"""  <text x="461" y="64" fill="#38bdf8" font-size="12" font-weight="700" text-anchor="middle">{Esc(block.Name)}_regblock ({block.DataWidth}-bit)</text>""");
        sb.AppendLine($"""  <text x="461" y="82" fill="#94a3b8" font-size="10" text-anchor="middle">Endian: {block.Endian} (Bus {block.BusEndian}) | BitOrder: {block.BitOrder}</text>""");

        var features = new List<(string Label, string Fill)>
        {
            ($"Locks: {block.Locks.Count}", block.HasAnyLocks ? "#be123c" : "#1e293b"),
            ($"TMR: {block.Registers.Count(r => r.Hardening == HardeningKind.Tmr)}", block.HasAnyTmr ? "#065f46" : "#1e293b"),
            ($"SECDED+Scrub: {block.Registers.Count(r => r.Hardening is HardeningKind.SecdedHsiao or HardeningKind.SecdedHamming)}", block.HasAnySecded ? "#065f46" : "#1e293b"),
            ($"Parity: {block.Registers.Count(r => r.Hardening is HardeningKind.ParityEven or HardeningKind.ParityOdd)}", block.HasAnyParity ? "#92400e" : "#1e293b"),
            ($"Shadow: {block.Registers.Count(r => r.Hardening == HardeningKind.Shadow)}", block.HasAnyShadow ? "#581c87" : "#1e293b"),
            ($"Health CSRs: {(block.AutoHealth ? "ON" : "OFF")}", block.AutoHealth ? "#1e3a8a" : "#1e293b")
        };
        for (int i = 0; i < features.Count; i++)
        {
            int col = i % 2, row = i / 2;
            int fx = 334 + col * 130, fy = 96 + row * 42;
            sb.AppendLine($"""  <rect x="{fx}" y="{fy}" width="122" height="32" rx="4" fill="{features[i].Fill}" stroke="#475569"/>""");
            sb.AppendLine($"""  <text x="{fx + 61}" y="{fy + 20}" fill="#f8fafc" font-size="10" font-weight="600" text-anchor="middle">{Esc(features[i].Label)}</text>""");
        }

        // Right: Clock Domains & Outputs
        int ry = 46;
        sb.AppendLine("""  <line x1="604" y1="80" x2="646" y2="80" stroke="#34d399" stroke-width="1.6"/>""");
        sb.AppendLine("""  <rect x="646" y="46" width="194" height="58" rx="6" fill="#064e3b" stroke="#34d399"/>""");
        sb.AppendLine("""  <text x="743" y="70" fill="#f8fafc" font-size="11" font-weight="700" text-anchor="middle">bus_clk Domain</text>""");
        sb.AppendLine("""  <text x="743" y="88" fill="#a7f3d0" font-size="9.5" text-anchor="middle">irq_o, irq_fault_o, scrub_pulse</text>""");
        ry += 72;

        foreach (var cd in block.ClockDomains.Take(2))
        {
            sb.AppendLine($"""  <line x1="604" y1="{ry + 28}" x2="646" y2="{ry + 28}" stroke="#fbbf24" stroke-width="1.6" stroke-dasharray="4,2"/>""");
            sb.AppendLine($"""  <rect x="646" y="{ry}" width="194" height="54" rx="6" fill="#172554" stroke="#60a5fa"/>""");
            sb.AppendLine($"""  <text x="743" y="{ry + 22}" fill="#f8fafc" font-size="11" font-weight="700" text-anchor="middle">CDC: {Esc(cd.Name)}</text>""");
            sb.AppendLine($"""  <text x="743" y="{ry + 40}" fill="#bfdbfe" font-size="9.5" text-anchor="middle">{cd.FreqMhz:0.###} MHz ({Esc(cd.ResetName)})</text>""");
            ry += 64;
        }

        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    /// <summary>Renders a silicon-datasheet-style visual Address Memory Map SVG showing every register, lock, FIFO, and burst memory window.</summary>
    public static string RenderMemoryMapSvg(RegisterBlock block)
    {
        var sb = new StringBuilder();
        const int svgW = 860, rowH = 26, padT = 40;
        int rows = Math.Max(1, block.Registers.Count);
        int svgH = padT + rows * rowH + 22;
        sb.AppendLine($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {svgW} {svgH}" width="{svgW}" height="{svgH}" font-family="'Segoe UI', Inter, system-ui, sans-serif">""");
        sb.AppendLine($"""  <rect x="0" y="0" width="{svgW}" height="{svgH}" rx="8" fill="#0f172a" stroke="#334155"/>""");
        sb.AppendLine($"""  <text x="16" y="24" fill="#f8fafc" font-size="13" font-weight="700">{Esc(block.Name)} — Address Space Memory Map (Stride {block.AddrStride}B, {block.DataWidth}-bit)</text>""");

        int y = padT;
        foreach (var r in block.Registers)
        {
            string fill = r.IsLockRegister ? "#9f1239"
                : r.Kind == RegisterKind.MemWindow ? "#4c1d95"
                : r.Kind is RegisterKind.FifoTx or RegisterKind.FifoRx or RegisterKind.FifoBi ? "#0f766e"
                : r.Hardening != HardeningKind.None ? "#065f46"
                : r.UsesCdc ? "#1d4ed8"
                : r.IsAutoGenerated ? "#334155"
                : "#1e3a8a";
            string endStr = r.Kind == RegisterKind.MemWindow
                ? $"0x{r.Offset:X4}..0x{r.Offset + (ulong)r.MemDepth * block.AddrStride - 1:X4}"
                : $"0x{r.Offset:X4}";
            string tag = r.Kind != RegisterKind.Standard ? r.Kind.ToString().ToUpperInvariant()
                : !string.IsNullOrEmpty(r.AliasOf) ? $"ALIAS->{r.AliasOf}"
                : r.Hardening != HardeningKind.None ? r.Hardening.ToString().ToUpperInvariant()
                : r.UsesCdc ? $"CDC:{r.ClockDomain}" : r.IsLockRegister ? "LOCK" : "STD";
            sb.AppendLine($"""  <text x="16" y="{y + 17}" fill="#38bdf8" font-size="10.5" font-family="monospace">{endStr}</text>""");
            sb.AppendLine($"""  <rect x="150" y="{y + 2}" width="692" height="{rowH - 4}" rx="4" fill="{fill}" stroke="#475569" stroke-width="0.9"/>""");
            sb.AppendLine($"""  <text x="162" y="{y + 17}" fill="#f8fafc" font-size="11" font-weight="700">{Esc(r.Name)}</text>""");
            sb.AppendLine($"""  <text x="410" y="{y + 17}" fill="#e2e8f0" font-size="10" font-family="monospace">RST=0x{r.ResetValue:X}</text>""");
            sb.AppendLine($"""  <text x="830" y="{y + 17}" fill="#cbd5e1" font-size="10" text-anchor="end" font-weight="600">{Esc(tag)}</text>""");
            y += rowH;
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string BuildHeaderBadges(RegisterBlock block, RegisterDef reg)
    {
        var tags = new List<string> { block.BitOrder.ToString().ToUpperInvariant(), block.Endian.ToString().ToUpperInvariant() };
        if (reg.Hardening != HardeningKind.None)
            tags.Add(reg.Scrub ? $"{reg.Hardening.ToString().ToUpperInvariant()}+SCRUB" : reg.Hardening.ToString().ToUpperInvariant());
        if (reg.WriteMask == WriteMaskMode.UpperHalf) tags.Add("ATOMIC-WMASK");
        if (!string.IsNullOrEmpty(reg.LockName)) tags.Add($"LOCK:{reg.LockName}");
        if (reg.UsesCdc) tags.Add($"CDC:{reg.ClockDomain}({reg.CdcKind})");
        return string.Join(" | ", tags);
    }

    private static string AccessFill(FieldAccess acc, bool isLock) => isLock ? "#be123c" : acc switch
    {
        FieldAccess.Ro or FieldAccess.RoConst => "#065f46",
        FieldAccess.Wo or FieldAccess.W1p or FieldAccess.Wo1 => "#581c87",
        FieldAccess.W1c or FieldAccess.W1s or FieldAccess.W0c or FieldAccess.W0s or FieldAccess.W1t or FieldAccess.Rc or FieldAccess.Rs => "#92400e",
        _ => "#1e3a8a"
    };

    private static string AccessStroke(FieldAccess acc, bool isLock) => isLock ? "#fb7185" : acc switch
    {
        FieldAccess.Ro or FieldAccess.RoConst => "#34d399",
        FieldAccess.Wo or FieldAccess.W1p or FieldAccess.Wo1 => "#c084fc",
        FieldAccess.W1c or FieldAccess.W1s or FieldAccess.W0c or FieldAccess.W0s or FieldAccess.W1t or FieldAccess.Rc or FieldAccess.Rs => "#fbbf24",
        _ => "#60a5fa"
    };

    private static string Esc(string s) => SecurityElement.Escape(s) ?? "";
}
