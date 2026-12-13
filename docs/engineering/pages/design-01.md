# 01 · Telemetry across clock domains

[Manual](index.md) · Worked designs

Start at ADC_CTRL and ADC_SAMPLE_CNT. The control word crosses coherently, while a sampled count may skip intermediate observations. A single synchronizer strategy would conflate these two interfaces.

## Trace the design

Read the four channel thresholds in order. Their offsets advance by four bytes from 0x40 to 0x4C. Next inspect RF_PKT_HDR and RF_PKT_DATA. They stage one message, and RF_PKT_COMMIT marks its transfer boundary. Hold the receiver busy in simulation and check that the pending message remains stable.

Use the [checkout setup](index.md) to inspect [examples/01_spacecraft_telemetry.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg).

```powershell
dotnet $cli inspect examples/01_spacecraft_telemetry.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json) for `spacecraft_ctrl` has schema hash `0xA8F048DA`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `FLIGHT_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `BOOT_CFG_LOCK` | `0x1` | none | bytestrobe |
| `0x10` | `FLIGHT_CTRL` | `0x8000` | tmr | bytestrobe |
| `0x14` | `NAV_GAIN` | `0x10000` | secdedhsiao | bytestrobe |
| `0x18` | `ATTITUDE_REF` | `0x40000000` | secdedhsiao | bytestrobe |
| `0x1C` | `SENSOR_CFG` | `0x50064` | parityeven | bytestrobe |
| `0x20` | `PYRO_ARM` | `0x0` | shadow | bytestrobe |
| `0x24` | `GPIO_ATOMIC` | `0x530` | none | upperhalf |
| `0x30` | `ADC_CTRL` | `0x2F0` | none | bytestrobe |
| `0x34` | `ADC_SAMPLE_CNT` | `0x0` | none | bytestrobe |
| `0x38` | `RF_TRIGGER` | `0x0` | none | bytestrobe |
| `0x3C` | `IRQ_STATUS` | `0x0` | none | bytestrobe |
| `0x40` | `CH_0_THRESHOLD` | `0xFE000100` | none | bytestrobe |
| `0x44` | `CH_1_THRESHOLD` | `0xFE000100` | none | bytestrobe |
| `0x48` | `CH_2_THRESHOLD` | `0xFE000100` | none | bytestrobe |
| `0x4C` | `CH_3_THRESHOLD` | `0xFE000100` | none | bytestrobe |
| `0x50` | `TELEM_FIFO` | `0x0` | none | bytestrobe |
| `0x54` | `RF_CMD_MBOX` | `0x0` | none | bytestrobe |
| `0x60` | `RF_PKT_HDR` | `0x0` | none | bytestrobe |
| `0x64` | `RF_PKT_DATA` | `0x0` | none | bytestrobe |
| `0x68` | `RF_PKT_COMMIT` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0xA8F048DA` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `FLIGHT_CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x0` |
| `FLIGHT_CTRL.MODE` | 3…1 | `0xE` | rw | `0x0` |
| `FLIGHT_CTRL.WDT_KICK` | 4…4 | `0x10` | w1p | `0x0` |
| `FLIGHT_CTRL.SAFE_REQ` | 5…5 | `0x20` | w1s | `0x0` |
| `FLIGHT_CTRL.PWM_LIM` | 15…8 | `0xFF00` | rw | `0x80` |
| `NAV_GAIN.KP` | 31…0 | `0xFFFFFFFF` | rw | `0x10000` |
| `ATTITUDE_REF.Q0` | 31…0 | `0xFFFFFFFF` | rw | `0x40000000` |
| `SENSOR_CFG.SAMPLE_DIV` | 15…0 | `0xFFFF` | rw | `0x64` |
| `SENSOR_CFG.FILTER_EN` | 16…16 | `0x10000` | rw | `0x1` |
| `SENSOR_CFG.GAIN_SEL` | 19…17 | `0xE0000` | rw | `0x2` |
| `PYRO_ARM.ARM_CODE` | 15…0 | `0xFFFF` | rw | `0x0` |
| `PYRO_ARM.ARM_EN` | 16…16 | `0x10000` | rw | `0x0` |
| `GPIO_ATOMIC.HEATERS` | 3…0 | `0xF` | rw | `0x0` |
| `GPIO_ATOMIC.PWR_RAILS` | 7…4 | `0xF0` | rw | `0x3` |
| `GPIO_ATOMIC.LEDS` | 11…8 | `0xF00` | rw | `0x5` |
| `ADC_CTRL.START` | 0…0 | `0x1` | rw | `0x0` |
| `ADC_CTRL.CH_MASK` | 7…4 | `0xF0` | rw | `0xF` |
| `ADC_CTRL.AVG_LOG2` | 11…8 | `0xF00` | rw | `0x2` |
| `ADC_SAMPLE_CNT.COUNT` | 15…0 | `0xFFFF` | ro | `0x0` |
| `RF_TRIGGER.TX_START` | 0…0 | `0x1` | w1p | `0x0` |
| `RF_TRIGGER.CAL_TRIG` | 1…1 | `0x2` | w1p | `0x0` |
| `IRQ_STATUS.ADC_DONE` | 0…0 | `0x1` | w1c | `0x0` |
| `IRQ_STATUS.RF_LOCKED` | 1…1 | `0x2` | w1c | `0x0` |
| `IRQ_STATUS.WDT_EXPIRE` | 2…2 | `0x4` | w1c | `0x0` |
| `IRQ_STATUS.OVER_TEMP` | 3…3 | `0x8` | w1c | `0x0` |
| `CH_0_THRESHOLD.LOW_LIM` | 15…0 | `0xFFFF` | rw | `0x100` |
| `CH_0_THRESHOLD.HIGH_LIM` | 31…16 | `0xFFFF0000` | rw | `0xFE00` |
| `CH_1_THRESHOLD.LOW_LIM` | 15…0 | `0xFFFF` | rw | `0x100` |
| `CH_1_THRESHOLD.HIGH_LIM` | 31…16 | `0xFFFF0000` | rw | `0xFE00` |
| `CH_2_THRESHOLD.LOW_LIM` | 15…0 | `0xFFFF` | rw | `0x100` |
| `CH_2_THRESHOLD.HIGH_LIM` | 31…16 | `0xFFFF0000` | rw | `0xFE00` |
| `CH_3_THRESHOLD.LOW_LIM` | 15…0 | `0xFFFF` | rw | `0x100` |
| `CH_3_THRESHOLD.HIGH_LIM` | 31…16 | `0xFFFF0000` | rw | `0xFE00` |
| `TELEM_FIFO.DATA` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `RF_CMD_MBOX.OPCODE` | 7…0 | `0xFF` | rw | `0x0` |
| `RF_CMD_MBOX.ARG` | 23…8 | `0xFFFF00` | rw | `0x0` |
| `RF_PKT_HDR.DST_ID` | 7…0 | `0xFF` | rw | `0x0` |
| `RF_PKT_HDR.LEN` | 15…8 | `0xFF00` | rw | `0x0` |
| `RF_PKT_DATA.WORD` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `RF_PKT_COMMIT.LAUNCH_TAG` | 15…0 | `0xFFFF` | rw | `0x0` |

## Related reading

- [Committing an atomic message](mailboxes.md)
- [Reviewing an ABI change](diff.md)
