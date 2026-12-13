# Automatic and explicit field positions

[Manual](index.md) · Register design

A field without brackets consumes one bit here. Parentheses request a width, while brackets give specific positions. For adjacent fields of widths 1, 1, 4 and 3, the accumulated width is nine bits.

## In the specification

[examples/07_custom_24bit_adc.rfg, line 6](https://github.com/jeffadickson/RegForge/blob/main/examples/07_custom_24bit_adc.rfg#L6)

```text
/// - Auto-bit-packing syntax: field ENABLE : rw = 1 (1-bit) and field OSR (4) : rw = 4 (4-bit)
/// - Full per-file-type @banner(...) headers & footers stamped across RTL, C++, C99, Python, C#, Formal & Docs!
@regblock(
    name        = "adc24_ctrl",
    version     = "1.0.0",
    addr_width  = 10,
    data_width  = 24,
    bus         = "direct, axi4_lite",
```

## Placement limits

The parser starts a cursor at zero for each register and advances it past the highest occupied bit. In an lsb0 register, placing a field at bit 7 and then adding an automatic three-bit field puts it at bits 10 through 8. The gap at bits 6 through 0 stays free. There is no cross-register optimizer, automatic spill or guarantee of minimum register count. Use explicit slices for a chosen layout and [groups](groups.md) to repeat it. The bit_packing setting controls software representation.

## Work through the case

Compute OSR as four bits starting at bit 2. Its mask is 0x3C. GAIN follows at bit 6. Compare the masks against the output, then consider what inserting a field before OSR would do to existing firmware. Pin externally committed positions explicitly.

Inspect the [complete register map](design-07.md) for the reset values and offsets used here.

## Follow the design

- [DRC060 · Missing, overlapping or oversized fields](fields.md)
- [Register map manifest](out-json.md)
