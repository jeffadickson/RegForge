# HTML datasheet

[Manual](index.md) · Publishing and exchange

Open the generated block document from its output directory. Follow a register name from the address map to the bit layout and compare the displayed reset value with the manifest.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit html
```

Open [`docs/spacecraft_ctrl_datasheet.html`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_datasheet.html) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Test long descriptions, narrow screens and non-ASCII units. If publishing under a different directory, check linked diagrams in that location. Review the rendered document independently of the compiler log.

## Compiler reference

- CLI spellings include `html`. In C# select `EmitTargets.Html`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/HtmlDocGenerator.cs) and [draft contract RF-EMIT-HTML](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
