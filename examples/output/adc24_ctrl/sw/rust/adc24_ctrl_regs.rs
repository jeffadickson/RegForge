// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// File: sw/rust/adc24_ctrl_regs.rs | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
//! Auto-generated `#![no_std]` Rust Register HAL for `adc24_ctrl`.
//! Version: 1.0.0 | Schema Hash: 0x905DE9C1 | Width: 24-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0x905DE9C1;
pub const DATA_WIDTH: usize = 24;
pub const DATA_MASK: u32 = 0xFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `CAL_LOCK` @ `0x0` — 3-Byte Lock Register placed by Register Number (#0 -> 0x00)
/// ```text
/// +---------------+
/// |    [23:0]     |
/// +---------------+
/// | KEY_OR_STATUS |
/// |      RW       |
/// +---------------+
/// ```
pub mod reg_cal_lock {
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
    pub const KEY_OR_STATUS_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_key_or_status(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_key_or_status(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `ADC_CTRL` @ `0x4` — Control Register placed by Register Number (#1 -> 0x04) with Auto-Bit-Packing!
/// ```text
/// +--------+-------+-------+------+--------+
/// | [23:9] | [8:6] | [5:2] | [1]  |  [0]   |
/// +--------+-------+-------+------+--------+
/// |  rsvd  | GAIN  |  OSR  | CONT | ENABLE |
/// |   --   |  RW   |  RW   |  RW  |   RW   |
/// +--------+-------+-------+------+--------+
/// ```
pub mod reg_adc_ctrl {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x91;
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
    pub const CONT_LSB: u32 = 1;
    pub const CONT_MASK: u32 = 0x2;
    #[inline] pub const fn get_cont(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_cont(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const OSR_LSB: u32 = 2;
    pub const OSR_MASK: u32 = 0x3C;
    #[inline] pub const fn get_osr(v: u32) -> u32 { (v >> 2) & 0xF }
    #[inline] pub const fn set_osr(reg: u32, v: u32) -> u32 { (reg & !0x3C) | ((v & 0xF) << 2) }
    pub const GAIN_LSB: u32 = 6;
    pub const GAIN_MASK: u32 = 0x1C0;
    #[inline] pub const fn get_gain(v: u32) -> u32 { (v >> 6) & 0x7 }
    #[inline] pub const fn set_gain(reg: u32, v: u32) -> u32 { (reg & !0x1C0) | ((v & 0x7) << 6) }
}

/// Register `CAL_OFFSET_24` @ `0x8` — 24-Bit Hsiao (30,24) SECDED Protected Calibration Offset (Auto-assigned to Reg #2 -> 0x08!)
/// ```text
/// +--------+
/// | [23:0] |
/// +--------+
/// |  TRIM  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_cal_offset_24 {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0x123456;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const TRIM_LSB: u32 = 0;
    pub const TRIM_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_trim(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_trim(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `CAL_SCALE_24` @ `0xC` — 24-Bit Even-Parity Protected Gain Scale (Auto-assigned to Reg #3 -> 0x0C!)
/// ```text
/// +--------+
/// | [23:0] |
/// +--------+
/// | SCALE  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_cal_scale_24 {
    pub const OFFSET: usize = 0xC;
    pub const RESET: u32 = 0x800000;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const SCALE_LSB: u32 = 0;
    pub const SCALE_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_scale(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_scale(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `SAMPLE_DATA` @ `0x10` — 24-Bit Live ADC Sample Readback (Auto-assigned to Reg #4 -> 0x10!)
/// ```text
/// +--------+
/// | [23:0] |
/// +--------+
/// |  CODE  |
/// |   RO   |
/// +--------+
/// ```
pub mod reg_sample_data {
    pub const OFFSET: usize = 0x10;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const CODE_LSB: u32 = 0;
    pub const CODE_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_code(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_code(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `RF_MAGIC_ID` @ `0x100` — RegForge constant identification word ('RFG1' = 0x52464731).
/// ```text
/// +---------+
/// | [23:0]  |
/// +---------+
/// |  MAGIC  |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_magic_id {
    pub const OFFSET: usize = 0x100;
    pub const RESET: u32 = 0x464731;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const MAGIC_LSB: u32 = 0;
    pub const MAGIC_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_magic(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_magic(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `RF_SCHEMA_HASH` @ `0x104` — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
/// ```text
/// +---------+
/// | [23:0]  |
/// +---------+
/// |  HASH   |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_schema_hash {
    pub const OFFSET: usize = 0x104;
    pub const RESET: u32 = 0x5DE9C1;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const HASH_LSB: u32 = 0;
    pub const HASH_MASK: u32 = 0xFFFFFF;
    #[inline] pub const fn get_hash(v: u32) -> u32 { (v >> 0) & 0xFFFFFF }
    #[inline] pub const fn set_hash(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFF) | ((v & 0xFFFFFF) << 0) }
}

/// Register `RF_HEALTH_FLAGS` @ `0x108` — Sticky hardware safety & security fault flags (write 1 to clear).
/// ```text
/// +--------+----------------+----------------+----------------+----------------+--------------+
/// | [23:8] |      [7]       |      [6]       |      [5]       |      [4]       |     [3]      |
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
/// | [23:10] | [9:0] |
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

/// Register `RF_SCRUB_CTRL` @ `0x110` — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
/// ```text
/// +---------+-----------+-------+---------------+-------------+----------+
/// | [23:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
/// |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// ```
pub mod reg_rf_scrub_ctrl {
    pub const OFFSET: usize = 0x110;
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
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
