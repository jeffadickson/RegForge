# Timing constraints

[Manual](index.md) · RTL and integration targets

Choose the file matching the implementation tool and inspect its object queries after hierarchy elaboration. Clock names and instance prefixes can change under integration.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit constraints
```

Open [`constraints/spacecraft_ctrl_vivado.xdc`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/constraints/spacecraft_ctrl_vivado.xdc) in the complete [example 01](design-01.md) bundle. The isolated selection produced 2 files for this input. See the file list below.

- `constraints/spacecraft_ctrl_portable.sdc`
- `constraints/spacecraft_ctrl_vivado.xdc`

## Integration check

Report matched endpoints per constraint. An empty collection can silently remove the intended timing treatment. Review exceptions and bundled data paths with the implemented clocks before signing off a crossing.

## Compiler reference

- CLI spellings include `constraints`, `xdc`, `sdc`. In C# select `EmitTargets.Constraints`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/ConstraintsGenerator.cs) and [draft contract RF-EMIT-CONSTRAINTS](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
