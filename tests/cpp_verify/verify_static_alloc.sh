#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

echo "Compiling freestanding C++20 HAL tests (static-allocation-only, -fno-exceptions -fno-rtti)..."
g++ -std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti \
    -DREGFORGE_FORBID_DYNAMIC_ALLOCATION \
    -I"$REPO_ROOT/tests/cpp_verify" \
    -I"$REPO_ROOT/examples/output/spacecraft_ctrl/sw/cpp" \
    "$REPO_ROOT/tests/cpp_verify/test_spacecraft_regs.cpp" \
    -o /tmp/test_spacecraft_regs

g++ -std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti \
    -DREGFORGE_FORBID_DYNAMIC_ALLOCATION \
    -I"$REPO_ROOT/tests/cpp_verify" \
    -I"$REPO_ROOT/examples/output/startracker_g4/sw/cpp" \
    "$REPO_ROOT/examples/startracker_e2e_demo/flight_software.cpp" \
    -o /tmp/startracker_fsw

/tmp/test_spacecraft_regs
/tmp/startracker_fsw

for bin in /tmp/test_spacecraft_regs /tmp/startracker_fsw; do
    if nm -u "$bin" | grep -E ' (malloc|calloc|realloc|free|aligned_alloc|_Znwm|_Znam|_ZdlPv|_ZdaPv)(@|$)'; then
        echo "ERROR: Dynamic heap allocation symbol detected in $bin!" >&2
        exit 1
    fi
    # Verify minimal static RAM footprint (.bss <= 1024 bytes)
    bss_bytes="$(size "$bin" | awk 'NR==2 {print $3}')"
    size "$bin"
    if [ "$bss_bytes" -gt 1024 ]; then
        echo "ERROR: Static .bss footprint ($bss_bytes bytes) exceeded 1024-byte budget in $bin!" >&2
        exit 1
    fi
done

echo "ELF static-allocation symbol audit & minimal-RAM check PASSED (zero heap symbols, tiny .bss)!"
