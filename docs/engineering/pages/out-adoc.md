# AsciiDoc datasheet

[Manual](index.md) · Publishing and exchange

Include the generated document beneath a project chapter with a suitable heading level. Check table delimiters and literal register identifiers when source descriptions contain formatting punctuation.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit adoc
```

Open [`docs/spacecraft_ctrl_datasheet.adoc`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_datasheet.adoc) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Build the parent document with its production attributes. Inspect a field description containing underscores, a multiword reset and the first heading after the include. Resolve duplicate anchors in the publication layer.

## Compiler reference

- CLI spellings include `adoc`, `asciidoc`. In C# select `EmitTargets.AsciiDoc`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-ASCIIDOC](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
