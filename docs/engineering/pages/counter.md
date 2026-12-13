# Saturating counters

[Manual](index.md) · Register design

A saturating event count stops at its maximum instead of wrapping to zero. Here COUNT occupies 32 bits. A sampled maximum means at least that many increments since initialization, subject to intervening software writes.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 63](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L63)

```text
    @reg(offset = 0x080, kind = "counter", saturate = true)
    reg PKT_COUNTER {
        field COUNT [31:0] : rw = 0
    }
```

## Work through the case

Initialize the model to 0xFFFFFFFE, pulse increment twice and expect 0xFFFFFFFF after both pulses. Test a software update coincident with an increment separately. State the priority observed for the chosen implementation in the integration contract.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Follow the design

- [DRC035 · Aliases and special registers](kinds.md)
- [Register map manifest](out-json.md)
