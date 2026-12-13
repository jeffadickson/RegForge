# 06 · Separating two watchdog timeouts

[Manual](index.md) · Worked designs

WDT_LOCK and WDT_PRESCALE_LOCK use different timing conventions. At 50 MHz, 24 cycles occupy 480 ns and 40 cycles occupy 800 ns. The second declaration expresses durations in milliseconds and seconds.

## Trace the design

Exercise the short sequence with a simulated bus master. Insert an idle interval well beyond the sequence window and confirm that a protected write fails. Repeat with the normal sequence and check that only one protected write succeeds. Budget bridge delays separately.

Use the [checkout setup](index.md) to inspect [examples/06_watchdog_seq_lock.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/06_watchdog_seq_lock.rfg).

```powershell
dotnet $cli inspect examples/06_watchdog_seq_lock.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/watchdog_ctrl/config/watchdog_ctrl.regmap.json) for `watchdog_ctrl` has schema hash `0x8C864F37`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `WDT_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `WDT_PRESCALE_LOCK` | `0x0` | none | bytestrobe |
| `0x10` | `WDT_CTRL` | `0xB` | tmr | bytestrobe |
| `0x14` | `WDT_KICK` | `0x0` | none | bytestrobe |
| `0x18` | `WDT_PERIOD` | `0x2FAF080` | secdedhsiao | bytestrobe |
| `0x1C` | `WDT_STATUS` | `0x4` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0x8C864F37` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `WDT_CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x1` |
| `WDT_CTRL.RESET_EN` | 1…1 | `0x2` | rw | `0x1` |
| `WDT_CTRL.WINDOW_EN` | 2…2 | `0x4` | rw | `0x0` |
| `WDT_CTRL.FREEZE_DIS` | 3…3 | `0x8` | rw | `0x1` |
| `WDT_KICK.KICK` | 0…0 | `0x1` | w1p | `0x0` |
| `WDT_PERIOD.TICKS` | 31…0 | `0xFFFFFFFF` | rw | `0x2FAF080` |
| `WDT_STATUS.WARN_IRQ` | 0…0 | `0x1` | w1c | `0x0` |
| `WDT_STATUS.RESET_FLAG` | 1…1 | `0x2` | w1c | `0x0` |
| `WDT_STATUS.ACTIVE` | 2…2 | `0x4` | ro | `0x1` |

## Related reading

- [Timing a protected write](locks.md)
- [Reviewing an ABI change](diff.md)
