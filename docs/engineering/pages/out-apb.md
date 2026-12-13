# APB4 peripheral

[Manual](index.md) · RTL and integration targets

Drive the setup phase before access. Keep address and control stable through wait states. For consecutive accesses to this slave, keep selection asserted and return enable low for the next setup.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Apb4)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit apb
```

Open [`rtl/io_hub_apb4.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_apb4.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Compare a byte write followed immediately by a read. Count transfers only at completion. The adapter fixture also checks an unmapped address so a stale error on the following legal access is visible.

## Compiler reference

- CLI spellings include `apb`, `apb4`. In C# select `EmitTargets.Apb4`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VerilogGenerator.cs) and [draft contract RF-EMIT-APB4](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
