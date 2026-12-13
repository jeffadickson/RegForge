# reStructuredText datasheet

[Manual](index.md) · Publishing and exchange

Place the output in a Sphinx source tree and reference it from a toctree. Keep indentation intact when composing tables or inserting custom notes around generated content.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit rst
```

Open [`docs/spacecraft_ctrl_datasheet.rst`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_datasheet.rst) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Run a warning-enabled documentation build and inspect title levels, column widths and literal markup. A valid standalone page can still collide with a label in another block when rendered as one manual.

## Compiler reference

- CLI spellings include `rst`, `sphinx`. In C# select `EmitTargets.Rst`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-RST](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
