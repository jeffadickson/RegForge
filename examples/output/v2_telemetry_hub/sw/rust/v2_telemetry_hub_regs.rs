// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: sw/rust/v2_telemetry_hub_regs.rs | Block: v2_telemetry_hub v2.0.0 | Schema: 0x0781348B
// -----------------------------------------------------------------------------
//! Auto-generated `#![no_std]` Rust Register HAL for `v2_telemetry_hub`.
//! Version: 2.0.0 | Schema Hash: 0x0781348B | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0x0781348B;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `ARM_LOCK` @ `0x0` — 3-Byte ASCII Timed Sequence Lock ("ARM" = 0x41 -> 0x52 -> 0x4D)
/// ```text
/// +---------------+
/// |    [31:0]     |
/// +---------------+
/// | KEY_OR_STATUS |
/// |      RW       |
/// +---------------+
/// ```
pub mod reg_arm_lock {
    pub const OFFSET: usize = 0x0;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const KEY_OR_STATUS_LSB: u32 = 0;
    pub const KEY_OR_STATUS_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_key_or_status(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_key_or_status(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `MASTER_CTRL` @ `0x4` — Master Control Register
/// ```text
/// +---------+--------------+-------+-----------+--------+
/// | [31:16] |    [15:8]    | [7:2] |    [1]    |  [0]   |
/// +---------+--------------+-------+-----------+--------+
/// |  rsvd   |   RATE_HZ    | rsvd  | SAFE_MODE | ENABLE |
/// |   --    | RW 10..250Hz |  --   |    RW     |   RW   |
/// +---------+--------------+-------+-----------+--------+
/// ```
pub mod reg_master_ctrl {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x6402;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const ENABLE_LSB: u32 = 0;
    pub const ENABLE_MASK: u32 = 0x1;
    #[inline] pub const fn get_enable(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_enable(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const SAFE_MODE_LSB: u32 = 1;
    pub const SAFE_MODE_MASK: u32 = 0x2;
    #[inline] pub const fn get_safe_mode(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_safe_mode(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const RATE_HZ_LSB: u32 = 8;
    pub const RATE_HZ_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_rate_hz(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_rate_hz(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    #[inline] pub fn rate_hz_to_hz(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (1f64) + (0f64) }
    #[inline] pub fn rate_hz_from_hz(val: f64) -> u32 { let c = if val < (10f64) { 10f64 } else if val > (250f64) { 250f64 } else { val }; let sc = (c - (0f64)) / (1f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
}

/// Register `CAL_SCALE` @ `0x8` — Conditionally included Hsiao SECDED calibration register (controlled by param ENABLE_ECC)
/// ```text
/// +---------------------+
/// |       [31:0]        |
/// +---------------------+
/// |        COEFF        |
/// | RW 0..6.554E+04gain |
/// +---------------------+
/// ```
pub mod reg_cal_scale {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0x10000;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const COEFF_LSB: u32 = 0;
    pub const COEFF_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_coeff(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_coeff(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
    #[inline] pub fn coeff_to_gain(raw: u32) -> f64 { (((raw as u64) & 0xFFFFFFFFu64) as f64) * (1.52587890625E-05f64) + (0f64) }
    #[inline] pub fn coeff_from_gain(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (65535.999984741211f64) { 65535.999984741211f64 } else { val }; let sc = (c - (0f64)) / (1.52587890625E-05f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4294967295.0 { return 0xFFFFFFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFFFFFFu64) as u32
    }
}

/// Register `CH0_CTRL` @ `0x40` — Channel Control Register (CH[0])
/// ```text
/// +---------+---------------+-------+-------+
/// | [31:16] |    [15:8]     | [7:2] | [1:0] |
/// +---------+---------------+-------+-------+
/// |  rsvd   |     GAIN      | rsvd  | STATE |
/// |   --    | RW 0.05..10dB |  --   |  RW   |
/// +---------+---------------+-------+-------+
/// ```
pub mod reg_ch0_ctrl {
    pub const OFFSET: usize = 0x40;
    pub const RESET: u32 = 0xA00;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const STATE_LSB: u32 = 0;
    pub const STATE_MASK: u32 = 0x3;
    #[inline] pub const fn get_state(v: u32) -> u32 { (v >> 0) & 0x3 }
    #[inline] pub const fn set_state(reg: u32, v: u32) -> u32 { (reg & !0x3) | ((v & 0x3) << 0) }
    pub const GAIN_LSB: u32 = 8;
    pub const GAIN_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_gain(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_gain(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    #[inline] pub fn gain_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.050000000000000003f64) + (0f64) }
    #[inline] pub fn gain_from_db(val: f64) -> u32 { let c = if val < (0.050000000000000003f64) { 0.050000000000000003f64 } else if val > (10f64) { 10f64 } else { val }; let sc = (c - (0f64)) / (0.050000000000000003f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
}

/// Register `CH0_DATA` @ `0x44` — Channel Sample Data Register (CH[0])
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// | SAMPLE |
/// |   RO   |
/// +--------+
/// ```
pub mod reg_ch0_data {
    pub const OFFSET: usize = 0x44;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const SAMPLE_LSB: u32 = 0;
    pub const SAMPLE_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_sample(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_sample(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `CH1_CTRL` @ `0x50` — Channel Control Register (CH[1])
/// ```text
/// +---------+---------------+-------+-------+
/// | [31:16] |    [15:8]     | [7:2] | [1:0] |
/// +---------+---------------+-------+-------+
/// |  rsvd   |     GAIN      | rsvd  | STATE |
/// |   --    | RW 0.05..10dB |  --   |  RW   |
/// +---------+---------------+-------+-------+
/// ```
pub mod reg_ch1_ctrl {
    pub const OFFSET: usize = 0x50;
    pub const RESET: u32 = 0xA00;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const STATE_LSB: u32 = 0;
    pub const STATE_MASK: u32 = 0x3;
    #[inline] pub const fn get_state(v: u32) -> u32 { (v >> 0) & 0x3 }
    #[inline] pub const fn set_state(reg: u32, v: u32) -> u32 { (reg & !0x3) | ((v & 0x3) << 0) }
    pub const GAIN_LSB: u32 = 8;
    pub const GAIN_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_gain(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_gain(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    #[inline] pub fn gain_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.050000000000000003f64) + (0f64) }
    #[inline] pub fn gain_from_db(val: f64) -> u32 { let c = if val < (0.050000000000000003f64) { 0.050000000000000003f64 } else if val > (10f64) { 10f64 } else { val }; let sc = (c - (0f64)) / (0.050000000000000003f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
}

/// Register `CH1_DATA` @ `0x54` — Channel Sample Data Register (CH[1])
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// | SAMPLE |
/// |   RO   |
/// +--------+
/// ```
pub mod reg_ch1_data {
    pub const OFFSET: usize = 0x54;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const SAMPLE_LSB: u32 = 0;
    pub const SAMPLE_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_sample(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_sample(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_MAGIC_ID` @ `0x100` — RegForge constant identification word ('RFG1' = 0x52464731).
/// ```text
/// +---------+
/// | [31:0]  |
/// +---------+
/// |  MAGIC  |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_magic_id {
    pub const OFFSET: usize = 0x100;
    pub const RESET: u32 = 0x52464731;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const MAGIC_LSB: u32 = 0;
    pub const MAGIC_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_magic(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_magic(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_SCHEMA_HASH` @ `0x104` — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
/// ```text
/// +---------+
/// | [31:0]  |
/// +---------+
/// |  HASH   |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_schema_hash {
    pub const OFFSET: usize = 0x104;
    pub const RESET: u32 = 0x781348B;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const HASH_LSB: u32 = 0;
    pub const HASH_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_hash(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_hash(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_HEALTH_FLAGS` @ `0x108` — Sticky hardware safety & security fault flags (write 1 to clear).
/// ```text
/// +--------+----------------+----------------+----------------+----------------+--------------+
/// | [31:8] |      [7]       |      [6]       |      [5]       |      [4]       |     [3]      |
/// +--------+----------------+----------------+----------------+----------------+--------------+
/// |  rsvd  | BUS_DECODE_ERR | SHADOW_STG_ERR | SHADOW_UPD_ERR | LOCK_VIOLATION | TMR_MISMATCH |
/// |   --   |      W1C       |      W1C       |      W1C       |      W1C       |     W1C      |
/// +--------+----------------+----------------+----------------+----------------+--------------+
/// +------------+------------+------------+
/// |    [2]     |    [1]     |    [0]     |
/// +------------+------------+------------+
/// | SECDED_DBE | SECDED_SBE | PARITY_ERR |
/// |    W1C     |    W1C     |    W1C     |
/// +------------+------------+------------+
/// ```
pub mod reg_rf_health_flags {
    pub const OFFSET: usize = 0x108;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PARITY_ERR_LSB: u32 = 0;
    pub const PARITY_ERR_MASK: u32 = 0x1;
    #[inline] pub const fn get_parity_err(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_parity_err(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const SECDED_SBE_LSB: u32 = 1;
    pub const SECDED_SBE_MASK: u32 = 0x2;
    #[inline] pub const fn get_secded_sbe(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_secded_sbe(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const SECDED_DBE_LSB: u32 = 2;
    pub const SECDED_DBE_MASK: u32 = 0x4;
    #[inline] pub const fn get_secded_dbe(v: u32) -> u32 { (v >> 2) & 0x1 }
    #[inline] pub const fn set_secded_dbe(reg: u32, v: u32) -> u32 { (reg & !0x4) | ((v & 0x1) << 2) }
    pub const TMR_MISMATCH_LSB: u32 = 3;
    pub const TMR_MISMATCH_MASK: u32 = 0x8;
    #[inline] pub const fn get_tmr_mismatch(v: u32) -> u32 { (v >> 3) & 0x1 }
    #[inline] pub const fn set_tmr_mismatch(reg: u32, v: u32) -> u32 { (reg & !0x8) | ((v & 0x1) << 3) }
    pub const LOCK_VIOLATION_LSB: u32 = 4;
    pub const LOCK_VIOLATION_MASK: u32 = 0x10;
    #[inline] pub const fn get_lock_violation(v: u32) -> u32 { (v >> 4) & 0x1 }
    #[inline] pub const fn set_lock_violation(reg: u32, v: u32) -> u32 { (reg & !0x10) | ((v & 0x1) << 4) }
    pub const SHADOW_UPD_ERR_LSB: u32 = 5;
    pub const SHADOW_UPD_ERR_MASK: u32 = 0x20;
    #[inline] pub const fn get_shadow_upd_err(v: u32) -> u32 { (v >> 5) & 0x1 }
    #[inline] pub const fn set_shadow_upd_err(reg: u32, v: u32) -> u32 { (reg & !0x20) | ((v & 0x1) << 5) }
    pub const SHADOW_STG_ERR_LSB: u32 = 6;
    pub const SHADOW_STG_ERR_MASK: u32 = 0x40;
    #[inline] pub const fn get_shadow_stg_err(v: u32) -> u32 { (v >> 6) & 0x1 }
    #[inline] pub const fn set_shadow_stg_err(reg: u32, v: u32) -> u32 { (reg & !0x40) | ((v & 0x1) << 6) }
    pub const BUS_DECODE_ERR_LSB: u32 = 7;
    pub const BUS_DECODE_ERR_MASK: u32 = 0x80;
    #[inline] pub const fn get_bus_decode_err(v: u32) -> u32 { (v >> 7) & 0x1 }
    #[inline] pub const fn set_bus_decode_err(reg: u32, v: u32) -> u32 { (reg & !0x80) | ((v & 0x1) << 7) }
}

/// Register `RF_FAULT_ADDR` @ `0x10C` — Address offset of the most recent detected hardening, lock, or decode fault.
/// ```text
/// +---------+-------+
/// | [31:10] | [9:0] |
/// +---------+-------+
/// |  rsvd   | ADDR  |
/// |   --    |  RO   |
/// +---------+-------+
/// ```
pub mod reg_rf_fault_addr {
    pub const OFFSET: usize = 0x10C;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const ADDR_LSB: u32 = 0;
    pub const ADDR_MASK: u32 = 0x3FF;
    #[inline] pub const fn get_addr(v: u32) -> u32 { (v >> 0) & 0x3FF }
    #[inline] pub const fn set_addr(reg: u32, v: u32) -> u32 { (reg & !0x3FF) | ((v & 0x3FF) << 0) }
}

/// Register `RF_ERR_COUNTERS` @ `0x110` — Saturating 8-bit SEU & hardening event counters (write any value to clear).
/// ```text
/// +---------+----------------+----------------+------------+
/// | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
/// +---------+----------------+----------------+------------+
/// | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
/// |   RO    |       RO       |       RO       |     RO     |
/// +---------+----------------+----------------+------------+
/// ```
pub mod reg_rf_err_counters {
    pub const OFFSET: usize = 0x110;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const PARITY_CNT_LSB: u32 = 0;
    pub const PARITY_CNT_MASK: u32 = 0xFF;
    #[inline] pub const fn get_parity_cnt(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_parity_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
    pub const SECDED_SBE_CNT_LSB: u32 = 8;
    pub const SECDED_SBE_CNT_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_secded_sbe_cnt(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_secded_sbe_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    pub const SECDED_DBE_CNT_LSB: u32 = 16;
    pub const SECDED_DBE_CNT_MASK: u32 = 0xFF0000;
    #[inline] pub const fn get_secded_dbe_cnt(v: u32) -> u32 { (v >> 16) & 0xFF }
    #[inline] pub const fn set_secded_dbe_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF0000) | ((v & 0xFF) << 16) }
    pub const TMR_CNT_LSB: u32 = 24;
    pub const TMR_CNT_MASK: u32 = 0xFF000000;
    #[inline] pub const fn get_tmr_cnt(v: u32) -> u32 { (v >> 24) & 0xFF }
    #[inline] pub const fn set_tmr_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF000000) | ((v & 0xFF) << 24) }
}

/// Register `RF_SEC_COUNTERS` @ `0x114` — Saturating 8-bit security & bus integrity counters.
/// ```text
/// +---------+-------------+----------------+--------------+
/// | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
/// +---------+-------------+----------------+--------------+
/// |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
/// |   --    |     RO      |       RO       |      RO      |
/// +---------+-------------+----------------+--------------+
/// ```
pub mod reg_rf_sec_counters {
    pub const OFFSET: usize = 0x114;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const LOCK_ERR_CNT_LSB: u32 = 0;
    pub const LOCK_ERR_CNT_MASK: u32 = 0xFF;
    #[inline] pub const fn get_lock_err_cnt(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_lock_err_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
    pub const SHADOW_ERR_CNT_LSB: u32 = 8;
    pub const SHADOW_ERR_CNT_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_shadow_err_cnt(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_shadow_err_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    pub const BUS_ERR_CNT_LSB: u32 = 16;
    pub const BUS_ERR_CNT_MASK: u32 = 0xFF0000;
    #[inline] pub const fn get_bus_err_cnt(v: u32) -> u32 { (v >> 16) & 0xFF }
    #[inline] pub const fn set_bus_err_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF0000) | ((v & 0xFF) << 16) }
}

/// Register `RF_SCRUB_CTRL` @ `0x118` — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
/// ```text
/// +---------+-----------+-------+---------------+-------------+----------+
/// | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
/// |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// ```
pub mod reg_rf_scrub_ctrl {
    pub const OFFSET: usize = 0x118;
    pub const RESET: u32 = 0x1;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const SCRUB_EN_LSB: u32 = 0;
    pub const SCRUB_EN_MASK: u32 = 0x1;
    #[inline] pub const fn get_scrub_en(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_scrub_en(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const SCRUB_FORCE_LSB: u32 = 1;
    pub const SCRUB_FORCE_MASK: u32 = 0x2;
    #[inline] pub const fn get_scrub_force(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_scrub_force(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const SCRUB_CNT_CLR_LSB: u32 = 2;
    pub const SCRUB_CNT_CLR_MASK: u32 = 0x4;
    #[inline] pub const fn get_scrub_cnt_clr(v: u32) -> u32 { (v >> 2) & 0x1 }
    #[inline] pub const fn set_scrub_cnt_clr(reg: u32, v: u32) -> u32 { (reg & !0x4) | ((v & 0x1) << 2) }
    pub const SCRUB_CNT_LSB: u32 = 8;
    pub const SCRUB_CNT_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_scrub_cnt(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_scrub_cnt(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
}

/// Conversion is its own inverse. Preserve any upper carrier padding supplied by the caller.
#[inline] fn convert_order(value: u32) -> u32 {
    value
}

/// Zero-overhead volatile MMIO register block handle.
pub struct Device { base: usize }
impl Device {
    /// # Safety
    /// The caller must ensure every accessed byte offset resolves to a valid,
    /// aligned MMIO word and prevent conflicting access for the lifetime of the device.
    #[inline] pub const unsafe fn new(base: usize) -> Self { Self { base } }
    /// Read one wire word at a byte offset without lane conversion.
    #[inline] pub fn read_raw(&self, offset: usize) -> u32 { unsafe { core::ptr::read_volatile((self.base + offset) as *const u32) } }
    /// Write one wire word at a byte offset without lane conversion or shadow sequencing.
    #[inline] pub fn write_raw(&self, offset: usize, val: u32) { unsafe { core::ptr::write_volatile((self.base + offset) as *mut u32, val) } }
}
