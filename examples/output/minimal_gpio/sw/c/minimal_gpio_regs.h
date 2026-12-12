/**
 * @file minimal_gpio_regs.h
 * @brief Auto-generated C99 Register Map Header for `minimal_gpio` (Schema 0xC2D95A5F).
 */
#ifndef REGFORGE_MINIMAL_GPIO_REGS_H
#define REGFORGE_MINIMAL_GPIO_REGS_H

#include <stdint.h>

#define MINIMAL_GPIO_MAGIC_ID     0x52464731U
#define MINIMAL_GPIO_SCHEMA_HASH  0xC2D95A5FU
#define MINIMAL_GPIO_DATA_WIDTH   32U
#define MINIMAL_GPIO_DATA_MASK    0xFFFFFFFFU
#define MINIMAL_GPIO_ADDR_WIDTH   8U
#define MINIMAL_GPIO_ADDR_STRIDE  4U

/* GPIO_OUT @ 0x0 — Atomic GPIO Output Register (upper 16 bits = write enable mask for lower 16 bits)
 * +---------+--------+
 * | [31:16] | [15:0] |
 * +---------+--------+
 * |  rsvd   |  PINS  |
 * |   --    |   RW   |
 * +---------+--------+
 */
#define MINIMAL_GPIO_GPIO_OUT_OFFSET  0x0U
#define MINIMAL_GPIO_GPIO_OUT_RESET   0x0U
#define MINIMAL_GPIO_GPIO_OUT_WMASK_PACK(mask, val) (((((uint32_t)(mask)) & 0xFFFFU) << 16U) | (((uint32_t)(val)) & (((uint32_t)(mask)) & 0xFFFFU)))
#define MINIMAL_GPIO_GPIO_OUT_PINS_LSB    0U
#define MINIMAL_GPIO_GPIO_OUT_PINS_WIDTH  16U
#define MINIMAL_GPIO_GPIO_OUT_PINS_MASK   0xFFFFU
#define MINIMAL_GPIO_GPIO_OUT_PINS_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_GPIO_OUT_PINS_LSB) & 0xFFFFU)
#define MINIMAL_GPIO_GPIO_OUT_PINS_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << MINIMAL_GPIO_GPIO_OUT_PINS_LSB))

/* GPIO_DIR @ 0x4 — GPIO Direction Control (1 = output, 0 = input)
 * +---------+--------+
 * | [31:16] | [15:0] |
 * +---------+--------+
 * |  rsvd   |  DIR   |
 * |   --    |   RW   |
 * +---------+--------+
 */
#define MINIMAL_GPIO_GPIO_DIR_OFFSET  0x4U
#define MINIMAL_GPIO_GPIO_DIR_RESET   0xFFU
#define MINIMAL_GPIO_GPIO_DIR_WMASK_PACK(mask, val) (((((uint32_t)(mask)) & 0xFFFFU) << 16U) | (((uint32_t)(val)) & (((uint32_t)(mask)) & 0xFFFFU)))
#define MINIMAL_GPIO_GPIO_DIR_DIR_LSB    0U
#define MINIMAL_GPIO_GPIO_DIR_DIR_WIDTH  16U
#define MINIMAL_GPIO_GPIO_DIR_DIR_MASK   0xFFFFU
#define MINIMAL_GPIO_GPIO_DIR_DIR_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_GPIO_DIR_DIR_LSB) & 0xFFFFU)
#define MINIMAL_GPIO_GPIO_DIR_DIR_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << MINIMAL_GPIO_GPIO_DIR_DIR_LSB))

/* GPIO_IN @ 0x8 — Live GPIO Input Pin State
 * +---------+--------+
 * | [31:16] | [15:0] |
 * +---------+--------+
 * |  rsvd   |  PINS  |
 * |   --    |   RO   |
 * +---------+--------+
 */
#define MINIMAL_GPIO_GPIO_IN_OFFSET  0x8U
#define MINIMAL_GPIO_GPIO_IN_RESET   0x0U
#define MINIMAL_GPIO_GPIO_IN_PINS_LSB    0U
#define MINIMAL_GPIO_GPIO_IN_PINS_WIDTH  16U
#define MINIMAL_GPIO_GPIO_IN_PINS_MASK   0xFFFFU
#define MINIMAL_GPIO_GPIO_IN_PINS_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_GPIO_IN_PINS_LSB) & 0xFFFFU)
#define MINIMAL_GPIO_GPIO_IN_PINS_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << MINIMAL_GPIO_GPIO_IN_PINS_LSB))

/* PWM_CFG @ 0xC — PWM Period & Duty Cycle
 * +---------+--------+-------+--------+
 * | [31:16] | [15:8] | [7:1] |  [0]   |
 * +---------+--------+-------+--------+
 * | PERIOD  |  DUTY  | rsvd  | ENABLE |
 * |   RW    |   RW   |  --   |   RW   |
 * +---------+--------+-------+--------+
 */
#define MINIMAL_GPIO_PWM_CFG_OFFSET  0xCU
#define MINIMAL_GPIO_PWM_CFG_RESET   0x3FF8000U
#define MINIMAL_GPIO_PWM_CFG_ENABLE_LSB    0U
#define MINIMAL_GPIO_PWM_CFG_ENABLE_WIDTH  1U
#define MINIMAL_GPIO_PWM_CFG_ENABLE_MASK   0x1U
#define MINIMAL_GPIO_PWM_CFG_ENABLE_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_PWM_CFG_ENABLE_LSB) & 0x1U)
#define MINIMAL_GPIO_PWM_CFG_ENABLE_SET(v) (((((uint32_t)(v)) & 0x1U) << MINIMAL_GPIO_PWM_CFG_ENABLE_LSB))
#define MINIMAL_GPIO_PWM_CFG_DUTY_LSB    8U
#define MINIMAL_GPIO_PWM_CFG_DUTY_WIDTH  8U
#define MINIMAL_GPIO_PWM_CFG_DUTY_MASK   0xFF00U
#define MINIMAL_GPIO_PWM_CFG_DUTY_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_PWM_CFG_DUTY_LSB) & 0xFFU)
#define MINIMAL_GPIO_PWM_CFG_DUTY_SET(v) (((((uint32_t)(v)) & 0xFFU) << MINIMAL_GPIO_PWM_CFG_DUTY_LSB))
#define MINIMAL_GPIO_PWM_CFG_PERIOD_LSB    16U
#define MINIMAL_GPIO_PWM_CFG_PERIOD_WIDTH  16U
#define MINIMAL_GPIO_PWM_CFG_PERIOD_MASK   0xFFFF0000U
#define MINIMAL_GPIO_PWM_CFG_PERIOD_GET(v) ((((uint32_t)(v)) >> MINIMAL_GPIO_PWM_CFG_PERIOD_LSB) & 0xFFFFU)
#define MINIMAL_GPIO_PWM_CFG_PERIOD_SET(v) (((((uint32_t)(v)) & 0xFFFFU) << MINIMAL_GPIO_PWM_CFG_PERIOD_LSB))

static inline uint32_t minimal_gpio_mmio_read(uintptr_t base, uintptr_t offset) {
    return *(volatile const uint32_t*)(base + offset);
}
static inline void minimal_gpio_mmio_write(uintptr_t base, uintptr_t offset, uint32_t val) {
    *(volatile uint32_t*)(base + offset) = val;
}

#endif /* REGFORGE_MINIMAL_GPIO_REGS_H */
