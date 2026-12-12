// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// MISRA-C:2012 Bootloader Register Definitions
// File: sw/c/adc24_ctrl_regs.h | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
/**
 * @file adc24_ctrl_regs.h
 * @brief Auto-generated C99 Register Map Header for `adc24_ctrl` (Schema 0x905DE9C1).
 */
#ifndef REGFORGE_ADC24_CTRL_REGS_H
#define REGFORGE_ADC24_CTRL_REGS_H

#include <stdint.h>

#define ADC24_CTRL_MAGIC_ID     0x52464731U
#define ADC24_CTRL_SCHEMA_HASH  0x905DE9C1U
#define ADC24_CTRL_DATA_WIDTH   24U
#define ADC24_CTRL_DATA_MASK    0xFFFFFFU
#define ADC24_CTRL_ADDR_WIDTH   10U
#define ADC24_CTRL_ADDR_STRIDE  4U

/* Lock Sequence: CAL_LOCK (mode=AutoRelockAfterWrite, key_width=8) */
#define ADC24_CTRL_CAL_LOCK_KEY_COUNT 3U
#define ADC24_CTRL_CAL_LOCK_KEY_0     0xADU
#define ADC24_CTRL_CAL_LOCK_KEY_1     0xC2U
#define ADC24_CTRL_CAL_LOCK_KEY_2     0x40U

/* CAL_LOCK @ 0x0 — 3-Byte Lock Register placed by Register Number (#0 -> 0x00)
 * +---------------+
 * |    [23:0]     |
 * +---------------+
 * | KEY_OR_STATUS |
 * |      RW       |
 * +---------------+
 */
#define ADC24_CTRL_CAL_LOCK_OFFSET  0x0U
#define ADC24_CTRL_CAL_LOCK_RESET   0x0U
#define ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_LSB    0U
#define ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_WIDTH  24U
#define ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_MASK   0xFFFFFFU
#define ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_CAL_LOCK_KEY_OR_STATUS_LSB))

/* ADC_CTRL @ 0x4 — Control Register placed by Register Number (#1 -> 0x04) with Auto-Bit-Packing!
 * +--------+-------+-------+------+--------+
 * | [23:9] | [8:6] | [5:2] | [1]  |  [0]   |
 * +--------+-------+-------+------+--------+
 * |  rsvd  | GAIN  |  OSR  | CONT | ENABLE |
 * |   --   |  RW   |  RW   |  RW  |   RW   |
 * +--------+-------+-------+------+--------+
 */
#define ADC24_CTRL_ADC_CTRL_OFFSET  0x4U
#define ADC24_CTRL_ADC_CTRL_RESET   0x91U
#define ADC24_CTRL_ADC_CTRL_ENABLE_LSB    0U
#define ADC24_CTRL_ADC_CTRL_ENABLE_WIDTH  1U
#define ADC24_CTRL_ADC_CTRL_ENABLE_MASK   0x1U
#define ADC24_CTRL_ADC_CTRL_ENABLE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_ADC_CTRL_ENABLE_LSB) & 0x1U)
#define ADC24_CTRL_ADC_CTRL_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_ADC_CTRL_ENABLE_LSB))
#define ADC24_CTRL_ADC_CTRL_CONT_LSB    1U
#define ADC24_CTRL_ADC_CTRL_CONT_WIDTH  1U
#define ADC24_CTRL_ADC_CTRL_CONT_MASK   0x2U
#define ADC24_CTRL_ADC_CTRL_CONT_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_ADC_CTRL_CONT_LSB) & 0x1U)
#define ADC24_CTRL_ADC_CTRL_CONT_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_ADC_CTRL_CONT_LSB))
#define ADC24_CTRL_ADC_CTRL_OSR_LSB    2U
#define ADC24_CTRL_ADC_CTRL_OSR_WIDTH  4U
#define ADC24_CTRL_ADC_CTRL_OSR_MASK   0x3CU
#define ADC24_CTRL_ADC_CTRL_OSR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_ADC_CTRL_OSR_LSB) & 0xFU)
#define ADC24_CTRL_ADC_CTRL_OSR_SET(v) (((((uint32_t)(v)) & 0xFU) << ADC24_CTRL_ADC_CTRL_OSR_LSB))
#define ADC24_CTRL_ADC_CTRL_GAIN_LSB    6U
#define ADC24_CTRL_ADC_CTRL_GAIN_WIDTH  3U
#define ADC24_CTRL_ADC_CTRL_GAIN_MASK   0x1C0U
#define ADC24_CTRL_ADC_CTRL_GAIN_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_ADC_CTRL_GAIN_LSB) & 0x7U)
#define ADC24_CTRL_ADC_CTRL_GAIN_SET(v) (((((uint32_t)(v)) & 0x7U) << ADC24_CTRL_ADC_CTRL_GAIN_LSB))

