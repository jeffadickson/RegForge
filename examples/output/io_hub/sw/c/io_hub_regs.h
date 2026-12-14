/**
 * @file io_hub_regs.h
 * @brief Auto-generated C99 Register Map Header for `io_hub` (Schema 0x2078FE33).
 */
#ifndef REGFORGE_IO_HUB_REGS_H
#define REGFORGE_IO_HUB_REGS_H

#include <stdint.h>

#define IO_HUB_MAGIC_ID     0x52464731U
#define IO_HUB_SCHEMA_HASH  0x2078FE33U
#define IO_HUB_DATA_WIDTH   32U
#define IO_HUB_DATA_MASK    0xFFFFFFFFU
#define IO_HUB_ADDR_WIDTH   10U
#define IO_HUB_ADDR_STRIDE  4U

/* HUB_CTRL @ 0x0 — Control Register (Reg #0 -> 0x00)
 * +--------+------+----------+--------+
 * | [31:3] | [2]  |   [1]    |  [0]   |
 * +--------+------+----------+--------+
 * |  rsvd  |  GO  | LOOPBACK | ENABLE |
 * |   --   | W1P  |    RW    |   RW   |
 * +--------+------+----------+--------+
 */
#define IO_HUB_HUB_CTRL_OFFSET  0x0U
#define IO_HUB_HUB_CTRL_RESET   0x1U
#define IO_HUB_HUB_CTRL_ENABLE_LSB    0U
#define IO_HUB_HUB_CTRL_ENABLE_WIDTH  1U
#define IO_HUB_HUB_CTRL_ENABLE_MASK   0x1U
#define IO_HUB_HUB_CTRL_ENABLE_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_ENABLE_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_ENABLE_LSB))
#define IO_HUB_HUB_CTRL_LOOPBACK_LSB    1U
#define IO_HUB_HUB_CTRL_LOOPBACK_WIDTH  1U
#define IO_HUB_HUB_CTRL_LOOPBACK_MASK   0x2U
#define IO_HUB_HUB_CTRL_LOOPBACK_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_LOOPBACK_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_LOOPBACK_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_LOOPBACK_LSB))
#define IO_HUB_HUB_CTRL_GO_LSB    2U
#define IO_HUB_HUB_CTRL_GO_WIDTH  1U
#define IO_HUB_HUB_CTRL_GO_MASK   0x4U
#define IO_HUB_HUB_CTRL_GO_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_GO_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_GO_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_GO_LSB))

/* CMD_FIFO @ 0x4 — TX-Only Hardware FIFO Register (SW writes push; full returns bus SLVERR!)
 * +--------+
 * | [31:0] |
 * +--------+
 * |  DATA  |
 * |   WO   |
 * +--------+
 */
#define IO_HUB_CMD_FIFO_OFFSET  0x4U
#define IO_HUB_CMD_FIFO_RESET   0x0U
#define IO_HUB_CMD_FIFO_DATA_LSB    0U
#define IO_HUB_CMD_FIFO_DATA_WIDTH  32U
#define IO_HUB_CMD_FIFO_DATA_MASK   0xFFFFFFFFU
#define IO_HUB_CMD_FIFO_DATA_GET(v) ((((uint32_t)(v)) >> IO_HUB_CMD_FIFO_DATA_LSB) & 0xFFFFFFFFU)
#define IO_HUB_CMD_FIFO_DATA_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_CMD_FIFO_DATA_LSB))

/* RESP_FIFO @ 0x8 — RX-Only Hardware FIFO Register (SW reads pop; empty returns bus SLVERR!)
 * +--------+
 * | [31:0] |
 * +--------+
 * |  DATA  |
 * |   RO   |
 * +--------+
 */
#define IO_HUB_RESP_FIFO_OFFSET  0x8U
#define IO_HUB_RESP_FIFO_RESET   0x0U
#define IO_HUB_RESP_FIFO_DATA_LSB    0U
#define IO_HUB_RESP_FIFO_DATA_WIDTH  32U
#define IO_HUB_RESP_FIFO_DATA_MASK   0xFFFFFFFFU
#define IO_HUB_RESP_FIFO_DATA_GET(v) ((((uint32_t)(v)) >> IO_HUB_RESP_FIFO_DATA_LSB) & 0xFFFFFFFFU)
#define IO_HUB_RESP_FIFO_DATA_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_RESP_FIFO_DATA_LSB))

