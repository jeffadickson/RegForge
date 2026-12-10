# RFGP v1 — RegForge Checked Debug UART Packet Protocol

The **RegForge Ground-Support Protocol (RFGP v1)** is a lightweight, binary, CRC-16-checked framing protocol implemented identically in:
1. Synthesizable Verilog (`{name}_uart_bridge.sv`)
2. C# HSE Library (`RegForge.Hse/RfgpProtocol.cs`) + C# WinForms GUI (`samples/RegForge.GuiDemo`)
3. Python HSE Library (`runtime/python/regforge_hse/protocol.py`)

## Frame Layout (8N1 UART)

| Byte(s) | Field | Encoding | Description |
| :--- | :--- | :--- | :--- |
| `0` | `SOF0` | `0xA5` | Start-of-frame sync byte 0 |
| `1` | `SOF1` | `0x5A` | Start-of-frame sync byte 1 |
| `2` | `VER_FLAGS` | `0x01` (req) / `0x81` (resp) | Protocol version (`[6:0]`) + direction bit (`[7] = 1` for FPGA response) |
| `3` | `SEQ` | `0..255` | Sequence number echoed verbatim in response |
| `4` | `CMD` | `0x01..0x07` | Command opcode |
| `5..6` | `LEN` | `uint16 LE` | Payload byte length (`0..72`) |
| `7..7+LEN-1` | `PAYLOAD` | bytes | Command request or response payload |
| `7+LEN..8+LEN` | `CRC16` | `uint16 BE` | **CRC-16/CCITT-FALSE** (`poly = 0x1021`, `init = 0xFFFF`) over bytes `[2 .. 7+LEN-1]` |

## Commands

| Opcode | Name | Request Payload | Response Payload |
| :--- | :--- | :--- | :--- |
| `0x01` | `PING` | *(empty)* | `[STATUS(1), VER(1), DATA_BYTES(1), FLAGS(1), SCHEMA_HASH(4 LE)]` |
| `0x02` | `READ_REG` | `[ADDR(4 LE)]` | `[STATUS(1), DATA(DATA_BYTES)]` |
| `0x03` | `WRITE_REG` | `[ADDR(4 LE), WSTRB(1), DATA(DATA_BYTES)]` | `[STATUS(1)]` |
| `0x04` | `BURST_READ` | `[ADDR(4 LE), COUNT(1), FLAGS(1: bit0=incr)]` | `[STATUS(1), DATA(COUNT * DATA_BYTES)]` |
| `0x05` | `BURST_WRITE` | `[ADDR(4 LE), COUNT(1), FLAGS(1: bit0=incr), DATA(COUNT * DATA_BYTES)]` | `[STATUS(1)]` |
| `0x06` | `RMW_REG` | `[ADDR(4 LE), MASK(DATA_BYTES), VALUE(DATA_BYTES)]` | `[STATUS(1), NEW_DATA(DATA_BYTES)]` |
| `0x07` | `HEALTH` | *(empty)* | `[STATUS(1), FLAGS(1), PARITY(1), SBE(1), DBE(1), TMR(1), LOCK(1), SHADOW(1), BUS(1)]` |

## Status Codes

| Code | Name | Meaning |
| :--- | :--- | :--- |
| `0x00` | `ST_OK` | Command succeeded |
| `0x01` | `ST_ERR_CRC` | Request CRC-16 failed verification (command NOT executed) |
| `0x02` | `ST_ERR_CMD` | Unknown command opcode |
| `0x03` | `ST_ERR_LEN` | Invalid or oversized payload length |
| `0x04` | `ST_ERR_BUS` | Register bus error (unmapped address, RO write, lock violation, parity/DBE fault, shadow mismatch) |

## Endianness & Safety Notes

- Multi-byte `DATA` / `MASK` / `VALUE` words inside RFGP payloads are encoded in the register block's logical `endian` (`little` or `big`), matching `.regmap.json`.
- `ADDR` and `SCHEMA_HASH` are always 32-bit little-endian.
- An internal hardware **RX watchdog timer** (`TIMEOUT_CYCLES`) automatically resets the parser back to `P_SOF0` if a noisy serial link drops bytes mid-packet, ensuring the Debug UART can never deadlock.
- On connect, GSE/HSE sends `PING` and compares the FPGA's hardware `SCHEMA_HASH` against the loaded `.regmap.json` to prevent bitstream/config drift!
