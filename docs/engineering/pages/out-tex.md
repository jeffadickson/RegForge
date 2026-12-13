# LaTeX datasheet

[Manual](index.md) · Publishing and exchange

Inspect the first lines to determine whether the output supplies its own preamble. Match the document engine and font support to the units and symbols used by the spec.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit tex
```

Open [`docs/spacecraft_ctrl_datasheet.tex`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_datasheet.tex) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Compile a specimen with underscores, percentages and long names. Review overfull boxes and page breaks in register tables. Keep style changes in the publishing template or generator so regeneration preserves them.

## Compiler reference

- CLI spellings include `tex`, `latex`. In C# select `EmitTargets.Latex`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-LATEX](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
