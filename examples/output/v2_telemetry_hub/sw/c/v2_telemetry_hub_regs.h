// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: sw/c/v2_telemetry_hub_regs.h | Block: v2_telemetry_hub v2.0.0 | Schema: 0x0781348B
// -----------------------------------------------------------------------------
/**
 * @file v2_telemetry_hub_regs.h
 * @brief Auto-generated C99 Register Map Header for `v2_telemetry_hub` (Schema 0x0781348B).
 */
#ifndef REGFORGE_V2_TELEMETRY_HUB_REGS_H
#define REGFORGE_V2_TELEMETRY_HUB_REGS_H

#include <stdint.h>

#define V2_TELEMETRY_HUB_MAGIC_ID     0x52464731U
#define V2_TELEMETRY_HUB_SCHEMA_HASH  0x0781348BU
#define V2_TELEMETRY_HUB_DATA_WIDTH   32U
#define V2_TELEMETRY_HUB_DATA_MASK    0xFFFFFFFFU
#define V2_TELEMETRY_HUB_ADDR_WIDTH   10U
#define V2_TELEMETRY_HUB_ADDR_STRIDE  4U

/* Lock Sequence: ARM_LOCK (mode=AutoRelockAfterWrite, key_width=8) */
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_COUNT 3U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_0     0x41U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_1     0x52U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_2     0x4DU

/* ARM_LOCK @ 0x0 — 3-Byte ASCII Timed Sequence Lock ("ARM" = 0x41 -> 0x52 -> 0x4D)
 * +---------------+
 * |    [31:0]     |
 * +---------------+
 * | KEY_OR_STATUS |
 * |      RW       |
 * +---------------+
 */
#define V2_TELEMETRY_HUB_ARM_LOCK_OFFSET  0x0U
#define V2_TELEMETRY_HUB_ARM_LOCK_RESET   0x0U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_LSB    0U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_WIDTH  32U
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_ARM_LOCK_KEY_OR_STATUS_LSB))

/* MASTER_CTRL @ 0x4 — Master Control Register
 * +---------+--------------+-------+-----------+--------+
 * | [31:16] |    [15:8]    | [7:2] |    [1]    |  [0]   |
 * +---------+--------------+-------+-----------+--------+
 * |  rsvd   |   RATE_HZ    | rsvd  | SAFE_MODE | ENABLE |
 * |   --    | RW 10..250Hz |  --   |    RW     |   RW   |
 * +---------+--------------+-------+-----------+--------+
 */
#define V2_TELEMETRY_HUB_MASTER_CTRL_OFFSET  0x4U
#define V2_TELEMETRY_HUB_MASTER_CTRL_RESET   0x6402U
#define V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_LSB    0U
#define V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_WIDTH  1U
#define V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_MASK   0x1U
#define V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_MASTER_CTRL_ENABLE_LSB))
#define V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_LSB    1U
#define V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_WIDTH  1U
#define V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_MASK   0x2U
#define V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_MASTER_CTRL_SAFE_MODE_LSB))
#define V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_LSB    8U
#define V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_WIDTH  8U
#define V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_MASK   0xFF00U
#define V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_MASTER_CTRL_RATE_HZ_LSB))
static inline double v2_telemetry_hub_master_ctrl_rate_hz_to_Hz(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (1.0) + (0.0);
}
static inline uint32_t v2_telemetry_hub_master_ctrl_rate_hz_from_Hz(double phys_val) {
    double c = (phys_val < (10.0)) ? (10.0) : ((phys_val > (250.0)) ? (250.0) : phys_val);
    double sc = (c - (0.0)) / (1.0);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}

/* CAL_SCALE @ 0x8 — Conditionally included Hsiao SECDED calibration register (controlled by param ENABLE_ECC)
 * +---------------------+
 * |       [31:0]        |
 * +---------------------+
 * |        COEFF        |
 * | RW 0..6.554E+04gain |
 * +---------------------+
 */
#define V2_TELEMETRY_HUB_CAL_SCALE_OFFSET  0x8U
#define V2_TELEMETRY_HUB_CAL_SCALE_RESET   0x10000U
#define V2_TELEMETRY_HUB_CAL_SCALE_COEFF_LSB    0U
#define V2_TELEMETRY_HUB_CAL_SCALE_COEFF_WIDTH  32U
#define V2_TELEMETRY_HUB_CAL_SCALE_COEFF_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_CAL_SCALE_COEFF_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CAL_SCALE_COEFF_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_CAL_SCALE_COEFF_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_CAL_SCALE_COEFF_LSB))
static inline double v2_telemetry_hub_cal_scale_coeff_to_gain(uint32_t raw) {
    return ((double)((raw) & 0xFFFFFFFFU)) * (1.52587890625E-05) + (0.0);
}
static inline uint32_t v2_telemetry_hub_cal_scale_coeff_from_gain(double phys_val) {
    double c = (phys_val < (0.0)) ? (0.0) : ((phys_val > (65535.999984741211)) ? (65535.999984741211) : phys_val);
    double sc = (c - (0.0)) / (1.52587890625E-05);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 4294967295.0) return (uint32_t)(0xFFFFFFFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFFFFFFFULL);
}

