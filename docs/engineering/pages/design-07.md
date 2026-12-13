# 07 · A 24-bit word on a four-byte stride

[Manual](index.md) · Worked designs

This design separates the three bytes of useful data from the distance between register addresses. Walk consecutive offsets and verify a stride of four. A three-byte pointer increment lands inside a slot.

## Trace the design

Inspect the OSR and GAIN masks after auto-packing. For CAL_OFFSET_24, preserve all 24 bits when transferring the trim value. Interpret signedness from the field contract before extending it into a host integer.

Use the [checkout setup](index.md) to inspect [examples/07_custom_24bit_adc.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/07_custom_24bit_adc.rfg).

```powershell
dotnet $cli inspect examples/07_custom_24bit_adc.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/adc24_ctrl/config/adc24_ctrl.regmap.json) for `adc24_ctrl` has schema hash `0x905DE9C1`. Each 24-bit word carries 3 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `CAL_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `ADC_CTRL` | `0x91` | tmr | bytestrobe |
| `0x8` | `CAL_OFFSET_24` | `0x123456` | secdedhsiao | bytestrobe |
| `0xC` | `CAL_SCALE_24` | `0x800000` | parityeven | bytestrobe |
| `0x10` | `SAMPLE_DATA` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0x5DE9C1` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `ADC_CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x1` |
| `ADC_CTRL.CONT` | 1…1 | `0x2` | rw | `0x0` |
| `ADC_CTRL.OSR` | 5…2 | `0x3C` | rw | `0x4` |
| `ADC_CTRL.GAIN` | 8…6 | `0x1C0` | rw | `0x2` |
| `CAL_OFFSET_24.TRIM` | 23…0 | `0xFFFFFF` | rw | `0x123456` |
| `CAL_SCALE_24.SCALE` | 23…0 | `0xFFFFFF` | rw | `0x800000` |
| `SAMPLE_DATA.CODE` | 23…0 | `0xFFFFFF` | ro | `0x0` |

## Related reading

- [Offsets, register numbers and stride](stride.md)
- [Reviewing an ABI change](diff.md)
