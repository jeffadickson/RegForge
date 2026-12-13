# TileLink-UL interface

[Manual](index.md) · RTL and integration targets

Trace a request from the A channel to its D channel response. Capture source, operation, address and mask together when the request transfers. Check the response against the original source.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.TileLinkUl)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit tlul
```

Open [`rtl/io_hub_tlul.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_tlul.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Try a partial write to ordinary storage and read the full word back. Delay response acceptance to check stability. Qualify any extra integrity fields or fabric extensions separately in the parent SoC.

## Compiler reference

- CLI spellings include `tlul`, `tilelink`. In C# select `EmitTargets.TileLinkUl`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-TILELINKUL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
