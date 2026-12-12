/**
 * @file uart_periph_regs.h
 * @brief Auto-generated C99 Register Map Header for `uart_periph` (Schema 0xACA6297F).
 */
#ifndef REGFORGE_UART_PERIPH_REGS_H
#define REGFORGE_UART_PERIPH_REGS_H

#include <stdint.h>

#define UART_PERIPH_MAGIC_ID     0x52464731U
#define UART_PERIPH_SCHEMA_HASH  0xACA6297FU
#define UART_PERIPH_DATA_WIDTH   32U
#define UART_PERIPH_DATA_MASK    0xFFFFFFFFU
#define UART_PERIPH_ADDR_WIDTH   8U
#define UART_PERIPH_ADDR_STRIDE  4U

/* CTRL @ 0x0 — UART control register (TMR hardened)
 * +--------+-------------+-------+-------+
 * | [31:4] |    [3:2]    |  [1]  |  [0]  |
 * +--------+-------------+-------+-------+
 * |  rsvd  | PARITY_MODE | RX_EN | TX_EN |
 * |   --   |     RW      |  RW   |  RW   |
 * +--------+-------------+-------+-------+
 */
#define UART_PERIPH_CTRL_OFFSET  0x0U
#define UART_PERIPH_CTRL_RESET   0x3U
#define UART_PERIPH_CTRL_TX_EN_LSB    0U
#define UART_PERIPH_CTRL_TX_EN_WIDTH  1U
#define UART_PERIPH_CTRL_TX_EN_MASK   0x1U
#define UART_PERIPH_CTRL_TX_EN_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_CTRL_TX_EN_LSB) & 0x1U)
#define UART_PERIPH_CTRL_TX_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_CTRL_TX_EN_LSB))
#define UART_PERIPH_CTRL_RX_EN_LSB    1U
#define UART_PERIPH_CTRL_RX_EN_WIDTH  1U
#define UART_PERIPH_CTRL_RX_EN_MASK   0x2U
#define UART_PERIPH_CTRL_RX_EN_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_CTRL_RX_EN_LSB) & 0x1U)
#define UART_PERIPH_CTRL_RX_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_CTRL_RX_EN_LSB))
#define UART_PERIPH_CTRL_PARITY_MODE_LSB    2U
#define UART_PERIPH_CTRL_PARITY_MODE_WIDTH  2U
#define UART_PERIPH_CTRL_PARITY_MODE_MASK   0xCU
#define UART_PERIPH_CTRL_PARITY_MODE_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_CTRL_PARITY_MODE_LSB) & 0x3U)
#define UART_PERIPH_CTRL_PARITY_MODE_SET(v) (((((uint32_t)(v)) & 0x3U) << UART_PERIPH_CTRL_PARITY_MODE_LSB))

/* BAUD_DIV @ 0x4 — Baud rate clock divisor
 * +---------+--------+
 * | [31:16] | [15:0] |
 * +---------+--------+
 * |  rsvd   |  DIV   |
 * |   --    |   RW   |
 * +---------+--------+
 */
#define UART_PERIPH_BAUD_DIV_OFFSET  0x4U
#define UART_PERIPH_BAUD_DIV_RESET   0x1B2U
#define UART_PERIPH_BAUD_DIV_DIV_LSB    0U
#define UART_PERIPH_BAUD_DIV_DIV_WIDTH  16U
#define UART_PERIPH_BAUD_DIV_DIV_MASK   0xFFFFU
#define UART_PERIPH_BAUD_DIV_DIV_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_BAUD_DIV_DIV_LSB) & 0xFFFFU)
#define UART_PERIPH_BAUD_DIV_DIV_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << UART_PERIPH_BAUD_DIV_DIV_LSB))

/* STATUS @ 0x8 — Live UART status flags
 * +--------+-----------+----------+---------+
 * | [31:3] |    [2]    |   [1]    |   [0]   |
 * +--------+-----------+----------+---------+
 * |  rsvd  | FRAME_ERR | RX_VALID | TX_FULL |
 * |   --   |    W1C    |    RO    |   RO    |
 * +--------+-----------+----------+---------+
 */
