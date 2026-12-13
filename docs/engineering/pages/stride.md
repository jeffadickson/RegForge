# Offsets, register numbers and stride

[Manual](index.md) · Register design

Treat offset as a byte distance and reg_num as a slot number. Read addr_stride from the emitted manifest. Multiplying the slot number by byte_width works for many blocks but fails for this 24-bit device.

## In the specification

[examples/07_custom_24bit_adc.rfg, line 45](https://github.com/jeffadickson/RegForge/blob/main/examples/07_custom_24bit_adc.rfg#L45)

```text
    @reg(reg_num = 1, hardening = "tmr", scrub = true, lock = "CAL_LOCK")
    reg ADC_CTRL {
        /// Master ADC enable (auto-placed at bit [0])
        field ENABLE   : rw = 1
        /// Continuous conversion mode (auto-placed at bit [1])
```

## Work through the case

Build a host address table for slots 0, 1 and 2. Expect offsets 0, 4 and 8. The three data bytes at offset 4 occupy addresses 4 through 6. The gap at 7 is padding. Do not count it as another data lane.

Inspect the [complete register map](design-07.md) for the reset values and offsets used here.

## Follow the design

- [DRC001 · Block and register widths](width.md)
- [Register map manifest](out-json.md)
