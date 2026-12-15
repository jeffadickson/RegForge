// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: sw/rust/phased_array_dsp_regs.rs | Block: phased_array_dsp v1.0.0 | Schema: 0xF7498B30
// -----------------------------------------------------------------------------
//! Auto-generated `#![no_std]` Rust Register HAL for `phased_array_dsp`.
//! Version: 1.0.0 | Schema Hash: 0xF7498B30 | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0xF7498B30;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `RF_TX_LOCK` @ `0x0` — RF transmit safety interlock
/// ```text
/// +---------------+
/// |    [31:0]     |
/// +---------------+
/// | KEY_OR_STATUS |
/// |      RW       |
/// +---------------+
/// ```
pub mod reg_rf_tx_lock {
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

/// Register `ARRAY_CTRL` @ `0x4` — Master beamformer mode & TX enable
/// ```text
/// +--------+-----------+-------+-------+
/// | [31:5] |    [4]    | [3:1] |  [0]  |
/// +--------+-----------+-------+-------+
/// |  rsvd  | SYNC_TRIG | MODE  | TX_EN |
/// |   --   |    W1P    |  RW   |  RW   |
/// +--------+-----------+-------+-------+
/// ```
pub mod reg_array_ctrl {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const TX_EN_LSB: u32 = 0;
    pub const TX_EN_MASK: u32 = 0x1;
    #[inline] pub const fn get_tx_en(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_tx_en(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const MODE_LSB: u32 = 1;
    pub const MODE_MASK: u32 = 0xE;
    #[inline] pub const fn get_mode(v: u32) -> u32 { (v >> 1) & 0x7 }
    #[inline] pub const fn set_mode(reg: u32, v: u32) -> u32 { (reg & !0xE) | ((v & 0x7) << 1) }
    pub const SYNC_TRIG_LSB: u32 = 4;
    pub const SYNC_TRIG_MASK: u32 = 0x10;
    #[inline] pub const fn get_sync_trig(v: u32) -> u32 { (v >> 4) & 0x1 }
    #[inline] pub const fn set_sync_trig(reg: u32, v: u32) -> u32 { (reg & !0x10) | ((v & 0x1) << 4) }
}

/// Register `TR_POWER` @ `0x8` — Atomic T/R module rail enables
/// ```text
/// +--------+-------+--------+
/// | [31:8] | [7:4] | [3:0]  |
/// +--------+-------+--------+
/// |  rsvd  | PA_EN | LNA_EN |
/// |   --   |  RW   |   RW   |
/// +--------+-------+--------+
/// ```
pub mod reg_tr_power {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0xF;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LNA_EN_LSB: u32 = 0;
    pub const LNA_EN_MASK: u32 = 0xF;
    #[inline] pub const fn get_lna_en(v: u32) -> u32 { (v >> 0) & 0xF }
    #[inline] pub const fn set_lna_en(reg: u32, v: u32) -> u32 { (reg & !0xF) | ((v & 0xF) << 0) }
    pub const PA_EN_LSB: u32 = 4;
    pub const PA_EN_MASK: u32 = 0xF0;
    #[inline] pub const fn get_pa_en(v: u32) -> u32 { (v >> 4) & 0xF }
    #[inline] pub const fn set_pa_en(reg: u32, v: u32) -> u32 { (reg & !0xF0) | ((v & 0xF) << 4) }
}

/// Register `DAC_CTRL` @ `0xC` — Calibrated Unipolar Bias & Bipolar Steering DACs
/// ```text
/// +-------------+---------+------------+
/// |   [31:16]   | [15:12] |   [11:0]   |
/// +-------------+---------+------------+
/// |   VSTEER    |  rsvd   |   VBIAS    |
/// | RW -10..10V |   --    | RW 0..3.3V |
/// +-------------+---------+------------+
/// ```
pub mod reg_dac_ctrl {
    pub const OFFSET: usize = 0xC;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const VBIAS_LSB: u32 = 0;
    pub const VBIAS_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_vbias(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_vbias(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    #[inline] pub fn vbias_to_v(raw: u32) -> f64 { (((raw as u64) & 0xFFFu64) as f64) * (0.00080586080586080586f64) + (0f64) }
    #[inline] pub fn vbias_from_v(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (3.2999999999999998f64) { 3.2999999999999998f64 } else { val }; let sc = (c - (0f64)) / (0.00080586080586080586f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4095.0 { return 0xFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFu64) as u32
    }
    pub const VSTEER_LSB: u32 = 16;
    pub const VSTEER_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_vsteer(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_vsteer(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
    #[inline] pub fn vsteer_to_v(raw: u32) -> f64 { let u = (raw as u64) & 0xFFFFu64; let s = if (u & (1u64 << 15)) != 0 { (u | !0xFFFFu64) as i64 } else { u as i64 }; (s as f64) * (0.00030518043793392844f64) + (0.00015259021896696368f64) }
    #[inline] pub fn vsteer_from_v(val: f64) -> u32 { let c = if val < (-10f64) { -10f64 } else if val > (10f64) { 10f64 } else { val }; let sc = (c - (0.00015259021896696368f64)) / (0.00030518043793392844f64);
        if sc <= -32768.0 { return 0x8000; }
        if sc >= 32767.0 { return 0x7FFF; }
        let whole = sc as i64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else if fraction <= -0.5 { -1 } else { 0 };
        ((q as u64) & 0xFFFFu64) as u32
    }
}

/// Register `TEMP_SNS` @ `0x10` — Non-linear NTC PA Thermistor Calibration Register
/// ```text
/// +---------+--------------+
/// | [31:12] |    [11:0]    |
/// +---------+--------------+
/// |  rsvd   |   PA_TEMP    |
/// |   --    | RW -40..125C |
/// +---------+--------------+
/// ```
pub mod reg_temp_sns {
    pub const OFFSET: usize = 0x10;
    pub const RESET: u32 = 0x800;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PA_TEMP_LSB: u32 = 0;
    pub const PA_TEMP_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_pa_temp(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_pa_temp(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    const PA_TEMP_RAW: [u64; 4] = [0x0u64, 0x400u64, 0x800u64, 0xFFFu64];
    const PA_TEMP_PHYS: [f64; 4] = [-40.0, 0.0, 25.0, 125.0];
    pub fn pa_temp_to_c(raw: u32) -> f64 {
        let (x, y) = (&PA_TEMP_RAW, &PA_TEMP_PHYS);
        let r = raw as u64 & 0xFFFu64;
        if r <= x[0] { return y[0]; }
        for i in 1..x.len() {
            if r == x[i] { return y[i]; }
            if r < x[i] {
                let t = (r - x[i-1]) as f64 / (x[i] - x[i-1]) as f64;
                return y[i-1] + t * (y[i] - y[i-1]);
            }
        }
        y[y.len()-1]
    }
    pub fn pa_temp_from_c(v: f64) -> u32 {
        let (x, y) = (&PA_TEMP_RAW, &PA_TEMP_PHYS);
        let inc = y[1] > y[0];
        if v == y[0] || (v < y[0]) == inc { return x[0] as u32; }
        for i in 1..x.len() {
            if v == y[i] { return x[i] as u32; }
            if (v < y[i]) == inc {
                let t = (v - y[i-1]) / (y[i] - y[i-1]);
                let sc = x[i-1] as f64 + t * (x[i] - x[i-1]) as f64;
                let whole = sc as u64;
                return whole.saturating_add(u64::from(sc - whole as f64 >= 0.5)).min(x[i]) as u32;
            }
        }
        x[x.len()-1] as u32
    }
}

/// Register `CH0_PHASE_GAIN` @ `0x20` — Element phase shifter & attenuator (CH[0])
/// ```text
/// +---------+--------+--------------+--------------+
/// | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
/// +---------+--------+--------------+--------------+
/// |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
/// |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
/// +---------+--------+--------------+--------------+
/// ```
pub mod reg_ch0_phase_gain {
    pub const OFFSET: usize = 0x20;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PHASE_DEG_LSB: u32 = 0;
    pub const PHASE_DEG_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_phase_deg(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_phase_deg(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    #[inline] pub fn phase_deg_to_deg(raw: u32) -> f64 { (((raw as u64) & 0xFFFu64) as f64) * (0.10000000000000001f64) + (0f64) }
    #[inline] pub fn phase_deg_from_deg(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (360f64) { 360f64 } else { val }; let sc = (c - (0f64)) / (0.10000000000000001f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4095.0 { return 0xFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFu64) as u32
    }
    pub const ATTEN_DB_LSB: u32 = 12;
    pub const ATTEN_DB_MASK: u32 = 0xFF000;
    #[inline] pub const fn get_atten_db(v: u32) -> u32 { (v >> 12) & 0xFF }
    #[inline] pub const fn set_atten_db(reg: u32, v: u32) -> u32 { (reg & !0xFF000) | ((v & 0xFF) << 12) }
    #[inline] pub fn atten_db_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.5f64) + (0f64) }
    #[inline] pub fn atten_db_from_db(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (63.5f64) { 63.5f64 } else { val }; let sc = (c - (0f64)) / (0.5f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
    pub const ACTIVE_LSB: u32 = 20;
    pub const ACTIVE_MASK: u32 = 0x100000;
    #[inline] pub const fn get_active(v: u32) -> u32 { (v >> 20) & 0x1 }
    #[inline] pub const fn set_active(reg: u32, v: u32) -> u32 { (reg & !0x100000) | ((v & 0x1) << 20) }
}

/// Register `CH0_RSSI` @ `0x24` — Element live RSSI detector (CH[0])
/// ```text
/// +---------+----------------+
/// | [31:16] |     [15:0]     |
/// +---------+----------------+
/// |  rsvd   |    RSSI_RAW    |
/// |   --    | RO 0..655.4dBm |
/// +---------+----------------+
/// ```
pub mod reg_ch0_rssi {
    pub const OFFSET: usize = 0x24;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const RSSI_RAW_LSB: u32 = 0;
    pub const RSSI_RAW_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_rssi_raw(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_rssi_raw(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    #[inline] pub fn rssi_raw_to_dbm(raw: u32) -> f64 { (((raw as u64) & 0xFFFFu64) as f64) * (0.01f64) + (0f64) }
    #[inline] pub fn rssi_raw_from_dbm(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (655.35000000000002f64) { 655.35000000000002f64 } else { val }; let sc = (c - (0f64)) / (0.01f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 65535.0 { return 0xFFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFFu64) as u32
    }
}

/// Register `CH1_PHASE_GAIN` @ `0x30` — Element phase shifter & attenuator (CH[1])
/// ```text
/// +---------+--------+--------------+--------------+
/// | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
/// +---------+--------+--------------+--------------+
/// |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
/// |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
/// +---------+--------+--------------+--------------+
/// ```
pub mod reg_ch1_phase_gain {
    pub const OFFSET: usize = 0x30;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PHASE_DEG_LSB: u32 = 0;
    pub const PHASE_DEG_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_phase_deg(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_phase_deg(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    #[inline] pub fn phase_deg_to_deg(raw: u32) -> f64 { (((raw as u64) & 0xFFFu64) as f64) * (0.10000000000000001f64) + (0f64) }
    #[inline] pub fn phase_deg_from_deg(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (360f64) { 360f64 } else { val }; let sc = (c - (0f64)) / (0.10000000000000001f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4095.0 { return 0xFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFu64) as u32
    }
    pub const ATTEN_DB_LSB: u32 = 12;
    pub const ATTEN_DB_MASK: u32 = 0xFF000;
    #[inline] pub const fn get_atten_db(v: u32) -> u32 { (v >> 12) & 0xFF }
    #[inline] pub const fn set_atten_db(reg: u32, v: u32) -> u32 { (reg & !0xFF000) | ((v & 0xFF) << 12) }
    #[inline] pub fn atten_db_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.5f64) + (0f64) }
    #[inline] pub fn atten_db_from_db(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (63.5f64) { 63.5f64 } else { val }; let sc = (c - (0f64)) / (0.5f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
    pub const ACTIVE_LSB: u32 = 20;
    pub const ACTIVE_MASK: u32 = 0x100000;
    #[inline] pub const fn get_active(v: u32) -> u32 { (v >> 20) & 0x1 }
    #[inline] pub const fn set_active(reg: u32, v: u32) -> u32 { (reg & !0x100000) | ((v & 0x1) << 20) }
}

/// Register `CH1_RSSI` @ `0x34` — Element live RSSI detector (CH[1])
/// ```text
/// +---------+----------------+
/// | [31:16] |     [15:0]     |
/// +---------+----------------+
/// |  rsvd   |    RSSI_RAW    |
/// |   --    | RO 0..655.4dBm |
/// +---------+----------------+
/// ```
pub mod reg_ch1_rssi {
    pub const OFFSET: usize = 0x34;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const RSSI_RAW_LSB: u32 = 0;
    pub const RSSI_RAW_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_rssi_raw(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_rssi_raw(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    #[inline] pub fn rssi_raw_to_dbm(raw: u32) -> f64 { (((raw as u64) & 0xFFFFu64) as f64) * (0.01f64) + (0f64) }
    #[inline] pub fn rssi_raw_from_dbm(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (655.35000000000002f64) { 655.35000000000002f64 } else { val }; let sc = (c - (0f64)) / (0.01f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 65535.0 { return 0xFFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFFu64) as u32
    }
}

/// Register `CH2_PHASE_GAIN` @ `0x40` — Element phase shifter & attenuator (CH[2])
/// ```text
/// +---------+--------+--------------+--------------+
/// | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
/// +---------+--------+--------------+--------------+
/// |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
/// |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
/// +---------+--------+--------------+--------------+
/// ```
pub mod reg_ch2_phase_gain {
    pub const OFFSET: usize = 0x40;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PHASE_DEG_LSB: u32 = 0;
    pub const PHASE_DEG_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_phase_deg(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_phase_deg(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    #[inline] pub fn phase_deg_to_deg(raw: u32) -> f64 { (((raw as u64) & 0xFFFu64) as f64) * (0.10000000000000001f64) + (0f64) }
    #[inline] pub fn phase_deg_from_deg(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (360f64) { 360f64 } else { val }; let sc = (c - (0f64)) / (0.10000000000000001f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4095.0 { return 0xFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFu64) as u32
    }
    pub const ATTEN_DB_LSB: u32 = 12;
    pub const ATTEN_DB_MASK: u32 = 0xFF000;
    #[inline] pub const fn get_atten_db(v: u32) -> u32 { (v >> 12) & 0xFF }
    #[inline] pub const fn set_atten_db(reg: u32, v: u32) -> u32 { (reg & !0xFF000) | ((v & 0xFF) << 12) }
    #[inline] pub fn atten_db_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.5f64) + (0f64) }
    #[inline] pub fn atten_db_from_db(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (63.5f64) { 63.5f64 } else { val }; let sc = (c - (0f64)) / (0.5f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
    pub const ACTIVE_LSB: u32 = 20;
    pub const ACTIVE_MASK: u32 = 0x100000;
    #[inline] pub const fn get_active(v: u32) -> u32 { (v >> 20) & 0x1 }
    #[inline] pub const fn set_active(reg: u32, v: u32) -> u32 { (reg & !0x100000) | ((v & 0x1) << 20) }
}

/// Register `CH2_RSSI` @ `0x44` — Element live RSSI detector (CH[2])
/// ```text
/// +---------+----------------+
/// | [31:16] |     [15:0]     |
/// +---------+----------------+
/// |  rsvd   |    RSSI_RAW    |
/// |   --    | RO 0..655.4dBm |
/// +---------+----------------+
/// ```
pub mod reg_ch2_rssi {
    pub const OFFSET: usize = 0x44;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const RSSI_RAW_LSB: u32 = 0;
    pub const RSSI_RAW_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_rssi_raw(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_rssi_raw(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    #[inline] pub fn rssi_raw_to_dbm(raw: u32) -> f64 { (((raw as u64) & 0xFFFFu64) as f64) * (0.01f64) + (0f64) }
    #[inline] pub fn rssi_raw_from_dbm(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (655.35000000000002f64) { 655.35000000000002f64 } else { val }; let sc = (c - (0f64)) / (0.01f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 65535.0 { return 0xFFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFFu64) as u32
    }
}

/// Register `CH3_PHASE_GAIN` @ `0x50` — Element phase shifter & attenuator (CH[3])
/// ```text
/// +---------+--------+--------------+--------------+
/// | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
/// +---------+--------+--------------+--------------+
/// |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
/// |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
/// +---------+--------+--------------+--------------+
/// ```
pub mod reg_ch3_phase_gain {
    pub const OFFSET: usize = 0x50;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PHASE_DEG_LSB: u32 = 0;
    pub const PHASE_DEG_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_phase_deg(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_phase_deg(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
    #[inline] pub fn phase_deg_to_deg(raw: u32) -> f64 { (((raw as u64) & 0xFFFu64) as f64) * (0.10000000000000001f64) + (0f64) }
    #[inline] pub fn phase_deg_from_deg(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (360f64) { 360f64 } else { val }; let sc = (c - (0f64)) / (0.10000000000000001f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 4095.0 { return 0xFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFu64) as u32
    }
    pub const ATTEN_DB_LSB: u32 = 12;
    pub const ATTEN_DB_MASK: u32 = 0xFF000;
    #[inline] pub const fn get_atten_db(v: u32) -> u32 { (v >> 12) & 0xFF }
    #[inline] pub const fn set_atten_db(reg: u32, v: u32) -> u32 { (reg & !0xFF000) | ((v & 0xFF) << 12) }
    #[inline] pub fn atten_db_to_db(raw: u32) -> f64 { (((raw as u64) & 0xFFu64) as f64) * (0.5f64) + (0f64) }
    #[inline] pub fn atten_db_from_db(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (63.5f64) { 63.5f64 } else { val }; let sc = (c - (0f64)) / (0.5f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 255.0 { return 0xFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFu64) as u32
    }
    pub const ACTIVE_LSB: u32 = 20;
    pub const ACTIVE_MASK: u32 = 0x100000;
    #[inline] pub const fn get_active(v: u32) -> u32 { (v >> 20) & 0x1 }
    #[inline] pub const fn set_active(reg: u32, v: u32) -> u32 { (reg & !0x100000) | ((v & 0x1) << 20) }
}

/// Register `CH3_RSSI` @ `0x54` — Element live RSSI detector (CH[3])
/// ```text
/// +---------+----------------+
/// | [31:16] |     [15:0]     |
/// +---------+----------------+
/// |  rsvd   |    RSSI_RAW    |
/// |   --    | RO 0..655.4dBm |
/// +---------+----------------+
/// ```
pub mod reg_ch3_rssi {
    pub const OFFSET: usize = 0x54;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const RSSI_RAW_LSB: u32 = 0;
    pub const RSSI_RAW_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_rssi_raw(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_rssi_raw(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    #[inline] pub fn rssi_raw_to_dbm(raw: u32) -> f64 { (((raw as u64) & 0xFFFFu64) as f64) * (0.01f64) + (0f64) }
    #[inline] pub fn rssi_raw_from_dbm(val: f64) -> u32 { let c = if val < (0f64) { 0f64 } else if val > (655.35000000000002f64) { 655.35000000000002f64 } else { val }; let sc = (c - (0f64)) / (0.01f64);
        if sc <= 0.0 { return 0x0; }
        if sc >= 65535.0 { return 0xFFFF; }
        let whole = sc as u64;
        let fraction = sc - whole as f64;
        let q = whole + if fraction >= 0.5 { 1 } else { 0 };
        ((q as u64) & 0xFFFFu64) as u32
    }
}

/// Register `BEAM_WEIGHT_LUT` @ `0x80` — 16-word complex beam-steering weight table
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |  DATA  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_beam_weight_lut {
    pub const OFFSET: usize = 0x80;
    pub const RESET: u32 = 0x0;
    pub const DEPTH: usize = 16;
    pub const DATA_LSB: u32 = 0;
    pub const DATA_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_data(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_data(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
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
    pub const RESET: u32 = 0xF7498B30;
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
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
