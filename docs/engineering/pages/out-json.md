# Register map manifest

[Manual](index.md) · Software targets

Use the block name and schema hash to identify the matching hardware build. Interpret offset as a byte address. Read the numeric mask and physical lsb for packing even when declared bit numbering is reversed.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit json
```

Open [`config/spacecraft_ctrl.regmap.json`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Check the manifest against a reset word assembled from its fields. If a client interprets high bits differently, inspect integer precision in the JSON reader and compare the hexadecimal spelling with the numeric value.

## Compiler reference

- CLI spellings include `json`, `config`, `regmap`. In C# select `EmitTargets.RegMapJson`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/RegMapJsonGenerator.cs) and [draft contract RF-EMIT-REGMAPJSON](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
