// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: sw/c/phased_array_dsp_regs.h | Block: phased_array_dsp v1.0.0 | Schema: 0xF7498B30
// -----------------------------------------------------------------------------
/**
 * @file phased_array_dsp_regs.h
 * @brief Auto-generated C99 Register Map Header for `phased_array_dsp` (Schema 0xF7498B30).
 */
#ifndef REGFORGE_PHASED_ARRAY_DSP_REGS_H
#define REGFORGE_PHASED_ARRAY_DSP_REGS_H

#include <stdint.h>

#define PHASED_ARRAY_DSP_MAGIC_ID     0x52464731U
#define PHASED_ARRAY_DSP_SCHEMA_HASH  0xF7498B30U
#define PHASED_ARRAY_DSP_DATA_WIDTH   32U
#define PHASED_ARRAY_DSP_DATA_MASK    0xFFFFFFFFU
#define PHASED_ARRAY_DSP_ADDR_WIDTH   10U
#define PHASED_ARRAY_DSP_ADDR_STRIDE  4U

/* Lock Sequence: RF_TX_LOCK (mode=AutoRelockAfterWrite, key_width=8) */
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_COUNT 3U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_0     0x52U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_1     0x44U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_2     0x52U

/* RF_TX_LOCK @ 0x0 — RF transmit safety interlock
 * +---------------+
 * |    [31:0]     |
 * +---------------+
 * | KEY_OR_STATUS |
 * |      RW       |
 * +---------------+
 */
#define PHASED_ARRAY_DSP_RF_TX_LOCK_OFFSET  0x0U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_RESET   0x0U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_LSB    0U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_WIDTH  32U
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_MASK   0xFFFFFFFFU
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_LSB) & 0xFFFFFFFFU)
#define PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << PHASED_ARRAY_DSP_RF_TX_LOCK_KEY_OR_STATUS_LSB))

/* ARRAY_CTRL @ 0x4 — Master beamformer mode & TX enable
 * +--------+-----------+-------+-------+
 * | [31:5] |    [4]    | [3:1] |  [0]  |
 * +--------+-----------+-------+-------+
 * |  rsvd  | SYNC_TRIG | MODE  | TX_EN |
 * |   --   |    W1P    |  RW   |  RW   |
 * +--------+-----------+-------+-------+
 */
#define PHASED_ARRAY_DSP_ARRAY_CTRL_OFFSET  0x4U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_RESET   0x0U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_LSB    0U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_WIDTH  1U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_MASK   0x1U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_ARRAY_CTRL_TX_EN_LSB))
#define PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_LSB    1U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_WIDTH  3U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_MASK   0xEU
#define PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_LSB) & 0x7U)
#define PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_SET(v) (((((uint32_t)(v)) & 0x7U) << PHASED_ARRAY_DSP_ARRAY_CTRL_MODE_LSB))
#define PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_LSB    4U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_WIDTH  1U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_MASK   0x10U
#define PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_ARRAY_CTRL_SYNC_TRIG_LSB))

/* TR_POWER @ 0x8 — Atomic T/R module rail enables
 * +--------+-------+--------+
 * | [31:8] | [7:4] | [3:0]  |
 * +--------+-------+--------+
 * |  rsvd  | PA_EN | LNA_EN |
 * |   --   |  RW   |   RW   |
 * +--------+-------+--------+
 */
