# VHDL register block

[Manual](index.md) · RTL and integration targets

Analyze the entity and architecture with VHDL-2008 enabled. Match vector directions and reset sense to the parent design. Share the byte address trace with the SystemVerilog simulation.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit vhdl
```

Open [`rtl/vhdl/spacecraft_ctrl_regblock.vhd`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/vhdl/spacecraft_ctrl_regblock.vhd) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Replay the same requests through tests/conformance/contract.vhd and contract.sv. Compare at completed transactions. The GPIO, event and SpaceWire fixtures exercise specific features, so repeat the comparison for additional modes you use.

## Compiler reference

- CLI spellings include `vhdl`, `vhd`. In C# select `EmitTargets.Vhdl`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VhdlGenerator.cs) and [draft contract RF-EMIT-VHDL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
