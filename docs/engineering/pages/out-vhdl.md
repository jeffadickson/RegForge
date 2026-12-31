# VHDL register block

[Manual](index.md) · RTL and integration targets

Analyze the entity and architecture with VHDL-2008 enabled. Match vector directions and reset sense to the parent design. Share the byte address trace with the SystemVerilog simulation.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit vhdl
```

Open [`rtl/vhdl/spacecraft_ctrl_regblock.vhd`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/vhdl/spacecraft_ctrl_regblock.vhd) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.

## Integration check

Replay the same requests through tests/conformance/contract.vhd and contract.sv. Compare at completed transactions. The GPIO, event and SpaceWire fixtures exercise specific features, so repeat the comparison for additional modes you use.

## Compare physical outputs after each transfer

Run the [shared replay](https://github.com/jeffadickson/RegForge/blob/main/examples/verification/README.md) using a fresh output directory. In the GPIO trace, the read value describes state before the request. The final 64 bits describe the physical output after the same rising edge. Read those bits from left to right as output, direction and PWM. A rejected write must leave them unchanged. A disconnected output can leave a bus read correct, so the replay checks both.

The two implementations share an independent F# reference for GPIO, SpaceWire and masked events. The pin comparison covers GPIO and all six SpaceWire control and route outputs. For SpaceWire, compare the last trace column with the physical LINK_CTRL and ROUTE_KEY words after the edge. The five reserved control bits are padding. See [the proof scope](out-formal.md) for the subset covered by induction. These finite traces leave FIFO, CDC, indirect memory, adapter timing and fault recovery outside the cross-language comparison. The Chisel, SpinalHDL, Amaranth and Clash bindings wrap RTL and have separate interface checks.

## Compiler reference

- CLI spellings include `vhdl`, `vhd`. In C# select `EmitTargets.Vhdl`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VhdlGenerator.cs) and [draft contract RF-EMIT-VHDL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
