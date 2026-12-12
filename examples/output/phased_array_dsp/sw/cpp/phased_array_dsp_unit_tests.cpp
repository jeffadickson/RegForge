// Auto-generated freestanding C++20 static-allocation physical-unit & HAL test for `phased_array_dsp`
// Compile: g++ -std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -DREGFORGE_FORBID_DYNAMIC_ALLOCATION
#include <array>
#include <cassert>
#include <cstdint>
#include <cstdio>
#include "phased_array_dsp_regs.hpp"

using namespace regforge::phased_array_dsp;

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
    { // Physical unit test: DAC_CTRL.VBIAS (V)
        const Word raw_mid = reg_dac_ctrl::VBIAS::from_V(1.6499999999999999);
        const double rt_mid = reg_dac_ctrl::VBIAS::to_V(raw_mid);
        assert(abs_d(rt_mid - (1.6499999999999999)) <= (0.066000000000000003)); ++checks;
        const Word raw_hi = reg_dac_ctrl::VBIAS::from_V((3.2999999999999998) + 10000.0);
        const double rt_hi = reg_dac_ctrl::VBIAS::to_V(raw_hi);
        assert(abs_d(rt_hi - (3.2999999999999998)) <= (0.066000000000000003)); ++checks;
        const Word raw_lo = reg_dac_ctrl::VBIAS::from_V((0.0) - 10000.0);
        const double rt_lo = reg_dac_ctrl::VBIAS::to_V(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (0.066000000000000003)); ++checks;
        dev.write_dac_ctrl_vbias_V(1.6499999999999999);
        assert(abs_d(dev.read_dac_ctrl_vbias_V() - (1.6499999999999999)) <= (0.066000000000000003)); ++checks;
        dev.write_dac_ctrl_vbias(units::Volts{1.6499999999999999});
        assert(abs_d(dev.read_dac_ctrl_vbias_qty().value - (1.6499999999999999)) <= (0.066000000000000003)); ++checks;
    }
    { // Physical unit test: DAC_CTRL.VSTEER (V)
        const Word raw_mid = reg_dac_ctrl::VSTEER::from_V(0.0);
        const double rt_mid = reg_dac_ctrl::VSTEER::to_V(raw_mid);
        assert(abs_d(rt_mid - (0.0)) <= (0.40000000000000002)); ++checks;
        const Word raw_hi = reg_dac_ctrl::VSTEER::from_V((10.0) + 10000.0);
        const double rt_hi = reg_dac_ctrl::VSTEER::to_V(raw_hi);
        assert(abs_d(rt_hi - (10.0)) <= (0.40000000000000002)); ++checks;
        const Word raw_lo = reg_dac_ctrl::VSTEER::from_V((-10.0) - 10000.0);
        const double rt_lo = reg_dac_ctrl::VSTEER::to_V(raw_lo);
        assert(abs_d(rt_lo - (-10.0)) <= (0.40000000000000002)); ++checks;
        dev.write_dac_ctrl_vsteer_V(0.0);
        assert(abs_d(dev.read_dac_ctrl_vsteer_V() - (0.0)) <= (0.40000000000000002)); ++checks;
        dev.write_dac_ctrl_vsteer(units::Volts{0});
        assert(abs_d(dev.read_dac_ctrl_vsteer_qty().value - (0)) <= (0.40000000000000002)); ++checks;
    }
    { // Physical unit test: TEMP_SNS.PA_TEMP (C)
        const Word raw_mid = reg_temp_sns::PA_TEMP::from_C(42.5);
        const double rt_mid = reg_temp_sns::PA_TEMP::to_C(raw_mid);
        assert(abs_d(rt_mid - (42.5)) <= (3.3000000000000003)); ++checks;
        const Word raw_hi = reg_temp_sns::PA_TEMP::from_C((125.0) + 10000.0);
        const double rt_hi = reg_temp_sns::PA_TEMP::to_C(raw_hi);
        assert(abs_d(rt_hi - (125.0)) <= (3.3000000000000003)); ++checks;
        const Word raw_lo = reg_temp_sns::PA_TEMP::from_C((-40.0) - 10000.0);
        const double rt_lo = reg_temp_sns::PA_TEMP::to_C(raw_lo);
        assert(abs_d(rt_lo - (-40.0)) <= (3.3000000000000003)); ++checks;
        dev.write_temp_sns_pa_temp_C(42.5);
        assert(abs_d(dev.read_temp_sns_pa_temp_C() - (42.5)) <= (3.3000000000000003)); ++checks;
        dev.write_temp_sns_pa_temp(units::Celsius{42.5});
        assert(abs_d(dev.read_temp_sns_pa_temp_qty().value - (42.5)) <= (3.3000000000000003)); ++checks;
    }
    { // Physical unit test: CH0_PHASE_GAIN.PHASE_DEG (deg)
        const Word raw_mid = reg_ch0_phase_gain::PHASE_DEG::from_deg(180.0);
        const double rt_mid = reg_ch0_phase_gain::PHASE_DEG::to_deg(raw_mid);
        assert(abs_d(rt_mid - (180.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_hi = reg_ch0_phase_gain::PHASE_DEG::from_deg((360.0) + 10000.0);
        const double rt_hi = reg_ch0_phase_gain::PHASE_DEG::to_deg(raw_hi);
        assert(abs_d(rt_hi - (360.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_lo = reg_ch0_phase_gain::PHASE_DEG::from_deg((0.0) - 10000.0);
        const double rt_lo = reg_ch0_phase_gain::PHASE_DEG::to_deg(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch0_phase_gain_phase_deg_deg(180.0);
        assert(abs_d(dev.read_ch0_phase_gain_phase_deg_deg() - (180.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch0_phase_gain_phase_deg(units::Degrees{180});
        assert(abs_d(dev.read_ch0_phase_gain_phase_deg_qty().value - (180)) <= (7.2000000000000002)); ++checks;
    }
    { // Physical unit test: CH0_PHASE_GAIN.ATTEN_DB (dB)
        const Word raw_mid = reg_ch0_phase_gain::ATTEN_DB::from_dB(31.75);
        const double rt_mid = reg_ch0_phase_gain::ATTEN_DB::to_dB(raw_mid);
        assert(abs_d(rt_mid - (31.75)) <= (1.27)); ++checks;
        const Word raw_hi = reg_ch0_phase_gain::ATTEN_DB::from_dB((63.5) + 10000.0);
        const double rt_hi = reg_ch0_phase_gain::ATTEN_DB::to_dB(raw_hi);
        assert(abs_d(rt_hi - (63.5)) <= (1.27)); ++checks;
        const Word raw_lo = reg_ch0_phase_gain::ATTEN_DB::from_dB((0.0) - 10000.0);
        const double rt_lo = reg_ch0_phase_gain::ATTEN_DB::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (1.27)); ++checks;
        dev.write_ch0_phase_gain_atten_db_dB(31.75);
        assert(abs_d(dev.read_ch0_phase_gain_atten_db_dB() - (31.75)) <= (1.27)); ++checks;
        dev.write_ch0_phase_gain_atten_db(units::Decibels{31.75});
        assert(abs_d(dev.read_ch0_phase_gain_atten_db_qty().value - (31.75)) <= (1.27)); ++checks;
    }
    { // Physical unit test: CH0_RSSI.RSSI_RAW (dBm)
        const Word raw_mid = reg_ch0_rssi::RSSI_RAW::from_dBm(327.67500000000001);
        const double rt_mid = reg_ch0_rssi::RSSI_RAW::to_dBm(raw_mid);
        assert(abs_d(rt_mid - (327.67500000000001)) <= (13.107000000000001)); ++checks;
        const Word raw_hi = reg_ch0_rssi::RSSI_RAW::from_dBm((655.35000000000002) + 10000.0);
        const double rt_hi = reg_ch0_rssi::RSSI_RAW::to_dBm(raw_hi);
        assert(abs_d(rt_hi - (655.35000000000002)) <= (13.107000000000001)); ++checks;
        const Word raw_lo = reg_ch0_rssi::RSSI_RAW::from_dBm((0.0) - 10000.0);
        const double rt_lo = reg_ch0_rssi::RSSI_RAW::to_dBm(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (13.107000000000001)); ++checks;
    }
    { // Physical unit test: CH1_PHASE_GAIN.PHASE_DEG (deg)
        const Word raw_mid = reg_ch1_phase_gain::PHASE_DEG::from_deg(180.0);
        const double rt_mid = reg_ch1_phase_gain::PHASE_DEG::to_deg(raw_mid);
        assert(abs_d(rt_mid - (180.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_hi = reg_ch1_phase_gain::PHASE_DEG::from_deg((360.0) + 10000.0);
        const double rt_hi = reg_ch1_phase_gain::PHASE_DEG::to_deg(raw_hi);
        assert(abs_d(rt_hi - (360.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_lo = reg_ch1_phase_gain::PHASE_DEG::from_deg((0.0) - 10000.0);
        const double rt_lo = reg_ch1_phase_gain::PHASE_DEG::to_deg(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch1_phase_gain_phase_deg_deg(180.0);
        assert(abs_d(dev.read_ch1_phase_gain_phase_deg_deg() - (180.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch1_phase_gain_phase_deg(units::Degrees{180});
        assert(abs_d(dev.read_ch1_phase_gain_phase_deg_qty().value - (180)) <= (7.2000000000000002)); ++checks;
    }
    { // Physical unit test: CH1_PHASE_GAIN.ATTEN_DB (dB)
        const Word raw_mid = reg_ch1_phase_gain::ATTEN_DB::from_dB(31.75);
        const double rt_mid = reg_ch1_phase_gain::ATTEN_DB::to_dB(raw_mid);
        assert(abs_d(rt_mid - (31.75)) <= (1.27)); ++checks;
        const Word raw_hi = reg_ch1_phase_gain::ATTEN_DB::from_dB((63.5) + 10000.0);
        const double rt_hi = reg_ch1_phase_gain::ATTEN_DB::to_dB(raw_hi);
        assert(abs_d(rt_hi - (63.5)) <= (1.27)); ++checks;
        const Word raw_lo = reg_ch1_phase_gain::ATTEN_DB::from_dB((0.0) - 10000.0);
        const double rt_lo = reg_ch1_phase_gain::ATTEN_DB::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (1.27)); ++checks;
        dev.write_ch1_phase_gain_atten_db_dB(31.75);
        assert(abs_d(dev.read_ch1_phase_gain_atten_db_dB() - (31.75)) <= (1.27)); ++checks;
        dev.write_ch1_phase_gain_atten_db(units::Decibels{31.75});
        assert(abs_d(dev.read_ch1_phase_gain_atten_db_qty().value - (31.75)) <= (1.27)); ++checks;
    }
    { // Physical unit test: CH1_RSSI.RSSI_RAW (dBm)
        const Word raw_mid = reg_ch1_rssi::RSSI_RAW::from_dBm(327.67500000000001);
        const double rt_mid = reg_ch1_rssi::RSSI_RAW::to_dBm(raw_mid);
        assert(abs_d(rt_mid - (327.67500000000001)) <= (13.107000000000001)); ++checks;
        const Word raw_hi = reg_ch1_rssi::RSSI_RAW::from_dBm((655.35000000000002) + 10000.0);
        const double rt_hi = reg_ch1_rssi::RSSI_RAW::to_dBm(raw_hi);
        assert(abs_d(rt_hi - (655.35000000000002)) <= (13.107000000000001)); ++checks;
        const Word raw_lo = reg_ch1_rssi::RSSI_RAW::from_dBm((0.0) - 10000.0);
        const double rt_lo = reg_ch1_rssi::RSSI_RAW::to_dBm(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (13.107000000000001)); ++checks;
    }
    { // Physical unit test: CH2_PHASE_GAIN.PHASE_DEG (deg)
        const Word raw_mid = reg_ch2_phase_gain::PHASE_DEG::from_deg(180.0);
        const double rt_mid = reg_ch2_phase_gain::PHASE_DEG::to_deg(raw_mid);
        assert(abs_d(rt_mid - (180.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_hi = reg_ch2_phase_gain::PHASE_DEG::from_deg((360.0) + 10000.0);
        const double rt_hi = reg_ch2_phase_gain::PHASE_DEG::to_deg(raw_hi);
        assert(abs_d(rt_hi - (360.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_lo = reg_ch2_phase_gain::PHASE_DEG::from_deg((0.0) - 10000.0);
        const double rt_lo = reg_ch2_phase_gain::PHASE_DEG::to_deg(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch2_phase_gain_phase_deg_deg(180.0);
        assert(abs_d(dev.read_ch2_phase_gain_phase_deg_deg() - (180.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch2_phase_gain_phase_deg(units::Degrees{180});
        assert(abs_d(dev.read_ch2_phase_gain_phase_deg_qty().value - (180)) <= (7.2000000000000002)); ++checks;
    }
    { // Physical unit test: CH2_PHASE_GAIN.ATTEN_DB (dB)
        const Word raw_mid = reg_ch2_phase_gain::ATTEN_DB::from_dB(31.75);
        const double rt_mid = reg_ch2_phase_gain::ATTEN_DB::to_dB(raw_mid);
        assert(abs_d(rt_mid - (31.75)) <= (1.27)); ++checks;
        const Word raw_hi = reg_ch2_phase_gain::ATTEN_DB::from_dB((63.5) + 10000.0);
        const double rt_hi = reg_ch2_phase_gain::ATTEN_DB::to_dB(raw_hi);
        assert(abs_d(rt_hi - (63.5)) <= (1.27)); ++checks;
        const Word raw_lo = reg_ch2_phase_gain::ATTEN_DB::from_dB((0.0) - 10000.0);
        const double rt_lo = reg_ch2_phase_gain::ATTEN_DB::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (1.27)); ++checks;
        dev.write_ch2_phase_gain_atten_db_dB(31.75);
        assert(abs_d(dev.read_ch2_phase_gain_atten_db_dB() - (31.75)) <= (1.27)); ++checks;
        dev.write_ch2_phase_gain_atten_db(units::Decibels{31.75});
        assert(abs_d(dev.read_ch2_phase_gain_atten_db_qty().value - (31.75)) <= (1.27)); ++checks;
    }
    { // Physical unit test: CH2_RSSI.RSSI_RAW (dBm)
        const Word raw_mid = reg_ch2_rssi::RSSI_RAW::from_dBm(327.67500000000001);
        const double rt_mid = reg_ch2_rssi::RSSI_RAW::to_dBm(raw_mid);
        assert(abs_d(rt_mid - (327.67500000000001)) <= (13.107000000000001)); ++checks;
        const Word raw_hi = reg_ch2_rssi::RSSI_RAW::from_dBm((655.35000000000002) + 10000.0);
        const double rt_hi = reg_ch2_rssi::RSSI_RAW::to_dBm(raw_hi);
        assert(abs_d(rt_hi - (655.35000000000002)) <= (13.107000000000001)); ++checks;
        const Word raw_lo = reg_ch2_rssi::RSSI_RAW::from_dBm((0.0) - 10000.0);
        const double rt_lo = reg_ch2_rssi::RSSI_RAW::to_dBm(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (13.107000000000001)); ++checks;
    }
    { // Physical unit test: CH3_PHASE_GAIN.PHASE_DEG (deg)
        const Word raw_mid = reg_ch3_phase_gain::PHASE_DEG::from_deg(180.0);
        const double rt_mid = reg_ch3_phase_gain::PHASE_DEG::to_deg(raw_mid);
        assert(abs_d(rt_mid - (180.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_hi = reg_ch3_phase_gain::PHASE_DEG::from_deg((360.0) + 10000.0);
        const double rt_hi = reg_ch3_phase_gain::PHASE_DEG::to_deg(raw_hi);
        assert(abs_d(rt_hi - (360.0)) <= (7.2000000000000002)); ++checks;
        const Word raw_lo = reg_ch3_phase_gain::PHASE_DEG::from_deg((0.0) - 10000.0);
        const double rt_lo = reg_ch3_phase_gain::PHASE_DEG::to_deg(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch3_phase_gain_phase_deg_deg(180.0);
        assert(abs_d(dev.read_ch3_phase_gain_phase_deg_deg() - (180.0)) <= (7.2000000000000002)); ++checks;
        dev.write_ch3_phase_gain_phase_deg(units::Degrees{180});
        assert(abs_d(dev.read_ch3_phase_gain_phase_deg_qty().value - (180)) <= (7.2000000000000002)); ++checks;
    }
    { // Physical unit test: CH3_PHASE_GAIN.ATTEN_DB (dB)
        const Word raw_mid = reg_ch3_phase_gain::ATTEN_DB::from_dB(31.75);
        const double rt_mid = reg_ch3_phase_gain::ATTEN_DB::to_dB(raw_mid);
        assert(abs_d(rt_mid - (31.75)) <= (1.27)); ++checks;
        const Word raw_hi = reg_ch3_phase_gain::ATTEN_DB::from_dB((63.5) + 10000.0);
        const double rt_hi = reg_ch3_phase_gain::ATTEN_DB::to_dB(raw_hi);
        assert(abs_d(rt_hi - (63.5)) <= (1.27)); ++checks;
        const Word raw_lo = reg_ch3_phase_gain::ATTEN_DB::from_dB((0.0) - 10000.0);
        const double rt_lo = reg_ch3_phase_gain::ATTEN_DB::to_dB(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (1.27)); ++checks;
        dev.write_ch3_phase_gain_atten_db_dB(31.75);
        assert(abs_d(dev.read_ch3_phase_gain_atten_db_dB() - (31.75)) <= (1.27)); ++checks;
        dev.write_ch3_phase_gain_atten_db(units::Decibels{31.75});
        assert(abs_d(dev.read_ch3_phase_gain_atten_db_qty().value - (31.75)) <= (1.27)); ++checks;
    }
    { // Physical unit test: CH3_RSSI.RSSI_RAW (dBm)
        const Word raw_mid = reg_ch3_rssi::RSSI_RAW::from_dBm(327.67500000000001);
        const double rt_mid = reg_ch3_rssi::RSSI_RAW::to_dBm(raw_mid);
        assert(abs_d(rt_mid - (327.67500000000001)) <= (13.107000000000001)); ++checks;
        const Word raw_hi = reg_ch3_rssi::RSSI_RAW::from_dBm((655.35000000000002) + 10000.0);
        const double rt_hi = reg_ch3_rssi::RSSI_RAW::to_dBm(raw_hi);
        assert(abs_d(rt_hi - (655.35000000000002)) <= (13.107000000000001)); ++checks;
        const Word raw_lo = reg_ch3_rssi::RSSI_RAW::from_dBm((0.0) - 10000.0);
        const double rt_lo = reg_ch3_rssi::RSSI_RAW::to_dBm(raw_lo);
        assert(abs_d(rt_lo - (0.0)) <= (13.107000000000001)); ++checks;
    }
    std::printf("Auto-generated C++20 unit test `phased_array_dsp` PASSED (%u checks across 15 physical field(s))\n", checks);
    return 0;
}
