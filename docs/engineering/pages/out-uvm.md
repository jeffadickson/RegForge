# UVM register model

[Manual](index.md) · Verification targets

Connect the register model to a bus adapter and set the map base to the system instance address. Match byte addressing and reset values before starting a predictor.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit uvm
```

Open [`uvm/spacecraft_ctrl_uvm_ral.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/uvm/spacecraft_ctrl_uvm_ral.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Exercise a hardware-updated field and compare the mirror with an observed bus read. A mirror mismatch can arise from a missing monitor event or a volatile field. Check both before changing RTL.

## Compiler reference

- CLI spellings include `uvm`, `ral`. In C# select `EmitTargets.UvmRal`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-UVMRAL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
