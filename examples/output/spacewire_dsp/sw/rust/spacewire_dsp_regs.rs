//! Auto-generated `#![no_std]` Rust Register HAL for `spacewire_dsp`.
//! Version: 2.0.0 | Schema Hash: 0x3FD47C99 | Width: 32-bit (Big)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0x3FD47C99;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `LINK_LOCK` @ `0x0` — SpaceWire Link Control (MSB0: bit 0 is physical bit 31!)
/// ```text
/// +---------------+
/// |    [31:0]     |
/// +---------------+
/// | KEY_OR_STATUS |
/// |      RW       |
/// +---------------+
/// ```
pub mod reg_link_lock {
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

/// Register `LINK_CTRL` @ `0x4` — 
/// ```text
/// +------------+------------+----------+---------+---------+---------+
/// |    [31]    |    [30]    |   [29]   | [28:24] | [23:16] | [15:0]  |
/// +------------+------------+----------+---------+---------+---------+
/// | LINK_START | AUTO_START | LINK_DIS |  rsvd   | TX_DIV  | PKT_TAG |
/// |     RW     |     RW     |    RW    |   --    |   RW    |   RW    |
/// +------------+------------+----------+---------+---------+---------+
/// ```
pub mod reg_link_ctrl {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x400A1234;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const PKT_TAG_LSB: u32 = 0;
    pub const PKT_TAG_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_pkt_tag(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_pkt_tag(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const TX_DIV_LSB: u32 = 16;
    pub const TX_DIV_MASK: u32 = 0xFF0000;
    #[inline] pub const fn get_tx_div(v: u32) -> u32 { (v >> 16) & 0xFF }
    #[inline] pub const fn set_tx_div(reg: u32, v: u32) -> u32 { (reg & !0xFF0000) | ((v & 0xFF) << 16) }
    pub const LINK_DIS_LSB: u32 = 29;
    pub const LINK_DIS_MASK: u32 = 0x20000000;
    #[inline] pub const fn get_link_dis(v: u32) -> u32 { (v >> 29) & 0x1 }
    #[inline] pub const fn set_link_dis(reg: u32, v: u32) -> u32 { (reg & !0x20000000) | ((v & 0x1) << 29) }
    pub const AUTO_START_LSB: u32 = 30;
    pub const AUTO_START_MASK: u32 = 0x40000000;
    #[inline] pub const fn get_auto_start(v: u32) -> u32 { (v >> 30) & 0x1 }
    #[inline] pub const fn set_auto_start(reg: u32, v: u32) -> u32 { (reg & !0x40000000) | ((v & 0x1) << 30) }
    pub const LINK_START_LSB: u32 = 31;
    pub const LINK_START_MASK: u32 = 0x80000000;
    #[inline] pub const fn get_link_start(v: u32) -> u32 { (v >> 31) & 0x1 }
    #[inline] pub const fn set_link_start(reg: u32, v: u32) -> u32 { (reg & !0x80000000) | ((v & 0x1) << 31) }
}

/// Register `ROUTE_KEY` @ `0x8` — Hsiao SECDED Protected SpaceWire Logical Routing Key
/// ```text
/// +----------+
/// |  [31:0]  |
/// +----------+
/// | KEY_WORD |
/// |    RW    |
/// +----------+
/// ```
pub mod reg_route_key {
    pub const OFFSET: usize = 0x8;
    pub const RESET: u32 = 0xABCD0102;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const KEY_WORD_LSB: u32 = 0;
    pub const KEY_WORD_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_key_word(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_key_word(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `LINK_STATUS` @ `0xC` — Link Status Register
/// ```text
/// +---------+--------+--------+---------+
/// | [31:28] |  [27]  | [26:8] |  [7:0]  |
/// +---------+--------+--------+---------+
/// |  STATE  | RX_ERR |  rsvd  | TX_CRED |
/// |   RO    |  W1C   |   --   |   RO    |
/// +---------+--------+--------+---------+
/// ```
pub mod reg_link_status {
    pub const OFFSET: usize = 0xC;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const TX_CRED_LSB: u32 = 0;
    pub const TX_CRED_MASK: u32 = 0xFF;
    #[inline] pub const fn get_tx_cred(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_tx_cred(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
    pub const RX_ERR_LSB: u32 = 27;
    pub const RX_ERR_MASK: u32 = 0x8000000;
    #[inline] pub const fn get_rx_err(v: u32) -> u32 { (v >> 27) & 0x1 }
    #[inline] pub const fn set_rx_err(reg: u32, v: u32) -> u32 { (reg & !0x8000000) | ((v & 0x1) << 27) }
    pub const STATE_LSB: u32 = 28;
    pub const STATE_MASK: u32 = 0xF0000000;
    #[inline] pub const fn get_state(v: u32) -> u32 { (v >> 28) & 0xF }
    #[inline] pub const fn set_state(reg: u32, v: u32) -> u32 { (reg & !0xF0000000) | ((v & 0xF) << 28) }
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
    pub const RESET: u32 = 0x3FD47C99;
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
    value.swap_bytes()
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
