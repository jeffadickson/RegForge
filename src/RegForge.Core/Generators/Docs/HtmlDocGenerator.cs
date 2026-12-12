using System.Net;
using System.Text;
using System.Text.Json;
using RegForge.Core.Ecc;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Docs;

/// <summary>
/// Generates a self-contained, zero-external-dependency interactive HTML5 datasheet ({name}_datasheet.html)
/// with sidebar search, inline SVG bitfield diagrams, interactive live Bitfield Encoder/Decoder Calculator,
/// Lock Sequence / CDC / Hardening summary cards, and RFGP v1 UART Protocol reference.
/// </summary>
public static class HtmlDocGenerator
{
    public static string Generate(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string title = $"{block.Name} — RegForge Hardware Register Datasheet";

        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"utf-8\">");
        sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        sb.AppendLine($"  <title>{H(title)}</title>");
        sb.AppendLine("""
  <style>
    :root { --bg: #0b1120; --panel: #111827; --card: #0f172a; --border: #1f2937; --text: #e2e8f0; --muted: #94a3b8; --accent: #38bdf8; --ok: #34d399; --warn: #fbbf24; --danger: #fb7185; }
    * { box-sizing: border-box; }
    body { margin: 0; font-family: 'Segoe UI', Inter, system-ui, sans-serif; background: var(--bg); color: var(--text); display: flex; min-height: 100vh; }
    aside { width: 290px; background: var(--panel); border-right: 1px solid var(--border); padding: 18px; position: sticky; top: 0; height: 100vh; overflow-y: auto; flex-shrink: 0; }
    main { flex: 1; padding: 28px 36px; max-width: 1200px; }
    h1, h2, h3 { color: #f8fafc; margin-top: 0; }
    .brand { font-size: 11px; text-transform: uppercase; letter-spacing: 0.14em; color: var(--accent); font-weight: 700; }
    .search { width: 100%; padding: 8px 10px; border-radius: 6px; border: 1px solid #334155; background: #0f172a; color: #f8fafc; margin: 12px 0; font-size: 13px; }
    .nav-item { display: flex; justify-content: space-between; padding: 6px 8px; border-radius: 5px; color: var(--text); text-decoration: none; font-size: 12.5px; margin-bottom: 2px; }
    .nav-item:hover { background: #1e293b; }
    .nav-off { font-family: monospace; color: var(--accent); font-size: 11.5px; }
    .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(175px, 1fr)); gap: 12px; margin: 16px 0 24px; }
    .kpi { background: var(--card); border: 1px solid var(--border); border-radius: 8px; padding: 12px 14px; }
    .kpi-lbl { font-size: 11px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.06em; }
    .kpi-val { font-size: 16px; font-weight: 700; color: #f8fafc; margin-top: 4px; font-family: monospace; }
    .card { background: var(--card); border: 1px solid var(--border); border-radius: 10px; padding: 18px 20px; margin-bottom: 22px; }
    .badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 11px; font-weight: 600; margin-right: 6px; background: #1e293b; color: #cbd5e1; border: 1px solid #334155; }
    .badge.sec { background: #4c0519; color: #fda4af; border-color: #be123c; }
    .badge.ecc { background: #064e3b; color: #6ee7b7; border-color: #059669; }
    .badge.cdc { background: #172554; color: #93c5fd; border-color: #2563eb; }
    .badge.wm  { background: #312e81; color: #c7d2fe; border-color: #4f46e5; }
    table { width: 100%; border-collapse: collapse; margin-top: 12px; font-size: 13px; }
    th, td { text-align: left; padding: 8px 10px; border-bottom: 1px solid #1e293b; vertical-align: top; }
    th { color: var(--muted); font-size: 11.5px; text-transform: uppercase; letter-spacing: 0.05em; background: #0b1222; }
    code { font-family: 'Cascadia Code', Consolas, monospace; font-size: 12.5px; color: #7dd3fc; }
    .svg-wrap { overflow-x: auto; margin: 12px 0; }
    .calc { background: #0b1222; border: 1px solid #1e293b; border-radius: 8px; padding: 12px 14px; margin-top: 14px; }
    .calc-row { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; margin-bottom: 8px; }
    .calc input { background: #0f172a; border: 1px solid #334155; color: #38bdf8; font-family: monospace; padding: 5px 9px; border-radius: 5px; font-size: 13px; width: 170px; }
    .calc-out { font-family: monospace; font-size: 12px; color: #cbd5e1; white-space: pre-wrap; }
    .enum-pill { display: inline-block; background: #1e293b; padding: 1px 6px; border-radius: 4px; margin: 2px 4px 2px 0; font-size: 11.5px; font-family: monospace; }
    .theme-btn { background: #1e293b; color: #e2e8f0; border: 1px solid #334155; border-radius: 5px; padding: 4px 10px; font-size: 11.5px; cursor: pointer; margin-top: 8px; }
    body.light { --bg: #f8fafc; --panel: #f1f5f9; --card: #ffffff; --border: #cbd5e1; --text: #0f172a; --muted: #475569; --accent: #0284c7; }
    body.light h1, body.light h2, body.light h3, body.light .kpi-val { color: #0f172a; }
    body.light th { background: #e2e8f0; color: #334155; }
    body.light code { color: #0369a1; }
    body.light .calc { background: #f1f5f9; }
    body.light .calc-out { color: #0f172a; }
    @media print { aside, .theme-btn, .calc { display: none !important; } body { background: #fff; color: #000; } .card { break-inside: avoid; border-color: #999; } }
  </style>
""");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");

