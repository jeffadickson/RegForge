/* Compile against the generated BENCH system header. A direct write may never read, replay,
   or accidentally issue an adjacent command. Denied operations may never call the driver. */
#include "bench_fields.h"
#include <assert.h>

static int write_command(void *context, rf_field field, uint64_t positioned) {
    unsigned *calls = context;
    assert(field.address == 0x80000100 && field.bytes == 4);
    assert(positioned == field.mask && (positioned == 1 || positioned == 16));
    ++*calls;
    return 0;
}

int main(void) {
    unsigned calls = 0;
    assert(rf_command(&calls, write_command, RF_BENCH__IP__EVENTS__DONE, 1).status == RF_OK);
    assert(rf_command(&calls, write_command, RF_BENCH__IP__EVENTS__REQUEST, 1).status == RF_OK);
    assert(rf_write(&calls, write_command, RF_BENCH__IP__EVENTS__REQUEST, 1).status == RF_MODE);
    assert(rf_command(&calls, write_command, RF_BENCH__IP__EVENTS__REQUEST, 2).status == RF_RANGE);
    assert(rf_write(&calls, write_command, RF_BENCH__IP__STATUS__MODE, 1).status == RF_MODE);
    assert(rf_write(&calls, write_command, RF_BENCH__IP__GUARDED__LEVEL, 1).status == RF_MODE);
    assert(rf_write(&calls, write_command, RF_BENCH__IP__PROTECTED__LIMIT, 1).status == RF_MODE);
    assert(rf_write(&calls, write_command, RF_BENCH__CH__PERIOD_W0__WORD0, 1).status == RF_MODE);
    assert(calls == 2);
    return 0;
}
