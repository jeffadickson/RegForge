# AXI4 burst slave

[Manual](index.md) · RTL and integration targets

Start with a single beat, then exercise a short burst inside WAVE_RAM. Track the starting address, transfer size, beat index and final-beat marker. Read the emitted state machine before relying on a burst type.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Axi4Full)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit axi4
```

Open [`rtl/io_hub_axi4_full.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_axi4_full.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Compare the last word of one burst with the first word of the next. Include response stalls. The AXI4-Lite replay cannot qualify IDs, bursts or outstanding transaction limits on this adapter.

## Compiler reference

- CLI spellings include `axi4`, `axi4_full`, `axi4-full`. In C# select `EmitTargets.Axi4Full`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-AXI4FULL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