#define UART_PERIPH_STATUS_OFFSET  0x8U
#define UART_PERIPH_STATUS_RESET   0x0U
#define UART_PERIPH_STATUS_TX_FULL_LSB    0U
#define UART_PERIPH_STATUS_TX_FULL_WIDTH  1U
#define UART_PERIPH_STATUS_TX_FULL_MASK   0x1U
#define UART_PERIPH_STATUS_TX_FULL_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_STATUS_TX_FULL_LSB) & 0x1U)
#define UART_PERIPH_STATUS_TX_FULL_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_STATUS_TX_FULL_LSB))
#define UART_PERIPH_STATUS_RX_VALID_LSB    1U
#define UART_PERIPH_STATUS_RX_VALID_WIDTH  1U
#define UART_PERIPH_STATUS_RX_VALID_MASK   0x2U
#define UART_PERIPH_STATUS_RX_VALID_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_STATUS_RX_VALID_LSB) & 0x1U)
#define UART_PERIPH_STATUS_RX_VALID_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_STATUS_RX_VALID_LSB))
#define UART_PERIPH_STATUS_FRAME_ERR_LSB    2U
#define UART_PERIPH_STATUS_FRAME_ERR_WIDTH  1U
#define UART_PERIPH_STATUS_FRAME_ERR_MASK   0x4U
#define UART_PERIPH_STATUS_FRAME_ERR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_STATUS_FRAME_ERR_LSB) & 0x1U)
#define UART_PERIPH_STATUS_FRAME_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_STATUS_FRAME_ERR_LSB))

/* RF_MAGIC_ID @ 0xC — RegForge constant identification word ('RFG1' = 0x52464731).
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  MAGIC  |
 * | ROCONST |
 * +---------+
 */
#define UART_PERIPH_RF_MAGIC_ID_OFFSET  0xCU
#define UART_PERIPH_RF_MAGIC_ID_RESET   0x52464731U
#define UART_PERIPH_RF_MAGIC_ID_MAGIC_LSB    0U
#define UART_PERIPH_RF_MAGIC_ID_MAGIC_WIDTH  32U
#define UART_PERIPH_RF_MAGIC_ID_MAGIC_MASK   0xFFFFFFFFU
#define UART_PERIPH_RF_MAGIC_ID_MAGIC_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_MAGIC_ID_MAGIC_LSB) & 0xFFFFFFFFU)
#define UART_PERIPH_RF_MAGIC_ID_MAGIC_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << UART_PERIPH_RF_MAGIC_ID_MAGIC_LSB))

/* RF_SCHEMA_HASH @ 0x10 — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  HASH   |
 * | ROCONST |
 * +---------+
 */
#define UART_PERIPH_RF_SCHEMA_HASH_OFFSET  0x10U
#define UART_PERIPH_RF_SCHEMA_HASH_RESET   0xACA6297FU
#define UART_PERIPH_RF_SCHEMA_HASH_HASH_LSB    0U
#define UART_PERIPH_RF_SCHEMA_HASH_HASH_WIDTH  32U
#define UART_PERIPH_RF_SCHEMA_HASH_HASH_MASK   0xFFFFFFFFU
#define UART_PERIPH_RF_SCHEMA_HASH_HASH_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SCHEMA_HASH_HASH_LSB) & 0xFFFFFFFFU)
#define UART_PERIPH_RF_SCHEMA_HASH_HASH_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << UART_PERIPH_RF_SCHEMA_HASH_HASH_LSB))

/* RF_HEALTH_FLAGS @ 0x14 — Sticky hardware safety & security fault flags (write 1 to clear).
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
#define UART_PERIPH_RF_HEALTH_FLAGS_OFFSET  0x14U
#define UART_PERIPH_RF_HEALTH_FLAGS_RESET   0x0U
#define UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_LSB    0U
#define UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_MASK   0x1U
#define UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_PARITY_ERR_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_LSB    1U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_MASK   0x2U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_SECDED_SBE_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_LSB    2U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_MASK   0x4U
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_SECDED_DBE_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB    3U
#define UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_MASK   0x8U
#define UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB    4U
#define UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_MASK   0x10U
#define UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB    5U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_MASK   0x20U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB    6U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_MASK   0x40U
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB))
#define UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB    7U
#define UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_WIDTH  1U
#define UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_MASK   0x80U
#define UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB) & 0x1U)
#define UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB))

/* RF_FAULT_ADDR @ 0x18 — Address offset of the most recent detected hardening, lock, or decode fault.
 * +--------+-------+
 * | [31:8] | [7:0] |
 * +--------+-------+
 * |  rsvd  | ADDR  |
 * |   --   |  RO   |
 * +--------+-------+
 */