/* STREAM_FIFO @ 0xC — Bidirectional Hardware FIFO Data Port (writes push TX FIFO, reads pop RX FIFO)
 * +--------+
 * | [31:0] |
 * +--------+
 * |  DATA  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_STREAM_FIFO_OFFSET  0xCU
#define IO_HUB_STREAM_FIFO_RESET   0x0U
#define IO_HUB_STREAM_FIFO_DATA_LSB    0U
#define IO_HUB_STREAM_FIFO_DATA_WIDTH  32U
#define IO_HUB_STREAM_FIFO_DATA_MASK   0xFFFFFFFFU
#define IO_HUB_STREAM_FIFO_DATA_GET(v) ((((uint32_t)(v)) >> IO_HUB_STREAM_FIFO_DATA_LSB) & 0xFFFFFFFFU)
#define IO_HUB_STREAM_FIFO_DATA_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_STREAM_FIFO_DATA_LSB))

/* WAVE_RAM @ 0x40 — 16-Word (64-Byte) Contiguous Burst Memory Window at 0x040..0x07C
 * +--------+
 * | [31:0] |
 * +--------+
 * |  DATA  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_WAVE_RAM_OFFSET  0x40U
#define IO_HUB_WAVE_RAM_RESET   0x0U
#define IO_HUB_WAVE_RAM_DATA_LSB    0U
#define IO_HUB_WAVE_RAM_DATA_WIDTH  32U
#define IO_HUB_WAVE_RAM_DATA_MASK   0xFFFFFFFFU
#define IO_HUB_WAVE_RAM_DATA_GET(v) ((((uint32_t)(v)) >> IO_HUB_WAVE_RAM_DATA_LSB) & 0xFFFFFFFFU)
#define IO_HUB_WAVE_RAM_DATA_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_WAVE_RAM_DATA_LSB))

/* PKT_COUNTER @ 0x80 — Hardware Event Counter (saturating; increments via cnt_pkt_counter_incr_i)
 * +--------+
 * | [31:0] |
 * +--------+
 * | COUNT  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_PKT_COUNTER_OFFSET  0x80U
#define IO_HUB_PKT_COUNTER_RESET   0x0U
#define IO_HUB_PKT_COUNTER_COUNT_LSB    0U
#define IO_HUB_PKT_COUNTER_COUNT_WIDTH  32U
#define IO_HUB_PKT_COUNTER_COUNT_MASK   0xFFFFFFFFU
#define IO_HUB_PKT_COUNTER_COUNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_PKT_COUNTER_COUNT_LSB) & 0xFFFFFFFFU)
#define IO_HUB_PKT_COUNTER_COUNT_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_PKT_COUNTER_COUNT_LSB))

/* HUB_CTRL_ALIAS @ 0x84 — Zero-Flop Register Alias sharing HUB_CTRL storage at offset 0x084
 * +--------+------+----------+--------+
 * | [31:3] | [2]  |   [1]    |  [0]   |
 * +--------+------+----------+--------+
 * |  rsvd  |  GO  | LOOPBACK | ENABLE |
 * |   --   | W1P  |    RW    |   RW   |
 * +--------+------+----------+--------+
 */
#define IO_HUB_HUB_CTRL_ALIAS_OFFSET  0x84U
#define IO_HUB_HUB_CTRL_ALIAS_RESET   0x1U
#define IO_HUB_HUB_CTRL_ALIAS_ENABLE_LSB    0U
#define IO_HUB_HUB_CTRL_ALIAS_ENABLE_WIDTH  1U
#define IO_HUB_HUB_CTRL_ALIAS_ENABLE_MASK   0x1U
#define IO_HUB_HUB_CTRL_ALIAS_ENABLE_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_ALIAS_ENABLE_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_ALIAS_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_ALIAS_ENABLE_LSB))
#define IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_LSB    1U
#define IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_WIDTH  1U
#define IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_MASK   0x2U
#define IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_ALIAS_LOOPBACK_LSB))
#define IO_HUB_HUB_CTRL_ALIAS_GO_LSB    2U
#define IO_HUB_HUB_CTRL_ALIAS_GO_WIDTH  1U
#define IO_HUB_HUB_CTRL_ALIAS_GO_MASK   0x4U
#define IO_HUB_HUB_CTRL_ALIAS_GO_GET(v) ((((uint32_t)(v)) >> IO_HUB_HUB_CTRL_ALIAS_GO_LSB) & 0x1U)
#define IO_HUB_HUB_CTRL_ALIAS_GO_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_HUB_CTRL_ALIAS_GO_LSB))

