# `watchdog_ctrl` — Hardware Register Datasheet

Safety-Critical Watchdog Timer Controller with 3-Byte Timed Sequence Lock Demonstrates: - 3-byte configurable unlock sequence (key_bytes = [0xA5, 0x5A, 0xC3]) - Configurable sequence-completion window (seq_timeout_cycles / seq_timeout_ms) - Configurable unlocked window (unlock_timeout_cycles / unlock_timeout_s, up to 60s+) - Immediate auto-relock after writing the protected WDT register - Every-cycle self-refreshing TMR on WDT_CTRL + Hsiao SECDED + Scrub on WDT_PERIOD

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0x8C864F37` |
| Address / Data Width | `10`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Rtg4` |
| Debug UART (RFGP v1) | Enabled (`115200` baud @ `50,000,000` Hz) |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`WDT_LOCK`](#wdt_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | 3-Byte Timed Sequence Lock protecting Watchdog Control: Write 0xA5 -> 0x5A -> 0xC3 within seq_timeout_cycles to unlock; auto-relocks immediately after writing WDT_CTRL OR if unlock_timeout_cycles expires! (Use seq_timeout_ms / unlock_timeout_s = 60.0 for real 1-minute hardware windows, or override LK_WDT_LOCK_SEQ_TIMEOUT / LK_WDT_LOCK_UNLOCK_TIMEOUT Verilog parameters.) |
| `0x4` | [`WDT_PRESCALE_LOCK`](#wdt_prescale_lock) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Production-Scale 60-Second (1-Minute) 3-Byte Timed Lock for Watchdog Prescaler |
| `0x10` | [`WDT_CTRL`](#wdt_ctrl) | `0xB` | Tmr+Scrub | `ByteStrobe` | WDT_LOCK | `bus_clk` | Every-Cycle Self-Refreshing TMR Watchdog Control Register (3-byte timed sequence protected!) |
| `0x14` | [`WDT_KICK`](#wdt_kick) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Watchdog Kick / Pet Register (single-cycle pulse; no lock required for routine kicks) |
| `0x18` | [`WDT_PERIOD`](#wdt_period) | `0x2FAF080` | SecdedHsiao+Scrub | `ByteStrobe` | WDT_PRESCALE_LOCK | `bus_clk` | Hsiao SECDED + Auto-Scrub Watchdog Timeout Reload Value (60s-window 3-byte lock protected) |
| `0x1C` | [`WDT_STATUS`](#wdt_status) | `0x4` | — | `ByteStrobe` | — | `bus_clk` | Watchdog Status & Early-Warning Interrupt Register |
| `0x100` | [`RF_MAGIC_ID`](#rf_magic_id) | `0x52464731` | — | `ByteStrobe` | — | `bus_clk` | RegForge constant identification word ('RFG1' = 0x52464731). |
| `0x104` | [`RF_SCHEMA_HASH`](#rf_schema_hash) | `0x8C864F37` | — | `ByteStrobe` | — | `bus_clk` | Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING. |
| `0x108` | [`RF_HEALTH_FLAGS`](#rf_health_flags) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Sticky hardware safety & security fault flags (write 1 to clear). |
| `0x10C` | [`RF_FAULT_ADDR`](#rf_fault_addr) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Address offset of the most recent detected hardening, lock, or decode fault. |
| `0x110` | [`RF_ERR_COUNTERS`](#rf_err_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit SEU & hardening event counters (write any value to clear). |
| `0x114` | [`RF_SEC_COUNTERS`](#rf_sec_counters) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Saturating 8-bit security & bus integrity counters. |
| `0x118` | [`RF_SCRUB_CTRL`](#rf_scrub_ctrl) | `0x1` | — | `ByteStrobe` | — | `bus_clk` | ECC (SECDED) & TMR hardware scrubber control and healed-upset counter. |

## Lock Sequence Controllers

| Lock Register | Offset | Mode | Key Sequence | Timeout (cycles) |
| :--- | :--- | :--- | :--- | :--- |
| `WDT_LOCK` | `0x0` | `AutoRelockAfterWrite` | `0xA5` → `0x5A` → `0xC3` | 40 |
| `WDT_PRESCALE_LOCK` | `0x4` | `AutoRelockAfterWrite` | `0x57` → `0x44` → `0x54` | 3000000000 |

## Register Definitions

### `WDT_LOCK`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

3-Byte Timed Sequence Lock protecting Watchdog Control: Write 0xA5 -> 0x5A -> 0xC3 within seq_timeout_cycles to unlock; auto-relocks immediately after writing WDT_CTRL OR if unlock_timeout_cycles expires! (Use seq_timeout_ms / unlock_timeout_s = 60.0 for real 1-minute hardware windows, or override LK_WDT_LOCK_SEQ_TIMEOUT / LK_WDT_LOCK_UNLOCK_TIMEOUT Verilog parameters.)

![WDT_LOCK Bitfield](svg/wdt_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `WDT_PRESCALE_LOCK`

- **Offset:** `0x4` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Production-Scale 60-Second (1-Minute) 3-Byte Timed Lock for Watchdog Prescaler

![WDT_PRESCALE_LOCK Bitfield](svg/wdt_prescale_lock.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `KEY_OR_STATUS` | `RW` | `NONE` | `0x0` | Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable). |

### `WDT_CTRL`

- **Offset:** `0x10` | **Reset:** `0xB` | **Hardening:** `Tmr` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `WDT_LOCK`

Every-Cycle Self-Refreshing TMR Watchdog Control Register (3-byte timed sequence protected!)

![WDT_CTRL Bitfield](svg/wdt_ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[3]` | `FREEZE_DIS` | `RW` | `READ` | `0x1` | Debug halt freeze inhibit |
| `[2]` | `WINDOW_EN` | `RW` | `READ` | `0x0` | Windowed watchdog mode enable |
| `[1]` | `RESET_EN` | `RW` | `READ` | `0x1` | Reset system on timeout (1 = hard reset, 0 = IRQ only) |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x1` | Watchdog master enable (1 = armed) |

### `WDT_KICK`

- **Offset:** `0x14` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Watchdog Kick / Pet Register (single-cycle pulse; no lock required for routine kicks)

![WDT_KICK Bitfield](svg/wdt_kick.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[0]` | `KICK` | `W1P` | `READ` | `0x0` | Write 1 to pet/refresh the watchdog timer |

### `WDT_PERIOD`

- **Offset:** `0x18` | **Reset:** `0x2FAF080` | **Hardening:** `SecdedHsiao` (Auto-Scrub) | **Write Mask:** `ByteStrobe`
- **Lock Protection:** `WDT_PRESCALE_LOCK`

Hsiao SECDED + Auto-Scrub Watchdog Timeout Reload Value (60s-window 3-byte lock protected)

![WDT_PERIOD Bitfield](svg/wdt_period.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `TICKS` | `RW` | `READ` | `0x2FAF080` | Watchdog expiration count in bus_clk ticks |

### `WDT_STATUS`

- **Offset:** `0x1C` | **Reset:** `0x4` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Watchdog Status & Early-Warning Interrupt Register

![WDT_STATUS Bitfield](svg/wdt_status.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[2]` | `ACTIVE` | `RO` | `WRITE` | `0x1` | Watchdog currently active |
| `[1]` | `RESET_FLAG` | `W1C` | `SET` | `0x0` | Last reset was caused by watchdog timeout (W1C) |
| `[0]` | `WARN_IRQ` | `W1C` | `SET` | `0x0` | Watchdog early-warning interrupt flag (W1C) |

### `RF_MAGIC_ID`

- **Offset:** `0x100` | **Reset:** `0x52464731` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

RegForge constant identification word ('RFG1' = 0x52464731).

![RF_MAGIC_ID Bitfield](svg/rf_magic_id.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `MAGIC` | `ROCONST` | `NONE` | `0x52464731` | ASCII 'RFG1' magic identifier. |

### `RF_SCHEMA_HASH`

- **Offset:** `0x104` | **Reset:** `0x8C864F37` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.

![RF_SCHEMA_HASH Bitfield](svg/rf_schema_hash.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `HASH` | `ROCONST` | `NONE` | `0x8C864F37` | Compile-time register map fingerprint. |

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

