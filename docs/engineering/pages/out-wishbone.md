# Wishbone slave

[Manual](index.md) · RTL and integration targets

Check the emitted address slice before connecting a word-addressed master. Align byte selects with the data lanes. Follow cycle and strobe through acknowledgment or error.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Wishbone)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit wishbone
```

Open [`rtl/io_hub_wishbone.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_wishbone.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Access two adjacent registers with distinct reset values. A repeated value can indicate that low address bits were dropped twice. Verify termination when the address is outside the implemented range.

## Compiler reference

- CLI spellings include `wishbone`, `wb`. In C# select `EmitTargets.Wishbone`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-WISHBONE](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
