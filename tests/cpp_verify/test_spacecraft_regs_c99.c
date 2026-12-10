#include <stdint.h>
#include <stdio.h>
#include "spacecraft_ctrl_regs.h"

int main(void) {
    if (SPACECRAFT_CTRL_MAGIC_ID != 0x52464731U) return 1;
    uint32_t v = SPACECRAFT_CTRL_FLIGHT_CTRL_MODE_SET(2U) | SPACECRAFT_CTRL_FLIGHT_CTRL_ENABLE_SET(1U);
    if (SPACECRAFT_CTRL_FLIGHT_CTRL_MODE_GET(v) != 2U) return 2;
    if (SPACECRAFT_CTRL_FLIGHT_CTRL_ENABLE_GET(v) != 1U) return 3;
    printf("C99 header verification PASSED (Schema 0x%08X)\n", SPACECRAFT_CTRL_SCHEMA_HASH);
    return 0;
}