/* AES_KEY_128_W0 @ 0x90 — Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 0: bits [31:0])
 * +--------+
 * | [31:0] |
 * +--------+
 * | WORD0  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_AES_KEY_128_W0_OFFSET  0x90U
#define IO_HUB_AES_KEY_128_W0_RESET   0x0U
#define IO_HUB_AES_KEY_128_W0_WORD0_LSB    0U
#define IO_HUB_AES_KEY_128_W0_WORD0_WIDTH  32U
#define IO_HUB_AES_KEY_128_W0_WORD0_MASK   0xFFFFFFFFU
#define IO_HUB_AES_KEY_128_W0_WORD0_GET(v) ((((uint32_t)(v)) >> IO_HUB_AES_KEY_128_W0_WORD0_LSB) & 0xFFFFFFFFU)
#define IO_HUB_AES_KEY_128_W0_WORD0_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_AES_KEY_128_W0_WORD0_LSB))

/* AES_KEY_128_W1 @ 0x94 — Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 1: bits [63:32])
 * +--------+
 * | [31:0] |
 * +--------+
 * | WORD1  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_AES_KEY_128_W1_OFFSET  0x94U
#define IO_HUB_AES_KEY_128_W1_RESET   0x0U
#define IO_HUB_AES_KEY_128_W1_WORD1_LSB    0U
#define IO_HUB_AES_KEY_128_W1_WORD1_WIDTH  32U
#define IO_HUB_AES_KEY_128_W1_WORD1_MASK   0xFFFFFFFFU
#define IO_HUB_AES_KEY_128_W1_WORD1_GET(v) ((((uint32_t)(v)) >> IO_HUB_AES_KEY_128_W1_WORD1_LSB) & 0xFFFFFFFFU)
#define IO_HUB_AES_KEY_128_W1_WORD1_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_AES_KEY_128_W1_WORD1_LSB))

/* AES_KEY_128_W2 @ 0x98 — Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 2: bits [95:64])
 * +--------+
 * | [31:0] |
 * +--------+
 * | WORD2  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_AES_KEY_128_W2_OFFSET  0x98U
#define IO_HUB_AES_KEY_128_W2_RESET   0x0U
#define IO_HUB_AES_KEY_128_W2_WORD2_LSB    0U
#define IO_HUB_AES_KEY_128_W2_WORD2_WIDTH  32U
#define IO_HUB_AES_KEY_128_W2_WORD2_MASK   0xFFFFFFFFU
#define IO_HUB_AES_KEY_128_W2_WORD2_GET(v) ((((uint32_t)(v)) >> IO_HUB_AES_KEY_128_W2_WORD2_LSB) & 0xFFFFFFFFU)
#define IO_HUB_AES_KEY_128_W2_WORD2_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_AES_KEY_128_W2_WORD2_LSB))

/* AES_KEY_128_W3 @ 0x9C — Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 3: bits [127:96])
 * +--------+
 * | [31:0] |
 * +--------+
 * | WORD3  |
 * |   RW   |
 * +--------+
 */
#define IO_HUB_AES_KEY_128_W3_OFFSET  0x9CU
#define IO_HUB_AES_KEY_128_W3_RESET   0x0U
#define IO_HUB_AES_KEY_128_W3_WORD3_LSB    0U
#define IO_HUB_AES_KEY_128_W3_WORD3_WIDTH  32U
#define IO_HUB_AES_KEY_128_W3_WORD3_MASK   0xFFFFFFFFU
#define IO_HUB_AES_KEY_128_W3_WORD3_GET(v) ((((uint32_t)(v)) >> IO_HUB_AES_KEY_128_W3_WORD3_LSB) & 0xFFFFFFFFU)
#define IO_HUB_AES_KEY_128_W3_WORD3_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_AES_KEY_128_W3_WORD3_LSB))

