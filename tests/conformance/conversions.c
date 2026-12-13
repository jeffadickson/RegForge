// Build as both C99 and C++20. Numeric vectors are independent of the generator.
#include <stdio.h>
#include <stdint.h>
#include <inttypes.h>
#include <string.h>
#ifdef __cplusplus
#include "numeric_probe_regs.hpp"
#define FROM(reg, v) regforge::numeric_probe::reg_##reg::CODE::from_V(v)
#define TO(reg, r) regforge::numeric_probe::reg_##reg::CODE::to_V(r)
#else
#include "numeric_probe_regs.h"
#define FROM(reg, v) numeric_probe_##reg##_code_from_V(v)
#define TO(reg, r) numeric_probe_##reg##_code_to_V(r)
#endif

// Exercise the decoder independently using the expected bits even on a failed encode.
#define CHECK(reg) do { bits = FROM(reg, value); decoded = TO(reg, expected); } while (0)
int main(void) {
    char reg[24];
    double value, physical, decoded;
    uint64_t expected, bits;
    unsigned count = 0;
    while (scanf("%23s %lf %" SCNu64 " %lf", reg, &value, &expected, &physical) == 4) {
        if (!strcmp(reg, "REVERSE")) CHECK(reverse);
        else if (!strcmp(reg, "WIDE")) CHECK(wide);
        else if (!strcmp(reg, "BIPOLAR")) CHECK(bipolar);
        else if (!strcmp(reg, "SENSOR")) CHECK(sensor);
        else if (!strcmp(reg, "KNOT")) CHECK(knot);
        else return 2;
        if (bits != expected || decoded != physical) {
            fprintf(stderr, "%s row %u: got %" PRIu64 " and %.17g\n", reg, count + 1, bits, decoded);
            return 1;
        }
        ++count;
    }
    printf("%u native vectors passed\n", count);
    return feof(stdin) && count == 30 ? 0 : 2;
}