#define PHASED_ARRAY_DSP_TR_POWER_OFFSET  0x8U
#define PHASED_ARRAY_DSP_TR_POWER_RESET   0xFU
#define PHASED_ARRAY_DSP_TR_POWER_WMASK_PACK(mask, val) (((((uint32_t)(mask)) & 0xFFFFU) << 16U) | (((uint32_t)(val)) & (((uint32_t)(mask)) & 0xFFFFU)))
#define PHASED_ARRAY_DSP_TR_POWER_LNA_EN_LSB    0U
#define PHASED_ARRAY_DSP_TR_POWER_LNA_EN_WIDTH  4U
#define PHASED_ARRAY_DSP_TR_POWER_LNA_EN_MASK   0xFU
#define PHASED_ARRAY_DSP_TR_POWER_LNA_EN_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_TR_POWER_LNA_EN_LSB) & 0xFU)
#define PHASED_ARRAY_DSP_TR_POWER_LNA_EN_SET(v) (((((uint32_t)(v)) & 0xFU) << PHASED_ARRAY_DSP_TR_POWER_LNA_EN_LSB))
#define PHASED_ARRAY_DSP_TR_POWER_PA_EN_LSB    4U
#define PHASED_ARRAY_DSP_TR_POWER_PA_EN_WIDTH  4U
#define PHASED_ARRAY_DSP_TR_POWER_PA_EN_MASK   0xF0U
#define PHASED_ARRAY_DSP_TR_POWER_PA_EN_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_TR_POWER_PA_EN_LSB) & 0xFU)
#define PHASED_ARRAY_DSP_TR_POWER_PA_EN_SET(v) (((((uint32_t)(v)) & 0xFU) << PHASED_ARRAY_DSP_TR_POWER_PA_EN_LSB))

/* DAC_CTRL @ 0xC — Calibrated Unipolar Bias & Bipolar Steering DACs
 * +-------------+---------+------------+
 * |   [31:16]   | [15:12] |   [11:0]   |
 * +-------------+---------+------------+
 * |   VSTEER    |  rsvd   |   VBIAS    |
 * | RW -10..10V |   --    | RW 0..3.3V |
 * +-------------+---------+------------+
 */
#define PHASED_ARRAY_DSP_DAC_CTRL_OFFSET  0xCU
#define PHASED_ARRAY_DSP_DAC_CTRL_RESET   0x0U
#define PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_LSB    0U
#define PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_WIDTH  12U
#define PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_MASK   0xFFFU
#define PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_DAC_CTRL_VBIAS_LSB))
static inline double phased_array_dsp_dac_ctrl_vbias_to_V(uint32_t raw) {
    return ((double)((raw) & 0xFFFU)) * (0.00080586080586080586) + (0.0);
}
static inline uint32_t phased_array_dsp_dac_ctrl_vbias_from_V(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (3.2999999999999998)) ? (3.2999999999999998) : phys_val);
    double sc = (c - (0.0)) / (0.00080586080586080586);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
}
#define PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_LSB    16U
#define PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_WIDTH  16U
#define PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_MASK   0xFFFF0000U
#define PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_LSB) & 0xFFFFU)
#define PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << PHASED_ARRAY_DSP_DAC_CTRL_VSTEER_LSB))
static inline double phased_array_dsp_dac_ctrl_vsteer_to_V(uint32_t raw) {
    uint64_t u = ((uint64_t)(raw) & 0xFFFFULL);
    int64_t s = (u & (1ULL << 15U)) ? (int64_t)(u | ~0xFFFFULL) : (int64_t)u;
    return ((double)s) * (0.00030518043793392844) + (0.00015259021896696368);
}
static inline uint32_t phased_array_dsp_dac_ctrl_vsteer_from_V(double phys_val) {
    double c = (phys_val < (-10.0)) ? (-10.0) : ((phys_val > (10.0)) ? (10.0) : phys_val);
    double sc = (c - (0.00015259021896696368)) / (0.00030518043793392844);
    if (!(sc > -32768.0)) return (uint32_t)(0x8000ULL);
    if (sc >= 32767.0) return (uint32_t)(0x7FFFULL);
    const int64_t whole = (int64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1 : (fraction <= -0.5 ? -1 : 0))) & 0xFFFFULL);
}

/* TEMP_SNS @ 0x10 — Non-linear NTC PA Thermistor Calibration Register
 * +---------+--------------+
 * | [31:12] |    [11:0]    |
 * +---------+--------------+
 * |  rsvd   |   PA_TEMP    |
 * |   --    | RW -40..125C |
 * +---------+--------------+
 */
