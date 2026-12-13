# 09 · Combining aliases and wide values

[Manual](index.md) · Worked designs

Compare ADCS_MODE_CTRL with MODE_ALIAS. Verify the common fields through both addresses. Then inspect the centroid and telemetry FIFOs, whose reads and writes have application-level effects.

## Trace the design

Stage TARGET_RA and TARGET_DEC before TARGET_COMMIT. Contrast that explicit transfer boundary with a value split across the four MISSION_AUTH_KEY words. Consecutive addresses alone do not make a multiword update atomic.

Use the [checkout setup](index.md) to inspect [examples/09_startracker_flight_computer.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/09_startracker_flight_computer.rfg).

```powershell
dotnet $cli inspect examples/09_startracker_flight_computer.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/startracker_g4/config/startracker_g4.regmap.json) for `startracker_g4` has schema hash `0xF6852A34`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `ADCS_SAFE_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `ADCS_MODE_CTRL` | `0x20` | tmr | bytestrobe |
| `0x8` | `MODE_ALIAS` | `0x0` | none | bytestrobe |
| `0xC` | `POWER_SWITCHES` | `0x22` | none | upperhalf |
| `0x10` | `PID_KP` | `0x28000` | secdedhsiao | bytestrobe |
| `0x14` | `PID_KD` | `0xC000` | secdedhsiao | bytestrobe |
| `0x18` | `THRUSTER_ARM` | `0x0` | shadow | bytestrobe |
| `0x1C` | `STAR_CENTROID_FIFO` | `0x0` | none | bytestrobe |
| `0x20` | `TELEM_DOWNLINK_FIFO` | `0x0` | none | bytestrobe |
| `0x24` | `FRAME_COUNTER` | `0x0` | none | bytestrobe |
| `0x28` | `ADCS_IRQ_STATUS` | `0x0` | none | bytestrobe |
| `0x40` | `TARGET_RA` | `0x0` | none | bytestrobe |
| `0x44` | `TARGET_DEC` | `0x0` | none | bytestrobe |
| `0x48` | `TARGET_COMMIT` | `0x1F4` | none | bytestrobe |
| `0x80` | `STAR_CATALOG_LUT` | `0x0` | none | bytestrobe |
| `0xC0` | `MISSION_AUTH_KEY_W0` | `0x0` | parityeven | bytestrobe |
| `0xC4` | `MISSION_AUTH_KEY_W1` | `0x0` | parityeven | bytestrobe |
| `0xC8` | `MISSION_AUTH_KEY_W2` | `0x0` | parityeven | bytestrobe |
| `0xCC` | `MISSION_AUTH_KEY_W3` | `0x0` | parityeven | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0xF6852A34` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `ADCS_MODE_CTRL.WHEEL_EN` | 0…0 | `0x1` | rw | `0x0` |
| `ADCS_MODE_CTRL.MODE` | 3…1 | `0xE` | rw | `0x0` |
| `ADCS_MODE_CTRL.EXPOSE_TRIG` | 4…4 | `0x10` | w1p | `0x0` |
| `ADCS_MODE_CTRL.KALMAN_EN` | 5…5 | `0x20` | rw | `0x1` |
| `MODE_ALIAS.WHEEL_EN` | 0…0 | `0x1` | rw | `0x0` |
| `MODE_ALIAS.MODE` | 3…1 | `0xE` | rw | `0x0` |
| `POWER_SWITCHES.CAM_PWR` | 0…0 | `0x1` | rw | `0x0` |
| `POWER_SWITCHES.GYRO_PWR` | 1…1 | `0x2` | rw | `0x1` |
| `POWER_SWITCHES.RW_PWR` | 4…2 | `0x1C` | rw | `0x0` |
| `POWER_SWITCHES.HEATER_EN` | 5…5 | `0x20` | rw | `0x1` |
| `PID_KP.KP` | 31…0 | `0xFFFFFFFF` | rw | `0x28000` |
| `PID_KD.KD` | 31…0 | `0xFFFFFFFF` | rw | `0xC000` |
| `THRUSTER_ARM.ARM_SIG` | 15…0 | `0xFFFF` | rw | `0x0` |
| `THRUSTER_ARM.VALVE_EN` | 16…16 | `0x10000` | rw | `0x0` |
| `STAR_CENTROID_FIFO.CENTROID_XY` | 31…0 | `0xFFFFFFFF` | ro | `0x0` |
| `TELEM_DOWNLINK_FIFO.PACKET_WORD` | 31…0 | `0xFFFFFFFF` | wo | `0x0` |
| `FRAME_COUNTER.FRAMES` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `ADCS_IRQ_STATUS.FRAME_READY` | 0…0 | `0x1` | w1c | `0x0` |
| `ADCS_IRQ_STATUS.SLEW_DONE` | 1…1 | `0x2` | w1c | `0x0` |
| `ADCS_IRQ_STATUS.STAR_LOST` | 2…2 | `0x4` | w1c | `0x0` |
| `ADCS_IRQ_STATUS.WHEEL_SAT` | 3…3 | `0x8` | w1c | `0x0` |
| `TARGET_RA.MICRODEG` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `TARGET_DEC.MICRODEG` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `TARGET_COMMIT.MAX_RATE_MDPS` | 15…0 | `0xFFFF` | rw | `0x1F4` |
| `TARGET_COMMIT.MANEUVER_ID` | 23…16 | `0xFF0000` | rw | `0x0` |
| `STAR_CATALOG_LUT.DATA` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `MISSION_AUTH_KEY_W0.WORD0` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `MISSION_AUTH_KEY_W1.WORD1` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `MISSION_AUTH_KEY_W2.WORD2` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `MISSION_AUTH_KEY_W3.WORD3` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |

## Related reading

- [Splitting a wide declaration](wide.md)
- [Reviewing an ABI change](diff.md)