/* CAL_OFFSET_24 @ 0x8 — 24-Bit Hsiao (30,24) SECDED Protected Calibration Offset (Auto-assigned to Reg #2 -> 0x08!)
 * +--------+
 * | [23:0] |
 * +--------+
 * |  TRIM  |
 * |   RW   |
 * +--------+
 */
#define ADC24_CTRL_CAL_OFFSET_24_OFFSET  0x8U
#define ADC24_CTRL_CAL_OFFSET_24_RESET   0x123456U
#define ADC24_CTRL_CAL_OFFSET_24_TRIM_LSB    0U
#define ADC24_CTRL_CAL_OFFSET_24_TRIM_WIDTH  24U
#define ADC24_CTRL_CAL_OFFSET_24_TRIM_MASK   0xFFFFFFU
#define ADC24_CTRL_CAL_OFFSET_24_TRIM_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_CAL_OFFSET_24_TRIM_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_CAL_OFFSET_24_TRIM_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_CAL_OFFSET_24_TRIM_LSB))

/* CAL_SCALE_24 @ 0xC — 24-Bit Even-Parity Protected Gain Scale (Auto-assigned to Reg #3 -> 0x0C!)
 * +--------+
 * | [23:0] |
 * +--------+
 * | SCALE  |
 * |   RW   |
 * +--------+
 */
#define ADC24_CTRL_CAL_SCALE_24_OFFSET  0xCU
#define ADC24_CTRL_CAL_SCALE_24_RESET   0x800000U
#define ADC24_CTRL_CAL_SCALE_24_SCALE_LSB    0U
#define ADC24_CTRL_CAL_SCALE_24_SCALE_WIDTH  24U
#define ADC24_CTRL_CAL_SCALE_24_SCALE_MASK   0xFFFFFFU
#define ADC24_CTRL_CAL_SCALE_24_SCALE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_CAL_SCALE_24_SCALE_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_CAL_SCALE_24_SCALE_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_CAL_SCALE_24_SCALE_LSB))

/* SAMPLE_DATA @ 0x10 — 24-Bit Live ADC Sample Readback (Auto-assigned to Reg #4 -> 0x10!)
 * +--------+
 * | [23:0] |
 * +--------+
 * |  CODE  |
 * |   RO   |
 * +--------+
 */
#define ADC24_CTRL_SAMPLE_DATA_OFFSET  0x10U
#define ADC24_CTRL_SAMPLE_DATA_RESET   0x0U
#define ADC24_CTRL_SAMPLE_DATA_CODE_LSB    0U
#define ADC24_CTRL_SAMPLE_DATA_CODE_WIDTH  24U
#define ADC24_CTRL_SAMPLE_DATA_CODE_MASK   0xFFFFFFU
#define ADC24_CTRL_SAMPLE_DATA_CODE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_SAMPLE_DATA_CODE_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_SAMPLE_DATA_CODE_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_SAMPLE_DATA_CODE_LSB))

/* RF_MAGIC_ID @ 0x100 — RegForge constant identification word ('RFG1' = 0x52464731).
 * +---------+
 * | [23:0]  |
 * +---------+
 * |  MAGIC  |
 * | ROCONST |
 * +---------+
 */
#define ADC24_CTRL_RF_MAGIC_ID_OFFSET  0x100U
#define ADC24_CTRL_RF_MAGIC_ID_RESET   0x464731U
#define ADC24_CTRL_RF_MAGIC_ID_MAGIC_LSB    0U
#define ADC24_CTRL_RF_MAGIC_ID_MAGIC_WIDTH  24U
#define ADC24_CTRL_RF_MAGIC_ID_MAGIC_MASK   0xFFFFFFU
#define ADC24_CTRL_RF_MAGIC_ID_MAGIC_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_MAGIC_ID_MAGIC_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_RF_MAGIC_ID_MAGIC_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_RF_MAGIC_ID_MAGIC_LSB))

/* RF_SCHEMA_HASH @ 0x104 — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
 * +---------+
 * | [23:0]  |
 * +---------+
 * |  HASH   |
 * | ROCONST |
 * +---------+
 */
