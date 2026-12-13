# External chip adapter

[Manual](index.md) · RTL and integration targets

Here the FPGA drives the external transaction. Start with the clk_div setting and trace how the divider controls edges in the generated state machine. Compare the resulting waveform with the peripheral timing requirements.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.ExtChipAdapterEnabled`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit ext_chip
```

Open [`rtl/io_hub_ext_chip_adapter.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_ext_chip_adapter.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Use a simulated peripheral with a known response. Verify select duration and the input sampling edge. The SPI slave fixture reverses the clock ownership and cannot serve as this adapter’s timing specification.

## Compiler reference

- CLI spellings include `ext_chip`, `ext-chip`. In C# select `EmitTargets.ExtChip`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-EXTCHIP](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