/* CH0_CTRL @ 0x40 — Channel Control Register (CH[0])
 * +---------+---------------+-------+-------+
 * | [31:16] |    [15:8]     | [7:2] | [1:0] |
 * +---------+---------------+-------+-------+
 * |  rsvd   |     GAIN      | rsvd  | STATE |
 * |   --    | RW 0.05..10dB |  --   |  RW   |
 * +---------+---------------+-------+-------+
 */
#define V2_TELEMETRY_HUB_CH0_CTRL_OFFSET  0x40U
#define V2_TELEMETRY_HUB_CH0_CTRL_RESET   0xA00U
#define V2_TELEMETRY_HUB_CH0_CTRL_STATE_LSB    0U
#define V2_TELEMETRY_HUB_CH0_CTRL_STATE_WIDTH  2U
#define V2_TELEMETRY_HUB_CH0_CTRL_STATE_MASK   0x3U
#define V2_TELEMETRY_HUB_CH0_CTRL_STATE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH0_CTRL_STATE_LSB) & 0x3U)
#define V2_TELEMETRY_HUB_CH0_CTRL_STATE_SET(v) (((((uint32_t)(v)) & 0x3U) << V2_TELEMETRY_HUB_CH0_CTRL_STATE_LSB))
#define V2_TELEMETRY_HUB_CH0_CTRL_GAIN_LSB    8U
#define V2_TELEMETRY_HUB_CH0_CTRL_GAIN_WIDTH  8U
#define V2_TELEMETRY_HUB_CH0_CTRL_GAIN_MASK   0xFF00U
#define V2_TELEMETRY_HUB_CH0_CTRL_GAIN_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH0_CTRL_GAIN_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_CH0_CTRL_GAIN_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_CH0_CTRL_GAIN_LSB))
static inline double v2_telemetry_hub_ch0_ctrl_gain_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.050000000000000003) + (0.0);
}
static inline uint32_t v2_telemetry_hub_ch0_ctrl_gain_from_dB(double phys_val) {
    double c = (phys_val < (0.050000000000000003)) ? (0.050000000000000003) : ((phys_val > (10.0)) ? (10.0) : phys_val);
    double sc = (c - (0.0)) / (0.050000000000000003);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}

/* CH0_DATA @ 0x44 — Channel Sample Data Register (CH[0])
 * +--------+
 * | [31:0] |
 * +--------+
 * | SAMPLE |
 * |   RO   |
 * +--------+
 */
#define V2_TELEMETRY_HUB_CH0_DATA_OFFSET  0x44U
#define V2_TELEMETRY_HUB_CH0_DATA_RESET   0x0U
#define V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_LSB    0U
#define V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_WIDTH  32U
#define V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_CH0_DATA_SAMPLE_LSB))

/* CH1_CTRL @ 0x50 — Channel Control Register (CH[1])
 * +---------+---------------+-------+-------+
 * | [31:16] |    [15:8]     | [7:2] | [1:0] |
 * +---------+---------------+-------+-------+
 * |  rsvd   |     GAIN      | rsvd  | STATE |
 * |   --    | RW 0.05..10dB |  --   |  RW   |
 * +---------+---------------+-------+-------+
 */
#define V2_TELEMETRY_HUB_CH1_CTRL_OFFSET  0x50U
#define V2_TELEMETRY_HUB_CH1_CTRL_RESET   0xA00U
#define V2_TELEMETRY_HUB_CH1_CTRL_STATE_LSB    0U
#define V2_TELEMETRY_HUB_CH1_CTRL_STATE_WIDTH  2U
#define V2_TELEMETRY_HUB_CH1_CTRL_STATE_MASK   0x3U
#define V2_TELEMETRY_HUB_CH1_CTRL_STATE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH1_CTRL_STATE_LSB) & 0x3U)
#define V2_TELEMETRY_HUB_CH1_CTRL_STATE_SET(v) (((((uint32_t)(v)) & 0x3U) << V2_TELEMETRY_HUB_CH1_CTRL_STATE_LSB))
#define V2_TELEMETRY_HUB_CH1_CTRL_GAIN_LSB    8U
#define V2_TELEMETRY_HUB_CH1_CTRL_GAIN_WIDTH  8U
#define V2_TELEMETRY_HUB_CH1_CTRL_GAIN_MASK   0xFF00U
#define V2_TELEMETRY_HUB_CH1_CTRL_GAIN_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH1_CTRL_GAIN_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_CH1_CTRL_GAIN_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_CH1_CTRL_GAIN_LSB))
static inline double v2_telemetry_hub_ch1_ctrl_gain_to_dB(uint32_t raw) {
    return ((double)((raw) & 0xFFU)) * (0.050000000000000003) + (0.0);
}
static inline uint32_t v2_telemetry_hub_ch1_ctrl_gain_from_dB(double phys_val) {
    double c = (phys_val < (0.050000000000000003)) ? (0.050000000000000003) : ((phys_val > (10.0)) ? (10.0) : phys_val);
    double sc = (c - (0.0)) / (0.050000000000000003);
    if (!(sc > 0.0)) return (uint32_t)(0U);
    if (sc >= 255.0) return (uint32_t)(0xFFULL);
    const uint64_t whole = (uint64_t)(sc);
    const double fraction = sc - (double)(whole);
    return (uint32_t)((uint64_t)(whole + (fraction >= 0.5 ? 1ULL : 0ULL)) & 0xFFULL);
}

