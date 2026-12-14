using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RegForge.Core.Model;
using RegForge.Core.Analysis;

namespace RegForge.Core.Validation;

/// <summary>Evidence from a required check. A failure prevents publication of the entire batch.</summary>
public sealed record AuditCheck(string Rule, bool Passed, string Evidence, double Milliseconds);

/// <summary>Hashes cover UTF-8 output bytes before publication, excluding this sidecar.</summary>
public sealed record AuditReport(string Name, IReadOnlyList<AuditCheck> Checks,
    IReadOnlyDictionary<string, string> Sha256, IReadOnlyList<string> Diagnostics)
{
    /// <summary>True only if every required step completed.</summary>
    public bool Passed => Checks.Count > 0 && Checks.All(c => c.Passed);

    /// <summary>Machine-readable evidence for the CLI and automation.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
}

// Only audited snapshots may reach WriteFiles. Compare the immutable records again because
// PipelineResult.Files is historically a mutable List and callers may replace its elements.
internal sealed class AuditedBatch : List<GeneratedFile>
{
    internal readonly AuditReport Report;
    internal readonly GeneratedFile[] Snapshot;
    internal AuditedBatch(AuditReport report, IEnumerable<GeneratedFile> files)
    {
        Report = report;
        if (report.Passed) AddRange(files);
        Snapshot = ToArray();
    }
}

/// <summary>Independent model reconstruction, emitted representation checks and HDL tool gates.</summary>
public static class DeepAudit
{
    internal static void Require(bool condition, string detail)
    {
        if (!condition) throw new InvalidDataException(detail);
    }

    /// <summary>Audit a candidate in memory. The list must contain the requested principal artifacts.</summary>
    public static AuditReport Inspect(RegisterBlock block, IReadOnlyList<GeneratedFile> files, EmitTargets targets)
        => Inspect(block, files, targets, []);

    internal static AuditReport Inspect(RegisterBlock b, IReadOnlyList<GeneratedFile> files, EmitTargets targets, List<Diagnostic> diagnostics)
    {
        var rules = new List<(string, Func<string>)>
        {
            ("AUD101", () => Map(b)),
            ("AUD102", () => b.Packing.Audit(b)),
            ("AUD103", () => ArtifactChecks.Compare(b, files, targets))
        };
        if (files.Any(f => f.Category == "rtl") || targets.HasFlag(EmitTargets.Verilog))
            rules.Add(("AUD104", () => HardwareAudit.Verify(b, files)));
        return Run(b.Name, files, rules, diagnostics);
    }

    internal static AuditReport Soc(SocManifest manifest, List<SocComposedInstance> instances,
        List<GeneratedFile> files, List<Diagnostic> diagnostics, SocLayout? layout) =>
        Run(manifest.Name, files, [("AUD105", () =>
        {
            if (layout != null)
            {
                layout.Audit(instances);
                if (instances.Count != 0) SocUvm.Check(layout, instances, files);
                Require(files.Single(f => f.Category == "layout").Content == layout.Serialize(), "Layout changed.");
            }
            var images = files.Where(f => f.Category is "docs" or "c" or "cpp")
                .ToDictionary(f => f.Category == "docs" ? Path.GetExtension(f.RelativePath) : f.Category);
            UInt128 end = 0;
            foreach (var instance in instances.OrderBy(x => x.Spec.BaseAddress))
            {
                Map(instance.Block);
                var spec = instance.Spec;
                Require(spec.BaseAddress >= end && instance.SizeBytes > 0, $"Overlapping instance {spec.InstanceName}.");
                end = (UInt128)spec.BaseAddress + instance.SizeBytes;
                Require(end <= (UInt128)ulong.MaxValue + 1, "Wrapping SoC window.");
                string hex = $"0x{spec.BaseAddress:X8}", id = spec.InstanceName.ToUpperInvariant();
                Require(images["c"].Content.Contains($"_{id}_BASE {hex}UL") &&
                    images["cpp"].Content.Contains($"kBase_{SocComposer.CppId(id)} = {hex}UL") &&
                    images[".svd"].Content.Contains($"<baseAddress>{hex}</baseAddress>") &&
                    images[".html"].Content.Contains($"<code>{hex}</code>"), $"SoC base mismatch for {id}.");
            }
            ArtifactChecks.SystemDocuments(instances, images[".svd"].Content, images[".html"].Content, layout != null);
            string routes = layout == null ? "" : ". " + SocFabric.Verify(manifest.Name.ToLowerInvariant(), instances,
                files.Single(f => f.Category == "fabric").Content);
            if (layout != null)
            {
                routes += ". " + SocModules.Verify(files, instances);
                routes += ". " + BindingAudit.Verify(files, instances, manifest.Name);
                if (layout.Views != null) routes += ". " + layout.Views.Verify(layout, instances, files);
            }
            return $"{instances.Count} disjoint windows, C/C++/SVD/HTML bases" + routes;
        })], diagnostics);

