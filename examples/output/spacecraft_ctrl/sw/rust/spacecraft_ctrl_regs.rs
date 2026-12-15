//! Auto-generated `#![no_std]` Rust Register HAL for `spacecraft_ctrl`.
//! Version: 1.2.0 | Schema Hash: 0xA8F048DA | Width: 32-bit (Little)
//! Register modules use logical words. Device raw methods transfer unchanged Little bus words.
#![allow(dead_code, non_camel_case_types)]

pub const MAGIC_ID: u32 = 0x52464731;
pub const SCHEMA_HASH: u32 = 0xA8F048DA;
pub const DATA_WIDTH: usize = 32;
pub const DATA_MASK: u32 = 0xFFFFFFFF;
pub const ADDR_STRIDE: usize = 4;

/// Register `FLIGHT_LOCK` @ `0x0` — Two-step unlock sequence register (automatically re-locks after each protected write!)
/// ```text
/// +---------------+
/// |    [31:0]     |
/// +---------------+
/// | KEY_OR_STATUS |
/// |      RW       |
/// +---------------+
/// ```
pub mod reg_flight_lock {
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

/// Register `BOOT_CFG_LOCK` @ `0x4` — Write-once lock-until-reset register (OpenTitan REGWEN pattern for boot calibration)
/// ```text
/// +--------+----------+
/// | [31:1] |   [0]    |
/// +--------+----------+
/// |  rsvd  | UNLOCKED |
/// |   --   |    RW    |
/// +--------+----------+
/// ```
pub mod reg_boot_cfg_lock {
    pub const OFFSET: usize = 0x4;
    pub const RESET: u32 = 0x1;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const UNLOCKED_LSB: u32 = 0;
    pub const UNLOCKED_MASK: u32 = 0x1;
    #[inline] pub const fn get_unlocked(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_unlocked(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
}

/// Register `FLIGHT_CTRL` @ `0x10` — Triple-Modular-Redundant (TMR) + Auto-Scrub + Lock-Protected Flight Control Register
/// ```text
/// +---------+----------+-------+----------+----------+-------+
/// | [31:16] |  [15:8]  | [7:6] |   [5]    |   [4]    | [3:1] |
/// +---------+----------+-------+----------+----------+-------+
/// |  rsvd   | PWM_LIM  | rsvd  | SAFE_REQ | WDT_KICK | MODE  |
/// |   --    | RW (pct) |  --   |   W1S    |   W1P    |  RW   |
/// +---------+----------+-------+----------+----------+-------+
/// +--------+
/// |  [0]   |
/// +--------+
/// | ENABLE |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_flight_ctrl {
    pub const OFFSET: usize = 0x10;
    pub const RESET: u32 = 0x8000;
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
    pub const MODE_LSB: u32 = 1;
    pub const MODE_MASK: u32 = 0xE;
    #[inline] pub const fn get_mode(v: u32) -> u32 { (v >> 1) & 0x7 }
    #[inline] pub const fn set_mode(reg: u32, v: u32) -> u32 { (reg & !0xE) | ((v & 0x7) << 1) }
    pub const WDT_KICK_LSB: u32 = 4;
    pub const WDT_KICK_MASK: u32 = 0x10;
    #[inline] pub const fn get_wdt_kick(v: u32) -> u32 { (v >> 4) & 0x1 }
    #[inline] pub const fn set_wdt_kick(reg: u32, v: u32) -> u32 { (reg & !0x10) | ((v & 0x1) << 4) }
    pub const SAFE_REQ_LSB: u32 = 5;
    pub const SAFE_REQ_MASK: u32 = 0x20;
    #[inline] pub const fn get_safe_req(v: u32) -> u32 { (v >> 5) & 0x1 }
    #[inline] pub const fn set_safe_req(reg: u32, v: u32) -> u32 { (reg & !0x20) | ((v & 0x1) << 5) }
    pub const PWM_LIM_LSB: u32 = 8;
    pub const PWM_LIM_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_pwm_lim(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_pwm_lim(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
}

/// Register `NAV_GAIN` @ `0x14` — Hsiao (39,32) SECDED + Auto-Scrub Protected Navigation Proportional Gain
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |   KP   |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_nav_gain {
    pub const OFFSET: usize = 0x14;
    pub const RESET: u32 = 0x10000;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const KP_LSB: u32 = 0;
    pub const KP_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_kp(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_kp(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `ATTITUDE_REF` @ `0x18` — Hsiao (39,32) SECDED + Periodic Background Scrubbing Attitude Quaternion Scalar
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |   Q0   |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_attitude_ref {
    pub const OFFSET: usize = 0x18;
    pub const RESET: u32 = 0x40000000;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const Q0_LSB: u32 = 0;
    pub const Q0_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_q0(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_q0(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `SENSOR_CFG` @ `0x1C` — Even-Parity Checked Sensor Configuration (locked until reset by BOOT_CFG_LOCK)
/// ```text
/// +---------+----------+-----------+------------+
/// | [31:20] | [19:17]  |   [16]    |   [15:0]   |
/// +---------+----------+-----------+------------+
/// |  rsvd   | GAIN_SEL | FILTER_EN | SAMPLE_DIV |
/// |   --    |    RW    |    RW     |     RW     |
/// +---------+----------+-----------+------------+
/// ```
pub mod reg_sensor_cfg {
    pub const OFFSET: usize = 0x1C;
    pub const RESET: u32 = 0x50064;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const SAMPLE_DIV_LSB: u32 = 0;
    pub const SAMPLE_DIV_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_sample_div(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_sample_div(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const FILTER_EN_LSB: u32 = 16;
    pub const FILTER_EN_MASK: u32 = 0x10000;
    #[inline] pub const fn get_filter_en(v: u32) -> u32 { (v >> 16) & 0x1 }
    #[inline] pub const fn set_filter_en(reg: u32, v: u32) -> u32 { (reg & !0x10000) | ((v & 0x1) << 16) }
    pub const GAIN_SEL_LSB: u32 = 17;
    pub const GAIN_SEL_MASK: u32 = 0xE0000;
    #[inline] pub const fn get_gain_sel(v: u32) -> u32 { (v >> 17) & 0x7 }
    #[inline] pub const fn set_gain_sel(reg: u32, v: u32) -> u32 { (reg & !0xE0000) | ((v & 0x7) << 17) }
}

/// Register `PYRO_ARM` @ `0x20` — Shadowed Dual-Write Register (requires 2 identical consecutive writes to arm pyrotechnics)
/// ```text
/// +---------+--------+----------+
/// | [31:17] |  [16]  |  [15:0]  |
/// +---------+--------+----------+
/// |  rsvd   | ARM_EN | ARM_CODE |
/// |   --    |   RW   |    RW    |
/// +---------+--------+----------+
/// ```
pub mod reg_pyro_arm {
    pub const OFFSET: usize = 0x20;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
        device.write_raw(OFFSET, wire); // Commit the same staged word.
    }
    pub const ARM_CODE_LSB: u32 = 0;
    pub const ARM_CODE_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_arm_code(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_arm_code(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const ARM_EN_LSB: u32 = 16;
    pub const ARM_EN_MASK: u32 = 0x10000;
    #[inline] pub const fn get_arm_en(v: u32) -> u32 { (v >> 16) & 0x1 }
    #[inline] pub const fn set_arm_en(reg: u32, v: u32) -> u32 { (reg & !0x10000) | ((v & 0x1) << 16) }
}

/// Register `GPIO_ATOMIC` @ `0x24` — Atomic Upper-Half Write-Mask Register: bits [31:16] are single-cycle bit write-enables for [15:0]
/// ```text
/// +---------+--------+-----------+---------+
/// | [31:12] | [11:8] |   [7:4]   |  [3:0]  |
/// +---------+--------+-----------+---------+
/// |  rsvd   |  LEDS  | PWR_RAILS | HEATERS |
/// |   --    |   RW   |    RW     |   RW    |
/// +---------+--------+-----------+---------+
/// ```
pub mod reg_gpio_atomic {
    pub const OFFSET: usize = 0x24;
    pub const RESET: u32 = 0x530;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const HEATERS_LSB: u32 = 0;
    pub const HEATERS_MASK: u32 = 0xF;
    #[inline] pub const fn get_heaters(v: u32) -> u32 { (v >> 0) & 0xF }
    #[inline] pub const fn set_heaters(reg: u32, v: u32) -> u32 { (reg & !0xF) | ((v & 0xF) << 0) }
    pub const PWR_RAILS_LSB: u32 = 4;
    pub const PWR_RAILS_MASK: u32 = 0xF0;
    #[inline] pub const fn get_pwr_rails(v: u32) -> u32 { (v >> 4) & 0xF }
    #[inline] pub const fn set_pwr_rails(reg: u32, v: u32) -> u32 { (reg & !0xF0) | ((v & 0xF) << 4) }
    pub const LEDS_LSB: u32 = 8;
    pub const LEDS_MASK: u32 = 0xF00;
    #[inline] pub const fn get_leds(v: u32) -> u32 { (v >> 8) & 0xF }
    #[inline] pub const fn set_leds(reg: u32, v: u32) -> u32 { (reg & !0xF00) | ((v & 0xF) << 8) }
}

/// Register `ADC_CTRL` @ `0x30` — Cross-Clock-Domain (CDC) Control Register (bus_clk -> adc_clk via closed-loop MCP handshake)
/// ```text
/// +---------+----------+---------+-------+-------+
/// | [31:12] |  [11:8]  |  [7:4]  | [3:1] |  [0]  |
/// +---------+----------+---------+-------+-------+
/// |  rsvd   | AVG_LOG2 | CH_MASK | rsvd  | START |
/// |   --    |    RW    |   RW    |  --   |  RW   |
/// +---------+----------+---------+-------+-------+
/// ```
pub mod reg_adc_ctrl {
    pub const OFFSET: usize = 0x30;
    pub const RESET: u32 = 0x2F0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const START_LSB: u32 = 0;
    pub const START_MASK: u32 = 0x1;
    #[inline] pub const fn get_start(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_start(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const CH_MASK_LSB: u32 = 4;
    pub const CH_MASK_MASK: u32 = 0xF0;
    #[inline] pub const fn get_ch_mask(v: u32) -> u32 { (v >> 4) & 0xF }
    #[inline] pub const fn set_ch_mask(reg: u32, v: u32) -> u32 { (reg & !0xF0) | ((v & 0xF) << 4) }
    pub const AVG_LOG2_LSB: u32 = 8;
    pub const AVG_LOG2_MASK: u32 = 0xF00;
    #[inline] pub const fn get_avg_log2(v: u32) -> u32 { (v >> 8) & 0xF }
    #[inline] pub const fn set_avg_log2(reg: u32, v: u32) -> u32 { (reg & !0xF00) | ((v & 0xF) << 8) }
}

/// Register `ADC_SAMPLE_CNT` @ `0x34` — Cross-Clock-Domain (CDC) Gray-Code Counter Readback (adc_clk -> bus_clk)
/// ```text
/// +---------+--------+
/// | [31:16] | [15:0] |
/// +---------+--------+
/// |  rsvd   | COUNT  |
/// |   --    |   RO   |
/// +---------+--------+
/// ```
pub mod reg_adc_sample_cnt {
    pub const OFFSET: usize = 0x34;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const COUNT_LSB: u32 = 0;
    pub const COUNT_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_count(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_count(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
}

/// Register `RF_TRIGGER` @ `0x38` — Cross-Clock-Domain (CDC) Trigger Pulse (bus_clk -> rf_clk via closed-loop toggle pulse sync)
/// ```text
/// +--------+----------+----------+
/// | [31:2] |   [1]    |   [0]    |
/// +--------+----------+----------+
/// |  rsvd  | CAL_TRIG | TX_START |
/// |   --   |   W1P    |   W1P    |
/// +--------+----------+----------+
/// ```
pub mod reg_rf_trigger {
    pub const OFFSET: usize = 0x38;
    pub const RESET: u32 = 0x0;
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const TX_START_LSB: u32 = 0;
    pub const TX_START_MASK: u32 = 0x1;
    #[inline] pub const fn get_tx_start(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_tx_start(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const CAL_TRIG_LSB: u32 = 1;
    pub const CAL_TRIG_MASK: u32 = 0x2;
    #[inline] pub const fn get_cal_trig(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_cal_trig(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
}

/// Register `IRQ_STATUS` @ `0x3C` — Sticky Interrupt Status Register (HW sets, SW writes 1 to clear; aggregates into irq_o)
/// ```text
/// +--------+-----------+------------+-----------+----------+
/// | [31:4] |    [3]    |    [2]     |    [1]    |   [0]    |
/// +--------+-----------+------------+-----------+----------+
/// |  rsvd  | OVER_TEMP | WDT_EXPIRE | RF_LOCKED | ADC_DONE |
/// |   --   |    W1C    |    W1C     |    W1C    |   W1C    |
/// +--------+-----------+------------+-----------+----------+
/// ```
pub mod reg_irq_status {
    pub const OFFSET: usize = 0x3C;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const ADC_DONE_LSB: u32 = 0;
    pub const ADC_DONE_MASK: u32 = 0x1;
    #[inline] pub const fn get_adc_done(v: u32) -> u32 { (v >> 0) & 0x1 }
    #[inline] pub const fn set_adc_done(reg: u32, v: u32) -> u32 { (reg & !0x1) | ((v & 0x1) << 0) }
    pub const RF_LOCKED_LSB: u32 = 1;
    pub const RF_LOCKED_MASK: u32 = 0x2;
    #[inline] pub const fn get_rf_locked(v: u32) -> u32 { (v >> 1) & 0x1 }
    #[inline] pub const fn set_rf_locked(reg: u32, v: u32) -> u32 { (reg & !0x2) | ((v & 0x1) << 1) }
    pub const WDT_EXPIRE_LSB: u32 = 2;
    pub const WDT_EXPIRE_MASK: u32 = 0x4;
    #[inline] pub const fn get_wdt_expire(v: u32) -> u32 { (v >> 2) & 0x1 }
    #[inline] pub const fn set_wdt_expire(reg: u32, v: u32) -> u32 { (reg & !0x4) | ((v & 0x1) << 2) }
    pub const OVER_TEMP_LSB: u32 = 3;
    pub const OVER_TEMP_MASK: u32 = 0x8;
    #[inline] pub const fn get_over_temp(v: u32) -> u32 { (v >> 3) & 0x1 }
    #[inline] pub const fn set_over_temp(reg: u32, v: u32) -> u32 { (reg & !0x8) | ((v & 0x1) << 3) }
}

/// Register `CH_0_THRESHOLD` @ `0x40` — Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (CH[0])
/// ```text
/// +----------+---------+
/// | [31:16]  | [15:0]  |
/// +----------+---------+
/// | HIGH_LIM | LOW_LIM |
/// | RW (mV)  | RW (mV) |
/// +----------+---------+
/// ```
pub mod reg_ch_0_threshold {
    pub const OFFSET: usize = 0x40;
    pub const RESET: u32 = 0xFE000100;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LOW_LIM_LSB: u32 = 0;
    pub const LOW_LIM_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_low_lim(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_low_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const HIGH_LIM_LSB: u32 = 16;
    pub const HIGH_LIM_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_high_lim(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_high_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
}

/// Register `CH_1_THRESHOLD` @ `0x44` — Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (CH[1])
/// ```text
/// +----------+---------+
/// | [31:16]  | [15:0]  |
/// +----------+---------+
/// | HIGH_LIM | LOW_LIM |
/// | RW (mV)  | RW (mV) |
/// +----------+---------+
/// ```
pub mod reg_ch_1_threshold {
    pub const OFFSET: usize = 0x44;
    pub const RESET: u32 = 0xFE000100;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LOW_LIM_LSB: u32 = 0;
    pub const LOW_LIM_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_low_lim(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_low_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const HIGH_LIM_LSB: u32 = 16;
    pub const HIGH_LIM_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_high_lim(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_high_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
}

/// Register `CH_2_THRESHOLD` @ `0x48` — Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (CH[2])
/// ```text
/// +----------+---------+
/// | [31:16]  | [15:0]  |
/// +----------+---------+
/// | HIGH_LIM | LOW_LIM |
/// | RW (mV)  | RW (mV) |
/// +----------+---------+
/// ```
pub mod reg_ch_2_threshold {
    pub const OFFSET: usize = 0x48;
    pub const RESET: u32 = 0xFE000100;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LOW_LIM_LSB: u32 = 0;
    pub const LOW_LIM_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_low_lim(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_low_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const HIGH_LIM_LSB: u32 = 16;
    pub const HIGH_LIM_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_high_lim(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_high_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
}

/// Register `CH_3_THRESHOLD` @ `0x4C` — Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (CH[3])
/// ```text
/// +----------+---------+
/// | [31:16]  | [15:0]  |
/// +----------+---------+
/// | HIGH_LIM | LOW_LIM |
/// | RW (mV)  | RW (mV) |
/// +----------+---------+
/// ```
pub mod reg_ch_3_threshold {
    pub const OFFSET: usize = 0x4C;
    pub const RESET: u32 = 0xFE000100;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LOW_LIM_LSB: u32 = 0;
    pub const LOW_LIM_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_low_lim(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_low_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
    pub const HIGH_LIM_LSB: u32 = 16;
    pub const HIGH_LIM_MASK: u32 = 0xFFFF0000;
    #[inline] pub const fn get_high_lim(v: u32) -> u32 { (v >> 16) & 0xFFFF }
    #[inline] pub const fn set_high_lim(reg: u32, v: u32) -> u32 { (reg & !0xFFFF0000) | ((v & 0xFFFF) << 16) }
}

/// Register `TELEM_FIFO` @ `0x50` — External Hardware FIFO Window (direct bus pass-through to downstream telemetry FIFO)
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |  DATA  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_telem_fifo {
    pub const OFFSET: usize = 0x50;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const DATA_LSB: u32 = 0;
    pub const DATA_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_data(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_data(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_CMD_MBOX` @ `0x54` — Backpressured Ready/Valid CDC Bus Mailbox (bus_clk -> rf_clk; returns bus error if full)
/// ```text
/// +---------+--------+--------+
/// | [31:24] | [23:8] | [7:0]  |
/// +---------+--------+--------+
/// |  rsvd   |  ARG   | OPCODE |
/// |   --    |   RW   |   RW   |
/// +---------+--------+--------+
/// ```
pub mod reg_rf_cmd_mbox {
    pub const OFFSET: usize = 0x54;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const OPCODE_LSB: u32 = 0;
    pub const OPCODE_MASK: u32 = 0xFF;
    #[inline] pub const fn get_opcode(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_opcode(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
    pub const ARG_LSB: u32 = 8;
    pub const ARG_MASK: u32 = 0xFFFF00;
    #[inline] pub const fn get_arg(v: u32) -> u32 { (v >> 8) & 0xFFFF }
    #[inline] pub const fn set_arg(reg: u32, v: u32) -> u32 { (reg & !0xFFFF00) | ((v & 0xFFFF) << 8) }
}

/// Register `RF_PKT_HDR` @ `0x60` — Staging word 0: Packet header & destination ID
/// ```text
/// +---------+--------+--------+
/// | [31:16] | [15:8] | [7:0]  |
/// +---------+--------+--------+
/// |  rsvd   |  LEN   | DST_ID |
/// |   --    |   RW   |   RW   |
/// +---------+--------+--------+
/// ```
pub mod reg_rf_pkt_hdr {
    pub const OFFSET: usize = 0x60;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const DST_ID_LSB: u32 = 0;
    pub const DST_ID_MASK: u32 = 0xFF;
    #[inline] pub const fn get_dst_id(v: u32) -> u32 { (v >> 0) & 0xFF }
    #[inline] pub const fn set_dst_id(reg: u32, v: u32) -> u32 { (reg & !0xFF) | ((v & 0xFF) << 0) }
    pub const LEN_LSB: u32 = 8;
    pub const LEN_MASK: u32 = 0xFF00;
    #[inline] pub const fn get_len(v: u32) -> u32 { (v >> 8) & 0xFF }
    #[inline] pub const fn set_len(reg: u32, v: u32) -> u32 { (reg & !0xFF00) | ((v & 0xFF) << 8) }
}

/// Register `RF_PKT_DATA` @ `0x64` — Staging word 1: 32-bit payload data
/// ```text
/// +--------+
/// | [31:0] |
/// +--------+
/// |  WORD  |
/// |   RW   |
/// +--------+
/// ```
pub mod reg_rf_pkt_data {
    pub const OFFSET: usize = 0x64;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const WORD_LSB: u32 = 0;
    pub const WORD_MASK: u32 = 0xFFFFFFFF;
    #[inline] pub const fn get_word(v: u32) -> u32 { (v >> 0) & 0xFFFFFFFF }
    #[inline] pub const fn set_word(reg: u32, v: u32) -> u32 { (reg & !0xFFFFFFFF) | ((v & 0xFFFFFFFF) << 0) }
}

/// Register `RF_PKT_COMMIT` @ `0x68` — Commit register: Writing this launches all 3 words atomically across CDC!
/// ```text
/// +---------+------------+
/// | [31:16] |   [15:0]   |
/// +---------+------------+
/// |  rsvd   | LAUNCH_TAG |
/// |   --    |     RW     |
/// +---------+------------+
/// ```
pub mod reg_rf_pkt_commit {
    pub const OFFSET: usize = 0x68;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    /// Write a logical word including any required write-mask or command bits.
    #[inline] pub fn write(device: &super::Device, value: u32) {
        let wire = super::convert_order(value);
        device.write_raw(OFFSET, wire);
    }
    pub const LAUNCH_TAG_LSB: u32 = 0;
    pub const LAUNCH_TAG_MASK: u32 = 0xFFFF;
    #[inline] pub const fn get_launch_tag(v: u32) -> u32 { (v >> 0) & 0xFFFF }
    #[inline] pub const fn set_launch_tag(reg: u32, v: u32) -> u32 { (reg & !0xFFFF) | ((v & 0xFFFF) << 0) }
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
    pub const RESET: u32 = 0xA8F048DA;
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
/// +---------+--------+
/// | [31:12] | [11:0] |
/// +---------+--------+
/// |  rsvd   |  ADDR  |
/// |   --    |   RO   |
/// +---------+--------+
/// ```
pub mod reg_rf_fault_addr {
    pub const OFFSET: usize = 0x10C;
    pub const RESET: u32 = 0x0;
    /// Read a logical word for use with the field getters.
    #[inline] pub fn read(device: &super::Device) -> u32 { super::convert_order(device.read_raw(OFFSET)) }
    pub const ADDR_LSB: u32 = 0;
    pub const ADDR_MASK: u32 = 0xFFF;
    #[inline] pub const fn get_addr(v: u32) -> u32 { (v >> 0) & 0xFFF }
    #[inline] pub const fn set_addr(reg: u32, v: u32) -> u32 { (reg & !0xFFF) | ((v & 0xFFF) << 0) }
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
