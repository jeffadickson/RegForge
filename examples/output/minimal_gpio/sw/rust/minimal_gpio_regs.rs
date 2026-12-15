//! Auto-generated `#![no_std]` Rust Register HAL for `minimal_gpio`.
//! Version: 1.0.0 | Schema Hash: 0xC2D95A5F | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0xC2D95A5F;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `GPIO_OUT` @ `0x0` — Atomic GPIO Output Register (upper 16 bits = write enable mask for lower 16 bits)
/// ```text
/// +---------+--------+
/// | [31:16] | [15:0] |
/// +---------+--------+
/// |  rsvd   |  PINS  |
/// |   --    |   RW   |
/// +---------+--------+
/// ```
pub mod reg_gpio_out {
    pub const OFFSET: usize = 0x0;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PINS_LSB: u32 = 0;
    pub const PINS_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_pins(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_pins(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
}

/// Register `GPIO_DIR` @ `0x4` — GPIO Direction Control (1 = output, 0 = input)
/// ```text
/// +---------+--------+
/// | [31:16] | [15:0] |
/// +---------+--------+
/// |  rsvd   |  DIR   |
/// |   --    |   RW   |
/// +---------+--------+
/// ```
pub mod reg_gpio_dir {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0xFF;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const DIR_LSB: u32 = 0;
    pub const DIR_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_dir(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_dir(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
}

/// Register `GPIO_IN` @ `0x8` — Live GPIO Input Pin State
/// ```text
/// +---------+--------+
/// | [31:16] | [15:0] |
/// +---------+--------+
/// |  rsvd   |  PINS  |
/// |   --    |   RO   |
/// +---------+--------+
/// ```
pub mod reg_gpio_in {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const PINS_LSB: u32 = 0;
    pub const PINS_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_pins(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_pins(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
}

/// Register `PWM_CFG` @ `0xC` — PWM Period & Duty Cycle
/// ```text
/// +---------+--------+-------+--------+
/// | [31:16] | [15:8] | [7:1] |  [0]   |
/// +---------+--------+-------+--------+
/// | PERIOD  |  DUTY  | rsvd  | ENABLE |
/// |   RW    |   RW   |  --   |   RW   |
/// +---------+--------+-------+--------+
/// ```
pub mod reg_pwm_cfg {
    pub const OFFSET: usize = 0xC;
    pub const RESET: u32 = 0x3FF8000;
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
    pub const DUTY_LSB: u32 = 8;
    pub const DUTY_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_duty(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_duty(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
    pub const PERIOD_LSB: u32 = 16;
    pub const PERIOD_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_period(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_period(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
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
