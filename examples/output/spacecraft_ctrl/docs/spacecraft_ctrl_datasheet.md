# `spacecraft_ctrl` — Hardware Register Datasheet

Spacecraft Telemetry, Flight Control & Radiation-Hardened Supervisor Block Showcases EVERY flagship RegForge capability: - Multi-step auto-relock & lock-until-reset registers - Triple Modular Redundancy (TMR) with auto-scrubbing - Hsiao (39,32) SECDED with periodic & immediate ECC scrubbing - Even parity protection + Shadowed dual-write protection - Atomic upper-half write-mask register (single-cycle bit set/clear without RMW!) - Multi-clock CDC (MCP handshake, Gray counter, Toggle pulse) across 3 clock domains - Configurable C++20 bit-packing (bitfields + Packed views) - Direct + AXI4-Lite + APB4 + Checked RFGP v1 Debug UART Bridge

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.2.0` |
| Schema Hash (CRC-32) | `0x70267F44` |
| Address / Data Width | `12`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite, Apb4` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `Bitfields` / `Xilinx` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `50,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`FLIGHT_LOCK`](#flight_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Two-step unlock sequence register (automatically re-locks after each protected write!) |
| `0x4` | [`BOOT_CFG_LOCK`](#boot_cfg_lock) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | Write-once lock-until-reset register (OpenTitan REGWEN pattern for boot calibration) |
| `0x10` | [`FLIGHT_CTRL`](#flight_ctrl) | `0x8000` | Tmr+Scrub | `ByteStrobe` | FLIGHT_LOCK | `bus_clk` | Triple-Modular-Redundant (TMR) + Auto-Scrub + Lock-Protected Flight Control Register |
| `0x14` | [`NAV_GAIN`](#nav_gain) | `0x10000` | SecdedHsiao+Scrub | `ByteStrobe` | FLIGHT_LOCK | `bus_clk` | Hsiao (39,32) SECDED + Auto-Scrub Protected Navigation Proportional Gain |
| `0x18` | [`ATTITUDE_REF`](#attitude_ref) | `0x40000000` | SecdedHsiao+Scrub | `ByteStrobe` | — | `bus_clk` | Hsiao (39,32) SECDED + Periodic Background Scrubbing Attitude Quaternion Scalar |
| `0x1C` | [`SENSOR_CFG`](#sensor_cfg) | `0x50064` | ParityEven | `ByteStrobe` | BOOT_CFG_LOCK | `bus_clk` | Even-Parity Checked Sensor Configuration (locked until reset by BOOT_CFG_LOCK) |
| `0x20` | [`PYRO_ARM`](#pyro_arm) | `0x0` | Shadow | `ByteStrobe` | — | `bus_clk` | Shadowed Dual-Write Register (requires 2 identical consecutive writes to arm pyrotechnics) |
| `0x24` | [`GPIO_ATOMIC`](#gpio_atomic) | `0x530` | — | `UpperHalf` | — | `bus_clk` | Atomic Upper-Half Write-Mask Register: bits [31:16] are single-cycle bit write-enables for [15:0] |
| `0x30` | [`ADC_CTRL`](#adc_ctrl) | `0x2F0` | — | `ByteStrobe` | — | `adc_clk` (McpHandshake) | Cross-Clock-Domain (CDC) Control Register (bus_clk -> adc_clk via closed-loop MCP handshake) |
| `0x34` | [`ADC_SAMPLE_CNT`](#adc_sample_cnt) | `0x0` | — | `ByteStrobe` | — | `adc_clk` (Gray) | Cross-Clock-Domain (CDC) Gray-Code Counter Readback (adc_clk -> bus_clk) |
| `0x38` | [`RF_TRIGGER`](#rf_trigger) | `0x0` | — | `ByteStrobe` | — | `rf_clk` (TogglePulse) | Cross-Clock-Domain (CDC) Trigger Pulse (bus_clk -> rf_clk via closed-loop toggle pulse sync) |
| `0x3C` | [`IRQ_STATUS`](#irq_status) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky Interrupt Status Register (HW sets, SW writes 1 to clear; aggregates into irq_o) |
| `0x40` | [`CH_0_THRESHOLD`](#ch_0_threshold) | `0xFE000100` | — | `ByteStrobe` | — | `bus_clk` | Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[0]) |
| `0x44` | [`CH_1_THRESHOLD`](#ch_1_threshold) | `0xFE000100` | — | `ByteStrobe` | — | `bus_clk` | Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[1]) |
| `0x48` | [`CH_2_THRESHOLD`](#ch_2_threshold) | `0xFE000100` | — | `ByteStrobe` | — | `bus_clk` | Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[2]) |
| `0x4C` | [`CH_3_THRESHOLD`](#ch_3_threshold) | `0xFE000100` | — | `ByteStrobe` | — | `bus_clk` | Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[3]) |
| `0x50` | [`TELEM_FIFO`](#telem_fifo) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | External Hardware FIFO Window (direct bus pass-through to downstream telemetry FIFO) |
| `0x54` | [`RF_CMD_MBOX`](#rf_cmd_mbox) | `0x0` | — | `ByteStrobe` | — | `rf_clk` (Mailbox) | Backpressured Ready/Valid CDC Bus Mailbox (bus_clk -> rf_clk; returns bus error if full) |
| `0x60` | [`RF_PKT_HDR`](#rf_pkt_hdr) | `0x0` | — | `ByteStrobe` | — | `rf_clk` (Mailbox) | Staging word 0: Packet header & destination ID |
| `0x64` | [`RF_PKT_DATA`](#rf_pkt_data) | `0x0` | — | `ByteStrobe` | — | `rf_clk` (Mailbox) | Staging word 1: 32-bit payload data |
| `0x68` | [`RF_PKT_COMMIT`](#rf_pkt_commit) | `0x0` | — | `ByteStrobe` | — | `rf_clk` (Mailbox) | Commit register: Writing this launches all 3 words atomically across CDC! |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0x70267F44` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `FLIGHT_LOCK` | `0x0` | `AutoRelockAfterWrite` | `0xCAFEBABE` → `0xA55A1234` | 1024 |
| `BOOT_CFG_LOCK` | `0x4` | `LockUntilReset` | Write `0` to lock permanently | 0 |

