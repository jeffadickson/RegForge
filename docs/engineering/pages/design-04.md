# 04 · Checking a SystemRDL import

[Manual](index.md) · Worked designs

Follow CTRL.OSR from the imported range 3 through 1. The reset code is 2, which contributes 4 to the register word. Compare the pulse semantics of TRIG with the persistent ENABLE field.

## Trace the design

Inspect CAL_COEFF for the rf_hardening extension. Compare IRQ_STAT with the RDL onwrite declaration. A tool that recognizes only basic field positions may preserve the address map while losing write-one-to-clear behavior.

Use the [checkout setup](index.md) to inspect [examples/04_sensor_hub.rdl](https://github.com/jeffadickson/RegForge/blob/main/examples/04_sensor_hub.rdl).

```powershell
dotnet $cli inspect examples/04_sensor_hub.rdl
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/sensor_hub/config/sensor_hub.regmap.json) for `sensor_hub` has schema hash `0x3943EEB6`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `CTRL` | `0x4` | parityeven | bytestrobe |
| `0x4` | `CAL_COEFF` | `0x10000` | secdedhsiao | bytestrobe |
| `0x8` | `IRQ_STAT` | `0x0` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x0` |
| `CTRL.OSR` | 3…1 | `0xE` | rw | `0x2` |
| `CTRL.TRIG` | 4…4 | `0x10` | w1p | `0x0` |
| `CAL_COEFF.GAIN` | 31…0 | `0xFFFFFFFF` | rw | `0x10000` |
| `IRQ_STAT.DATA_RDY` | 0…0 | `0x1` | w1c | `0x0` |
| `IRQ_STAT.OVERFLOW` | 1…1 | `0x2` | w1c | `0x0` |

## Related reading

- [Importing SystemRDL](rdl.md)
- [Reviewing an ABI change](diff.md)
