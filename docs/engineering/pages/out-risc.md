# AXI to native RISC bridge

[Manual](index.md) · RTL and integration targets

Distinguish native grant from response completion. Keep address and write data stable while the native target delays grant. Record the accepted native command for each upstream request.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Risc)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit risc
```

Open [`rtl/io_hub_axi_to_risc.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_axi_to_risc.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Use adapter mode 2 to examine contention. Compare the request count under throttling with the number of responses. Grant latency changes throughput and must not duplicate a command.

## Compiler reference

- CLI spellings include `risc`, `obi`, `axi_to_risc`. In C# select `EmitTargets.Risc`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-RISC](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
