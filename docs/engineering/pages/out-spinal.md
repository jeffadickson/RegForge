# SpinalHDL integration

[Manual](index.md) · RTL and integration targets

Check how the wrapper maps the parent clock domain to the RTL pins. Compare the names in the generated HDL with the top module, especially if your project applies a naming convention.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit spinal
```

Open [`rtl/spinalhdl/spacecraft_ctrl_spinal.scala`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/spinalhdl/spacecraft_ctrl_spinal.scala) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Drive reset from the parent, release it and sample a known reset word. An unresolved black box points to the RTL source list. Unknown data after release warrants checking the clock mapping first.

## Compiler reference

- CLI spellings include `spinal`, `spinalhdl`. In C# select `EmitTargets.SpinalHdl`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-SPINALHDL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
