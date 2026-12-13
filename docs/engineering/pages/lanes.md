# Logical values and physical byte lanes

[Manual](index.md) · Register design

Separate three questions. Which declared index denotes the high bit? Which byte contains that bit? On which lane is that byte transferred? The first follows bit_order and the others depend on logical and bus endianness.

## In the specification

[examples/02_big_endian_spacewire.rfg, line 11](https://github.com/jeffadickson/RegForge/blob/main/examples/02_big_endian_spacewire.rfg#L11)

```text
    endian      = "big",
    bus_endian  = "little",
    bit_order   = "msb0",
    bit_packing = "packed_views",
    vendor      = "RTG4",
```

## Work through the case

Trace 0x11223344 across a reversed four-lane bus. The observed word is 0x44332211. A logical low-byte enable 0001 follows its byte to 1000. Check a single-lane write because a full-width write hides an incorrect strobe permutation.

Inspect the [complete register map](design-02.md) for the reset values and offsets used here.

## Follow the design

- [Independent bus replay](rtl.md)
- [Register map manifest](out-json.md)