## Register Definitions

### `FLIGHT_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Two-step unlock sequence register (automatically re-locks after each protected write!)

![FLIGHT_LOCK Bitfield](svg/flight_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (2 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `BOOT_CFG_LOCK`

- **Offset:** `0x4` | **Reset:** `0x1` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Write-once lock-until-reset register (OpenTitan REGWEN pattern for boot calibration)

![BOOT_CFG_LOCK Bitfield](svg/boot_cfg_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[0]` | `UNLOCKED` | `RW` | `NONE` | `0x1` | Write 0 to lock protected registers permanently until hardware reset. |

### `FLIGHT_CTRL`

- **Offset:** `0x10` | **Reset:** `0x8000` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `FLIGHT_LOCK`

Triple-Modular-Redundant (TMR) + Auto-Scrub + Lock-Protected Flight Control Register

![FLIGHT_CTRL Bitfield](svg/flight_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `PWM_LIM` | `RW` | `READ` | `0x80` | Thruster PWM duty limit |
| `[5]` | `SAFE_REQ` | `W1S` | `READ` | `0x0` | Emergency safing latch (write-1-to-set) |
| `[4]` | `WDT_KICK` | `W1P` | `READ` | `0x0` | Watchdog kick pulse (1-cycle self-clearing strobe) |
| `[3:1]` | `MODE` | `RW` | `READ` | `0x0` | Operating mode selection Values: `0`=SAFE, `1`=STANDBY, `2`=NOMINAL, `3`=CALIB, `4`=TEST |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x0` | Master enable for attitude control loop |

### `NAV_GAIN`

- **Offset:** `0x14` | **Reset:** `0x10000` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `FLIGHT_LOCK`

Hsiao (39,32) SECDED + Auto-Scrub Protected Navigation Proportional Gain

![NAV_GAIN Bitfield](svg/nav_gain.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KP` | `RW` | `READ` | `0x10000` | Q16.16 fixed-point proportional control gain |

### `ATTITUDE_REF`

- **Offset:** `0x18` | **Reset:** `0x40000000` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`

Hsiao (39,32) SECDED + Periodic Background Scrubbing Attitude Quaternion Scalar

![ATTITUDE_REF Bitfield](svg/attitude_ref.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `Q0` | `RW` | `READ` | `0x40000000` | Reference attitude setpoint (Q1.30) |

### `SENSOR_CFG`

- **Offset:** `0x1C` | **Reset:** `0x50064` | **Hardening:** `ParityEven` | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `BOOT_CFG_LOCK`

Even-Parity Checked Sensor Configuration (locked until reset by BOOT_CFG_LOCK)

![SENSOR_CFG Bitfield](svg/sensor_cfg.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[19:17]` | `GAIN_SEL` | `RW` | `READ` | `0x2` | Programmable gain amplifier setting |
| `[16]` | `FILTER_EN` | `RW` | `READ` | `0x1` | Enable digital anti-aliasing filter |
| `[15:0]` | `SAMPLE_DIV` | `RW` | `READ` | `0x64` | ADC decimation divider |

### `PYRO_ARM`

- **Offset:** `0x20` | **Reset:** `0x0` | **Hardening:** `Shadow` | **Write Mask:** `ByteStrobe`

Shadowed Dual-Write Register (requires 2 identical consecutive writes to arm pyrotechnics)

![PYRO_ARM Bitfield](svg/pyro_arm.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[16]` | `ARM_EN` | `RW` | `READ` | `0x0` | Master pyrotechnic arm enable |
| `[15:0]` | `ARM_CODE` | `RW` | `READ` | `0x0` | Pyrotechnic arming signature code |

### `GPIO_ATOMIC`

- **Offset:** `0x24` | **Reset:** `0x530` | **Hardening:** `None` | **Write Mask:** `UpperHalf`

Atomic Upper-Half Write-Mask Register: bits [31:16] are single-cycle bit write-enables for [15:0]

![GPIO_ATOMIC Bitfield](svg/gpio_atomic.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[11:8]` | `LEDS` | `RW` | `READ` | `0x5` | Telemetry LED indicators |
| `[7:4]` | `PWR_RAILS` | `RW` | `READ` | `0x3` | Power rail enables |
| `[3:0]` | `HEATERS` | `RW` | `READ` | `0x0` | Heater relay enables (single-write atomic set/clear without RMW!) |

### `ADC_CTRL`

- **Offset:** `0x30` | **Reset:** `0x2F0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `adc_clk` via `McpHandshake` (3 stages)

Cross-Clock-Domain (CDC) Control Register (bus_clk -> adc_clk via closed-loop MCP handshake)

![ADC_CTRL Bitfield](svg/adc_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[11:8]` | `AVG_LOG2` | `RW` | `READ` | `0x2` | Log2 hardware oversampling count |
| `[7:4]` | `CH_MASK` | `RW` | `READ` | `0xF` | Channel enable mask |
| `[0]` | `START` | `RW` | `READ` | `0x0` | Start ADC acquisition |

### `ADC_SAMPLE_CNT`

- **Offset:** `0x34` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `adc_clk` via `Gray` (3 stages)

Cross-Clock-Domain (CDC) Gray-Code Counter Readback (adc_clk -> bus_clk)

![ADC_SAMPLE_CNT Bitfield](svg/adc_sample_cnt.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `COUNT` | `RO` | `WRITE` | `0x0` | Monotonic ADC sample counter synchronized via Gray code |

### `RF_TRIGGER`

- **Offset:** `0x38` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `rf_clk` via `TogglePulse` (2 stages)

Cross-Clock-Domain (CDC) Trigger Pulse (bus_clk -> rf_clk via closed-loop toggle pulse sync)

![RF_TRIGGER Bitfield](svg/rf_trigger.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[1]` | `CAL_TRIG` | `W1P` | `READ` | `0x0` | Trigger RF synthesizer recalibration in rf_clk domain |
| `[0]` | `TX_START` | `W1P` | `READ` | `0x0` | Initiate RF burst transmission in rf_clk domain |

### `IRQ_STATUS`

- **Offset:** `0x3C` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Sticky Interrupt Status Register (HW sets, SW writes 1 to clear; aggregates into irq_o)

![IRQ_STATUS Bitfield](svg/irq_status.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[3]` | `OVER_TEMP` | `W1C` | `SET` | `0x0` |  |
| `[2]` | `WDT_EXPIRE` | `W1C` | `SET` | `0x0` |  |
| `[1]` | `RF_LOCKED` | `W1C` | `SET` | `0x0` |  |
| `[0]` | `ADC_DONE` | `W1C` | `SET` | `0x0` |  |

### `CH_0_THRESHOLD`

- **Offset:** `0x40` | **Reset:** `0xFE000100` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[0])

![CH_0_THRESHOLD Bitfield](svg/ch_0_threshold.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `HIGH_LIM` | `RW` | `READ` | `0xFE00` | High alarm threshold |
| `[15:0]` | `LOW_LIM` | `RW` | `READ` | `0x100` | Low alarm threshold |

### `CH_1_THRESHOLD`

- **Offset:** `0x44` | **Reset:** `0xFE000100` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[1])

![CH_1_THRESHOLD Bitfield](svg/ch_1_threshold.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `HIGH_LIM` | `RW` | `READ` | `0xFE00` | High alarm threshold |
| `[15:0]` | `LOW_LIM` | `RW` | `READ` | `0x100` | Low alarm threshold |

### `CH_2_THRESHOLD`

- **Offset:** `0x48` | **Reset:** `0xFE000100` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[2])

![CH_2_THRESHOLD Bitfield](svg/ch_2_threshold.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `HIGH_LIM` | `RW` | `READ` | `0xFE00` | High alarm threshold |
| `[15:0]` | `LOW_LIM` | `RW` | `READ` | `0x100` | Low alarm threshold |

### `CH_3_THRESHOLD`

- **Offset:** `0x4C` | **Reset:** `0xFE000100` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[3])

![CH_3_THRESHOLD Bitfield](svg/ch_3_threshold.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `HIGH_LIM` | `RW` | `READ` | `0xFE00` | High alarm threshold |
| `[15:0]` | `LOW_LIM` | `RW` | `READ` | `0x100` | Low alarm threshold |

### `TELEM_FIFO`

- **Offset:** `0x50` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

External Hardware FIFO Window (direct bus pass-through to downstream telemetry FIFO)

![TELEM_FIFO Bitfield](svg/telem_fifo.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `DATA` | `RW` | `READ` | `0x0` | 32-bit telemetry packet FIFO word |

### `RF_CMD_MBOX`

- **Offset:** `0x54` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `rf_clk` via `Mailbox` (2 stages)

Backpressured Ready/Valid CDC Bus Mailbox (bus_clk -> rf_clk; returns bus error if full)

![RF_CMD_MBOX Bitfield](svg/rf_cmd_mbox.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[23:8]` | `ARG` | `RW` | `READ` | `0x0` |  |
| `[7:0]` | `OPCODE` | `RW` | `READ` | `0x0` | RF command opcode & argument delivered coherently with valid/ready backpressure |

### `RF_PKT_HDR`

- **Offset:** `0x60` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `rf_clk` via `Mailbox` (2 stages)

Staging word 0: Packet header & destination ID

![RF_PKT_HDR Bitfield](svg/rf_pkt_hdr.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:8]` | `LEN` | `RW` | `READ` | `0x0` |  |
| `[7:0]` | `DST_ID` | `RW` | `READ` | `0x0` |  |

### `RF_PKT_DATA`

- **Offset:** `0x64` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `rf_clk` via `Mailbox` (2 stages)

Staging word 1: 32-bit payload data

![RF_PKT_DATA Bitfield](svg/rf_pkt_data.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `WORD` | `RW` | `READ` | `0x0` |  |

### `RF_PKT_COMMIT`

- **Offset:** `0x68` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`
- **Clock Domain Crossing:** `rf_clk` via `Mailbox` (2 stages)

Commit register: Writing this launches all 3 words atomically across CDC!

![RF_PKT_COMMIT Bitfield](svg/rf_pkt_commit.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `LAUNCH_TAG` | `RW` | `READ` | `0x0` |  |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0x70267F44` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0x70267F44` | Compile-time register map fingerprint. |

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
| `[11:0]` | `ADDR` | `RO` | `WRITE` | `0x0` | Latched fault register byte offset. |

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