    private static AuditReport Run(string name, IReadOnlyList<GeneratedFile> files,
        List<(string Code, Func<string> Check)> rules, List<Diagnostic> diagnostics)
    {
        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        rules.Insert(0, ("AUD100", () =>
        {
            Require(!diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error), "Compiler errors before publication.");
            Require(name.Length > 0 && name.IndexOfAny(['/', '\\', ':']) < 0 && name is not "." and not "..", "Invalid block name.");
            foreach (var file in files)
            {
                Require(!string.IsNullOrWhiteSpace(file.Content) && !Path.IsPathRooted(file.RelativePath) &&
                    !file.RelativePath.Contains(':') && file.RelativePath.Split('/', '\\').All(p => p is not ("" or ".." or ".")),
                    $"Empty artifact or invalid destination {file.RelativePath}.");
                Require(hashes.TryAdd(file.RelativePath, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(file.Content)))),
                    $"Duplicate artifact {file.RelativePath}.");
            }
            return $"{files.Count} unique artifact paths and SHA-256 digests";
        }));
        var checks = new List<AuditCheck>();
        foreach (var (code, check) in rules)
        {
            var timer = Stopwatch.StartNew();
            try { checks.Add(new(code, true, check(), timer.Elapsed.TotalMilliseconds)); }
            catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
            {
                checks.Add(new(code, false, ex.Message, timer.Elapsed.TotalMilliseconds));
                diagnostics.Add(new(DiagnosticSeverity.Error, code, ex.Message));
                break;
            }
        }
        Diagnostics.RegForgeLog.Info("audit", $"Audited {name}", ("checks", checks.Count), ("files", files.Count));
        return new(name, checks.AsReadOnly(), hashes.AsReadOnly(),
            Array.AsReadOnly(diagnostics.Select(d => $"{d.Severity} {d.Code} {d.Message}").ToArray()));
    }

    // Build bit ownership from endpoints instead of FieldDef.Mask. A field's deposit/extract
    // maps are permutations of basis vectors, so checking each index covers all payload values.
    internal static ulong Bits(FieldDef field)
    {
        ulong value = 0;
        for (int i = field.Lsb; i <= field.Msb; i++) value |= 1UL << i;
        return value;
    }

    private static string Map(RegisterBlock block)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        UInt128 end = 0;
        int bits = 0, shadows = 0, crossings = 0;
        Require(block.DataWidth is > 0 and <= 64 && block.AddrWidth is > 0 and <= 32 && block.AddrStride > 0,
            "Invalid data or address width or stride.");
        foreach (var reg in block.Registers.OrderBy(x => x.Offset))
        {
            Require(names.Add(reg.Name) && reg.Offset >= end && reg.Offset % block.AddrStride == 0, $"Address conflict at {reg.Name}.");
            int words = reg.Kind == RegisterKind.MemWindow ? reg.MemDepth : 1;
            Require(words > 0, $"Invalid depth for {reg.Name}.");
            end = (UInt128)reg.Offset + (UInt128)block.AddrStride * (uint)words;
            Require(end <= ((UInt128)1 << block.AddrWidth), $"Window overflow for {reg.Name}.");
            bool domain = !string.IsNullOrEmpty(reg.ClockDomain);
            Require(domain == (reg.CdcKind != CdcKind.None) && (!domain ||
                (reg.CdcStages is >= 2 and <= 4 && block.ClockDomains.Count(d => d.Name == reg.ClockDomain) == 1)),
                $"Incomplete CDC for {reg.Name}.");
            if (domain) crossings++;
            if (reg.AliasOf is { } name)
            {
                var target = block.Registers.SingleOrDefault(r => r.Name == name);
                Require(target != null && target.AliasOf == null && target.Kind == RegisterKind.Standard &&
                    target.LockName == reg.LockName && target.WriteMask == reg.WriteMask &&
                    target.Hardening == reg.Hardening && target.Fields.SequenceEqual(reg.Fields),
                    $"Incorrect backing semantics for {reg.Name}.");
            }
            else if (reg.Hardening == HardeningKind.Shadow)
            {
                shadows++;
                Require(!domain && reg.Kind == RegisterKind.Standard && !reg.IsExternal && reg.AliasOf == null &&
                    reg.Fields.Any(f => f.IsSwWritable), $"Shadow protocol unavailable for {reg.Name}.");
            }
            var owners = new bool[block.DataWidth];
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ulong reset = 0;
            foreach (var f in reg.Fields)
            {
                string id = $"{reg.Name}.{f.Name}";
                Require(fields.Add(f.Name) && f.Lsb >= 0 && f.Msb >= f.Lsb && f.Msb < reg.Width && f.Msb < block.DataWidth,
                    $"Duplicate or out-of-range field {id}.");
                Require(Enum.IsDefined(f.Access) && Enum.IsDefined(f.HwAccess) &&
                    (f.Width == 64 || f.ResetValue < (1UL << f.Width)), $"Invalid access or reset for {id}.");
                Require(reg.WriteMask != WriteMaskMode.UpperHalf || f.Msb < block.DataWidth / 2, $"Atomic mask collision at {id}.");
                ulong mask = Bits(f);
                Require(mask == f.Mask && (mask >> f.Lsb) == f.RawMask, $"Invalid field mask for {id}.");
                for (int bit = f.Lsb; bit <= f.Msb; bit++)
                {
                    Require(!owners[bit], $"Duplicate assignment to {reg.Name}[{bit}].");
                    owners[bit] = true;
                    reset |= ((f.ResetValue >> (bit - f.Lsb)) & 1UL) << bit;
                    bits++;
                }
            }
            Require(reset == reg.ResetValue, $"Reset mismatch at {reg.Name}.");
        }
        return $"{names.Count} windows, {bits} disjoint bit owners and reset bits, {shadows} shadow words, {crossings} crossings";
    }
}
