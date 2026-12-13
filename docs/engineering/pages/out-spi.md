# SPI slave interface

[Manual](index.md) · RTL and integration targets

The host supplies serial clock and chip select. Use the Mode 0 example and read the emitted shift counter to determine when command bits and returned data are valid.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.SpiSlaveEnabled`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit spi
```

Open [`rtl/io_hub_spi_slave.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_spi_slave.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Capture chip select, clock and both serial data directions together. Check the first bit and final edge. In simulation deassert select midway and test that the next complete transfer starts at the intended boundary.

## Compiler reference

- CLI spellings include `spi`, `spi_slave`. In C# select `EmitTargets.SpiSlave`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-SPISLAVE](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
