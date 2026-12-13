# Markdown datasheet

[Manual](index.md) · Publishing and exchange

Request md,svg together when the document should link diagrams. Preserve relative paths when copying to a documentation repository. A Markdown-only generation can produce different links.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit md
```

Open [`docs/spacecraft_ctrl_datasheet.md`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_datasheet.md) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Render a table containing descriptions and field names before publication. Check a diagram link from the rendered page. Compare the two selector combinations before classifying a textual difference as a register change.

## Compiler reference

- CLI spellings include `md`, `markdown`. In C# select `EmitTargets.Markdown`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MarkdownDocGenerator.cs) and [draft contract RF-EMIT-MARKDOWN](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