#define PHASED_ARRAY_DSP_TEMP_SNS_OFFSET  0x10U
#define PHASED_ARRAY_DSP_TEMP_SNS_RESET   0x800U
#define PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_LSB    0U
#define PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_WIDTH  12U
#define PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_MASK   0xFFFU
#define PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_TEMP_SNS_PA_TEMP_LSB))
static const uint64_t phased_array_dsp_temp_sns_pa_temp_raw[] = { 0x0ULL, 0x400ULL, 0x800ULL, 0xFFFULL };
static const double phased_array_dsp_temp_sns_pa_temp_phys[] = { -40.0, 0.0, 25.0, 125.0 };
static inline double phased_array_dsp_temp_sns_pa_temp_to_C(uint32_t raw) {
    const uint64_t *x = phased_array_dsp_temp_sns_pa_temp_raw;
    const double *y = phased_array_dsp_temp_sns_pa_temp_phys;
    uint64_t r = (uint64_t)raw & 0xFFFULL;
    if (r <= x[0]) return y[0];
    for (unsigned i = 1; i < 4U; ++i) {
        if (r == x[i]) return y[i];
        if (r < x[i]) {
            double t = (double)(r - x[i-1]) / (double)(x[i] - x[i-1]);
            return y[i-1] + t * (y[i] - y[i-1]);
        }
    }
    return y[3];
}
static inline uint32_t phased_array_dsp_temp_sns_pa_temp_from_C(double v) {
    const uint64_t *x = phased_array_dsp_temp_sns_pa_temp_raw;
    const double *y = phased_array_dsp_temp_sns_pa_temp_phys;
    const int inc = y[1] > y[0];
    if (v == y[0] || (v < y[0]) == inc) return (uint32_t)x[0];
    for (unsigned i = 1; i < 4U; ++i) {
        if (v == y[i]) return (uint32_t)x[i];
        if ((v < y[i]) == inc) {
            double t = (v - y[i-1]) / (y[i] - y[i-1]);
            double sc = (double)x[i-1] + t * (double)(x[i] - x[i-1]);
            if (sc >= (double)x[i]) return (uint32_t)x[i];
            if (!(sc > 0.0)) return (uint32_t)(0U);
            if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
            const uint64_t whole = (uint64_t)(sc);
            const double fraction = sc - (double)(whole);
            return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
        }
    }
    return (uint32_t)x[3];
}

/* CH0_PHASE_GAIN @ 0x20 — Element phase shifter & attenuator (CH[0])
 * +---------+--------+--------------+--------------+
 * | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
 * +---------+--------+--------------+--------------+
 * |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
 * |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
 * +---------+--------+--------------+--------------+
 */
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_OFFSET  0x20U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_RESET   0x0U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_LSB    0U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_WIDTH  12U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_MASK   0xFFFU
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_CH0_PHASE_GAIN_PHASE_DEG_LSB))
static inline double phased_array_dsp_ch0_phase_gain_phase_deg_to_deg(uint32_t raw) {
    return ((double)((raw) & 0xFFFU)) * (0.10000000000000001) + (0.0);
}
static inline uint32_t phased_array_dsp_ch0_phase_gain_phase_deg_from_deg(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (360.0)) ? (360.0) : phys_val);
    double sc = (c - (0.0)) / (0.10000000000000001);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
}
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_LSB    12U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_WIDTH  8U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_MASK   0xFF000U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ATTEN_DB_LSB))
static inline double phased_array_dsp_ch0_phase_gain_atten_db_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.5) + (0.0);
}
static inline uint32_t phased_array_dsp_ch0_phase_gain_atten_db_from_dB(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (63.5)) ? (63.5) : phys_val);
    double sc = (c - (0.0)) / (0.5);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_LSB    20U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_WIDTH  1U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_MASK   0x100000U
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_CH0_PHASE_GAIN_ACTIVE_LSB))

