# Atomic lower-half writes

[Manual](index.md) · Register design

The low half carries data and the high half selects which bits change. To set pin 1 and clear pin 3, the select mask is 0x000A and the data is 0x0002. Combine them into one write of 0x000A0002.

## In the specification

[examples/03_minimal_direct.rfg, line 14](https://github.com/jeffadickson/RegForge/blob/main/examples/03_minimal_direct.rfg#L14)

```text
    @reg(offset = 0x00, write_mask = "upper_half")
    reg GPIO_OUT {
        field PINS [15:0] : rw = 0x0000
    }

    /// GPIO Direction Control (1 = output, 0 = input)
    @reg(offset = 0x04, write_mask = "upper_half")
    reg GPIO_DIR {
```

## Work through the case

Starting from 0x000C, the expected result is 0x0006. Pin 2 survives because its mask bit is clear. Repeat with a zero select mask and confirm the original value is preserved. Also exercise byte strobes if your bridge can suppress lanes.

Inspect the [complete register map](design-03.md) for the reset values and offsets used here.

## Follow the design

- [DRC052 · Write-enable overlap](mask.md)
- [Register map manifest](out-json.md)