/* CH1_DATA @ 0x54 — Channel Sample Data Register (CH[1])
 * +--------+
 * | [31:0] |
 * +--------+
 * | SAMPLE |
 * |   RO   |
 * +--------+
 */
#define V2_TELEMETRY_HUB_CH1_DATA_OFFSET  0x54U
#define V2_TELEMETRY_HUB_CH1_DATA_RESET   0x0U
#define V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_LSB    0U
#define V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_WIDTH  32U
#define V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_CH1_DATA_SAMPLE_LSB))

/* RF_MAGIC_ID @ 0x100 — RegForge constant identification word ('RFG1' = 0x52464731).
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  MAGIC  |
 * | ROCONST |
 * +---------+
 */
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_OFFSET  0x100U
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_RESET   0x52464731U
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_LSB    0U
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_WIDTH  32U
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_RF_MAGIC_ID_MAGIC_LSB))

/* RF_SCHEMA_HASH @ 0x104 — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  HASH   |
 * | ROCONST |
 * +---------+
 */
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_OFFSET  0x104U
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_RESET   0x781348BU
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_LSB    0U
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_WIDTH  32U
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_MASK   0xFFFFFFFFU
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_LSB) & 0xFFFFFFFFU)
#define V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << V2_TELEMETRY_HUB_RF_SCHEMA_HASH_HASH_LSB))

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
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_OFFSET  0x108U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_RESET   0x0U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB    0U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_MASK   0x1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB    1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_MASK   0x2U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB    2U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_MASK   0x4U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB    3U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_MASK   0x8U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB    4U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_MASK   0x10U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB    5U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_MASK   0x20U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB    6U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_MASK   0x40U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB))
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB    7U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_MASK   0x80U
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB))

/* RF_FAULT_ADDR @ 0x10C — Address offset of the most recent detected hardening, lock, or decode fault.
 * +---------+-------+
 * | [31:10] | [9:0] |
 * +---------+-------+
 * |  rsvd   | ADDR  |
 * |   --    |  RO   |
 * +---------+-------+
 */
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_OFFSET  0x10CU
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_RESET   0x0U
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_LSB    0U
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_WIDTH  10U
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_MASK   0x3FFU
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_LSB) & 0x3FFU)
#define V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_SET(v) (((((uint32_t)(v)) & 0x3FFU) << V2_TELEMETRY_HUB_RF_FAULT_ADDR_ADDR_LSB))

/* RF_ERR_COUNTERS @ 0x110 — Saturating 8-bit SEU & hardening event counters (write any value to clear).
 * +---------+----------------+----------------+------------+
 * | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
 * +---------+----------------+----------------+------------+
 * | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
 * |   RO    |       RO       |       RO       |     RO     |
 * +---------+----------------+----------------+------------+
 */
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_OFFSET  0x110U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_RESET   0x0U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB    0U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_MASK   0xFFU
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB))
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB    8U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_MASK   0xFF00U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB))
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB    16U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_MASK   0xFF0000U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB))
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB    24U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_MASK   0xFF000000U
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB))

/* RF_SEC_COUNTERS @ 0x114 — Saturating 8-bit security & bus integrity counters.
 * +---------+-------------+----------------+--------------+
 * | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
 * +---------+-------------+----------------+--------------+
 * |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
 * |   --    |     RO      |       RO       |      RO      |
 * +---------+-------------+----------------+--------------+
 */
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_OFFSET  0x114U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_RESET   0x0U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB    0U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_MASK   0xFFU
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB))
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB    8U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_MASK   0xFF00U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB))
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB    16U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_MASK   0xFF0000U
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB))

/* RF_SCRUB_CTRL @ 0x118 — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
 * +---------+-----------+-------+---------------+-------------+----------+
 * | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
 * +---------+-----------+-------+---------------+-------------+----------+
 * |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
 * |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
 * +---------+-----------+-------+---------------+-------------+----------+
 */
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_OFFSET  0x118U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_RESET   0x1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB    0U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_MASK   0x1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB))
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB    1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_MASK   0x2U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB))
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB    2U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_WIDTH  1U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_MASK   0x4U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB) & 0x1U)
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_SET(v) (((((uint32_t)(v)) & 0x1U) << V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB))
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB    8U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_WIDTH  8U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_MASK   0xFF00U
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_GET(v) ((((uint32_t)(v)) >> V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB) & 0xFFU)
#define V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << V2_TELEMETRY_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB))

static inline uint32_t v2_telemetry_hub_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void v2_telemetry_hub_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_V2_TELEMETRY_HUB_REGS_H */
