// Auto-generated freestanding C++20 static-allocation physical-unit & HAL test for `v2_telemetry_hub`
// Compile: g++ -std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -DREGFORGE_FORBID_DYNAMIC_ALLOCATION
#include <array>
#include <cassert>
#include <cstdint>
#include <cstdio>
#include "v2_telemetry_hub_regs.hpp"

using namespace regforge::v2_telemetry_hub;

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
    { // Physical unit test: MASTER_CTRL.RATE_HZ (Hz)
        const Word raw_mid = reg_master_ctrl::RATE_HZ::from_Hz(130.0);
        const double rt_mid = reg_master_ctrl::RATE_HZ::to_Hz(raw_mid);
        assert(abs_d(rt_mid - (130.0)) <= (4.7999999999999998)); ++checks;
        const Word raw_hi = reg_master_ctrl::RATE_HZ::from_Hz((250.0) + 10000.0);
        const double rt_hi = reg_master_ctrl::RATE_HZ::to_Hz(raw_hi);
        assert(abs_d(rt_hi - (250.0)) <= (4.7999999999999998)); ++checks;
        const Word raw_lo = reg_master_ctrl::RATE_HZ::from_Hz((10.0) - 10000.0);
        const double rt_lo = reg_master_ctrl::RATE_HZ::to_Hz(raw_lo);
        assert(abs_d(rt_lo - (10.0)) <= (4.7999999999999998)); ++checks;
        dev.write_master_ctrl_rate_hz_Hz(130.0);
        assert(abs_d(dev.read_master_ctrl_rate_hz_Hz() - (130.0)) <= (4.7999999999999998)); ++checks;
        dev.write_master_ctrl_rate_hz(units::Hertz{130});
        assert(abs_d(dev.read_master_ctrl_rate_hz_qty().value - (130)) <= (4.7999999999999998)); ++checks;
    }
    { // Physical unit test: CAL_SCALE.COEFF (gain)
        const Word raw_mid = reg_cal_scale::COEFF::from_gain(32767.999992370605);
        const double rt_mid = reg_cal_scale::COEFF::to_gain(raw_mid);
        assert(abs_d(rt_mid - (32767.999992370605)) <= (1310.7199996948243)); ++checks;
        const Word raw_hi = reg_cal_scale::COEFF::from_gain((65535.999984741211) + 10000.0);
        const double rt_hi = reg_cal_scale::COEFF::to_gain(raw_hi);
        assert(abs_d(rt_hi - (65535.999984741211)) <= (1310.7199996948243)); ++checks;
        const Word raw_lo = reg_cal_scale::COEFF::from_gain((0.0) - 10000.0);
        const double rt_lo = reg_cal_scale::COEFF::to_gain(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (1310.7199996948243)); ++checks;
        dev.write_cal_scale_coeff_gain(32767.999992370605);
        assert(abs_d(dev.read_cal_scale_coeff_gain() - (32767.999992370605)) <= (1310.7199996948243)); ++checks;
    }
    { // Physical unit test: CH0_CTRL.GAIN (dB)
        const Word raw_mid = reg_ch0_ctrl::GAIN::from_dB(5.0250000000000004);
        const double rt_mid = reg_ch0_ctrl::GAIN::to_dB(raw_mid);
        assert(abs_d(rt_mid - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
        const Word raw_hi = reg_ch0_ctrl::GAIN::from_dB((10.0) + 10000.0);
        const double rt_hi = reg_ch0_ctrl::GAIN::to_dB(raw_hi);
        assert(abs_d(rt_hi - (10.0)) <= (0.19899999999999998)); ++checks;
        const Word raw_lo = reg_ch0_ctrl::GAIN::from_dB((0.050000000000000003) - 10000.0);
        const double rt_lo = reg_ch0_ctrl::GAIN::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.050000000000000003)) <= (0.19899999999999998)); ++checks;
        dev.write_ch0_ctrl_gain_dB(5.0250000000000004);
        assert(abs_d(dev.read_ch0_ctrl_gain_dB() - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
        dev.write_ch0_ctrl_gain(units::Decibels{5.0250000000000004});
        assert(abs_d(dev.read_ch0_ctrl_gain_qty().value - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
    }
    { // Physical unit test: CH1_CTRL.GAIN (dB)
        const Word raw_mid = reg_ch1_ctrl::GAIN::from_dB(5.0250000000000004);
        const double rt_mid = reg_ch1_ctrl::GAIN::to_dB(raw_mid);
        assert(abs_d(rt_mid - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
        const Word raw_hi = reg_ch1_ctrl::GAIN::from_dB((10.0) + 10000.0);
        const double rt_hi = reg_ch1_ctrl::GAIN::to_dB(raw_hi);
        assert(abs_d(rt_hi - (10.0)) <= (0.19899999999999998)); ++checks;
        const Word raw_lo = reg_ch1_ctrl::GAIN::from_dB((0.050000000000000003) - 10000.0);
        const double rt_lo = reg_ch1_ctrl::GAIN::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.050000000000000003)) <= (0.19899999999999998)); ++checks;
        dev.write_ch1_ctrl_gain_dB(5.0250000000000004);
        assert(abs_d(dev.read_ch1_ctrl_gain_dB() - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
        dev.write_ch1_ctrl_gain(units::Decibels{5.0250000000000004});
        assert(abs_d(dev.read_ch1_ctrl_gain_qty().value - (5.0250000000000004)) <= (0.19899999999999998)); ++checks;
    }
    std::printf("Auto-generated C++20 unit test `v2_telemetry_hub` PASSED (%u checks across 4 physical field(s))\n", checks);
    return 0;
}
