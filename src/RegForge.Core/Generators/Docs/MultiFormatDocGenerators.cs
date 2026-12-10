using System.Security;
using System.Text;
using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Docs;

/// <summary>
/// Multi-format documentation & EDA interchange generators:
/// - AsciiDoc (.adoc) for Asciidoctor / PDF / Antora
/// - reStructuredText (.rst) for Sphinx / ReadTheDocs
/// - LaTeX (.tex) for publication-grade PDF datasheets
/// - CSV (.csv) for Excel / DOORS / Polarion / Cameo import
/// - WaveDrom JSON (.wavedrom.json) for WaveDrom bitfield renderers
/// - IEEE 1685 IP-XACT XML (.ipxact.xml) for Vivado / Quartus / PeakRDL / EDA tools
/// </summary>
public static class MultiFormatDocGenerators
{
    public static string GenerateAsciiDoc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"= {block.Name} — Hardware Register Datasheet");
        sb.AppendLine(":toc: left");
        sb.AppendLine(":icons: font");
        sb.AppendLine(":source-highlighter: highlightjs");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(block.Description))
        {
            sb.AppendLine(block.Description);
            sb.AppendLine();
        }

        sb.AppendLine("== Block Configuration");
        sb.AppendLine("[cols=\"1,3\", options=\"header\"]");
        sb.AppendLine("|===");
        sb.AppendLine("| Property | Value");
        sb.AppendLine($"| Version | `{block.Version}`");
        sb.AppendLine($"| Schema Hash (CRC-32) | `0x{block.SchemaHash:X8}`");
        sb.AppendLine($"| Address / Data Width | `{block.AddrWidth}`-bit / `{block.DataWidth}`-bit");
        sb.AppendLine($"| Bus Interfaces | `{string.Join(", ", block.Buses)}`");
        sb.AppendLine($"| Endianness / Bit Order | `{block.Endian}` (Bus `{block.BusEndian}`), `{block.BitOrder}`");
        sb.AppendLine($"| Bit Packing / Vendor | `{block.BitPacking}` / `{block.Vendor}`");
        sb.AppendLine($"| Debug UART (RFGP v1) | {(block.UartDebug.Enabled ? $"Enabled (`{block.UartDebug.BaudRate}` baud)" : "Disabled")}");
        sb.AppendLine("|===");
        sb.AppendLine();

        sb.AppendLine("== Memory Map");
        sb.AppendLine("[cols=\"1,2,1,2,1,1,3\", options=\"header\"]");
        sb.AppendLine("|===");
        sb.AppendLine("| Offset | Register | Reset | Hardening | WriteMask | Lock | Description");
        foreach (var r in block.Registers)
        {
            string h = r.Hardening == HardeningKind.None ? "—" : (r.Scrub ? $"{r.Hardening}+Scrub" : r.Hardening.ToString());
            sb.AppendLine($"| `0x{r.Offset:X}` | <<reg-{r.Name.ToLowerInvariant()},{r.Name}>> | `0x{r.ResetValue:X}` | {h} | `{r.WriteMask}` | {r.LockName ?? "—"} | {r.Description.Replace("|", "\\|")}");
        }
        sb.AppendLine("|===");
        sb.AppendLine();

        sb.AppendLine("== Register Reference");
        foreach (var r in block.Registers)
        {
            sb.AppendLine($"[[reg-{r.Name.ToLowerInvariant()}]]");
            sb.AppendLine($"=== {r.Name} (`0x{r.Offset:X}`)");
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(r.Description))
                sb.AppendLine(r.Description);
            sb.AppendLine();
            sb.AppendLine($"image::svg/{r.Name.ToLowerInvariant()}.svg[{r.Name} Bitfield Diagram]");
            sb.AppendLine();
            sb.AppendLine("[cols=\"1,2,1,1,1,4\", options=\"header\"]");
            sb.AppendLine("|===");
            sb.AppendLine("| Bits | Field | SW | HW | Reset | Description");
            foreach (var f in r.Fields.OrderByDescending(x => x.Msb))
            {
                string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                sb.AppendLine($"| `{bits}` | `{f.Name}` | `{f.Access.ToString().ToUpperInvariant()}` | `{f.HwAccess.ToString().ToUpperInvariant()}` | `0x{f.ResetValue:X}` | {f.Description.Replace("|", "\\|")}");
            }
            sb.AppendLine("|===");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string GenerateRst(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string title = $"{block.Name} Register Reference Manual";
        sb.AppendLine(new string('=', title.Length));
        sb.AppendLine(title);
        sb.AppendLine(new string('=', title.Length));
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(block.Description))
        {
            sb.AppendLine(block.Description);
            sb.AppendLine();
        }
        sb.AppendLine($"- **Version**: ``{block.Version}``");
        sb.AppendLine($"- **Schema Hash**: ``0x{block.SchemaHash:X8}``");
        sb.AppendLine($"- **Geometry**: ``{block.AddrWidth}``-bit addr / ``{block.DataWidth}``-bit data, ``{block.Endian}`` endian, ``{block.BitOrder}``");
        sb.AppendLine();

        sb.AppendLine("Memory Map");
        sb.AppendLine("----------");
        sb.AppendLine();
        sb.AppendLine(".. list-table::");
        sb.AppendLine("   :header-rows: 1");
        sb.AppendLine();
        sb.AppendLine("   * - Offset");
        sb.AppendLine("     - Register");
        sb.AppendLine("     - Reset");
        sb.AppendLine("     - Hardening");
        sb.AppendLine("     - Lock");
        sb.AppendLine("     - Description");
        foreach (var r in block.Registers)
        {
            sb.AppendLine($"   * - ``0x{r.Offset:X}``");
            sb.AppendLine($"     - ``{r.Name}``");
            sb.AppendLine($"     - ``0x{r.ResetValue:X}``");
            sb.AppendLine($"     - {r.Hardening}{(r.Scrub ? "+Scrub" : "")}");
            sb.AppendLine($"     - {r.LockName ?? "-"}");
            sb.AppendLine($"     - {r.Description}");
        }
        sb.AppendLine();

        foreach (var r in block.Registers)
        {
            string h = $"{r.Name} (0x{r.Offset:X})";
            sb.AppendLine(h);
            sb.AppendLine(new string('^', h.Length));
            sb.AppendLine();
            sb.AppendLine($".. image:: svg/{r.Name.ToLowerInvariant()}.svg");
            sb.AppendLine($"   :alt: {r.Name} bitfield layout");
            sb.AppendLine();
            sb.AppendLine(".. list-table::");
            sb.AppendLine("   :header-rows: 1");
            sb.AppendLine();
            sb.AppendLine("   * - Bits");
            sb.AppendLine("     - Field");
            sb.AppendLine("     - SW");
            sb.AppendLine("     - Reset");
            sb.AppendLine("     - Description");
            foreach (var f in r.Fields.OrderByDescending(x => x.Msb))
            {
                string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                sb.AppendLine($"   * - ``{bits}``");
                sb.AppendLine($"     - ``{f.Name}``");
                sb.AppendLine($"     - ``{f.Access.ToString().ToUpperInvariant()}``");
                sb.AppendLine($"     - ``0x{f.ResetValue:X}``");
                sb.AppendLine($"     - {f.Description}");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string GenerateLatex(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine(@"\documentclass[10pt,letterpaper]{article}");
        sb.AppendLine(@"\usepackage[margin=0.8in]{geometry}");
        sb.AppendLine(@"\usepackage{booktabs,longtable,xcolor,hyperref,array}");
        sb.AppendLine(@"\hypersetup{colorlinks=true,linkcolor=blue!60!black}");
        sb.AppendLine($@"\title{{\textbf{{{Tex(block.Name)}}} --- Hardware Register Datasheet}}");
        sb.AppendLine($@"\author{{Generated by RegForge (Schema \texttt{{0x{block.SchemaHash:X8}}})}}");
        sb.AppendLine($@"\date{{Version {Tex(block.Version)}}}");
        sb.AppendLine(@"\begin{document}");
        sb.AppendLine(@"\maketitle");
        sb.AppendLine(@"\tableofcontents\newpage");
        sb.AppendLine();
        sb.AppendLine(@"\section{Block Summary}");
        if (!string.IsNullOrWhiteSpace(block.Description))
            sb.AppendLine(Tex(block.Description) + "\n");
        sb.AppendLine(@"\begin{tabular}{ll}\toprule");
        sb.AppendLine($@"Address / Data Width & {block.AddrWidth}-bit / {block.DataWidth}-bit \\");
        sb.AppendLine($@"Bus Interfaces & \texttt{{{Tex(string.Join(", ", block.Buses))}}} \\");
        sb.AppendLine($@"Endianness / Bit Order & {block.Endian} (bus: {block.BusEndian}), {block.BitOrder} \\");
        sb.AppendLine($@"Schema Hash (CRC-32) & \texttt{{0x{block.SchemaHash:X8}}} \\");
        sb.AppendLine($@"Debug UART (RFGP v1) & {(block.UartDebug.Enabled ? $"{block.UartDebug.BaudRate} baud" : "Disabled")} \\");
        sb.AppendLine(@"\bottomrule\end{tabular}");
        sb.AppendLine();

        sb.AppendLine(@"\section{Memory Map}");
        sb.AppendLine(@"\begin{longtable}{lllll p{5cm}}\toprule");
        sb.AppendLine(@"\textbf{Offset} & \textbf{Register} & \textbf{Reset} & \textbf{Hardening} & \textbf{Lock} & \textbf{Description} \\\midrule\endhead");
        foreach (var r in block.Registers)
        {
            sb.AppendLine($@"\texttt{{0x{r.Offset:X}}} & \texttt{{{Tex(r.Name)}}} & \texttt{{0x{r.ResetValue:X}}} & {Tex(r.Hardening.ToString())} & {Tex(r.LockName ?? "--")} & {Tex(r.Description)} \\");
        }
        sb.AppendLine(@"\bottomrule\end{longtable}");
        sb.AppendLine();

        sb.AppendLine(@"\section{Register Definitions}");
        foreach (var r in block.Registers)
        {
            sb.AppendLine($@"\subsection{{\texttt{{{Tex(r.Name)}}} @ \texttt{{0x{r.Offset:X}}}}}");
            sb.AppendLine($@"\noindent\textbf{{Reset:}} \texttt{{0x{r.ResetValue:X}}} \quad \textbf{{Hardening:}} {Tex(r.Hardening.ToString())} \quad \textbf{{Write Mask:}} {Tex(r.WriteMask.ToString())}\\");
            if (!string.IsNullOrWhiteSpace(r.Description))
                sb.AppendLine(Tex(r.Description) + "\n");
            sb.AppendLine(@"\begin{longtable}{llll p{7cm}}\toprule");
            sb.AppendLine(@"\textbf{Bits} & \textbf{Field} & \textbf{Access} & \textbf{Reset} & \textbf{Description} \\\midrule\endhead");
            foreach (var f in r.Fields.OrderByDescending(x => x.Msb))
            {
                string bits = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                sb.AppendLine($@"\texttt{{{bits}}} & \texttt{{{Tex(f.Name)}}} & \texttt{{{f.Access.ToString().ToUpperInvariant()}}} & \texttt{{0x{f.ResetValue:X}}} & {Tex(f.Description)} \\");
            }
            sb.AppendLine(@"\bottomrule\end{longtable}");
        }
        sb.AppendLine(@"\end{document}");
        return sb.ToString();
    }

    public static string GenerateCsv(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RegOffset,Register,RegReset,Hardening,Scrub,WriteMask,Lock,ClockDomain,CDC,Field,MSB,LSB,Width,SWAccess,HWAccess,FieldReset,EnumType,Units,Description");
        foreach (var r in block.Registers)
        {
            foreach (var f in r.Fields.OrderByDescending(x => x.Msb))
            {
                sb.AppendLine(string.Join(",",
                    $"0x{r.Offset:X}", Csv(r.Name), $"0x{r.ResetValue:X}",
                    r.Hardening, r.Scrub, r.WriteMask, Csv(r.LockName ?? ""),
                    Csv(r.ClockDomain ?? "bus_clk"), r.CdcKind,
                    Csv(f.Name), f.Msb, f.Lsb, f.Width,
                    f.Access.ToString().ToUpperInvariant(), f.HwAccess.ToString().ToUpperInvariant(),
                    $"0x{f.ResetValue:X}", Csv(f.EnumType ?? ""), Csv(f.Units ?? ""), Csv(f.Description)));
            }
        }
        return sb.ToString();
    }

    public static string GenerateWaveDromJson(RegisterBlock block)
    {
        var map = new Dictionary<string, object>();
        foreach (var r in block.Registers)
        {
            var items = new List<object>();
            int cursor = 0;
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                if (f.Lsb > cursor)
                    items.Add(new { bits = f.Lsb - cursor });
                int color = f.Access switch
                {
                    FieldAccess.Ro or FieldAccess.RoConst => 6,
                    FieldAccess.Wo or FieldAccess.W1p => 4,
                    FieldAccess.W1c or FieldAccess.W1s => 5,
                    _ => r.IsLockRegister ? 2 : 7
                };
                items.Add(new { name = f.Name, bits = f.Width, attr = new[] { f.Access.ToString().ToUpperInvariant(), $"0x{f.ResetValue:X}" }, type = color });
                cursor = f.Msb + 1;
            }
            if (cursor < r.Width)
                items.Add(new { bits = r.Width - cursor });

            map[r.Name] = new
            {
                reg = items,
                config = new { bits = r.Width, lanes = r.Width > 32 ? 2 : 1, hspace = 900, vflip = block.BitOrder == BitOrder.Msb0 }
            };
        }
        return JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true });
    }

    public static string GenerateIpXactXml(RegisterBlock block)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        sb.AppendLine("""<ipxact:component xmlns:ipxact="http://www.accellera.org/XMLSchema/IPXACT/1685-2014">""");
        sb.AppendLine("  <ipxact:vendor>RegForge</ipxact:vendor>");
        sb.AppendLine("  <ipxact:library>generated</ipxact:library>");
        sb.AppendLine($"  <ipxact:name>{Xml(block.Name)}</ipxact:name>");
        sb.AppendLine($"  <ipxact:version>{Xml(block.Version)}</ipxact:version>");
        sb.AppendLine("  <ipxact:memoryMaps>");
        sb.AppendLine("    <ipxact:memoryMap>");
        sb.AppendLine($"      <ipxact:name>{Xml(block.Name)}_map</ipxact:name>");
        sb.AppendLine("      <ipxact:addressBlock>");
        sb.AppendLine($"        <ipxact:name>{Xml(block.Name)}_regs</ipxact:name>");
        sb.AppendLine("        <ipxact:baseAddress>0x0</ipxact:baseAddress>");
        sb.AppendLine($"        <ipxact:range>{1UL << block.AddrWidth}</ipxact:range>");
        sb.AppendLine($"        <ipxact:width>{block.DataWidth}</ipxact:width>");
        foreach (var r in block.Registers)
        {
            sb.AppendLine("        <ipxact:register>");
            sb.AppendLine($"          <ipxact:name>{Xml(r.Name)}</ipxact:name>");
            sb.AppendLine($"          <ipxact:description>{Xml(r.Description)}</ipxact:description>");
            sb.AppendLine($"          <ipxact:addressOffset>0x{r.Offset:X}</ipxact:addressOffset>");
            sb.AppendLine($"          <ipxact:size>{r.Width}</ipxact:size>");
            sb.AppendLine("          <ipxact:reset>");
            sb.AppendLine($"            <ipxact:value>0x{r.ResetValue:X}</ipxact:value>");
            sb.AppendLine("          </ipxact:reset>");
            foreach (var f in r.Fields.OrderBy(x => x.Lsb))
            {
                string acc = f.Access switch
                {
                    FieldAccess.Ro or FieldAccess.RoConst or FieldAccess.Rc or FieldAccess.Rs => "read-only",
                    FieldAccess.Wo or FieldAccess.W1p => "write-only",
                    FieldAccess.Wo1 => "writeOnce",
                    _ => "read-write"
                };
                sb.AppendLine("          <ipxact:field>");
                sb.AppendLine($"            <ipxact:name>{Xml(f.Name)}</ipxact:name>");
                sb.AppendLine($"            <ipxact:description>{Xml(f.Description)}</ipxact:description>");
                sb.AppendLine($"            <ipxact:bitOffset>{f.Lsb}</ipxact:bitOffset>");
                sb.AppendLine($"            <ipxact:bitWidth>{f.Width}</ipxact:bitWidth>");
                sb.AppendLine($"            <ipxact:access>{acc}</ipxact:access>");
                sb.AppendLine("          </ipxact:field>");
            }
            sb.AppendLine("        </ipxact:register>");
        }
        sb.AppendLine("      </ipxact:addressBlock>");
        sb.AppendLine("    </ipxact:memoryMap>");
        sb.AppendLine("  </ipxact:memoryMaps>");
        sb.AppendLine("</ipxact:component>");
        return sb.ToString();
    }

    private static string Tex(string s) => s
        .Replace("\\", @"\textbackslash{}")
        .Replace("_", @"\_")
        .Replace("&", @"\&")
        .Replace("%", @"\%")
        .Replace("#", @"\#")
        .Replace("$", @"\$")
        .Replace("{", @"\{")
        .Replace("}", @"\}");

    private static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
    private static string Xml(string s) => SecurityElement.Escape(s) ?? "";
}
