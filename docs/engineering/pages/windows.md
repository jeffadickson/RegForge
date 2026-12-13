# Memory window boundaries

[Manual](index.md) · Register design

Depth counts entries. For a four-byte stride, 16 entries consume 64 bytes. The last word begins at 0x7C and ends at 0x7F. The inclusive final byte and final word address answer different questions.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 59](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L59)

```text
    @mem_window(offset = 0x040, depth = 16)
    mem_window WAVE_RAM;

    /// Hardware Event Counter (saturating; increments via cnt_pkt_counter_incr_i)
    @reg(offset = 0x080, kind = "counter", saturate = true)
    reg PKT_COUNTER {
```

## Work through the case

Drive a memory model with a unique pattern at indices zero and fifteen. Read both and confirm the next address selects PKT_COUNTER. Capture the external index and byte enables to distinguish a decoder error from a memory-model error.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Follow the design

- [DRC021 · Alignment and collisions](address.md)
- [Register map manifest](out-json.md)
