# Splitting a wide declaration

[Manual](index.md) · Register design

A 128-bit declaration on a 32-bit block expands to four addressable words. Identify the generated suffixes and offsets before deciding the order in which application software will assemble them.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 76](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L76)

```text
    @reg(offset = 0x090, width = 128)
    reg AES_KEY_128 {
        field KEY [127:0] : rw = 0
    }
}
```

## Work through the case

Use four distinct test patterns in simulation. The addresses run from 0x90 through 0x9C in four-byte steps. Verify each mapping independently. If a hardware reader needs an indivisible update, design a staging and commit protocol around those writes.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Follow the design

- [Committing an atomic message](mailboxes.md)
- [Register map manifest](out-json.md)
