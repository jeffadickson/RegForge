# Two addresses for shared storage

[Manual](index.md) · Register design

An alias refers to an existing register. HUB_CTRL_ALIAS exposes ENABLE and LOOPBACK through a second address. Compare the field lists because the primary register also declares a pulse.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 69](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L69)

```text
    @reg(offset = 0x084, alias_of = "HUB_CTRL")
    reg HUB_CTRL_ALIAS {
        field ENABLE   : rw = 1
        field LOOPBACK : rw = 0
    }
```

## Work through the case

Write LOOPBACK through the alias, then read HUB_CTRL. Repeat in the opposite direction. Track the pulse output separately and avoid assuming that all primary operations exist in the alias. A duplicate declaration without alias_of describes different storage.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Follow the design

- [DRC035 · Aliases and special registers](kinds.md)
- [Register map manifest](out-json.md)
