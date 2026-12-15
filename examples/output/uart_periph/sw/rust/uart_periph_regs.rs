//! Auto-generated `#![no_std]` Rust Register HAL for `uart_periph`.
//! Version: 1.0.0 | Schema Hash: 0xACA6297F | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0xACA6297F;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `CTRL` @ `0x0` — UART control register (TMR hardened)
/// ```text
/// +--------+-------------+-------+-------+
/// | [31:4] |    [3:2]    |  [1]  |  [0]  |
/// +--------+-------------+-------+-------+
/// |  rsvd  | PARITY_MODE | RX_EN | TX_EN |
/// |   --   |     RW      |  RW   |  RW   |
/// +--------+-------------+-------+-------+
/// ```
pub mod reg_ctrl {
    pub const OFFSET: usize = 0x0;
    pub const RESET: u32 = 0x3;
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
    pub const RX_EN_LSB: u32 = 1;
    pub const RX_EN_MASK: u32 = 0x2;
    #[inline] pub const fn get_rx_en(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_rx_en(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const PARITY_MODE_LSB: u32 = 2;
    pub const PARITY_MODE_MASK: u32 = 0xC;
    #[inline] pub const fn get_parity_mode(v: u32) -> u32 { (v >> 2) & 0x3 }
    #[inline] pub const fn set_parity_mode(reg: u32, v: u32) -> u32 { (reg & !0xC) | ((v & 0x3) << 2) }
}

/// Register `BAUD_DIV` @ `0x4` — Baud rate clock divisor
/// ```text
/// +---------+--------+
/// | [31:16] | [15:0] |
/// +---------+--------+
/// |  rsvd   |  DIV   |
/// |   --    |   RW   |
/// +---------+--------+
/// ```
pub mod reg_baud_div {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x1B2;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const DIV_LSB: u32 = 0;
    pub const DIV_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_div(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_div(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
}

/// Register `STATUS` @ `0x8` — Live UART status flags
/// ```text
/// +--------+-----------+----------+---------+
/// | [31:3] |    [2]    |   [1]    |   [0]   |
/// +--------+-----------+----------+---------+
/// |  rsvd  | FRAME_ERR | RX_VALID | TX_FULL |
/// |   --   |    W1C    |    RO    |   RO    |
/// +--------+-----------+----------+---------+
/// ```
pub mod reg_status {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const TX_FULL_LSB: u32 = 0;
    pub const TX_FULL_MASK: u32 = 0x1;
    #[inline] pub const fn get_tx_full(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_tx_full(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const RX_VALID_LSB: u32 = 1;
    pub const RX_VALID_MASK: u32 = 0x2;
    #[inline] pub const fn get_rx_valid(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_rx_valid(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const FRAME_ERR_LSB: u32 = 2;
    pub const FRAME_ERR_MASK: u32 = 0x4;
    #[inline] pub const fn get_frame_err(v: u32) -> u32 { (v >> 2) & 0x1 }
    #[inline] pub const fn set_frame_err(reg: u32, v: u32) -> u32 { (reg & !0x4) | ((v & 0x1) << 2) }
}

/// Register `RF_MAGIC_ID` @ `0xC` — RegForge constant identification word ('RFG1' = 0x52464731).
/// ```text
/// +---------+
/// | [31:0]  |
/// +---------+
/// |  MAGIC  |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_magic_id {
    pub const OFFSET: usize = 0xC;
    pub const RESET: u32 = 0x52464731;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const MAGIC_LSB: u32 = 0;
    pub const MAGIC_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_magic(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_magic(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_SCHEMA_HASH` @ `0x10` — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
/// ```text
/// +---------+
/// | [31:0]  |
/// +---------+
/// |  HASH   |
/// | ROCONST |
/// +---------+
/// ```
pub mod reg_rf_schema_hash {
    pub const OFFSET: usize = 0x10;
    pub const RESET: u32 = 0xACA6297F;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const HASH_LSB: u32 = 0;
    pub const HASH_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_hash(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_hash(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_HEALTH_FLAGS` @ `0x14` — Sticky hardware safety & security fault flags (write 1 to clear).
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
    pub const OFFSET: usize = 0x14;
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

/// Register `RF_FAULT_ADDR` @ `0x18` — Address offset of the most recent detected hardening, lock, or decode fault.
/// ```text
/// +--------+-------+
/// | [31:8] | [7:0] |
/// +--------+-------+
/// |  rsvd  | ADDR  |
/// |   --   |  RO   |
/// +--------+-------+
/// ```
pub mod reg_rf_fault_addr {
    pub const OFFSET: usize = 0x18;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const ADDR_LSB: u32 = 0;
    pub const ADDR_MASK: u32 = 0xFF;
    #[inline] pub const fn get_addr(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_addr(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
}

/// Register `RF_ERR_COUNTERS` @ `0x1C` — Saturating 8-bit SEU & hardening event counters (write any value to clear).
/// ```text
/// +---------+----------------+----------------+------------+
/// | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
/// +---------+----------------+----------------+------------+
/// | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
/// |   RO    |       RO       |       RO       |     RO     |
/// +---------+----------------+----------------+------------+
/// ```
pub mod reg_rf_err_counters {
    pub const OFFSET: usize = 0x1C;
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

/// Register `RF_SEC_COUNTERS` @ `0x20` — Saturating 8-bit security & bus integrity counters.
/// ```text
/// +---------+-------------+----------------+--------------+
/// | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
/// +---------+-------------+----------------+--------------+
/// |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
/// |   --    |     RO      |       RO       |      RO      |
/// +---------+-------------+----------------+--------------+
/// ```
pub mod reg_rf_sec_counters {
    pub const OFFSET: usize = 0x20;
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

/// Register `RF_SCRUB_CTRL` @ `0x24` — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
/// ```text
/// +---------+-----------+-------+---------------+-------------+----------+
/// | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
/// |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
/// +---------+-----------+-------+---------------+-------------+----------+
/// ```
pub mod reg_rf_scrub_ctrl {
    pub const OFFSET: usize = 0x24;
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
