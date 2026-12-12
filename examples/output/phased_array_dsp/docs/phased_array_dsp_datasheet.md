<!--
  CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
  Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
  SPDX-License-Identifier: MIT
  Author: RF FPGA Architecture Team
  Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
  File: docs/phased_array_dsp_datasheet.md | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
-->
# `phased_array_dsp` — Hardware Register Datasheet

Programmatic Cameo 1.0 Phased-Array Radar Beamformer CSR Block

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0xF0BA1CA9` |
| Address / Data Width | `10`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite, TileLinkUl` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Xilinx` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `100,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`RF_TX_LOCK`](#rf_tx_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | RF transmit safety interlock |
| `0x4` | [`ARRAY_CTRL`](#array_ctrl) | `0x0` | Tmr+Scrub | `ByteStrobe` | RF_TX_LOCK | `bus_clk` | Master beamformer mode & TX enable |
| `0x8` | [`TR_POWER`](#tr_power) | `0xF` | — | `UpperHalf` | — | `bus_clk` | Atomic T/R module rail enables |
| `0xC` | [`DAC_CTRL`](#dac_ctrl) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Calibrated Unipolar Bias & Bipolar Steering DACs |
| `0x10` | [`TEMP_SNS`](#temp_sns) | `0x800` | — | `ByteStrobe` | — | `bus_clk` | Non-linear NTC PA Thermistor Calibration Register |
| `0x20` | [`CH0_PHASE_GAIN`](#ch0_phase_gain) | `0x0` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Element phase shifter & attenuator (CH[0]) |
| `0x24` | [`CH0_RSSI`](#ch0_rssi) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Element live RSSI detector (CH[0]) |
| `0x30` | [`CH1_PHASE_GAIN`](#ch1_phase_gain) | `0x0` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Element phase shifter & attenuator (CH[1]) |
| `0x34` | [`CH1_RSSI`](#ch1_rssi) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Element live RSSI detector (CH[1]) |
| `0x40` | [`CH2_PHASE_GAIN`](#ch2_phase_gain) | `0x0` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Element phase shifter & attenuator (CH[2]) |
| `0x44` | [`CH2_RSSI`](#ch2_rssi) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Element live RSSI detector (CH[2]) |
| `0x50` | [`CH3_PHASE_GAIN`](#ch3_phase_gain) | `0x0` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Element phase shifter & attenuator (CH[3]) |
| `0x54` | [`CH3_RSSI`](#ch3_rssi) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Element live RSSI detector (CH[3]) |
| `0x80` | [`BEAM_WEIGHT_LUT`](#beam_weight_lut) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 16-word complex beam-steering weight table |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0xF0BA1CA9` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `RF_TX_LOCK` | `0x0` | `AutoRelockAfterWrite` | `0x52` → `0x44` → `0x52` | 3000000000 |

## Register Definitions

### `RF_TX_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RF transmit safety interlock

![RF_TX_LOCK Bitfield](svg/rf_tx_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `ARRAY_CTRL`

- **Offset:** `0x4` | **Reset:** `0x0` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `RF_TX_LOCK`

Master beamformer mode & TX enable

![ARRAY_CTRL Bitfield](svg/array_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[4]` | `SYNC_TRIG` | `W1P` | `READ` | `0x0` | Trigger coherent phase latch |
| `[3:1]` | `MODE` | `RW` | `READ` | `0x0` | Beamformer operating mode Values: `0`=STANDBY, `1`=CALIB, `2`=TRACK, `3`=SCAN |
| `[0]` | `TX_EN` | `RW` | `READ` | `0x0` | Master RF PA transmit enable |

### `TR_POWER`

- **Offset:** `0x8` | **Reset:** `0xF` | **Hardening:** `None` | **Write Mask:** `UpperHalf`

Atomic T/R module rail enables

![TR_POWER Bitfield](svg/tr_power.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[7:4]` | `PA_EN` | `RW` | `READ` | `0x0` | Power amplifier enables |
| `[3:0]` | `LNA_EN` | `RW` | `READ` | `0xF` | Low-noise amplifier enables |

### `DAC_CTRL`

- **Offset:** `0xC` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Calibrated Unipolar Bias & Bipolar Steering DACs

![DAC_CTRL Bitfield](svg/dac_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `VSTEER` | `RW` | `READ` | `0x0` | 16-bit bipolar two's-complement steering DAC (-10V..+10V) |
| `[11:0]` | `VBIAS` | `RW` | `READ` | `0x0` | 12-bit unipolar bias DAC (0.0V..3.3V) |

### `TEMP_SNS`

- **Offset:** `0x10` | **Reset:** `0x800` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Non-linear NTC PA Thermistor Calibration Register

![TEMP_SNS Bitfield](svg/temp_sns.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[11:0]` | `PA_TEMP` | `RW` | `READ` | `0x800` | Non-linear NTC thermistor curve (-40..125 C) |

### `CH0_PHASE_GAIN`

- **Offset:** `0x20` | **Reset:** `0x0` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Element phase shifter & attenuator (CH[0])

![CH0_PHASE_GAIN Bitfield](svg/ch0_phase_gain.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[20]` | `ACTIVE` | `RW` | `READ` | `0x0` | Element active flag |
| `[19:12]` | `ATTEN_DB` | `RW` | `READ` | `0x0` | Digital step attenuator (0.5 dB LSB) |
| `[11:0]` | `PHASE_DEG` | `RW` | `READ` | `0x0` | Phase shift (0.1 deg LSB) |

### `CH0_RSSI`

- **Offset:** `0x24` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Element live RSSI detector (CH[0])

![CH0_RSSI Bitfield](svg/ch0_rssi.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `RSSI_RAW` | `RO` | `WRITE` | `0x0` | Measured RF power |

### `CH1_PHASE_GAIN`

- **Offset:** `0x30` | **Reset:** `0x0` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Element phase shifter & attenuator (CH[1])

![CH1_PHASE_GAIN Bitfield](svg/ch1_phase_gain.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[20]` | `ACTIVE` | `RW` | `READ` | `0x0` | Element active flag |
| `[19:12]` | `ATTEN_DB` | `RW` | `READ` | `0x0` | Digital step attenuator (0.5 dB LSB) |
| `[11:0]` | `PHASE_DEG` | `RW` | `READ` | `0x0` | Phase shift (0.1 deg LSB) |

### `CH1_RSSI`

- **Offset:** `0x34` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Element live RSSI detector (CH[1])

![CH1_RSSI Bitfield](svg/ch1_rssi.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `RSSI_RAW` | `RO` | `WRITE` | `0x0` | Measured RF power |

### `CH2_PHASE_GAIN`

- **Offset:** `0x40` | **Reset:** `0x0` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Element phase shifter & attenuator (CH[2])

![CH2_PHASE_GAIN Bitfield](svg/ch2_phase_gain.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[20]` | `ACTIVE` | `RW` | `READ` | `0x0` | Element active flag |
| `[19:12]` | `ATTEN_DB` | `RW` | `READ` | `0x0` | Digital step attenuator (0.5 dB LSB) |
| `[11:0]` | `PHASE_DEG` | `RW` | `READ` | `0x0` | Phase shift (0.1 deg LSB) |

### `CH2_RSSI`

- **Offset:** `0x44` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Element live RSSI detector (CH[2])

![CH2_RSSI Bitfield](svg/ch2_rssi.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `RSSI_RAW` | `RO` | `WRITE` | `0x0` | Measured RF power |

### `CH3_PHASE_GAIN`

- **Offset:** `0x50` | **Reset:** `0x0` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Element phase shifter & attenuator (CH[3])

![CH3_PHASE_GAIN Bitfield](svg/ch3_phase_gain.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[20]` | `ACTIVE` | `RW` | `READ` | `0x0` | Element active flag |
| `[19:12]` | `ATTEN_DB` | `RW` | `READ` | `0x0` | Digital step attenuator (0.5 dB LSB) |
| `[11:0]` | `PHASE_DEG` | `RW` | `READ` | `0x0` | Phase shift (0.1 deg LSB) |

### `CH3_RSSI`

- **Offset:** `0x54` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Element live RSSI detector (CH[3])

![CH3_RSSI Bitfield](svg/ch3_rssi.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `RSSI_RAW` | `RO` | `WRITE` | `0x0` | Measured RF power |

### `BEAM_WEIGHT_LUT`

- **Offset:** `0x80` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

16-word complex beam-steering weight table

![BEAM_WEIGHT_LUT Bitfield](svg/beam_weight_lut.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `RW` | `READWRITE` | `0x0` |  |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0xF0BA1CA9` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0xF0BA1CA9` | Compile-time register map fingerprint. |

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

<!--
  Verify Schema Hash Against FPGA Bitstream
  CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
-->
