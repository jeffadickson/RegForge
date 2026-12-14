# `io_hub` — Hardware Register Datasheet

Multi-Bus Adapter, Hardware FIFO & Burst Memory Window Showcase Demonstrates: - AXI4-Lite -> RISC / OBI Native Bus Adapter + RISC Slave + Wishbone B4 Slave - 4-Wire SPI Mode 0 Slave Register Bridge (@spi_slave) - Off-Chip External SPI Master Device Adapter (@ext_chip) - First-class Hardware FIFO registers (fifo_tx, fifo_rx, fifo_bi) with full/empty SLVERR - Contiguous 16-word Burst Memory Window (WAVE_RAM @ 0x040..0x07C) - CMSIS-SVD, UVM RAL, and Rust #![no_std] ecosystem exports!

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0x2078FE33` |
| Address / Data Width | `10`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite, Axi4Full, Apb4, Risc, Wishbone, TileLinkUl` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Xilinx` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `50,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`HUB_CTRL`](#hub_ctrl) | `0x1` | Tmr+Scrub | `ByteStrobe` | — | `bus_clk` | Control Register (Reg #0 -> 0x00) |
| `0x4` | [`CMD_FIFO`](#cmd_fifo) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | TX-Only Hardware FIFO Register (SW writes push; full returns bus SLVERR!) |
| `0x8` | [`RESP_FIFO`](#resp_fifo) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | RX-Only Hardware FIFO Register (SW reads pop; empty returns bus SLVERR!) |
| `0xC` | [`STREAM_FIFO`](#stream_fifo) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Bidirectional Hardware FIFO Data Port (writes push TX FIFO, reads pop RX FIFO) |
| `0x40` | [`WAVE_RAM`](#wave_ram) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 16-Word (64-Byte) Contiguous Burst Memory Window at 0x040..0x07C |
| `0x80` | [`PKT_COUNTER`](#pkt_counter) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Hardware Event Counter (saturating; increments via cnt_pkt_counter_incr_i) |
| `0x84` | [`HUB_CTRL_ALIAS`](#hub_ctrl_alias) | `0x1` | Tmr+Scrub | `ByteStrobe` | — | `bus_clk` | Zero-Flop Register Alias sharing HUB_CTRL storage at offset 0x084 |
| `0x90` | [`AES_KEY_128_W0`](#aes_key_128_w0) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 0: bits [31:0]) |
| `0x94` | [`AES_KEY_128_W1`](#aes_key_128_w1) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 1: bits [63:32]) |
| `0x98` | [`AES_KEY_128_W2`](#aes_key_128_w2) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 2: bits [95:64]) |
| `0x9C` | [`AES_KEY_128_W3`](#aes_key_128_w3) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 3: bits [127:96]) |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0x2078FE33` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Register Definitions

### `HUB_CTRL`

- **Offset:** `0x0` | **Reset:** `0x1` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Control Register (Reg #0 -> 0x00)

![HUB_CTRL Bitfield](svg/hub_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[2]` | `GO` | `W1P` | `READ` | `0x0` | Trigger waveform DMA burst |
| `[1]` | `LOOPBACK` | `RW` | `READ` | `0x0` | Loopback diagnostic mode |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x1` | Master enable |

### `CMD_FIFO`

- **Offset:** `0x4` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

TX-Only Hardware FIFO Register (SW writes push; full returns bus SLVERR!)

![CMD_FIFO Bitfield](svg/cmd_fifo.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `WO` | `READ` | `0x0` | 32-bit command word pushed into TX FIFO |

### `RESP_FIFO`

- **Offset:** `0x8` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RX-Only Hardware FIFO Register (SW reads pop; empty returns bus SLVERR!)

![RESP_FIFO Bitfield](svg/resp_fifo.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `RO` | `WRITE` | `0x0` | 32-bit response word popped from RX FIFO |

### `STREAM_FIFO`

- **Offset:** `0xC` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Bidirectional Hardware FIFO Data Port (writes push TX FIFO, reads pop RX FIFO)

![STREAM_FIFO Bitfield](svg/stream_fifo.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `RW` | `READ` | `0x0` | Bidirectional FIFO data word |

### `WAVE_RAM`

- **Offset:** `0x40` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

16-Word (64-Byte) Contiguous Burst Memory Window at 0x040..0x07C

![WAVE_RAM Bitfield](svg/wave_ram.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `RW` | `READWRITE` | `0x0` | Word element [0..15] inside WAVE_RAM burst memory window. |

### `PKT_COUNTER`

- **Offset:** `0x80` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Hardware Event Counter (saturating; increments via cnt_pkt_counter_incr_i)

![PKT_COUNTER Bitfield](svg/pkt_counter.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `COUNT` | `RW` | `READ` | `0x0` |  |

### `HUB_CTRL_ALIAS`

- **Offset:** `0x84` | **Reset:** `0x1` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Zero-Flop Register Alias sharing HUB_CTRL storage at offset 0x084

![HUB_CTRL_ALIAS Bitfield](svg/hub_ctrl_alias.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[2]` | `GO` | `W1P` | `READ` | `0x0` | Trigger waveform DMA burst |
| `[1]` | `LOOPBACK` | `RW` | `READ` | `0x0` | Loopback diagnostic mode |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x1` | Master enable |

### `AES_KEY_128_W0`

- **Offset:** `0x90` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 0: bits [31:0])

![AES_KEY_128_W0 Bitfield](svg/aes_key_128_w0.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `WORD0` | `RW` | `READ` | `0x0` | Bits [31:0] of 128-bit register AES_KEY_128. |

### `AES_KEY_128_W1`

- **Offset:** `0x94` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 1: bits [63:32])

![AES_KEY_128_W1 Bitfield](svg/aes_key_128_w1.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `WORD1` | `RW` | `READ` | `0x0` | Bits [63:32] of 128-bit register AES_KEY_128. |

### `AES_KEY_128_W2`

- **Offset:** `0x98` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 2: bits [95:64])

![AES_KEY_128_W2 Bitfield](svg/aes_key_128_w2.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `WORD2` | `RW` | `READ` | `0x0` | Bits [95:64] of 128-bit register AES_KEY_128. |

### `AES_KEY_128_W3`

- **Offset:** `0x9C` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 3: bits [127:96])

![AES_KEY_128_W3 Bitfield](svg/aes_key_128_w3.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `WORD3` | `RW` | `READ` | `0x0` | Bits [127:96] of 128-bit register AES_KEY_128. |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0x2078FE33` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0x2078FE33` | Compile-time register map fingerprint. |

### `RF_HEALTH_FLAGS`

- **Offset:** `0x108` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Sticky hardware safety & security fault flags (write 1 to clear).

![RF_HEALTH_FLAGS Bitfield](svg/rf_health_flags.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[7]` | `BUS_DECODE_ERR` | `W1C` | `SET` | `0x0` | Sticky bus unmapped-address decode error. |
| `[6]` | `SHADOW_STG_ERR` | `W1C` | `SET` | `0x0` | Sticky shadowed register storage replica mismatch error. |
| `[5]` | `SHADOW_UPD_ERR` | `W1C` | `SET` | `0x0` | Sticky shadowed register dual-write mismatch error. |
| `[4]` | `LOCK_VIOLATION` | `W1C` | `SET` | `0x0` | Sticky lock sequence wrong-key or write-while-locked violation. |
| `[3]` | `TMR_MISMATCH` | `W1C` | `SET` | `0x0` | Sticky TMR replica voter disagreement detected. |
| `[2]` | `SECDED_DBE` | `W1C` | `SET` | `0x0` | Sticky SECDED uncorrectable double-bit error detected. |
| `[1]` | `SECDED_SBE` | `W1C` | `SET` | `0x0` | Sticky SECDED single-bit error corrected (and scrubbed if enabled). |
| `[0]` | `PARITY_ERR` | `W1C` | `SET` | `0x0` | Sticky parity check mismatch detected on a protected register. |

### `RF_FAULT_ADDR`

- **Offset:** `0x10C` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Address offset of the most recent detected hardening, lock, or decode fault.

![RF_FAULT_ADDR Bitfield](svg/rf_fault_addr.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[9:0]` | `ADDR` | `RO` | `WRITE` | `0x0` | Latched fault register byte offset. |

### `RF_ERR_COUNTERS`

- **Offset:** `0x110` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Saturating 8-bit SEU & hardening event counters (write any value to clear).

![RF_ERR_COUNTERS Bitfield](svg/rf_err_counters.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:24]` | `TMR_CNT` | `RO` | `WRITE` | `0x0` | TMR voter disagreement count. |
| `[23:16]` | `SECDED_DBE_CNT` | `RO` | `WRITE` | `0x0` | SECDED double-bit error detection count. |
| `[15:8]` | `SECDED_SBE_CNT` | `RO` | `WRITE` | `0x0` | SECDED single-bit error correction count. |
| `[7:0]` | `PARITY_CNT` | `RO` | `WRITE` | `0x0` | Parity error count (saturates at 255). |

### `RF_SEC_COUNTERS`

- **Offset:** `0x114` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Saturating 8-bit security & bus integrity counters.

![RF_SEC_COUNTERS Bitfield](svg/rf_sec_counters.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:16]` | `BUS_ERR_CNT` | `RO` | `WRITE` | `0x0` | Unmapped bus address error count. |
| `[15:8]` | `SHADOW_ERR_CNT` | `RO` | `WRITE` | `0x0` | Shadow register update/storage error count. |
| `[7:0]` | `LOCK_ERR_CNT` | `RO` | `WRITE` | `0x0` | Lock sequence & write-while-locked violation count. |

### `RF_SCRUB_CTRL`

- **Offset:** `0x118` | **Reset:** `0x1` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.

![RF_SCRUB_CTRL Bitfield](svg/rf_scrub_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `SCRUB_CNT` | `RO` | `WRITE` | `0x0` | Saturating count of SEU upsets healed by hardware ECC/TMR scrubbing. |
| `[2]` | `SCRUB_CNT_CLR` | `W1P` | `NONE` | `0x0` | Write 1 to clear SCRUB_CNT. |
| `[1]` | `SCRUB_FORCE` | `W1P` | `NONE` | `0x0` | Write 1 to trigger an immediate 1-cycle scrub sweep across all SECDED & TMR registers. |
| `[0]` | `SCRUB_EN` | `RW` | `NONE` | `0x1` | Master enable for automatic/periodic ECC & TMR scrubbing. |

