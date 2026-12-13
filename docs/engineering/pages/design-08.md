# 08 · Bus adapters and a memory window

[Manual](index.md) · Worked designs

Trace a command through CMD_FIFO and a response through RESP_FIFO. These ports consume transactions. Use WAVE_RAM instead when testing repeated reads of stable data in the memory model.

## Trace the design

Index 15 in the memory window lands at 0x40 + 15 × 4 = 0x7C. The next slot at 0x80 belongs to PKT_COUNTER. End a burst before that boundary and check the counter independently. A window appears once in the register inventory.

Use the [checkout setup](index.md) to inspect [examples/08_bus_adapters_fifo_mem.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg).

```powershell
dotnet $cli inspect examples/08_bus_adapters_fifo_mem.rfg
```

## Address map

The [default manifest](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/config/io_hub.regmap.json) for `io_hub` has schema hash `0x63F717C3`. Each 32-bit word carries 4 bytes. The address stride is 4 bytes. Logical order is little, bus order is little and declared numbering is lsb0.

| Byte offset | Register | Reset | Hardening | Write mask |
| --- | --- | --- | --- | --- |
| `0x0` | `HUB_CTRL` | `0x1` | tmr | bytestrobe |
| `0x4` | `CMD_FIFO` | `0x0` | none | bytestrobe |
| `0x8` | `RESP_FIFO` | `0x0` | none | bytestrobe |
| `0xC` | `STREAM_FIFO` | `0x0` | none | bytestrobe |
| `0x40` | `WAVE_RAM` | `0x0` | none | bytestrobe |
| `0x80` | `PKT_COUNTER` | `0x0` | none | bytestrobe |
| `0x84` | `HUB_CTRL_ALIAS` | `0x1` | none | bytestrobe |
| `0x90` | `AES_KEY_128_W0` | `0x0` | none | bytestrobe |
| `0x94` | `AES_KEY_128_W1` | `0x0` | none | bytestrobe |
| `0x98` | `AES_KEY_128_W2` | `0x0` | none | bytestrobe |
| `0x9C` | `AES_KEY_128_W3` | `0x0` | none | bytestrobe |
| `0x100` | `RF_MAGIC_ID` | `0x52464731` | none | bytestrobe |
| `0x104` | `RF_SCHEMA_HASH` | `0x63F717C3` | none | bytestrobe |
| `0x108` | `RF_HEALTH_FLAGS` | `0x0` | none | bytestrobe |
| `0x10C` | `RF_FAULT_ADDR` | `0x0` | none | bytestrobe |
| `0x110` | `RF_ERR_COUNTERS` | `0x0` | none | bytestrobe |
| `0x114` | `RF_SEC_COUNTERS` | `0x0` | none | bytestrobe |
| `0x118` | `RF_SCRUB_CTRL` | `0x1` | none | bytestrobe |

## User fields

Bits are physical positions from high to low. Reset codes here are unshifted. The address map above also includes any automatically added registers.

| Field | Bits | Mask | Software | Reset |
| --- | --- | --- | --- | --- |
| `HUB_CTRL.ENABLE` | 0…0 | `0x1` | rw | `0x1` |
| `HUB_CTRL.LOOPBACK` | 1…1 | `0x2` | rw | `0x0` |
| `HUB_CTRL.GO` | 2…2 | `0x4` | w1p | `0x0` |
| `CMD_FIFO.DATA` | 31…0 | `0xFFFFFFFF` | wo | `0x0` |
| `RESP_FIFO.DATA` | 31…0 | `0xFFFFFFFF` | ro | `0x0` |
| `STREAM_FIFO.DATA` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `WAVE_RAM.DATA` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `PKT_COUNTER.COUNT` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `HUB_CTRL_ALIAS.ENABLE` | 0…0 | `0x1` | rw | `0x1` |
| `HUB_CTRL_ALIAS.LOOPBACK` | 1…1 | `0x2` | rw | `0x0` |
| `AES_KEY_128_W0.WORD0` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `AES_KEY_128_W1.WORD1` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `AES_KEY_128_W2.WORD2` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |
| `AES_KEY_128_W3.WORD3` | 31…0 | `0xFFFFFFFF` | rw | `0x0` |

## Related reading

- [Memory window boundaries](windows.md)
- [Reviewing an ABI change](diff.md)
