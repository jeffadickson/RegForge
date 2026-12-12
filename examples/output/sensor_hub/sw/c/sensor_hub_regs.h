/**
 * @file sensor_hub_regs.h
 * @brief Auto-generated C99 Register Map Header for `sensor_hub` (Schema 0x3943EEB6).
 */
#ifndef REGFORGE_SENSOR_HUB_REGS_H
#define REGFORGE_SENSOR_HUB_REGS_H

#include <stdint.h>

#define SENSOR_HUB_MAGIC_ID     0x52464731U
#define SENSOR_HUB_SCHEMA_HASH  0x3943EEB6U
#define SENSOR_HUB_DATA_WIDTH   32U
#define SENSOR_HUB_DATA_MASK    0xFFFFFFFFU
#define SENSOR_HUB_ADDR_WIDTH   12U
#define SENSOR_HUB_ADDR_STRIDE  4U

/* CTRL @ 0x0 — Main sensor hub control with parity check enabled
 * +--------+------+-------+--------+
 * | [31:5] | [4]  | [3:1] |  [0]   |
 * +--------+------+-------+--------+
 * |  rsvd  | TRIG |  OSR  | ENABLE |
 * |   --   | W1P  |  RW   |   RW   |
 * +--------+------+-------+--------+
 */
#define SENSOR_HUB_CTRL_OFFSET  0x0U
#define SENSOR_HUB_CTRL_RESET   0x4U
#define SENSOR_HUB_CTRL_ENABLE_LSB    0U
#define SENSOR_HUB_CTRL_ENABLE_WIDTH  1U
#define SENSOR_HUB_CTRL_ENABLE_MASK   0x1U
#define SENSOR_HUB_CTRL_ENABLE_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_CTRL_ENABLE_LSB) & 0x1U)
#define SENSOR_HUB_CTRL_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << SENSOR_HUB_CTRL_ENABLE_LSB))
#define SENSOR_HUB_CTRL_OSR_LSB    1U
#define SENSOR_HUB_CTRL_OSR_WIDTH  3U
#define SENSOR_HUB_CTRL_OSR_MASK   0xEU
#define SENSOR_HUB_CTRL_OSR_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_CTRL_OSR_LSB) & 0x7U)
#define SENSOR_HUB_CTRL_OSR_SET(v) (((((uint32_t)(v)) & 0x7U) << SENSOR_HUB_CTRL_OSR_LSB))
#define SENSOR_HUB_CTRL_TRIG_LSB    4U
#define SENSOR_HUB_CTRL_TRIG_WIDTH  1U
#define SENSOR_HUB_CTRL_TRIG_MASK   0x10U
#define SENSOR_HUB_CTRL_TRIG_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_CTRL_TRIG_LSB) & 0x1U)
#define SENSOR_HUB_CTRL_TRIG_SET(v) (((((uint32_t)(v)) & 0x1U) << SENSOR_HUB_CTRL_TRIG_LSB))

/* CAL_COEFF @ 0x4 — SECDED protected calibration factor
 * +--------+
 * | [31:0] |
 * +--------+
 * |  GAIN  |
 * |   RW   |
 * +--------+
 */
#define SENSOR_HUB_CAL_COEFF_OFFSET  0x4U
#define SENSOR_HUB_CAL_COEFF_RESET   0x10000U
#define SENSOR_HUB_CAL_COEFF_GAIN_LSB    0U
#define SENSOR_HUB_CAL_COEFF_GAIN_WIDTH  32U
#define SENSOR_HUB_CAL_COEFF_GAIN_MASK   0xFFFFFFFFU
#define SENSOR_HUB_CAL_COEFF_GAIN_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_CAL_COEFF_GAIN_LSB) & 0xFFFFFFFFU)
#define SENSOR_HUB_CAL_COEFF_GAIN_SET(v) (((((uint32_t)(v)) & 0xFFFFFFFFU) << SENSOR_HUB_CAL_COEFF_GAIN_LSB))

/* IRQ_STAT @ 0x8 — Write-1-to-clear interrupt flags
 * +--------+----------+----------+
 * | [31:2] |   [1]    |   [0]    |
 * +--------+----------+----------+
 * |  rsvd  | OVERFLOW | DATA_RDY |
 * |   --   |   W1C    |   W1C    |
 * +--------+----------+----------+
 */
#define SENSOR_HUB_IRQ_STAT_OFFSET  0x8U
#define SENSOR_HUB_IRQ_STAT_RESET   0x0U
#define SENSOR_HUB_IRQ_STAT_DATA_RDY_LSB    0U
#define SENSOR_HUB_IRQ_STAT_DATA_RDY_WIDTH  1U
#define SENSOR_HUB_IRQ_STAT_DATA_RDY_MASK   0x1U
#define SENSOR_HUB_IRQ_STAT_DATA_RDY_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_IRQ_STAT_DATA_RDY_LSB) & 0x1U)
#define SENSOR_HUB_IRQ_STAT_DATA_RDY_SET(v) (((((uint32_t)(v)) & 0x1U) << SENSOR_HUB_IRQ_STAT_DATA_RDY_LSB))
#define SENSOR_HUB_IRQ_STAT_OVERFLOW_LSB    1U
#define SENSOR_HUB_IRQ_STAT_OVERFLOW_WIDTH  1U
#define SENSOR_HUB_IRQ_STAT_OVERFLOW_MASK   0x2U
#define SENSOR_HUB_IRQ_STAT_OVERFLOW_GET(v) ((((uint32_t)(v)) >> SENSOR_HUB_IRQ_STAT_OVERFLOW_LSB) & 0x1U)
#define SENSOR_HUB_IRQ_STAT_OVERFLOW_SET(v) (((((uint32_t)(v)) & 0x1U) << SENSOR_HUB_IRQ_STAT_OVERFLOW_LSB))

static inline uint32_t sensor_hub_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void sensor_hub_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_SENSOR_HUB_REGS_H */
