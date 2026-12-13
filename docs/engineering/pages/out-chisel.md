# Chisel integration

[Manual](index.md) · RTL and integration targets

Read the generated bundle before connecting a controller. Group the clock, reset, request, response and live hardware pins by direction. Provide the corresponding RTL when elaborating a black box.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit chisel
```

Open [`rtl/chisel/spacecraft_ctrl_chisel.scala`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/chisel/spacecraft_ctrl_chisel.scala) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

In the parent build, inspect the emitted module name and width of each address port. A Scala type check cannot establish that the downstream Verilog module was linked or that the reset polarity matches.

## Compiler reference

- CLI spellings include `chisel`, `scala`. In C# select `EmitTargets.Chisel`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-CHISEL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
