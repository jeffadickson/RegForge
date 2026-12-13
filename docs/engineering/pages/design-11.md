# 11 · From a Cameo loop to a register map

[Manual](index.md) · Worked designs

Start with the NUM_CHANNELS default of four. Match each CHn_PHASE_GAIN register to its CHn_RSSI companion. Check the generated names against the loop indices before connecting per-channel firmware.

## Trace the design

Generate a two-channel variant separately. Verify that the later channel pairs disappear and compare the remaining addresses. Check the units on DAC_CTRL and TEMP_SNS using the generated conversion tests before integrating a sensor model.

Use the [checkout setup](index.md) to inspect [examples/11_cameo_script_phased_array.cameo](https://github.com/jeffadickson/RegForge/blob/main/examples/11_cameo_script_phased_array.cameo).

```powershell
dotnet $cli inspect examples/11_cameo_script_phased_array.cameo
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/phased_array_dsp/config/phased_array_dsp.regmap.json) for `phased_array_dsp` has schema hash `0xF7498B30`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `RF_TX_LOCK` | `0x0` | none | bytestrobe |
| `0x4` | `ARRAY_CTRL` | `0x0` | tmr | bytestrobe |
| `0x8` | `TR_POWER` | `0xF` | none | upperhalf |
| `0xC` | `DAC_CTRL` | `0x0` | none | bytestrobe |
| `0x10` | `TEMP_SNS` | `0x800` | none | bytestrobe |
| `0x20` | `CH0_PHASE_GAIN` | `0x0` | secdedhsiao | bytestrobe |
| `0x24` | `CH0_RSSI` | `0x0` | none | bytestrobe |
| `0x30` | `CH1_PHASE_GAIN` | `0x0` | secdedhsiao | bytestrobe |
| `0x34` | `CH1_RSSI` | `0x0` | none | bytestrobe |
| `0x40` | `CH2_PHASE_GAIN` | `0x0` | secdedhsiao | bytestrobe |
| `0x44` | `CH2_RSSI` | `0x0` | none | bytestrobe |
| `0x50` | `CH3_PHASE_GAIN` | `0x0` | secdedhsiao | bytestrobe |
| `0x54` | `CH3_RSSI` | `0x0` | none | bytestrobe |
| `0x80` | `BEAM_WEIGHT_LUT` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0xF7498B30` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `ARRAY_CTRL.TX_EN` | 0…0 | `0x1` | rw | `0x0` |
| `ARRAY_CTRL.MODE` | 3…1 | `0xE` | rw | `0x0` |
| `ARRAY_CTRL.SYNC_TRIG` | 4…4 | `0x10` | w1p | `0x0` |
| `TR_POWER.LNA_EN` | 3…0 | `0xF` | rw | `0xF` |
| `TR_POWER.PA_EN` | 7…4 | `0xF0` | rw | `0x0` |
| `DAC_CTRL.VBIAS` | 11…0 | `0xFFF` | rw | `0x0` |
| `DAC_CTRL.VSTEER` | 31…16 | `0xFFFF0000` | rw | `0x0` |
| `TEMP_SNS.PA_TEMP` | 11…0 | `0xFFF` | rw | `0x800` |
| `CH0_PHASE_GAIN.PHASE_DEG` | 11…0 | `0xFFF` | rw | `0x0` |
| `CH0_PHASE_GAIN.ATTEN_DB` | 19…12 | `0xFF000` | rw | `0x0` |
| `CH0_PHASE_GAIN.ACTIVE` | 20…20 | `0x100000` | rw | `0x0` |
| `CH0_RSSI.RSSI_RAW` | 15…0 | `0xFFFF` | ro | `0x0` |
| `CH1_PHASE_GAIN.PHASE_DEG` | 11…0 | `0xFFF` | rw | `0x0` |
| `CH1_PHASE_GAIN.ATTEN_DB` | 19…12 | `0xFF000` | rw | `0x0` |
| `CH1_PHASE_GAIN.ACTIVE` | 20…20 | `0x100000` | rw | `0x0` |
| `CH1_RSSI.RSSI_RAW` | 15…0 | `0xFFFF` | ro | `0x0` |
| `CH2_PHASE_GAIN.PHASE_DEG` | 11…0 | `0xFFF` | rw | `0x0` |
| `CH2_PHASE_GAIN.ATTEN_DB` | 19…12 | `0xFF000` | rw | `0x0` |
| `CH2_PHASE_GAIN.ACTIVE` | 20…20 | `0x100000` | rw | `0x0` |
| `CH2_RSSI.RSSI_RAW` | 15…0 | `0xFFFF` | ro | `0x0` |
| `CH3_PHASE_GAIN.PHASE_DEG` | 11…0 | `0xFFF` | rw | `0x0` |
| `CH3_PHASE_GAIN.ATTEN_DB` | 19…12 | `0xFF000` | rw | `0x0` |
| `CH3_PHASE_GAIN.ACTIVE` | 20…20 | `0x100000` | rw | `0x0` |
| `CH3_RSSI.RSSI_RAW` | 15…0 | `0xFFFF` | ro | `0x0` |
| `BEAM_WEIGHT_LUT.DATA` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |

## Related reading

- [Programmatic Cameo specifications](cameo-input.md)
- [Reviewing an ABI change](diff.md)
