# 02 · Tracing a reversed bit layout

[Manual](index.md) · Worked designs

Use LINK_CTRL as a packing exercise. With msb0, LINK_START at declared index zero occupies physical bit 31. TX_DIV at declared indices 8 through 15 occupies bits 23 through 16. Work in logical words before applying lane conversion.

## Trace the design

Construct the reset image from AUTO_START, TX_DIV and PKT_TAG. The expected logical word is 0x400A1234. After byte reversal it is 0x34120A40. Compare the two representations at opposite sides of the adapter and track the write strobes with the bytes.

Use the [checkout setup](index.md) to inspect [examples/02_big_endian_spacewire.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/02_big_endian_spacewire.rfg).

```powershell
dotnet $cli inspect examples/02_big_endian_spacewire.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacewire_dsp/config/spacewire_dsp.regmap.json) for `spacewire_dsp` has schema hash `0x3FD47C99`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is big, bus order is little and declared numbering is msb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `LINK_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `LINK_CTRL` | `0x400A1234` | parityodd | bytestrobe |
| `0x8` | `ROUTE_KEY` | `0xABCD0102` | secdedhsiao | bytestrobe |
| `0xC` | `LINK_STATUS` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0x3FD47C99` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `LINK_CTRL.PKT_TAG` | 15…0 | `0xFFFF` | rw | `0x1234` |
| `LINK_CTRL.TX_DIV` | 23…16 | `0xFF0000` | rw | `0xA` |
| `LINK_CTRL.LINK_DIS` | 29…29 | `0x20000000` | rw | `0x0` |
| `LINK_CTRL.AUTO_START` | 30…30 | `0x40000000` | rw | `0x1` |
| `LINK_CTRL.LINK_START` | 31…31 | `0x80000000` | rw | `0x0` |
| `ROUTE_KEY.KEY_WORD` | 31…0 | `0xFFFFFFFF` | rw | `0xABCD0102` |
| `LINK_STATUS.TX_CRED` | 7…0 | `0xFF` | ro | `0x0` |
| `LINK_STATUS.RX_ERR` | 27…27 | `0x8000000` | w1c | `0x0` |
| `LINK_STATUS.STATE` | 31…28 | `0xF0000000` | ro | `0x0` |

## Related reading

- [Logical values and physical byte lanes](lanes.md)
- [Reviewing an ABI change](diff.md)
