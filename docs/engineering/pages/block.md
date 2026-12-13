# Planning an address space

[Manual](index.md) · Register design

Choose the bus-visible name before generating drivers. The name appears in filenames, module identifiers and the manifest. In minimal_gpio, eight address bits describe 256 byte addresses. With four bytes between registers that leaves 64 aligned starting positions.

## In the specification

[examples/03_minimal_direct.rfg, line 2](https://github.com/jeffadickson/RegForge/blob/main/examples/03_minimal_direct.rfg#L2)

```text
@regblock(
    name        = "minimal_gpio",
    version     = "1.0.0",
    addr_width  = 8,
    data_width  = 32,
    bus         = "direct",
    endian      = "little",
    bit_packing = "packed_views",
    auto_health = false
)
```

## Work through the case

Draw a row per occupied slot, including generated locks and status registers. Leave gaps for planned growth. An aligned access inside the address width can still be unmapped. In the GPIO example 0x10 follows the last register and is a useful negative test.

Inspect the [complete register map](design-03.md) for the reset values and offsets used here.

## Follow the design

- [DRC021 · Alignment and collisions](address.md)
- [Register map manifest](out-json.md)
