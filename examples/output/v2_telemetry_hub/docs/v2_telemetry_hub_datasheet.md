<!--
  DO-254 DAL-B SHARED LIBRARY
  Copyright (c) 2026 RegForge Aerospace Systems
  SPDX-License-Identifier: MIT
  File: docs/v2_telemetry_hub_datasheet.md | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
-->
# `v2_telemetry_hub` — Hardware Register Datasheet

Cameo-Reg v2 Showcase: imports, params, if/else, reusable groups, align/reserve, unit literals (50MHz, 10ms, 60s), key_ascii, typed bus lists, field ranges/scales, and safety invariants!

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `2.0.0` |
| Schema Hash (CRC-32) | `0xF450C57F` |
| Address / Data Width | `10`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite, TileLinkUl` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Xilinx` |
| Debug UART (RFGP v1) | Disabled |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`ARM_LOCK`](#arm_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 3-Byte ASCII Timed Sequence Lock ("ARM" = 0x41 -> 0x52 -> 0x4D) |
| `0x4` | [`MASTER_CTRL`](#master_ctrl) | `0x6402` | Tmr | `ByteStrobe` | ARM_LOCK | `bus_clk` | Master Control Register |
| `0x8` | [`CAL_SCALE`](#cal_scale) | `0x10000` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Conditionally included Hsiao SECDED calibration register (controlled by param ENABLE_ECC) |
| `0x40` | [`CH0_CTRL`](#ch0_ctrl) | `0xA00` | — | `ByteStrobe` | — | `bus_clk` | Channel Control Register (CH[0]) |
| `0x44` | [`CH0_DATA`](#ch0_data) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Channel Sample Data Register (CH[0]) |
| `0x50` | [`CH1_CTRL`](#ch1_ctrl) | `0xA00` | — | `ByteStrobe` | — | `bus_clk` | Channel Control Register (CH[1]) |
| `0x54` | [`CH1_DATA`](#ch1_data) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Channel Sample Data Register (CH[1]) |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0xF450C57F` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `ARM_LOCK` | `0x0` | `AutoRelockAfterWrite` | `0x41` → `0x52` → `0x4D` | 3000000000 |

## Register Definitions

### `ARM_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

3-Byte ASCII Timed Sequence Lock ("ARM" = 0x41 -> 0x52 -> 0x4D)

![ARM_LOCK Bitfield](svg/arm_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `MASTER_CTRL`

- **Offset:** `0x4` | **Reset:** `0x6402` | **Hardening:** `Tmr` | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `ARM_LOCK`

Master Control Register

![MASTER_CTRL Bitfield](svg/master_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `RATE_HZ` | `RW` | `READ` | `0x64` |  |
| `[1]` | `SAFE_MODE` | `RW` | `READ` | `0x1` |  |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x0` |  |

### `CAL_SCALE`

- **Offset:** `0x8` | **Reset:** `0x10000` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Conditionally included Hsiao SECDED calibration register (controlled by param ENABLE_ECC)

![CAL_SCALE Bitfield](svg/cal_scale.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `COEFF` | `RW` | `READ` | `0x10000` |  |

### `CH0_CTRL`

- **Offset:** `0x40` | **Reset:** `0xA00` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Channel Control Register (CH[0])

![CH0_CTRL Bitfield](svg/ch0_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `GAIN` | `RW` | `READ` | `0xA` |  |
| `[1:0]` | `STATE` | `RW` | `READ` | `0x0` |  Values: `0`=DISABLED, `1`=ARMED, `2`=ACTIVE, `3`=FAULT |

### `CH0_DATA`

- **Offset:** `0x44` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Channel Sample Data Register (CH[0])

![CH0_DATA Bitfield](svg/ch0_data.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `SAMPLE` | `RO` | `WRITE` | `0x0` |  |

### `CH1_CTRL`

- **Offset:** `0x50` | **Reset:** `0xA00` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Channel Control Register (CH[1])

![CH1_CTRL Bitfield](svg/ch1_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `GAIN` | `RW` | `READ` | `0xA` |  |
| `[1:0]` | `STATE` | `RW` | `READ` | `0x0` |  Values: `0`=DISABLED, `1`=ARMED, `2`=ACTIVE, `3`=FAULT |

### `CH1_DATA`

- **Offset:** `0x54` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Channel Sample Data Register (CH[1])

![CH1_DATA Bitfield](svg/ch1_data.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `SAMPLE` | `RO` | `WRITE` | `0x0` |  |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0xF450C57F` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0xF450C57F` | Compile-time register map fingerprint. |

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

