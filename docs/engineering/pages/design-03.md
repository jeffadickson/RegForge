# 03 · First GPIO transaction

[Manual](index.md) · Worked designs

Start at GPIO_DIR. Its reset enables outputs 0 through 7. GPIO_OUT uses the same upper-half convention. Set pin 2 using 0x00040004, then clear it with 0x00040000. Use all byte lanes for this experiment.

## Trace the design

Confirm that GPIO_DIR remains 0x00FF. Next read PWM_CFG. Its period and duty occupy different slices and its reset image is 0x03FF8000. A read of GPIO_IN samples external pins, so loopback requires a connection in the test fixture.

Use the [checkout setup](index.md) to inspect [examples/03_minimal_direct.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/03_minimal_direct.rfg).

```powershell
dotnet $cli inspect examples/03_minimal_direct.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/minimal_gpio/config/minimal_gpio.regmap.json) for `minimal_gpio` has schema hash `0xC2D95A5F`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `GPIO_OUT` | `0x0` | none | upperhalf |
| `0x4` | `GPIO_DIR` | `0xFF` | none | upperhalf |
| `0x8` | `GPIO_IN` | `0x0` | none | bytestrobe |
| `0xC` | `PWM_CFG` | `0x3FF8000` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `GPIO_OUT.PINS` | 15…0 | `0xFFFF` | rw | `0x0` |
| `GPIO_DIR.DIR` | 15…0 | `0xFFFF` | rw | `0xFF` |
| `GPIO_IN.PINS` | 15…0 | `0xFFFF` | ro | `0x0` |
| `PWM_CFG.ENABLE` | 0…0 | `0x1` | rw | `0x0` |
| `PWM_CFG.DUTY` | 15…8 | `0xFF00` | rw | `0x80` |
| `PWM_CFG.PERIOD` | 31…16 | `0xFFFF0000` | rw | `0x3FF` |

## Related reading

- [Atomic lower-half writes](masks.md)
- [Reviewing an ABI change](diff.md)
