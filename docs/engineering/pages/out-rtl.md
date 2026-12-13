# SystemVerilog register block

[Manual](index.md) · RTL and integration targets

Start at the direct bus. Match the request address, byte enables and returned error to one register before adding a wrapper. Compile the hardening and crossing primitives alongside the block when referenced.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit rtl
```

Open [`rtl/spacecraft_ctrl_regblock.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/spacecraft_ctrl_regblock.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 3 files for this input. See the file list below.

- `rtl/spacecraft_ctrl_cdc_prims.sv`
- `rtl/spacecraft_ctrl_hardening_prims.sv`
- `rtl/spacecraft_ctrl_regblock.sv`

## Integration check

Use a read of a fixed reset field and a write to an unmapped address. If elaboration fails first, resolve missing modules from the same generation run. Mixing a new block with old primitives can leave the ports inconsistent.

## Compiler reference

- CLI spellings include `rtl`, `verilog`, `sv`. In C# select `EmitTargets.Verilog`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VerilogGenerator.cs) and [draft contract RF-EMIT-VERILOG](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
