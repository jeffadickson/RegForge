# Reviewing an ABI change

[Manual](index.md) · Compiler and host workflows

Start with identical inputs to establish the baseline. Then replace only the second path with the candidate. A moved register can break existing software even if its name is unchanged. A changed reset can affect startup code even when all masks match.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli diff examples/03_minimal_direct.rfg examples/03_minimal_direct.rfg --md
```

## What to check

Read the report before accepting the candidate. Exit code 3 denotes a detected breaking change. Separate that outcome from an invalid input or an invocation error. Review units, side effects and timing explicitly even when the reported breaking count is zero.

## Inside the example

[src/RegForge.Cli/Program.cs, line 290](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Cli/Program.cs#L290)

```text
        var oldRes = CameoRegScriptHost.RunFromFile(args[0], EmitTargets.None);
        var newRes = CameoRegScriptHost.RunFromFile(args[1], EmitTargets.None);
        PrintDiagnostics(oldRes.Diagnostics);
        PrintDiagnostics(newRes.Diagnostics);
        if (oldRes.HasErrors || newRes.HasErrors) return 2;

        var report = RegForge.Core.Analysis.SpecDiffAnalyzer.Compare(oldRes.Block, newRes.Block);
        RegForgeLog.Info("diff", $"Compared register maps", ("breaking", report.BreakingCount),
            ("additions", report.NonBreakingCount), ("changes", report.Changes.Count));
        if (asMd)
            Console.WriteLine(RegForge.Core.Analysis.SpecDiffAnalyzer.FormatMarkdown(report));
        else
        {
            Console.WriteLine($"RegForge ABI Diff: {report.OldBlock} (0x{report.OldSchemaHash:X8}) -> {report.NewBlock} (0x{report.NewSchemaHash:X8})");
            Console.WriteLine($"Breaking: {report.BreakingCount} | Non-Breaking: {report.NonBreakingCount}");
            foreach (var c in report.Changes)
                Console.WriteLine($"  [{c.Severity.ToString().ToUpperInvariant(),-11}] {c.Category,-10} {c.Target,-24} {c.Message}");
        }
        return report.HasBreakingChanges ? 3 : 0;
    }
```

Continue with [Parameter-controlled builds](variants.md).