        // Sidebar Navigation
        sb.AppendLine("  <aside>");
        sb.AppendLine("    <div class=\"brand\">RegForge Datasheet</div>");
        sb.AppendLine($"    <h2 style=\"margin:6px 0 4px;font-size:18px;\">{H(block.Name)}</h2>");
        sb.AppendLine($"    <div style=\"font-size:12px;color:#94a3b8;\">v{H(block.Version)} &bull; Hash <code>0x{block.SchemaHash:X8}</code></div>");
        sb.AppendLine("    <div style=\"display:flex;gap:6px;\">");
        sb.AppendLine("      <button class=\"theme-btn\" onclick=\"document.body.classList.toggle('light')\">Light / Dark</button>");
        sb.AppendLine("      <button class=\"theme-btn\" onclick=\"window.print()\">Print / PDF</button>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <input id=\"regSearch\" class=\"search\" type=\"text\" placeholder=\"Filter registers / fields...\" oninput=\"filterRegs()\">");
        sb.AppendLine("    <div style=\"font-size:11px;color:#64748b;text-transform:uppercase;margin:8px 0 4px;\">Overview</div>");
        sb.AppendLine("    <a class=\"nav-item\" href=\"#summary\"><span>Architecture Summary</span></a>");
        sb.AppendLine("    <a class=\"nav-item\" href=\"#memmap\"><span>Memory Map</span></a>");
        if (block.UartDebug.Enabled)
            sb.AppendLine("    <a class=\"nav-item\" href=\"#uart\"><span>Debug UART (RFGP v1)</span></a>");
        sb.AppendLine("    <div style=\"font-size:11px;color:#64748b;text-transform:uppercase;margin:12px 0 4px;\">Registers</div>");
        sb.AppendLine("    <div id=\"navList\">");
        foreach (var reg in block.Registers)
        {
            sb.AppendLine($"      <a class=\"nav-item\" data-name=\"{H(reg.Name.ToLowerInvariant())}\" href=\"#reg-{H(reg.Name)}\"><span>{H(reg.Name)}</span><span class=\"nav-off\">0x{reg.Offset:X}</span></a>");
        }
        sb.AppendLine("    </div>");
        sb.AppendLine("  </aside>");

