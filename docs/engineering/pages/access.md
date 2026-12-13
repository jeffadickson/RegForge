# Software ownership and live inputs

[Manual](index.md) · Register design

Software reads GPIO_IN, and hardware supplies its value. In contrast, the ENABLE bit of PWM_CFG belongs to persistent software configuration. A reset value on an input declaration cannot force an external signal.

## In the specification

[examples/03_minimal_direct.rfg, line 27](https://github.com/jeffadickson/RegForge/blob/main/examples/03_minimal_direct.rfg#L27)

```text
    reg GPIO_IN {
        field PINS [15:0] : ro = 0, hw = w
    }

    /// PWM Period & Duty Cycle
    @reg(offset = 0x0C)
    reg PWM_CFG {
        field ENABLE [0]     : rw = 0
        field DUTY   [15:8]  : rw = 0x80
        field PERIOD [31:16] : rw = 0x03FF
```

## Work through the case

Hold the simulated input at 0x0055, read it twice and then change it to 0x00AA. Both reads should reflect the corresponding driven value. Verify that a software write cannot take ownership. For PWM_CFG, check persistence across an unrelated access.

Inspect the [complete register map](design-03.md) for the reset values and offsets used here.

## Follow the design

- [DRC060 · Missing, overlapping or oversized fields](fields.md)
- [Register map manifest](out-json.md)