/* CH0_RSSI @ 0x24 — Element live RSSI detector (CH[0])
 * +---------+----------------+
 * | [31:16] |     [15:0]     |
 * +---------+----------------+
 * |  rsvd   |    RSSI_RAW    |
 * |   --    | RO 0..655.4dBm |
 * +---------+----------------+
 */
#define PHASED_ARRAY_DSP_CH0_RSSI_OFFSET  0x24U
#define PHASED_ARRAY_DSP_CH0_RSSI_RESET   0x0U
#define PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_LSB    0U
#define PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_WIDTH  16U
#define PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_MASK   0xFFFFU
#define PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_LSB) & 0xFFFFU)
#define PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << PHASED_ARRAY_DSP_CH0_RSSI_RSSI_RAW_LSB))
static inline double phased_array_dsp_ch0_rssi_rssi_raw_to_dBm(uint32_t raw) {
    return ((double)((raw) & 0xFFFFU)) * (0.01) + (0.0);
}
static inline uint32_t phased_array_dsp_ch0_rssi_rssi_raw_from_dBm(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (655.35000000000002)) ? (655.35000000000002) : phys_val);
    double sc = (c - (0.0)) / (0.01);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 65535.0) return (uint32_t)(0xFFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFFULL);
}

/* CH1_PHASE_GAIN @ 0x30 — Element phase shifter & attenuator (CH[1])
 * +---------+--------+--------------+--------------+
 * | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
 * +---------+--------+--------------+--------------+
 * |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
 * |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
 * +---------+--------+--------------+--------------+
 */
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_OFFSET  0x30U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_RESET   0x0U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_LSB    0U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_WIDTH  12U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_MASK   0xFFFU
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_CH1_PHASE_GAIN_PHASE_DEG_LSB))
static inline double phased_array_dsp_ch1_phase_gain_phase_deg_to_deg(uint32_t raw) {
    return ((double)((raw) & 0xFFFU)) * (0.10000000000000001) + (0.0);
}
static inline uint32_t phased_array_dsp_ch1_phase_gain_phase_deg_from_deg(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (360.0)) ? (360.0) : phys_val);
    double sc = (c - (0.0)) / (0.10000000000000001);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
}
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_LSB    12U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_WIDTH  8U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_MASK   0xFF000U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ATTEN_DB_LSB))
static inline double phased_array_dsp_ch1_phase_gain_atten_db_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.5) + (0.0);
}
static inline uint32_t phased_array_dsp_ch1_phase_gain_atten_db_from_dB(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (63.5)) ? (63.5) : phys_val);
    double sc = (c - (0.0)) / (0.5);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_LSB    20U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_WIDTH  1U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_MASK   0x100000U
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_CH1_PHASE_GAIN_ACTIVE_LSB))

/* CH1_RSSI @ 0x34 — Element live RSSI detector (CH[1])
 * +---------+----------------+
 * | [31:16] |     [15:0]     |
 * +---------+----------------+
 * |  rsvd   |    RSSI_RAW    |
 * |   --    | RO 0..655.4dBm |
 * +---------+----------------+
 */
#define PHASED_ARRAY_DSP_CH1_RSSI_OFFSET  0x34U
#define PHASED_ARRAY_DSP_CH1_RSSI_RESET   0x0U
#define PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_LSB    0U
#define PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_WIDTH  16U
#define PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_MASK   0xFFFFU
#define PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_LSB) & 0xFFFFU)
#define PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << PHASED_ARRAY_DSP_CH1_RSSI_RSSI_RAW_LSB))
static inline double phased_array_dsp_ch1_rssi_rssi_raw_to_dBm(uint32_t raw) {
    return ((double)((raw) & 0xFFFFU)) * (0.01) + (0.0);
}
static inline uint32_t phased_array_dsp_ch1_rssi_rssi_raw_from_dBm(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (655.35000000000002)) ? (655.35000000000002) : phys_val);
    double sc = (c - (0.0)) / (0.01);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 65535.0) return (uint32_t)(0xFFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFFULL);
}