/* RF_MAGIC_ID @ 0x100 — RegForge constant identification word ('RFG1' = 0x52464731).
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  MAGIC  |
 * | ROCONST |
 * +---------+
 */
#define IO_HUB_RF_MAGIC_ID_OFFSET  0x100U
#define IO_HUB_RF_MAGIC_ID_RESET   0x52464731U
#define IO_HUB_RF_MAGIC_ID_MAGIC_LSB    0U
#define IO_HUB_RF_MAGIC_ID_MAGIC_WIDTH  32U
#define IO_HUB_RF_MAGIC_ID_MAGIC_MASK   0xFFFFFFFFU
#define IO_HUB_RF_MAGIC_ID_MAGIC_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_MAGIC_ID_MAGIC_LSB) & 0xFFFFFFFFU)
#define IO_HUB_RF_MAGIC_ID_MAGIC_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_RF_MAGIC_ID_MAGIC_LSB))

/* RF_SCHEMA_HASH @ 0x104 — Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
 * +---------+
 * | [31:0]  |
 * +---------+
 * |  HASH   |
 * | ROCONST |
 * +---------+
 */
#define IO_HUB_RF_SCHEMA_HASH_OFFSET  0x104U
#define IO_HUB_RF_SCHEMA_HASH_RESET   0x2078FE33U
#define IO_HUB_RF_SCHEMA_HASH_HASH_LSB    0U
#define IO_HUB_RF_SCHEMA_HASH_HASH_WIDTH  32U
#define IO_HUB_RF_SCHEMA_HASH_HASH_MASK   0xFFFFFFFFU
#define IO_HUB_RF_SCHEMA_HASH_HASH_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SCHEMA_HASH_HASH_LSB) & 0xFFFFFFFFU)
#define IO_HUB_RF_SCHEMA_HASH_HASH_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << IO_HUB_RF_SCHEMA_HASH_HASH_LSB))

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
#define IO_HUB_RF_HEALTH_FLAGS_OFFSET  0x108U
#define IO_HUB_RF_HEALTH_FLAGS_RESET   0x0U
#define IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB    0U
#define IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_MASK   0x1U
#define IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_PARITY_ERR_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB    1U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_MASK   0x2U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_SECDED_SBE_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB    2U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_MASK   0x4U
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_SECDED_DBE_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB    3U
#define IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_MASK   0x8U
#define IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_TMR_MISMATCH_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB    4U
#define IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_MASK   0x10U
#define IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_LOCK_VIOLATION_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB    5U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_MASK   0x20U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_SHADOW_UPD_ERR_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB    6U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_MASK   0x40U
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_SHADOW_STG_ERR_LSB))
#define IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB    7U
#define IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_WIDTH  1U
#define IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_MASK   0x80U
#define IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB) & 0x1U)
#define IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_HEALTH_FLAGS_BUS_DECODE_ERR_LSB))

/* RF_FAULT_ADDR @ 0x10C — Address offset of the most recent detected hardening, lock, or decode fault.
 * +---------+-------+
 * | [31:10] | [9:0] |
 * +---------+-------+
 * |  rsvd   | ADDR  |
 * |   --    |  RO   |
 * +---------+-------+
 */
#define IO_HUB_RF_FAULT_ADDR_OFFSET  0x10CU
#define IO_HUB_RF_FAULT_ADDR_RESET   0x0U
#define IO_HUB_RF_FAULT_ADDR_ADDR_LSB    0U
#define IO_HUB_RF_FAULT_ADDR_ADDR_WIDTH  10U
#define IO_HUB_RF_FAULT_ADDR_ADDR_MASK   0x3FFU
#define IO_HUB_RF_FAULT_ADDR_ADDR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_FAULT_ADDR_ADDR_LSB) & 0x3FFU)
#define IO_HUB_RF_FAULT_ADDR_ADDR_SET(v) (((((uint32_t)(v)) & 0x3FFU) << IO_HUB_RF_FAULT_ADDR_ADDR_LSB))

/* RF_ERR_COUNTERS @ 0x110 — Saturating 8-bit SEU & hardening event counters (write any value to clear).
 * +---------+----------------+----------------+------------+
 * | [31:24] |    [23:16]     |     [15:8]     |   [7:0]    |
 * +---------+----------------+----------------+------------+
 * | TMR_CNT | SECDED_DBE_CNT | SECDED_SBE_CNT | PARITY_CNT |
 * |   RO    |       RO       |       RO       |     RO     |
 * +---------+----------------+----------------+------------+
 */
