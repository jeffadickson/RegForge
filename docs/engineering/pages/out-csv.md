# CSV register inventory

[Manual](index.md) · Publishing and exchange

Import using a CSV parser and explicit column types. Retain hexadecimal spellings as text and sort a separately parsed numeric offset. Keep the block name with every row during cross-block joins.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit csv
```

Open [`docs/spacecraft_ctrl_registers.csv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_registers.csv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Compare the first and last offsets against the manifest after import. Check row granularity before counting registers. Automatic spreadsheet conversions can silently change leading zeros and wide integer values.

## Compiler reference

- CLI spellings include `csv`. In C# select `EmitTargets.Csv`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-CSV](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