#define UART_PERIPH_RF_FAULT_ADDR_OFFSET  0x18U
#define UART_PERIPH_RF_FAULT_ADDR_RESET   0x0U
#define UART_PERIPH_RF_FAULT_ADDR_ADDR_LSB    0U
#define UART_PERIPH_RF_FAULT_ADDR_ADDR_WIDTH  8U
#define UART_PERIPH_RF_FAULT_ADDR_ADDR_MASK   0xFFU
#define UART_PERIPH_RF_FAULT_ADDR_ADDR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_FAULT_ADDR_ADDR_LSB) & 0xFFU)
#define UART_PERIPH_RF_FAULT_ADDR_ADDR_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_FAULT_ADDR_ADDR_LSB))

/* RF_ERR_COUNTERS @ 0x1C — Saturating 8-bit SEU & hardening event counters (write any value to clear).
 * +---------+----------------+----------------+------------+
 * | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
 * +---------+----------------+----------------+------------+
 * | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
 * |   RO    |       RO       |       RO       |     RO     |
 * +---------+----------------+----------------+------------+
 */
#define UART_PERIPH_RF_ERR_COUNTERS_OFFSET  0x1CU
#define UART_PERIPH_RF_ERR_COUNTERS_RESET   0x0U
#define UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_LSB    0U
#define UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_WIDTH  8U
#define UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_MASK   0xFFU
#define UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_ERR_COUNTERS_PARITY_CNT_LSB))
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB    8U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_WIDTH  8U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_MASK   0xFF00U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB))
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB    16U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_WIDTH  8U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_MASK   0xFF0000U
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB))
#define UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_LSB    24U
#define UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_WIDTH  8U
#define UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_MASK   0xFF000000U
#define UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_ERR_COUNTERS_TMR_CNT_LSB))

/* RF_SEC_COUNTERS @ 0x20 — Saturating 8-bit security & bus integrity counters.
 * +---------+-------------+----------------+--------------+
 * | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
 * +---------+-------------+----------------+--------------+
 * |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
 * |   --    |     RO      |       RO       |      RO      |
 * +---------+-------------+----------------+--------------+
 */
#define UART_PERIPH_RF_SEC_COUNTERS_OFFSET  0x20U
#define UART_PERIPH_RF_SEC_COUNTERS_RESET   0x0U
#define UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB    0U
#define UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_WIDTH  8U
#define UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_MASK   0xFFU
#define UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB))
#define UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB    8U
#define UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_WIDTH  8U
#define UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_MASK   0xFF00U
#define UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB))
#define UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB    16U
#define UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_WIDTH  8U
#define UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_MASK   0xFF0000U
#define UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB))

/* RF_SCRUB_CTRL @ 0x24 — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
 * +---------+-----------+-------+---------------+-------------+----------+
 * | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
 * +---------+-----------+-------+---------------+-------------+----------+
 * |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
 * |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
 * +---------+-----------+-------+---------------+-------------+----------+
 */
#define UART_PERIPH_RF_SCRUB_CTRL_OFFSET  0x24U
#define UART_PERIPH_RF_SCRUB_CTRL_RESET   0x1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_LSB    0U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_WIDTH  1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_MASK   0x1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_LSB) & 0x1U)
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_SCRUB_CTRL_SCRUB_EN_LSB))
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_LSB    1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_WIDTH  1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_MASK   0x2U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_LSB) & 0x1U)
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_SCRUB_CTRL_SCRUB_FORCE_LSB))
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB    2U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_WIDTH  1U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_MASK   0x4U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB) & 0x1U)
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_SET(v) (((((uint32_t)(v)) & 0x1U) << UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB))
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_LSB    8U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_WIDTH  8U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_MASK   0xFF00U
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_GET(v) ((((uint32_t)(v)) >> UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_LSB) & 0xFFU)
#define UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << UART_PERIPH_RF_SCRUB_CTRL_SCRUB_CNT_LSB))

static inline uint32_t uart_periph_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void uart_periph_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_UART_PERIPH_REGS_H */
