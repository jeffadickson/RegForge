# Using the compiler from C#

[Manual](index.md) · Compiler and host workflows

Call RunFromSource for an in-memory Cameo-Reg declaration. Select EmitTargets.RegMapJson to inspect a single manifest. For a file with imports, preserve its location and use the appropriate frontend. The CLI dispatches programmatic Cameo separately.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session. Choose a fresh output directory for this run.

```powershell
dotnet $cli generate examples/03_minimal_direct.rfg -o $out --emit json
```

## What to check

Inspect HasErrors and all diagnostics before consuming Files. Stage outputs in a clean directory, check expected relative paths, then publish the complete set. A failed run can leave older files in a reused destination. Preserve the last working bundle for recovery.

## Inside the example

[src/RegForge.Core/RegForgePipeline.cs, line 80](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/RegForgePipeline.cs#L80)

```text
    public static PipelineResult RunFromSource(
        string cameoRegSource,
        string fileName = "<input>",
        EmitTargets targets = EmitTargets.All,
        Dictionary<string, ulong>? paramOverrides = null)
    {
        var (block, diags) = Dsl.CameoRegParser.Parse(cameoRegSource, fileName, paramOverrides);
        return ElaborateAndGenerate(block, diags, targets);
    }

    public static PipelineResult ElaborateAndGenerate(RegisterBlock block, List<Diagnostic> parseDiags, EmitTargets targets)
    {
        using var pipeStage = Diagnostics.RegForgeLog.Stage("pipeline");
        var allDiags = new List<Diagnostic>(parseDiags);
        using (Diagnostics.RegForgeLog.Stage("drc"))
            allDiags.AddRange(DesignRuleChecker.ElaborateAndValidate(block));

        var files = new List<GeneratedFile>();
        if (allDiags.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
```

Continue with [Register map manifest](out-json.md).