/* CH2_PHASE_GAIN @ 0x40 — Element phase shifter & attenuator (CH[2])
 * +---------+--------+--------------+--------------+
 * | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
 * +---------+--------+--------------+--------------+
 * |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
 * |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
 * +---------+--------+--------------+--------------+
 */
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_OFFSET  0x40U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_RESET   0x0U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_LSB    0U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_WIDTH  12U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_MASK   0xFFFU
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_CH2_PHASE_GAIN_PHASE_DEG_LSB))
static inline double phased_array_dsp_ch2_phase_gain_phase_deg_to_deg(uint32_t raw) {
    return ((double)((raw) & 0xFFFU)) * (0.10000000000000001) + (0.0);
}
static inline uint32_t phased_array_dsp_ch2_phase_gain_phase_deg_from_deg(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (360.0)) ? (360.0) : phys_val);
    double sc = (c - (0.0)) / (0.10000000000000001);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
}
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_LSB    12U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_WIDTH  8U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_MASK   0xFF000U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ATTEN_DB_LSB))
static inline double phased_array_dsp_ch2_phase_gain_atten_db_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.5) + (0.0);
}
static inline uint32_t phased_array_dsp_ch2_phase_gain_atten_db_from_dB(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (63.5)) ? (63.5) : phys_val);
    double sc = (c - (0.0)) / (0.5);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_LSB    20U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_WIDTH  1U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_MASK   0x100000U
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_CH2_PHASE_GAIN_ACTIVE_LSB))

/* CH2_RSSI @ 0x44 — Element live RSSI detector (CH[2])
 * +---------+----------------+
 * | [31:16] |     [15:0]     |
 * +---------+----------------+
 * |  rsvd   |    RSSI_RAW    |
 * |   --    | RO 0..655.4dBm |
 * +---------+----------------+
 */
#define PHASED_ARRAY_DSP_CH2_RSSI_OFFSET  0x44U
#define PHASED_ARRAY_DSP_CH2_RSSI_RESET   0x0U
#define PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_LSB    0U
#define PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_WIDTH  16U
#define PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_MASK   0xFFFFU
#define PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_LSB) & 0xFFFFU)
#define PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << PHASED_ARRAY_DSP_CH2_RSSI_RSSI_RAW_LSB))
static inline double phased_array_dsp_ch2_rssi_rssi_raw_to_dBm(uint32_t raw) {
    return ((double)((raw) & 0xFFFFU)) * (0.01) + (0.0);
}
static inline uint32_t phased_array_dsp_ch2_rssi_rssi_raw_from_dBm(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (655.35000000000002)) ? (655.35000000000002) : phys_val);
    double sc = (c - (0.0)) / (0.01);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 65535.0) return (uint32_t)(0xFFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFFULL);
}

/* CH3_PHASE_GAIN @ 0x50 — Element phase shifter & attenuator (CH[3])
 * +---------+--------+--------------+--------------+
 * | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
 * +---------+--------+--------------+--------------+
 * |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
 * |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
 * +---------+--------+--------------+--------------+
 */
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_OFFSET  0x50U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_RESET   0x0U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_LSB    0U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_WIDTH  12U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_MASK   0xFFFU
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_LSB) & 0xFFFU)
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_SET(v) (((((uint32_t)(v)) & 0xFFFU) << PHASED_ARRAY_DSP_CH3_PHASE_GAIN_PHASE_DEG_LSB))
static inline double phased_array_dsp_ch3_phase_gain_phase_deg_to_deg(uint32_t raw) {
    return ((double)((raw) & 0xFFFU)) * (0.10000000000000001) + (0.0);
}
static inline uint32_t phased_array_dsp_ch3_phase_gain_phase_deg_from_deg(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (360.0)) ? (360.0) : phys_val);
    double sc = (c - (0.0)) / (0.10000000000000001);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4095.0) return (uint32_t)(0xFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFULL);
}
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_LSB    12U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_WIDTH  8U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_MASK   0xFF000U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ATTEN_DB_LSB))
static inline double phased_array_dsp_ch3_phase_gain_atten_db_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.5) + (0.0);
}
static inline uint32_t phased_array_dsp_ch3_phase_gain_atten_db_from_dB(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (63.5)) ? (63.5) : phys_val);
    double sc = (c - (0.0)) / (0.5);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_LSB    20U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_WIDTH  1U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_MASK   0x100000U
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_CH3_PHASE_GAIN_ACTIVE_LSB))

