using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Json;
using RegForge.Core.Model;
using RegForge.Core.Validation;

namespace RegForge.Core.Analysis;

public sealed record SocInstanceSpec(
    string InstanceName,
    string SpecPath,
    ulong BaseAddress,
    ulong? WindowSizeBytes = null)
{
    /// <summary>Optional leaf bus clock name. Null connects directly to the fabric clock.</summary>
    public string? BusDomain { get; init; }
}

public sealed record SocManifest(
    string Name,
    string Version,
    string Description,
    List<SocInstanceSpec> Peripherals);

public sealed record SocComposedInstance(
    SocInstanceSpec Spec,
    RegisterBlock Block,
    ulong SizeBytes);

public sealed record SocComposeResult(
    SocManifest Manifest,
    List<SocComposedInstance> Instances,
    List<Diagnostic> Diagnostics,
    List<GeneratedFile> Files)
{
    /// <summary>Composition evidence after successful input validation.</summary>
    public AuditReport? Audit => (Files as AuditedBatch)?.Report;

    /// <summary>Portable placement constraints and results for hierarchical inputs.</summary>
    public SocLayout? Layout { get; internal init; }

    /// <summary>Reused aggregate and register-map renders. Per-variant RTL hits are logged separately.</summary>
    public int RenderCacheHits { get; internal init; }

    /// <summary>Publish artifacts and an optional new review lock in one transaction.</summary>
    public void Publish(string output, string? freeze = null, string? locked = null)
    {
        if (HasErrors || Audit?.Passed != true) throw new InvalidDataException("Failed SoC composition.");
        var data = Files.SingleOrDefault(f => f.Category == "layout")?.Content;
        if (freeze != null && data == null) throw new InvalidDataException("Freezing requires a hierarchy.");
        AuditPublisher.Publish(output, Files, null, freeze, data, locked);
    }

    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}

