#include <stdint.h>
#include <stdio.h>
#include "spacecraft_ctrl_regs.h"

int main(void) {
    if (SPACECRAFT_CTRL_MAGIC_ID != 0x52464731U) return 1;
    if (SPACECRAFT_CTRL_DATA_WIDTH != 32U || SPACECRAFT_CTRL_DATA_MASK != 0xFFFFFFFFU) return 2;
    if (SPACECRAFT_CTRL_FLIGHT_LOCK_KEY_COUNT != 2U) return 3;
    if (SPACECRAFT_CTRL_FLIGHT_LOCK_KEY_0 != 0xCAFEBABEU) return 4;
    if (SPACECRAFT_CTRL_FLIGHT_LOCK_KEY_1 != 0xA55A1234U) return 5;

    uint32_t v = SPACECRAFT_CTRL_FLIGHT_CTRL_MODE_SET(2U) | SPACECRAFT_CTRL_FLIGHT_CTRL_ENABLE_SET(1U);
    if (SPACECRAFT_CTRL_FLIGHT_CTRL_MODE_GET(v) != 2U) return 6;
    if (SPACECRAFT_CTRL_FLIGHT_CTRL_ENABLE_GET(v) != 1U) return 7;

    /* Verify atomic upper-half write-mask packing macro */
    uint32_t wm = SPACECRAFT_CTRL_GPIO_ATOMIC_WMASK_PACK(0x000FU, 0x000AU);
    if (wm != 0x000F000AU) return 8;

    printf("C99 header verification PASSED (Schema 0x%08X)\n", SPACECRAFT_CTRL_SCHEMA_HASH);
    return 0;
}