        // Main Content
        sb.AppendLine("  <main>");
        if (block.Banner.HasAnyContent)
        {
            sb.AppendLine("    <div class=\"card\" style=\"border-left:4px solid var(--accent);padding:10px 16px;font-size:12px;color:var(--muted);\">");
            if (!string.IsNullOrWhiteSpace(block.Banner.Classification))
                sb.AppendLine($"      <div style=\"font-weight:700;color:var(--warn);\">{H(block.Banner.Classification)}</div>");
            if (!string.IsNullOrWhiteSpace(block.Banner.Header))
                sb.AppendLine($"      <div>{H(block.Banner.Header)}</div>");
            if (block.Banner.TargetHeaders.TryGetValue("docs", out var dh))
                sb.AppendLine($"      <div>{H(dh)}</div>");
            var metaParts = new[] { block.Banner.Copyright, block.Banner.License, string.IsNullOrWhiteSpace(block.Banner.Author) ? null : $"Author: {block.Banner.Author}" }.Where(x => !string.IsNullOrWhiteSpace(x));
            sb.AppendLine($"      <div>{H(string.Join(" | ", metaParts))}</div>");
            sb.AppendLine("    </div>");
        }
        sb.AppendLine("    <section id=\"summary\">");
        sb.AppendLine($"      <h1>{H(block.Name)} Register Reference Manual</h1>");
        if (!string.IsNullOrWhiteSpace(block.Description))
            sb.AppendLine($"      <p style=\"color:#cbd5e1;font-size:14.5px;\">{H(block.Description)}</p>");

