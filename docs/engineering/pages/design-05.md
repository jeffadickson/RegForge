# 05 · Reviewing a YAML peripheral

[Manual](index.md) · Worked designs

TX_EN and RX_EN both start high. PARITY_MODE occupies bits 3 and 2 and starts at zero. Those fields yield a CTRL reset word of 3. Verify the YAML bit strings against the physical masks below.

## Trace the design

Compare the protection of CTRL and BAUD_DIV. Distinguish the user UART control registers here from the optional RFGP debug transport used in other examples. The presence of a baud divider alone does not instantiate a debug bridge.

Use the [checkout setup](index.md) to inspect [examples/05_uart_peripheral.yaml](https://github.com/jeffadickson/RegForge/blob/main/examples/05_uart_peripheral.yaml).

```powershell
dotnet $cli inspect examples/05_uart_peripheral.yaml
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/uart_periph/config/uart_periph.regmap.json) for `uart_periph` has schema hash `0xACA6297F`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `CTRL` | `0x3` | tmr | bytestrobe |
| `0x4` | `BAUD_DIV` | `0x1B2` | parityeven | bytestrobe |
| `0x8` | `STATUS` | `0x0` | none | bytestrobe |
| `0xC` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x10` | `RF_SCHEMA_HASH` | `0xACA6297F` | none | bytestrobe |
| `0x14` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x18` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x1C` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x20` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x24` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `CTRL.TX_EN` | 0…0 | `0x1` | rw | `0x1` |
| `CTRL.RX_EN` | 1…1 | `0x2` | rw | `0x1` |
| `CTRL.PARITY_MODE` | 3…2 | `0xC` | rw | `0x0` |
| `BAUD_DIV.DIV` | 15…0 | `0xFFFF` | rw | `0x1B2` |
| `STATUS.TX_FULL` | 0…0 | `0x1` | ro | `0x0` |
| `STATUS.RX_VALID` | 1…1 | `0x2` | ro | `0x0` |
| `STATUS.FRAME_ERR` | 2…2 | `0x4` | w1c | `0x0` |

## Related reading

- [Importing YAML](yaml.md)
- [Reviewing an ABI change](diff.md)