/// <summary>
/// Chip-Level SoC Address-Map Composer: places multiple independent RegForge peripheral blocks
/// at SoC base addresses, runs cross-peripheral address-space overlap DRC, and generates:
/// - Unified Chip-Level CMSIS-SVD ({soc}.svd)
/// - Unified Static-Allocation C++20 &amp; C99 SoC Base-Address Headers ({soc}_soc.hpp / .h)
/// - Unified Chip-Level HTML5 SoC Reference Manual ({soc}_soc_manual.html)
/// </summary>
public static class SocComposer
{
    public static SocComposeResult ComposeFromJson(
        string socJsonPath,
        Func<string, (RegisterBlock Block, List<Diagnostic> Diags)> blockLoader)
    {
        var diags = new List<Diagnostic>();
        using var doc = JsonDocument.Parse(File.ReadAllText(socJsonPath));
        var root = doc.RootElement;
        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "soc" : "soc";
        string ver = root.TryGetProperty("version", out var v) ? v.GetString() ?? "1.0.0" : "1.0.0";
        string desc = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";

        string baseDir = Path.GetDirectoryName(Path.GetFullPath(socJsonPath)) ?? ".";
        var periphSpecs = new List<SocInstanceSpec>();
        if (root.TryGetProperty("peripherals", out var parr))
        {
            foreach (var p in parr.EnumerateArray())
            {
                string inst = p.GetProperty("instance").GetString() ?? "PERIPH";
                string rel = p.GetProperty("spec").GetString() ?? "";
                string rawBase = p.GetProperty("base_address").ValueKind == JsonValueKind.String
                    ? p.GetProperty("base_address").GetString()!
                    : p.GetProperty("base_address").GetUInt64().ToString(CultureInfo.InvariantCulture);
                ulong baseAddr = rawBase.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? ulong.Parse(rawBase[2..].Replace("_", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                    : ulong.Parse(rawBase.Replace("_", ""), CultureInfo.InvariantCulture);
                ulong? win = p.TryGetProperty("size_bytes", out var sb) ? sb.GetUInt64() : null;
                periphSpecs.Add(new SocInstanceSpec(inst, Path.GetFullPath(Path.Combine(baseDir, rel)), baseAddr, win));
            }
        }

        var manifest = new SocManifest(name, ver, desc, periphSpecs);
        var instances = new List<SocComposedInstance>();
        var seenInstNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var sp in periphSpecs)
        {
            if (!seenInstNames.Add(sp.InstanceName))
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "SOC001", $"Duplicate SoC peripheral instance name '{sp.InstanceName}'."));
            if (!File.Exists(sp.SpecPath))
            {
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "SOC002", $"Peripheral spec file not found: '{sp.SpecPath}'."));
                continue;
            }
            var (blk, bDiags) = blockLoader(sp.SpecPath);
            diags.AddRange(bDiags);
            if (bDiags.Any(d => d.Severity == DiagnosticSeverity.Error)) continue;
            ulong size = sp.WindowSizeBytes ?? (1UL << blk.AddrWidth);
            // Inclusive end permits a window ending at UInt64.MaxValue.
            if (size == 0 || size - 1 > ulong.MaxValue - sp.BaseAddress)
            {
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "SOC004",
                    $"Invalid or overflowing address window for '{sp.InstanceName}' ({size} bytes)."));
                continue;
            }
            foreach (var reg in blk.Registers)
            {
                // Match the stride-based allocation used by DesignRuleChecker, including memory words.
                int words = reg.Kind == RegisterKind.MemWindow ? reg.MemDepth : 1;
                if (words <= 0 || reg.Offset >= size || blk.AddrStride == 0 ||
                    (ulong)words > (size - reg.Offset) / blk.AddrStride)
                    diags.Add(new Diagnostic(DiagnosticSeverity.Error, "SOC005",
                        $"'{sp.InstanceName}.{reg.Name}' at offset 0x{reg.Offset:X} does not fit the {size}-byte window."));
            }
            instances.Add(new SocComposedInstance(sp, blk, size));
        }

        // Cross-peripheral address-space overlap DRC!
        var sorted = instances.OrderBy(i => i.Spec.BaseAddress).ToList();
        for (int i = 0; i + 1 < sorted.Count; i++)
        {
            var a = sorted[i];
            var b = sorted[i + 1];
            ulong aEnd = a.Spec.BaseAddress + (a.SizeBytes - 1);
            if (aEnd >= b.Spec.BaseAddress)
            {
                diags.Add(new Diagnostic(DiagnosticSeverity.Error, "SOC003",
                    $"SoC address overlap: '{a.Spec.InstanceName}' [0x{a.Spec.BaseAddress:X8}..0x{aEnd:X8}] overlaps '{b.Spec.InstanceName}' [0x{b.Spec.BaseAddress:X8}..0x{b.Spec.BaseAddress + (b.SizeBytes - 1):X8}]."));
            }
        }

        return Render(manifest, sorted, diags, null);
    }

    internal static SocComposeResult Render(SocManifest manifest, List<SocComposedInstance> sorted,
        List<Diagnostic> diags, SocLayout? layout, string? previous = null, int jobs = 4, SocDependencies? dependencies = null)
    {
        var files = new List<GeneratedFile>();
        if (layout != null)
        {
            ArgumentNullException.ThrowIfNull(dependencies);
            dependencies.Index(manifest, layout, sorted);
            string key = manifest.Name.ToLowerInvariant();
            files.Add(new($"soc/{key}.layout.json", layout.Serialize(), "layout"));
            if (sorted.Count > 0)
            {
                files.Add(new($"soc/{key}_fabric.sv", dependencies.Fabric(key, sorted), "fabric"));
                if (!dependencies.RestoreBindings(key, files))
                    SocBindings.Generate(manifest.Name, sorted, files);
                SocUvm.Emit(layout, sorted, files);
                layout.Views?.Emit(layout, sorted, files);
            }
            SocModules.Generate(key, sorted, files, previous, jobs, dependencies);
            SocHostIndex.Generate(manifest.Name, sorted, files, layout);
        }

        if (!diags.Any(x => x.Severity == DiagnosticSeverity.Error))
        {
            string pfx = manifest.Name.ToLowerInvariant();
            void Emit(string suffix, Func<string> generate, string category)
            {
                string path = $"soc/{pfx}{suffix}";
                files.Add(new(path, dependencies?.Render(path, generate) ?? generate(), category));
            }
            Emit(".svd", () => EmitUnifiedSvd(manifest, sorted), "docs");
            Emit("_soc.hpp", () => EmitSocCppHeader(manifest, sorted), "cpp");
            Emit("_soc.h", () => EmitSocCHeader(manifest, sorted), "c");
            Emit("_soc_manual.html", () => EmitSocHtml(manifest, sorted, layout), "docs");
        }

        dependencies?.Append(sorted, files);
        if (files.Count != 0)
            files = new AuditedBatch(DeepAudit.Soc(manifest, sorted, files, diags, layout), files);
        return new SocComposeResult(manifest, sorted, diags, files) { Layout = layout, RenderCacheHits = dependencies?.Hits ?? 0 };
    }

    private static string EmitUnifiedSvd(SocManifest m, List<SocComposedInstance> insts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.AppendLine("<device schemaVersion=\"1.3\" xmlns:xs=\"http://www.w3.org/2001/XMLSchema-instance\">");
        sb.AppendLine($"  <name>{Xml(m.Name)}</name>");
        sb.AppendLine($"  <version>{Xml(m.Version)}</version>");
        sb.AppendLine($"  <description>{Xml(m.Description)}</description>");
        sb.AppendLine("  <addressUnitBits>8</addressUnitBits>");
        // The fabric exposes the low lanes of each leaf. Report the widest populated port.
        sb.AppendLine($"  <width>{insts.Select(x => x.Block.DataWidth).DefaultIfEmpty(32).Max()}</width>");
        sb.AppendLine("  <peripherals>");
        foreach (var inst in insts)
        {
            sb.AppendLine("    <peripheral>");
            sb.AppendLine($"      <name>{Xml(inst.Spec.InstanceName)}</name>");
            sb.AppendLine($"      <description>{Xml(inst.Block.Description)} (Block {inst.Block.Name} v{inst.Block.Version}, Schema 0x{inst.Block.SchemaHash:X8})</description>");
            sb.AppendLine($"      <baseAddress>0x{inst.Spec.BaseAddress:X8}</baseAddress>");
            sb.AppendLine("      <addressBlock>");
            sb.AppendLine("        <offset>0x0</offset>");
            sb.AppendLine($"        <size>0x{inst.SizeBytes:X}</size>");
            sb.AppendLine("        <usage>registers</usage>");
            sb.AppendLine("      </addressBlock>");
            sb.AppendLine("      <registers>");
            foreach (var r in inst.Block.Registers)
            {
                sb.AppendLine("        <register>");
                sb.AppendLine($"          <name>{Xml(r.Name)}</name>");
                sb.AppendLine($"          <description>{Xml(r.Description)}</description>");
                sb.AppendLine($"          <addressOffset>0x{r.Offset:X}</addressOffset>");
                sb.AppendLine($"          <size>{r.Width}</size>");
                sb.AppendLine($"          <resetValue>0x{r.ResetValue:X}</resetValue>");
                if (r.Fields.Count != 0)
                {
                    sb.AppendLine("          <fields>");
                    foreach (var f in r.Fields.OrderBy(x => x.Lsb))
                    {
                        var (access, effect, action) = f.Access switch
                        {
                            FieldAccess.Ro or FieldAccess.RoConst => ("read-only", "", ""),
                            FieldAccess.Rc => ("read-only", "", "clear"),
                            FieldAccess.Rs => ("read-only", "", "set"),
                            FieldAccess.Wrc => ("read-write", "", "clear"),
                            FieldAccess.Wrs => ("read-write", "", "set"),
                            FieldAccess.Wo or FieldAccess.W1p => ("write-only", "", ""),
                            FieldAccess.Wo1 => ("writeOnce", "", ""),
                            FieldAccess.W1c => ("read-write", "oneToClear", ""),
                            FieldAccess.W1s => ("read-write", "oneToSet", ""),
                            FieldAccess.W1t => ("read-write", "oneToToggle", ""),
                            FieldAccess.W0c => ("read-write", "zeroToClear", ""),
                            FieldAccess.W0s => ("read-write", "zeroToSet", ""),
                            FieldAccess.Rw => ("read-write", "", ""),
                            _ => throw new InvalidDataException($"Unknown SVD policy {f.Access}")
                        };
                        sb.AppendLine("            <field>");
                        sb.AppendLine($"              <name>{Xml(f.Name)}</name>");
                        sb.AppendLine($"              <description>{Xml(f.Description)}</description>");
                        sb.AppendLine($"              <bitOffset>{f.Lsb}</bitOffset>");
                        sb.AppendLine($"              <bitWidth>{f.Width}</bitWidth>");
                        sb.AppendLine($"              <access>{access}</access>");
                        if (effect.Length > 0) sb.AppendLine($"              <modifiedWriteValues>{effect}</modifiedWriteValues>");
                        if (action.Length > 0) sb.AppendLine($"              <readAction>{action}</readAction>");
                        sb.AppendLine("            </field>");
                    }
                    sb.AppendLine("          </fields>");
                }
                sb.AppendLine("        </register>");
            }
            sb.AppendLine("      </registers>");
            sb.AppendLine("    </peripheral>");
        }
        sb.AppendLine("  </peripherals>");
        sb.AppendLine("</device>");
        return sb.ToString();
    }

    // Encode the entire path when it contains a hierarchy delimiter or the escape prefix.
    // The hex encoding distinguishes e.g. A_B.C from A.B_C and avoids reserved C++ names.
    internal static string CppId(string path)
    {
        string upper = path.ToUpperInvariant();
        if (!upper.Contains("__") && !upper.StartsWith("RFZ", StringComparison.Ordinal)) return upper;
        return "RFZ" + Convert.ToHexString(Encoding.UTF8.GetBytes(upper));
    }

    private static string EmitSocCppHeader(SocManifest m, List<SocComposedInstance> insts)
    {
        var sb = new StringBuilder();
        string guard = $"REGFORGE_SOC_{m.Name.ToUpperInvariant()}_HPP";
        sb.AppendLine($"// Auto-generated Static-Allocation Chip-Level SoC Memory Map: {m.Name} v{m.Version}");
        sb.AppendLine($"#ifndef {guard}");
        sb.AppendLine($"#define {guard}");
        sb.AppendLine("#include <cstdint>");
        sb.AppendLine();
        sb.AppendLine($"namespace regforge::soc::{CppId(m.Name).ToLowerInvariant()} {{");
        foreach (var inst in insts)
        {
            string id = CppId(inst.Spec.InstanceName);
            sb.AppendLine($"static constexpr uintptr_t kBase_{id} = 0x{inst.Spec.BaseAddress:X8}UL; // {inst.Block.Name} (Schema 0x{inst.Block.SchemaHash:X8}, {inst.SizeBytes} bytes)");
            sb.AppendLine($"static constexpr uint32_t  kHash_{id} = 0x{inst.Block.SchemaHash:X8}U;");
        }
        sb.AppendLine($"}} // namespace regforge::soc::{CppId(m.Name).ToLowerInvariant()}");
        sb.AppendLine($"#endif // {guard}");
        return sb.ToString();
    }

    private static string EmitSocCHeader(SocManifest m, List<SocComposedInstance> insts)
    {
        var sb = new StringBuilder();
        string guard = $"REGFORGE_SOC_{m.Name.ToUpperInvariant()}_H";
        string pfx = m.Name.ToUpperInvariant();
        sb.AppendLine($"/* Auto-generated Chip-Level SoC Memory Map: {m.Name} v{m.Version} */");
        sb.AppendLine($"#ifndef {guard}");
        sb.AppendLine($"#define {guard}");
        sb.AppendLine("#include <stdint.h>");
        foreach (var inst in insts)
        {
            string id = inst.Spec.InstanceName.ToUpperInvariant();
            sb.AppendLine($"#define {pfx}_{id}_BASE 0x{inst.Spec.BaseAddress:X8}UL");
            sb.AppendLine($"#define {pfx}_{id}_SIZE 0x{inst.SizeBytes:X}UL");
            sb.AppendLine($"#define {pfx}_{id}_HASH 0x{inst.Block.SchemaHash:X8}U");
        }
        sb.AppendLine($"#endif /* {guard} */");
        return sb.ToString();
    }

    private static string EmitSocHtml(SocManifest m, List<SocComposedInstance> insts, SocLayout? layout)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.AppendLine($"<title>{Xml(m.Name)} v{Xml(m.Version)} — SoC Memory Map Manual</title>");
        sb.AppendLine("<style>body{background:#0b1120;color:#e2e8f0;font-family:'Segoe UI',system-ui,sans-serif;margin:0;padding:28px 40px;}table{width:100%;border-collapse:collapse;margin-top:16px;}th,td{text-align:left;padding:10px;border-bottom:1px solid #1e293b;}th{color:#94a3b8;font-size:12px;text-transform:uppercase;}code{color:#38bdf8;font-family:monospace;}</style>");
        sb.AppendLine("</head><body>");
        sb.AppendLine($"<h1>{Xml(m.Name)} v{Xml(m.Version)} — Chip-Level SoC Reference Manual</h1>");
        sb.AppendLine($"<p style=\"color:#94a3b8;\">{Xml(m.Description)}</p>");
        sb.AppendLine("<table><thead><tr><th>Instance</th><th>Base Address</th><th>End Address</th><th>Size</th><th>Block</th><th>Registers</th><th>Schema Hash</th></tr></thead><tbody>");
        foreach (var inst in insts)
        {
            ulong end = inst.Spec.BaseAddress + (inst.SizeBytes - 1);
            string label = layout == null ? Xml(inst.Spec.InstanceName) :
                $"<a style='color:#38bdf8' href='#ip-{inst.Spec.InstanceName}'>{Xml(inst.Spec.InstanceName.Replace("__", "."))}</a>";
            sb.AppendLine($"<tr><td><strong>{label}</strong></td><td><code>0x{inst.Spec.BaseAddress:X8}</code></td><td><code>0x{end:X8}</code></td><td>{inst.SizeBytes} B</td><td><code>{Xml(inst.Block.Name)}</code></td><td>{inst.Block.Registers.Count}</td><td><code>0x{inst.Block.SchemaHash:X8}</code></td></tr>");
        }
        sb.Append("</tbody></table>");
        if (layout != null)
        {
            layout.Views?.AppendHtml(sb, layout, insts);
            sb.Append("<h2>Subsystems and reserved windows</h2><ul>");
            foreach (var w in layout.Windows.Where(x => x.Kind != "leaf"))
                sb.Append($"<li>{Xml(w.Path)} · {w.Kind} · 0x{w.Base:X} · {w.Size} bytes</li>");
            sb.Append("</ul>");
            for (int slot = 0; slot < insts.Count; slot++)
            {
                var instance = insts[slot];
                string id = instance.Spec.InstanceName;
                sb.Append($"<section id='ip-{id}'><h2>Port {slot} · {Xml(id.Replace("__", "."))}</h2>");
                sb.Append($"<p>{Xml(instance.Block.Description)}</p><p><a style='color:#38bdf8' href='modules/{id}.regmap.json'>Local manifest</a></p>");
                foreach (var reg in instance.Block.Registers)
                {
                    sb.Append($"<details><summary><code>0x{instance.Spec.BaseAddress + reg.Offset:X}</code> · {Xml(reg.Name)} (+0x{reg.Offset:X})</summary>");
                    sb.Append($"<p>{Xml(reg.Description)}</p><table><tr><th>Field</th><th>Physical bits</th><th>Access</th><th>Reset</th><th>Description</th></tr>");
                    foreach (var field in reg.Fields.OrderByDescending(f => f.Msb))
                        sb.Append($"<tr><td>{Xml(field.Name)}</td><td>{field.Msb}:{field.Lsb}</td><td>{field.Access}</td><td>0x{field.ResetValue:X}</td><td>{Xml(field.Description)}</td></tr>");
                    sb.Append("</table></details>");
                }
                sb.Append("</section>");
            }
            sb.AppendLine();
        }
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string Xml(string s) => SecurityElement.Escape(s) ?? "";
}
