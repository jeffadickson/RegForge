# Repeated register banks

[Manual](index.md) · Register design

The bank declaration gives a base, count and byte stride. A count of four creates indices zero through three. The THRESHOLD registers share field layout while each has its own address.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 163](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L163)

```text
    @bank(name = "CH", count = 4, offset = 0x040, stride = 0x04)
    reg THRESHOLD {
        /// Low alarm threshold
        field LOW_LIM  [15:0]  : rw = 0x0100, units = "mV"
        /// High alarm threshold
        field HIGH_LIM [31:16] : rw = 0xFE00, units = "mV"
    }
```

## Work through the case

For channel 2, add two strides to 0x40 to obtain 0x48. Write a distinct test value there and verify that channels 1 and 3 remain unchanged. When extending the bank, check 0x50 first because TELEM_FIFO already occupies that slot.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC021 · Alignment and collisions](address.md)
- [Register map manifest](out-json.md)