/* CH3_RSSI @ 0x54 — Element live RSSI detector (CH[3])
 * +---------+----------------+
 * | [31:16] |     [15:0]     |
 * +---------+----------------+
 * |  rsvd   |    RSSI_RAW    |
 * |   --    | RO 0..655.4dBm |
 * +---------+----------------+
 */
#define PHASED_ARRAY_DSP_CH3_RSSI_OFFSET  0x54U
#define PHASED_ARRAY_DSP_CH3_RSSI_RESET   0x0U
#define PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_LSB    0U
#define PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_WIDTH  16U
#define PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_MASK   0xFFFFU
#define PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_LSB) & 0xFFFFU)
#define PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << PHASED_ARRAY_DSP_CH3_RSSI_RSSI_RAW_LSB))
static inline double phased_array_dsp_ch3_rssi_rssi_raw_to_dBm(uint32_t raw) {
    return ((double)((raw) & 0xFFFFU)) * (0.01) + (0.0);
}
static inline uint32_t phased_array_dsp_ch3_rssi_rssi_raw_from_dBm(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (655.35000000000002)) ? (655.35000000000002) : phys_val);
    double sc = (c - (0.0)) / (0.01);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 65535.0) return (uint32_t)(0xFFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFFULL);
}

/* BEAM_WEIGHT_LUT @ 0x80 — 16-word complex beam-steering weight table
 * +--------+
 * | [31:0] |
 * +--------+
 * |  DATA  |
 * |   RW   |
 * +--------+
 */
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_OFFSET  0x80U
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_RESET   0x0U
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_LSB    0U
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_WIDTH  32U
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_MASK   0xFFFFFFFFU
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_LSB) & 0xFFFFFFFFU)
#define PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << PHASED_ARRAY_DSP_BEAM_WEIGHT_LUT_DATA_LSB))

/* RF_MAGIC_ID @ 0x100 — RegForge constant identification word ('RFG1' = 0x52464731).
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  MAGIC  |
 * | ROCONST |
 * +---------+
 */
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_OFFSET  0x100U
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_RESET   0x52464731U
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_LSB    0U
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_WIDTH  32U
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_MASK   0xFFFFFFFFU
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_LSB) & 0xFFFFFFFFU)
#define PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << PHASED_ARRAY_DSP_RF_MAGIC_ID_MAGIC_LSB))

/* RF_SCHEMA_HASH @ 0x104 — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  HASH   |
 * | ROCONST |
 * +---------+
 */
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_OFFSET  0x104U
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_RESET   0xF7498B30U
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_LSB    0U
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_WIDTH  32U
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_MASK   0xFFFFFFFFU
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_LSB) & 0xFFFFFFFFU)
#define PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << PHASED_ARRAY_DSP_RF_SCHEMA_HASH_HASH_LSB))