#define ADC24_CTRL_RF_SCHEMA_HASH_OFFSET  0x104U
#define ADC24_CTRL_RF_SCHEMA_HASH_RESET   0x5DE9C1U
#define ADC24_CTRL_RF_SCHEMA_HASH_HASH_LSB    0U
#define ADC24_CTRL_RF_SCHEMA_HASH_HASH_WIDTH  24U
#define ADC24_CTRL_RF_SCHEMA_HASH_HASH_MASK   0xFFFFFFU
#define ADC24_CTRL_RF_SCHEMA_HASH_HASH_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_SCHEMA_HASH_HASH_LSB) & 0xFFFFFFU)
#define ADC24_CTRL_RF_SCHEMA_HASH_HASH_SET(v) (((((uint32_t)(v)) & 0xFFFFFFU) << ADC24_CTRL_RF_SCHEMA_HASH_HASH_LSB))

/* RF_HEALTH_FLAGS @ 0x108 — Sticky hardware safety & security fault flags (write 1 to clear).
 * +--------+----------------+----------------+----------------+----------------+--------------+
 * | [23:8] |      [7]       |      [6]       |      [5]       |      [4]       |     [3]      |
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
#define ADC24_CTRL_RF_HEALTH_FLAGS_OFFSET  0x108U
#define ADC24_CTRL_RF_HEALTH_FLAGS_RESET   0x0U
#define ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_LSB    0U
#define ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_MASK   0x1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_PARITY_ERR_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_LSB    1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_MASK   0x2U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_SBE_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_LSB    2U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_MASK   0x4U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_SECDED_DBE_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB    3U
#define ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_MASK   0x8U
#define ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB    4U
#define ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_MASK   0x10U
#define ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB    5U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_MASK   0x20U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB    6U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_MASK   0x40U
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB))
#define ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB    7U
#define ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_WIDTH  1U
#define ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_MASK   0x80U
#define ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB) & 0x1U)
#define ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB))

/* RF_FAULT_ADDR @ 0x10C — Address offset of the most recent detected hardening, lock, or decode fault.
 * +---------+-------+
 * | [23:10] | [9:0] |
 * +---------+-------+
 * |  rsvd   | ADDR  |
 * |   --    |  RO   |
 * +---------+-------+
 */
#define ADC24_CTRL_RF_FAULT_ADDR_OFFSET  0x10CU
#define ADC24_CTRL_RF_FAULT_ADDR_RESET   0x0U
#define ADC24_CTRL_RF_FAULT_ADDR_ADDR_LSB    0U
#define ADC24_CTRL_RF_FAULT_ADDR_ADDR_WIDTH  10U
#define ADC24_CTRL_RF_FAULT_ADDR_ADDR_MASK   0x3FFU
#define ADC24_CTRL_RF_FAULT_ADDR_ADDR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_FAULT_ADDR_ADDR_LSB) & 0x3FFU)
#define ADC24_CTRL_RF_FAULT_ADDR_ADDR_SET(v) (((((uint32_t)(v)) & 0x3FFU) << ADC24_CTRL_RF_FAULT_ADDR_ADDR_LSB))

/* RF_SCRUB_CTRL @ 0x110 — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
 * +---------+-----------+-------+---------------+-------------+----------+
 * | [23:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
 * +---------+-----------+-------+---------------+-------------+----------+
 * |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
 * |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
 * +---------+-----------+-------+---------------+-------------+----------+
 */
#define ADC24_CTRL_RF_SCRUB_CTRL_OFFSET  0x110U
#define ADC24_CTRL_RF_SCRUB_CTRL_RESET   0x1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_LSB    0U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_WIDTH  1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_MASK   0x1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_LSB) & 0x1U)
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_EN_LSB))
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_LSB    1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_WIDTH  1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_MASK   0x2U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_LSB) & 0x1U)
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_FORCE_LSB))
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB    2U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_WIDTH  1U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_MASK   0x4U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB) & 0x1U)
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_SET(v) (((((uint32_t)(v)) & 0x1U) << ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB))
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_LSB    8U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_WIDTH  8U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_MASK   0xFF00U
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_GET(v) ((((uint32_t)(v)) >> ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_LSB) & 0xFFU)
#define ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << ADC24_CTRL_RF_SCRUB_CTRL_SCRUB_CNT_LSB))

static inline uint32_t adc24_ctrl_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void adc24_ctrl_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_ADC24_CTRL_REGS_H */
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
