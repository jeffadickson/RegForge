# 10 · Elaborating reusable channels

[Manual](index.md) · Worked designs

Follow the import to common/flight_common.rfg. The default instance count creates CH0 and CH1. Their group bases are 0x40 and 0x50. Compare the matching fields within each group.

## Trace the design

Generate another variant with NUM_CHANNELS=3 in a fresh directory. Look for CH2_CTRL at 0x60. Changing ENABLE_ECC independently selects a different CAL_SCALE declaration. Compare the effective field metadata as well as the register count.

Use the [checkout setup](index.md) to inspect [examples/10_cameoreg_v2_showcase.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/10_cameoreg_v2_showcase.rfg).

```powershell
dotnet $cli inspect examples/10_cameoreg_v2_showcase.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/v2_telemetry_hub/config/v2_telemetry_hub.regmap.json) for `v2_telemetry_hub` has schema hash `0x0781348B`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `ARM_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `MASTER_CTRL` | `0x6402` | tmr | bytestrobe |
| `0x8` | `CAL_SCALE` | `0x10000` | secdedhsiao | bytestrobe |
| `0x40` | `CH0_CTRL` | `0xA00` | none | bytestrobe |
| `0x44` | `CH0_DATA` | `0x0` | none | bytestrobe |
| `0x50` | `CH1_CTRL` | `0xA00` | none | bytestrobe |
| `0x54` | `CH1_DATA` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0x781348B` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `MASTER_CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x0` |
| `MASTER_CTRL.SAFE_MODE` | 1…1 | `0x2` | rw | `0x1` |
| `MASTER_CTRL.RATE_HZ` | 15…8 | `0xFF00` | rw | `0x64` |
| `CAL_SCALE.COEFF` | 31…0 | `0xFFFFFFFF` | rw | `0x10000` |
| `CH0_CTRL.STATE` | 1…0 | `0x3` | rw | `0x0` |
| `CH0_CTRL.GAIN` | 15…8 | `0xFF00` | rw | `0xA` |
| `CH0_DATA.SAMPLE` | 31…0 | `0xFFFFFFFF` | ro | `0x0` |
| `CH1_CTRL.STATE` | 1…0 | `0x3` | rw | `0x0` |
| `CH1_CTRL.GAIN` | 15…8 | `0xFF00` | rw | `0xA` |
| `CH1_DATA.SAMPLE` | 31…0 | `0xFFFFFFFF` | ro | `0x0` |

## Related reading

- [Imports and reusable groups](groups.md)
- [Reviewing an ABI change](diff.md)
