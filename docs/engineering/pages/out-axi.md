# AXI4-Lite slave

[Manual](index.md) · RTL and integration targets

Allow the write address and data to arrive independently. Associate one accepted address with one accepted data beat. Hold the response until the master accepts it.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Axi4Lite)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit axi
```

Open [`rtl/io_hub_axi4_lite.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_axi4_lite.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Delay each channel separately and stall the response. Check that a held valid signal cannot cause repeated writes. Use the adapter replay for direct and crossed paths and inspect ready signals during simultaneous reads and writes.

## Compiler reference

- CLI spellings include `axi`, `axi4_lite`, `axi4-lite`. In C# select `EmitTargets.Axi4Lite`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VerilogGenerator.cs) and [draft contract RF-EMIT-AXI4LITE](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