        sb.AppendLine("      <div class=\"grid\">");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Bus Interfaces</div><div class=\"kpi-val\">{H(string.Join(", ", block.Buses))}</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Width (Addr / Data)</div><div class=\"kpi-val\">{block.AddrWidth}-bit / {block.DataWidth}-bit</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Endian / Bit Order</div><div class=\"kpi-val\">{block.Endian} / {block.BitOrder}</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Schema Hash (CRC32)</div><div class=\"kpi-val\">0x{block.SchemaHash:X8}</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Registers / Locks / CDC</div><div class=\"kpi-val\">{block.Registers.Count} / {block.Locks.Count} / {block.ClockDomains.Count}</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"kpi-lbl\">Bit Packing / Vendor</div><div class=\"kpi-val\">{block.BitPacking} / {block.Vendor}</div></div>");
        sb.AppendLine("      </div>");

        sb.AppendLine("      <div class=\"card\">");
        sb.AppendLine("        <h3>Architecture, Hardening &amp; CDC Topology</h3>");
        sb.AppendLine("        <div class=\"svg-wrap\">");
        sb.AppendLine(SvgBitfieldRenderer.RenderArchitectureSvg(block));
        sb.AppendLine("        </div>");
        sb.AppendLine("      </div>");

        if (block.HasAnySecded)
        {
            var code = HsiaoCode.Create(block.DataWidth);
            sb.AppendLine("      <div class=\"card\">");
            sb.AppendLine($"        <h3>Hsiao ({code.TotalBits}, {code.DataBits}) SECDED Protection &amp; Check-Bit Matrix</h3>");
            sb.AppendLine($"        <p style=\"color:#cbd5e1;font-size:13px;\">Protected registers store <code>{code.DataBits}</code> data bits + <code>{code.CheckBits}</code> minimum odd-weight-column check bits (Hamming distance &ge; 4). Single-bit upsets are corrected combinationally on read/output and healed via auto/periodic/on-demand scrubbing (<code>RF_SCRUB_CTRL</code>); all double-bit upsets assert <code>SECDED_DBE</code> and bus <code>SLVERR</code>.</p>");
            sb.AppendLine("        <table><thead><tr><th>Check Bit</th><th>Row Fan-In</th><th>Data Bit Mask (Hex)</th></tr></thead><tbody>");
            for (int r = 0; r < code.CheckBits; r++)
                sb.AppendLine($"          <tr><td><code>cb[{r}]</code></td><td>{System.Numerics.BitOperations.PopCount(code.RowMasks[r])} XOR inputs</td><td><code>0x{code.RowMasks[r]:X}</code></td></tr>");
            sb.AppendLine("        </tbody></table>");
            sb.AppendLine("      </div>");
        }
        sb.AppendLine("      <div class=\"card\">");
        sb.AppendLine("        <h3>Visual Address Space Map</h3>");
        sb.AppendLine("        <div class=\"svg-wrap\">");
        sb.AppendLine(SvgBitfieldRenderer.RenderMemoryMapSvg(block));
        sb.AppendLine("        </div>");
        sb.AppendLine("      </div>");
        sb.AppendLine("    </section>");

        // Memory Map Table
        sb.AppendLine("    <section id=\"memmap\" class=\"card\">");
        sb.AppendLine("      <h2>Memory Map Overview</h2>");
        sb.AppendLine("      <table><thead><tr><th>Reg #</th><th>Offset</th><th>Register</th><th>Reset</th><th>Hardening</th><th>Write Mask</th><th>Lock</th><th>Clock Domain / CDC</th><th>Description</th></tr></thead><tbody>");
        foreach (var reg in block.Registers)
        {
            string hard = reg.Hardening == HardeningKind.None ? "—" : (reg.Scrub ? $"{reg.Hardening} + Scrub" : reg.Hardening.ToString());
            string cdc = reg.UsesCdc ? $"{reg.ClockDomain} ({reg.CdcKind}, {reg.CdcStages}s)" : "bus_clk";
            ulong rnum = reg.RegNum ?? (reg.Offset / Math.Max(1UL, block.AddrStride));
            sb.AppendLine($"        <tr><td><code>#{rnum}</code></td><td><code>0x{reg.Offset:X}</code></td><td><a style=\"color:#38bdf8;text-decoration:none;font-weight:600;\" href=\"#reg-{H(reg.Name)}\">{H(reg.Name)}</a></td><td><code>0x{reg.ResetValue:X}</code></td><td>{H(hard)}</td><td>{H(reg.WriteMask.ToString())}</td><td>{H(reg.LockName ?? "—")}</td><td>{H(cdc)}</td><td style=\"color:#94a3b8;\">{H(reg.Description)}</td></tr>");
        }
        sb.AppendLine("      </tbody></table>");
        sb.AppendLine("    </section>");

        // Safety Invariants & Interlocks (Cameo-Reg v2 `invariant` declarations)
        if (block.Invariants.Count > 0)
        {
            sb.AppendLine("    <section id=\"invariants\" class=\"card\">");
            sb.AppendLine("      <h2>Safety Invariants &amp; Hardware/GSE Interlocks</h2>");
            sb.AppendLine("      <table><thead><tr><th>Invariant</th><th>Formal Specification</th><th>Notes</th></tr></thead><tbody>");
            foreach (var inv in block.Invariants)
                sb.AppendLine($"        <tr><td><strong>{H(inv.Name)}</strong></td><td><code>{H(inv.Expression)}</code></td><td style=\"color:#94a3b8;\">{H(inv.Description)}</td></tr>");
            sb.AppendLine("      </tbody></table>");
            sb.AppendLine("    </section>");
        }

        // Debug UART Protocol Reference
        if (block.UartDebug.Enabled)
        {
            sb.AppendLine("    <section id=\"uart\" class=\"card\">");
            sb.AppendLine("      <h2>Debug UART HSE/GSE Bridge (RFGP v1)</h2>");
            sb.AppendLine($"      <p style=\"color:#cbd5e1;font-size:13px;\">Clock: <code>{block.UartDebug.ClockHz:N0} Hz</code> &bull; Baud: <code>{block.UartDebug.BaudRate} 8N1</code> &bull; RX Watchdog: <code>{block.UartDebug.TimeoutMs} ms</code> &bull; Commands: <code>PING (0x01)</code>, <code>READ (0x02)</code>, <code>WRITE (0x03)</code>, <code>BURST_READ (0x04)</code>, <code>BURST_WRITE (0x05)</code>, <code>RMW (0x06)</code>, <code>HEALTH (0x07)</code>.</p>");
            sb.AppendLine("      <div class=\"svg-wrap\">");
            sb.AppendLine(SvgBitfieldRenderer.RenderRfgpPacketSvg());
            sb.AppendLine("      </div>");
            sb.AppendLine("    </section>");
        }

        // Per-Register Detailed Sections with SVG Bitfield + Live Interactive Decoder
        foreach (var reg in block.Registers)
        {
            string fieldJson = JsonSerializer.Serialize(reg.Fields.OrderBy(f => f.Lsb).Select(f => new
            {
                name = f.Name,
                lsb = f.Lsb,
                msb = f.Msb,
                width = f.Width,
                access = f.Access.ToString().ToUpperInvariant(),
                scale = f.HasPhysicalConversion ? f.Scale : null,
                phys_offset = f.HasPhysicalConversion ? (f.PhysOffset ?? 0.0) : (double?)null,
                signed = f.IsSigned,
                units = f.Units,
                enums = !string.IsNullOrEmpty(f.EnumType) && block.FindEnum(f.EnumType) is { } ed
                    ? ed.Entries.ToDictionary(e => e.Value.ToString(), e => e.Name)
                    : null
            }));

            sb.AppendLine($"    <section id=\"reg-{H(reg.Name)}\" class=\"card reg-card\" data-search=\"{H((reg.Name + " " + reg.Description + " " + string.Join(" ", reg.Fields.Select(f => f.Name))).ToLowerInvariant())}\">");
            sb.AppendLine($"      <h2 style=\"margin-bottom:6px;\">{H(reg.Name)} <span style=\"font-size:14px;color:#38bdf8;font-family:monospace;\">@ 0x{reg.Offset:X}</span></h2>");
            sb.AppendLine("      <div style=\"margin-bottom:8px;\">");
            sb.AppendLine($"        <span class=\"badge\">Reset: 0x{reg.ResetValue:X}</span>");
            if (reg.Hardening != HardeningKind.None)
                sb.AppendLine($"        <span class=\"badge ecc\">{H(reg.Hardening.ToString())}{(reg.Scrub ? " + Scrub" : "")}</span>");
            if (reg.WriteMask == WriteMaskMode.UpperHalf)
                sb.AppendLine("        <span class=\"badge wm\">Atomic Upper-Half Write Mask</span>");
            if (!string.IsNullOrEmpty(reg.LockName))
                sb.AppendLine($"        <span class=\"badge sec\">Protected by {H(reg.LockName)}</span>");
            if (reg.UsesCdc)
                sb.AppendLine($"        <span class=\"badge cdc\">CDC: {H(reg.ClockDomain!)} ({reg.CdcKind}, {reg.CdcStages} stages)</span>");
            sb.AppendLine("      </div>");
            if (!string.IsNullOrWhiteSpace(reg.Description))
                sb.AppendLine($"      <p style=\"color:#cbd5e1;font-size:13.5px;\">{H(reg.Description)}</p>");

            // Crisp SVG Bitfield Usage Diagram
            sb.AppendLine("      <div class=\"svg-wrap\">");
            sb.AppendLine(SvgBitfieldRenderer.RenderRegisterBitfield(block, reg));
            sb.AppendLine("      </div>");

            // Interactive Live Bitfield Decoder
            sb.AppendLine($"      <div class=\"calc\" data-reg=\"{H(reg.Name)}\" data-fields='{H(fieldJson)}'>");
            sb.AppendLine("        <div class=\"calc-row\">");
            sb.AppendLine("          <strong style=\"font-size:12px;color:#94a3b8;\">Live Bitfield Decoder:</strong>");
            sb.AppendLine($"          <input type=\"text\" value=\"0x{reg.ResetValue:X}\" oninput=\"decodeReg(this)\" aria-label=\"Hex register value\">");
            sb.AppendLine("        </div>");
            sb.AppendLine("        <div class=\"calc-out\"></div>");
            sb.AppendLine("      </div>");

            // Detailed Field Table
            sb.AppendLine("      <table><thead><tr><th>Bits</th><th>Field</th><th>SW Access</th><th>HW Access</th><th>Reset</th><th>Description &amp; Enumerations</th></tr></thead><tbody>");
            foreach (var f in reg.Fields.OrderByDescending(x => x.Msb))
            {
                string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                var descSb = new StringBuilder(H(f.Description));
                if (!string.IsNullOrEmpty(f.Units)) descSb.Append($" <span class=\"badge\">Units: {H(f.Units)}</span>");
                if (f.PhysMin is { } pMin && f.PhysMax is { } pMax) descSb.Append($" <span class=\"badge\">Phys: {pMin.ToString("G6", System.Globalization.CultureInfo.InvariantCulture)}..{pMax.ToString("G6", System.Globalization.CultureInfo.InvariantCulture)} {H(f.Units ?? "")}</span>");
                if (f.IsSigned) descSb.Append(" <span class=\"badge\">Signed 2's Comp</span>");
                if (f.MinValue is { } fMin && f.MaxValue is { } fMax) descSb.Append($" <span class=\"badge\">Range: {fMin}..{fMax}</span>");
                if (f.Scale is { } fSc) descSb.Append($" <span class=\"badge\">Scale: {fSc.ToString("G", System.Globalization.CultureInfo.InvariantCulture)}</span>");
                if (!string.IsNullOrEmpty(f.Format)) descSb.Append($" <span class=\"badge\">Format: {H(f.Format)}</span>");
                if (!string.IsNullOrEmpty(f.EnumType) && block.FindEnum(f.EnumType) is { } ed)
                {
                    descSb.Append("<div style=\"margin-top:5px;\">");
                    foreach (var en in ed.Entries)
                        descSb.Append($"<span class=\"enum-pill\">{en.Value} = {H(en.Name)}</span>");
                    descSb.Append("</div>");
                }
                sb.AppendLine($"        <tr><td><code>{bits}</code></td><td><strong>{H(f.Name)}</strong></td><td><code>{f.Access.ToString().ToUpperInvariant()}</code></td><td><code>{f.HwAccess.ToString().ToUpperInvariant()}</code></td><td><code>0x{f.ResetValue:X}</code></td><td>{descSb}</td></tr>");
            }
            sb.AppendLine("      </tbody></table>");
            sb.AppendLine("    </section>");
        }

        if (block.Banner.HasAnyContent)
        {
            sb.AppendLine("    <footer class=\"card\" style=\"font-size:12px;color:var(--muted);text-align:center;\">");
            if (block.Banner.TargetFooters.TryGetValue("docs", out var df))
                sb.AppendLine($"      <div>{H(df)}</div>");
            if (!string.IsNullOrWhiteSpace(block.Banner.Footer))
                sb.AppendLine($"      <div>{H(block.Banner.Footer)}</div>");
            if (!string.IsNullOrWhiteSpace(block.Banner.Classification))
                sb.AppendLine($"      <div style=\"font-weight:700;color:var(--warn);\">{H(block.Banner.Classification)}</div>");
            sb.AppendLine("    </footer>");
        }

        sb.AppendLine("  </main>");
        sb.AppendLine("""
  <script>
    function decodeReg(input) {
      const box = input.closest('.calc');
      const out = box.querySelector('.calc-out');
      const fields = JSON.parse(box.dataset.fields);
      let raw = 0n;
      try {
        const txt = input.value.trim();
        raw = txt.startsWith('0x') || txt.startsWith('0X') ? BigInt(txt) : BigInt(txt || '0');
      } catch {
        out.textContent = 'Invalid numeric value (use 0x... or decimal)';
        return;
      }
      const lines = fields.map(f => {
        const mask = (1n << BigInt(f.width)) - 1n;
        const v = (raw >> BigInt(f.lsb)) & mask;
        const enumName = f.enums && f.enums[v.toString()] ? ' (' + f.enums[v.toString()] + ')' : '';
        let physStr = '';
        if (f.scale !== null && f.scale !== undefined) {
          let num = Number(v);
          if (f.signed && v >= (1n << BigInt(f.width - 1))) num = Number(v - (1n << BigInt(f.width)));
          const pv = num * f.scale + (f.phys_offset || 0);
          physStr = ` => ${pv.toFixed(4)} ${f.units || ''}`.trimEnd();
        }
        return `  ${f.name.padEnd(18)} [${String(f.msb).padStart(2)}:${String(f.lsb).padStart(2)}] = 0x${v.toString(16).toUpperCase()} (${v.toString()})${enumName}${physStr}`;
      });
      const hex = '0x' + raw.toString(16).toUpperCase();
      const regName = box.dataset.reg;
      const rLo = regName.toLowerCase();
      lines.push('');
      lines.push(`  // C++20 : dev.write_${rLo}(${hex}U);`);
      lines.push(`  // Python: dev.regs.${regName}.write(${hex})`);
      lines.push(`  // C# HSE: client.WriteRegister("${regName}", ${hex}UL);`);
      out.textContent = lines.join('\n');
    }
    function filterRegs() {
      const q = document.getElementById('regSearch').value.trim().toLowerCase();
      document.querySelectorAll('.reg-card').forEach(el => {
        el.style.display = (!q || el.dataset.search.includes(q)) ? '' : 'none';
      });
      document.querySelectorAll('#navList .nav-item').forEach(el => {
        el.style.display = (!q || el.dataset.name.includes(q)) ? '' : 'none';
      });
    }
    document.querySelectorAll('.calc input').forEach(decodeReg);
  </script>
""");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }

    private static string H(string s) => WebUtility.HtmlEncode(s);
}
