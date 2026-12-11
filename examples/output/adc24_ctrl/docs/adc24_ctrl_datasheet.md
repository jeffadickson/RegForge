<!--
  UNCLASSIFIED // FLIGHT INSTRUMENTATION
  Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
  SPDX-License-Identifier: MIT
  Author: Avionics FPGA & Embedded Team
  24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
  Controlled Interface Control Document (ICD) — Verify Schema Hash
  File: docs/adc24_ctrl_datasheet.md | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
-->
# `adc24_ctrl` — Hardware Register Datasheet

24-Bit Precision Sigma-Delta ADC Controller Demonstrates: - Arbitrary non-power-of-two register width (data_width = 24, byte_width = 3, addr_stride = 4) - Hsiao (30, 24) SECDED + Auto-Scrub (6 check bits mathematically computed for 24-bit words!) - Register number addressing (reg_num = 0, 1, 2) AND automatic sequential offset allocation - Auto-bit-packing syntax: field ENABLE : rw = 1 (1-bit) and field OSR (4) : rw = 4 (4-bit) - Full per-file-type @banner(...) headers & footers stamped across RTL, C++, C99, Python, C#, Formal & Docs!

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0x905DE9C1` |
| Address / Data Width | `10`-bit / `24`-bit |
| Bus Interfaces | `Direct, Axi4Lite` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Rtg4` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `50,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`CAL_LOCK`](#cal_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 3-Byte Lock Register placed by Register Number (#0 -> 0x00) |
| `0x4` | [`ADC_CTRL`](#adc_ctrl) | `0x91` | Tmr+Scrub | `ByteStrobe` | CAL_LOCK | `bus_clk` | Control Register placed by Register Number (#1 -> 0x04) with Auto-Bit-Packing! |
| `0x8` | [`CAL_OFFSET_24`](#cal_offset_24) | `0x123456` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | 24-Bit Hsiao (30,24) SECDED Protected Calibration Offset (Auto-assigned to Reg #2 -> 0x08!) |
| `0xC` | [`CAL_SCALE_24`](#cal_scale_24) | `0x800000` | ParityEven | `ByteStrobe` | — | `bus_clk` | 24-Bit Even-Parity Protected Gain Scale (Auto-assigned to Reg #3 -> 0x0C!) |
| `0x10` | [`SAMPLE_DATA`](#sample_data) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 24-Bit Live ADC Sample Readback (Auto-assigned to Reg #4 -> 0x10!) |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0x5DE9C1` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `CAL_LOCK` | `0x0` | `AutoRelockAfterWrite` | `0xAD` → `0xC2` → `0x40` | 60 |

## Register Definitions

### `CAL_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

3-Byte Lock Register placed by Register Number (#0 -> 0x00)

![CAL_LOCK Bitfield](svg/cal_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `ADC_CTRL`

- **Offset:** `0x4` | **Reset:** `0x91` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `CAL_LOCK`

Control Register placed by Register Number (#1 -> 0x04) with Auto-Bit-Packing!

![ADC_CTRL Bitfield](svg/adc_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[8:6]` | `GAIN` | `RW` | `READ` | `0x2` | Programmable gain code (auto-placed at bits [8:6]) |
| `[5:2]` | `OSR` | `RW` | `READ` | `0x4` | Oversampling ratio exponent (auto-placed at bits [5:2]) |
| `[1]` | `CONT` | `RW` | `READ` | `0x0` | Continuous conversion mode (auto-placed at bit [1]) |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x1` | Master ADC enable (auto-placed at bit [0]) |

### `CAL_OFFSET_24`

- **Offset:** `0x8` | **Reset:** `0x123456` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

24-Bit Hsiao (30,24) SECDED Protected Calibration Offset (Auto-assigned to Reg #2 -> 0x08!)

![CAL_OFFSET_24 Bitfield](svg/cal_offset_24.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `TRIM` | `RW` | `READ` | `0x123456` | 24-bit signed offset trim word |

### `CAL_SCALE_24`

- **Offset:** `0xC` | **Reset:** `0x800000` | **Hardening:** `ParityEven` | **Write Mask:** `ByteStrobe`

24-Bit Even-Parity Protected Gain Scale (Auto-assigned to Reg #3 -> 0x0C!)

![CAL_SCALE_24 Bitfield](svg/cal_scale_24.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `SCALE` | `RW` | `READ` | `0x800000` | 24-bit gain multiplier |

### `SAMPLE_DATA`

- **Offset:** `0x10` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

24-Bit Live ADC Sample Readback (Auto-assigned to Reg #4 -> 0x10!)

![SAMPLE_DATA Bitfield](svg/sample_data.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `CODE` | `RO` | `WRITE` | `0x0` | Latest 24-bit conversion sample |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0x5DE9C1` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:0]` | `HASH` | `ROCONST` | `NONE` | `0x5DE9C1` | Compile-time register map fingerprint. |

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

### `RF_SCRUB_CTRL`

- **Offset:** `0x110` | **Reset:** `0x1` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.

![RF_SCRUB_CTRL Bitfield](svg/rf_scrub_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `SCRUB_CNT` | `RO` | `WRITE` | `0x0` | Saturating count of SEU upsets healed by hardware ECC/TMR scrubbing. |
| `[2]` | `SCRUB_CNT_CLR` | `W1P` | `NONE` | `0x0` | Write 1 to clear SCRUB_CNT. |
| `[1]` | `SCRUB_FORCE` | `W1P` | `NONE` | `0x0` | Write 1 to trigger an immediate 1-cycle scrub sweep across all SECDED & TMR registers. |
| `[0]` | `SCRUB_EN` | `RW` | `NONE` | `0x1` | Master enable for automatic/periodic ECC & TMR scrubbing. |

<!--
  Controlled ICD Footer — Release v1.0.0
  End of RegForge auto-generated artifact — Do not edit manually.
  UNCLASSIFIED // FLIGHT INSTRUMENTATION
-->
