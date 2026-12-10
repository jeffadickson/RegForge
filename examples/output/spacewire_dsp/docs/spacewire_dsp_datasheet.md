# `spacewire_dsp` — Hardware Register Datasheet

Big-Endian + MSB0 Bit-Order SpaceWire / PowerPC DSP Interface Demonstrates independent endianness control: - Logical register endian = big, physical AXI/Direct bus endian = little -> automatic wire byte-lane swapping & WSTRB reversal! - MSB0 bit numbering (bit 0 = MSB, bit 31 = LSB) matching aerospace SpaceWire/MIL-STD ICDs!

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `2.0.0` |
| Schema Hash (CRC-32) | `0x3FD47C99` |
| Address / Data Width | `10`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite` |
| Endianness / Bit Order | Logical `Big`, Bus `Little`, BitOrder `Msb0` |
| Bit Packing / Vendor | `PackedViews` / `Rtg4` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `40,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`LINK_LOCK`](#link_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | SpaceWire Link Control (MSB0: bit 0 is physical bit 31!) |
| `0x4` | [`LINK_CTRL`](#link_ctrl) | `0x400A1234` | ParityOdd | `ByteStrobe` | LINK_LOCK | `bus_clk` |  |
| `0x8` | [`ROUTE_KEY`](#route_key) | `0xABCD0102` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Hsiao SECDED Protected SpaceWire Logical Routing Key |
| `0xC` | [`LINK_STATUS`](#link_status) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Link Status Register |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0x3FD47C99` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `LINK_LOCK` | `0x0` | `Sticky` | `0x53505752` | 0 |

## Register Definitions

### `LINK_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

SpaceWire Link Control (MSB0: bit 0 is physical bit 31!)

![LINK_LOCK Bitfield](svg/link_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (1 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `LINK_CTRL`

- **Offset:** `0x4` | **Reset:** `0x400A1234` | **Hardening:** `ParityOdd` | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `LINK_LOCK`

![LINK_CTRL Bitfield](svg/link_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[0]` | `LINK_START` | `RW` | `READ` | `0x0` | Link start (MSB0 bit 0 -> physical bit 31) |
| `[1]` | `AUTO_START` | `RW` | `READ` | `0x1` | Autostart enable (MSB0 bit 1 -> physical bit 30) |
| `[2]` | `LINK_DIS` | `RW` | `READ` | `0x0` | Link disable (MSB0 bit 2 -> physical bit 29) |
| `[8:15]` | `TX_DIV` | `RW` | `READ` | `0xA` | TX clock divisor (MSB0 bits 8..15 -> physical bits 23..16) |
| `[16:31]` | `PKT_TAG` | `RW` | `READ` | `0x1234` | Packet sequence tag (MSB0 bits 16..31 -> physical bits 15..0) |

### `ROUTE_KEY`

- **Offset:** `0x8` | **Reset:** `0xABCD0102` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Hsiao SECDED Protected SpaceWire Logical Routing Key

![ROUTE_KEY Bitfield](svg/route_key.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[0:31]` | `KEY_WORD` | `RW` | `READ` | `0xABCD0102` |  |

### `LINK_STATUS`

- **Offset:** `0xC` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Link Status Register

![LINK_STATUS Bitfield](svg/link_status.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[0:3]` | `STATE` | `RO` | `WRITE` | `0x0` |  |
| `[4]` | `RX_ERR` | `W1C` | `SET` | `0x0` |  |
| `[24:31]` | `TX_CRED` | `RO` | `WRITE` | `0x0` |  |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0x3FD47C99` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0x3FD47C99` | Compile-time register map fingerprint. |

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

