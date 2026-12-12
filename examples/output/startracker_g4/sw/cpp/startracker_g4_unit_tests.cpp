// Auto-generated freestanding C++20 static-allocation physical-unit & HAL test for `startracker_g4`
// Compile: g++ -std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -DREGFORGE_FORBID_DYNAMIC_ALLOCATION
#include <array>
#include <cassert>
#include <cstdint>
#include <cstdio>
#include "startracker_g4_regs.hpp"

using namespace regforge::startracker_g4;

struct StaticTestMem {
    static constexpr size_t kSlots = 64U;
    struct Slot { uintptr_t off; Word val; bool used; };
    std::array<Slot, kSlots> slots{};
    [[nodiscard]] Word read(uintptr_t off) const noexcept {
        for (const auto& s : slots) if (s.used && s.off == off) return s.val;
        return 0U;
    }
    void write(uintptr_t off, Word v) noexcept {
        for (auto& s : slots) if (s.used && s.off == off) { s.val = v; return; }
        for (auto& s : slots) if (!s.used) { s = {off, v, true}; return; }
    }
};
struct StaticTestBus {
    StaticTestMem* mem;
    [[nodiscard]] Word read(uintptr_t off) const noexcept { return mem->read(off); }
    void write(uintptr_t off, Word v) const noexcept { mem->write(off, v); }
};
static constexpr double abs_d(double x) noexcept { return x < 0.0 ? -x : x; }

int main() {
    static StaticTestMem mem{};
    mem.write(reg_rf_magic_id::kOffset, BlockInfo::kMagicId);
    mem.write(reg_rf_schema_hash::kOffset, BlockInfo::kSchemaHash);
    Device<StaticTestBus> dev{StaticTestBus{&mem}};
    assert(dev.verify_fingerprint());
    unsigned checks = 0U;
    { // Physical unit test: TARGET_COMMIT.MAX_RATE_MDPS (deg/s)
        const Word raw_mid = reg_target_commit::MAX_RATE_MDPS::from_deg_s(2.5049999999999999);
        const double rt_mid = reg_target_commit::MAX_RATE_MDPS::to_deg_s(raw_mid);
        assert(abs_d(rt_mid - (2.5049999999999999)) <= (0.0998)); ++checks;
        const Word raw_hi = reg_target_commit::MAX_RATE_MDPS::from_deg_s((5.0) + 10000.0);
        const double rt_hi = reg_target_commit::MAX_RATE_MDPS::to_deg_s(raw_hi);
        assert(abs_d(rt_hi - (5.0)) <= (0.0998)); ++checks;
        const Word raw_lo = reg_target_commit::MAX_RATE_MDPS::from_deg_s((0.01) - 10000.0);
        const double rt_lo = reg_target_commit::MAX_RATE_MDPS::to_deg_s(raw_lo);
        assert(abs_d(rt_lo - (0.01)) <= (0.0998)); ++checks;
        dev.write_target_commit_max_rate_mdps_deg_s(2.5049999999999999);
        assert(abs_d(dev.read_target_commit_max_rate_mdps_deg_s() - (2.5049999999999999)) <= (0.0998)); ++checks;
        dev.write_target_commit_max_rate_mdps(units::DegPerSec{2.5049999999999999});
        assert(abs_d(dev.read_target_commit_max_rate_mdps_qty().value - (2.5049999999999999)) <= (0.0998)); ++checks;
    }
    std::printf("Auto-generated C++20 unit test `startracker_g4` PASSED (%u checks across 1 physical field(s))\n", checks);
    return 0;
}
