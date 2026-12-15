//! Auto-generated `#![no_std]` Rust Register HAL for `sensor_hub`.
//! Version: 1.0.0 | Schema Hash: 0x3943EEB6 | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0x3943EEB6;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `CTRL` @ `0x0` — Main sensor hub control with parity check enabled
/// ```text
/// +--------+------+-------+--------+
/// | [31:5] | [4]  | [3:1] |  [0]   |
/// +--------+------+-------+--------+
/// |  rsvd  | TRIG |  OSR  | ENABLE |
/// |   --   | W1P  |  RW   |   RW   |
/// +--------+------+-------+--------+
/// ```
pub mod reg_ctrl {
    pub const OFFSET: usize = 0x0;
    pub const RESET: u32 = 0x4;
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
    pub const OSR_LSB: u32 = 1;
    pub const OSR_MASK: u32 = 0xE;
    #[inline] pub const fn get_osr(v: u32) -> u32 { (v >> 1) & 0x7 }
    #[inline] pub const fn set_osr(reg: u32, v: u32) -> u32 { (reg & !0xE) | ((v & 0x7) << 1) }
    pub const TRIG_LSB: u32 = 4;
    pub const TRIG_MASK: u32 = 0x10;
    #[inline] pub const fn get_trig(v: u32) -> u32 { (v >> 4) & 0x1 }
    #[inline] pub const fn set_trig(reg: u32, v: u32) -> u32 { (reg & !0x10) | ((v & 0x1) << 4) }
}

/// Register `CAL_COEFF` @ `0x4` — SECDED protected calibration factor
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |  GAIN  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_cal_coeff {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x10000;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const GAIN_LSB: u32 = 0;
    pub const GAIN_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_gain(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_gain(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `IRQ_STAT` @ `0x8` — Write-1-to-clear interrupt flags
/// ```text
/// +--------+----------+----------+
/// | [31:2] |   [1]    |   [0]    |
/// +--------+----------+----------+
/// |  rsvd  | OVERFLOW | DATA_RDY |
/// |   --   |   W1C    |   W1C    |
/// +--------+----------+----------+
/// ```
pub mod reg_irq_stat {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const DATA_RDY_LSB: u32 = 0;
    pub const DATA_RDY_MASK: u32 = 0x1;
    #[inline] pub const fn get_data_rdy(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_data_rdy(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const OVERFLOW_LSB: u32 = 1;
    pub const OVERFLOW_MASK: u32 = 0x2;
    #[inline] pub const fn get_overflow(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_overflow(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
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