/* RF_HEALTH_FLAGS @ 0x108 — Sticky hardware safety & security fault flags (write 1 to clear).
 * +--------+----------------+----------------+----------------+----------------+--------------+
 * | [31:8] |      [7]       |      [6]       |      [5]       |      [4]       |     [3]      |
 * +--------+----------------+----------------+----------------+----------------+--------------+
 * |  rsvd  | BUS_DECODE_ERR | SHADOW_STG_ERR | SHADOW_UPD_ERR | LOCK_VIOLATION | TMR_MISMATCH |
 * |   --   |      W1C       |      W1C       |      W1C       |      W1C       |     W1C      |
 * +--------+----------------+----------------+----------------+----------------+--------------+
 * +------------+------------+------------+
 * |    [2]     |    [1]     |    [0]     |
 * +------------+------------+------------+
 * | SECDED_DBE | SECDED_SBE | PARITY_ERR |
 * |    W1C     |    W1C     |    W1C     |
 * +------------+------------+------------+
 */
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_OFFSET  0x108U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_RESET   0x0U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_LSB    0U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_MASK   0x1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_PARITY_ERR_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_LSB    1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_MASK   0x2U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_SBE_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_LSB    2U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_MASK   0x4U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SECDED_DBE_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB    3U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_MASK   0x8U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB    4U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_MASK   0x10U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB    5U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_MASK   0x20U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB    6U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_MASK   0x40U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB))
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB    7U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_MASK   0x80U
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB))

/* RF_FAULT_ADDR @ 0x10C — Address offset of the most recent detected hardening, lock, or decode fault.
 * +---------+-------+
 * | [31:10] | [9:0] |
 * +---------+-------+
 * |  rsvd   | ADDR  |
 * |   --    |  RO   |
 * +---------+-------+
 */
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_OFFSET  0x10CU
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_RESET   0x0U
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_LSB    0U
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_WIDTH  10U
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_MASK   0x3FFU
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_LSB) & 0x3FFU)
#define PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_SET(v) (((((uint32_t)(v)) & 0x3FFU) << PHASED_ARRAY_DSP_RF_FAULT_ADDR_ADDR_LSB))

/* RF_ERR_COUNTERS @ 0x110 — Saturating 8-bit SEU & hardening event counters (write any value to clear).
 * +---------+----------------+----------------+------------+
 * | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
 * +---------+----------------+----------------+------------+
 * | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
 * |   RO    |       RO       |       RO       |     RO     |
 * +---------+----------------+----------------+------------+
 */
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_OFFSET  0x110U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_RESET   0x0U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_LSB    0U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_MASK   0xFFU
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_ERR_COUNTERS_PARITY_CNT_LSB))
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB    8U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_MASK   0xFF00U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB))
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB    16U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_MASK   0xFF0000U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB))
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_LSB    24U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_MASK   0xFF000000U
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_ERR_COUNTERS_TMR_CNT_LSB))

/* RF_SEC_COUNTERS @ 0x114 — Saturating 8-bit security & bus integrity counters.
 * +---------+-------------+----------------+--------------+
 * | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
 * +---------+-------------+----------------+--------------+
 * |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
 * |   --    |     RO      |       RO       |      RO      |
 * +---------+-------------+----------------+--------------+
 */
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_OFFSET  0x114U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_RESET   0x0U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB    0U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_MASK   0xFFU
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB))
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB    8U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_MASK   0xFF00U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB))
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB    16U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_MASK   0xFF0000U
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB))

/* RF_SCRUB_CTRL @ 0x118 — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
 * +---------+-----------+-------+---------------+-------------+----------+
 * | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
 * +---------+-----------+-------+---------------+-------------+----------+
 * |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
 * |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
 * +---------+-----------+-------+---------------+-------------+----------+
 */
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_OFFSET  0x118U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_RESET   0x1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_LSB    0U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_MASK   0x1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_EN_LSB))
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_LSB    1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_MASK   0x2U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_FORCE_LSB))
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB    2U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_WIDTH  1U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_MASK   0x4U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB) & 0x1U)
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_SET(v) (((((uint32_t)(v)) & 0x1U) << PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB))
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_LSB    8U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_WIDTH  8U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_MASK   0xFF00U
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_GET(v) ((((uint32_t)(v)) >> PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_LSB) & 0xFFU)
#define PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << PHASED_ARRAY_DSP_RF_SCRUB_CTRL_SCRUB_CNT_LSB))

static inline uint32_t phased_array_dsp_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void phased_array_dsp_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_PHASED_ARRAY_DSP_REGS_H */
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