#define IO_HUB_RF_ERR_COUNTERS_OFFSET  0x110U
#define IO_HUB_RF_ERR_COUNTERS_RESET   0x0U
#define IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB    0U
#define IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_WIDTH  8U
#define IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_MASK   0xFFU
#define IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_ERR_COUNTERS_PARITY_CNT_LSB))
#define IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB    8U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_WIDTH  8U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_MASK   0xFF00U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_ERR_COUNTERS_SECDED_SBE_CNT_LSB))
#define IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB    16U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_WIDTH  8U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_MASK   0xFF0000U
#define IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_ERR_COUNTERS_SECDED_DBE_CNT_LSB))
#define IO_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB    24U
#define IO_HUB_RF_ERR_COUNTERS_TMR_CNT_WIDTH  8U
#define IO_HUB_RF_ERR_COUNTERS_TMR_CNT_MASK   0xFF000000U
#define IO_HUB_RF_ERR_COUNTERS_TMR_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_ERR_COUNTERS_TMR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_ERR_COUNTERS_TMR_CNT_LSB))

/* RF_SEC_COUNTERS @ 0x114 — Saturating 8-bit security & bus integrity counters.
 * +---------+-------------+----------------+--------------+
 * | [31:24] |   [23:16]   |     [15:8]     |    [7:0]     |
 * +---------+-------------+----------------+--------------+
 * |  rsvd   | BUS_ERR_CNT | SHADOW_ERR_CNT | LOCK_ERR_CNT |
 * |   --    |     RO      |       RO       |      RO      |
 * +---------+-------------+----------------+--------------+
 */
#define IO_HUB_RF_SEC_COUNTERS_OFFSET  0x114U
#define IO_HUB_RF_SEC_COUNTERS_RESET   0x0U
#define IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB    0U
#define IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_WIDTH  8U
#define IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_MASK   0xFFU
#define IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_SEC_COUNTERS_LOCK_ERR_CNT_LSB))
#define IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB    8U
#define IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_WIDTH  8U
#define IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_MASK   0xFF00U
#define IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_SEC_COUNTERS_SHADOW_ERR_CNT_LSB))
#define IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB    16U
#define IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_WIDTH  8U
#define IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_MASK   0xFF0000U
#define IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_SEC_COUNTERS_BUS_ERR_CNT_LSB))

/* RF_SCRUB_CTRL @ 0x118 — ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.
 * +---------+-----------+-------+---------------+-------------+----------+
 * | [31:16] |  [15:8]   | [7:3] |      [2]      |     [1]     |   [0]    |
 * +---------+-----------+-------+---------------+-------------+----------+
 * |  rsvd   | SCRUB_CNT | rsvd  | SCRUB_CNT_CLR | SCRUB_FORCE | SCRUB_EN |
 * |   --    |    RO     |  --   |      W1P      |     W1P     |    RW    |
 * +---------+-----------+-------+---------------+-------------+----------+
 */
#define IO_HUB_RF_SCRUB_CTRL_OFFSET  0x118U
#define IO_HUB_RF_SCRUB_CTRL_RESET   0x1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB    0U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_WIDTH  1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_MASK   0x1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB) & 0x1U)
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_SCRUB_CTRL_SCRUB_EN_LSB))
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB    1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_WIDTH  1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_MASK   0x2U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB) & 0x1U)
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_SCRUB_CTRL_SCRUB_FORCE_LSB))
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB    2U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_WIDTH  1U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_MASK   0x4U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB) & 0x1U)
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_SET(v) (((((uint32_t)(v)) & 0x1U) << IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_CLR_LSB))
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB    8U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_WIDTH  8U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_MASK   0xFF00U
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_GET(v) ((((uint32_t)(v)) >> IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB) & 0xFFU)
#define IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_SET(v) (((((uint32_t)(v)) & 0xFFU) << IO_HUB_RF_SCRUB_CTRL_SCRUB_CNT_LSB))

static inline uint32_t io_hub_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void io_hub_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_IO_HUB_REGS_H */
