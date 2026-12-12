/**
 * @file flight_software.cpp
 * @brief StarTracker-G4 Killer End-to-End Embedded C++20 Flight Controller Demo & Unit Test.
 *
 * 100% STATIC ALLOCATION ONLY — zero heap, zero dynamic containers, zero exceptions, zero RTTI!
 * Demonstrates adapting generated RegForge C++20 code cleanly to a real flight application
 * using composable zero-heap Bus Decorators:
 *   Device<LoggingBus<RangeGuardBus<StarTrackerHwSim>, FlightTraceSink>>
 *
 * Compiled with strict freestanding embedded flags:
 *   g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -DREGFORGE_FORBID_DYNAMIC_ALLOCATION
 */
#include <array>
#include <cassert>
#include <cstdint>
#include <cstdio>

#include "static_alloc_checker.hpp"
#include "startracker_g4_regs.hpp"

using namespace regforge::startracker_g4;

/// Ultra-compact statically allocated register backing store (< 384 bytes total RAM, zero heap!)
struct StaticMemSpace {
    static constexpr size_t kMaxSlots = 32U;
    struct Slot { uint16_t offset; Word value; bool used; };
    std::array<Slot, kMaxSlots> slots{};

    [[nodiscard]] Word load(uintptr_t off) const noexcept {
        for (const auto& s : slots)
            if (s.used && s.offset == static_cast<uint16_t>(off)) return s.value;
        return 0U;
    }

    void store(uintptr_t off, Word val) noexcept {
        for (auto& s : slots)
            if (s.used && s.offset == static_cast<uint16_t>(off)) { s.value = val; return; }
        for (auto& s : slots)
            if (!s.used) { s = {static_cast<uint16_t>(off), val, true}; return; }
    }
};
static_assert(sizeof(StaticMemSpace) <= 512U, "StaticMemSpace must keep minimal static RAM footprint");

/// Behavioral hardware simulator implementing StarTracker-G4's atomic write-mask,
/// 3-byte lock FSM, shadowed dual-write, burst star catalog LUT, and health telemetry.
struct StarTrackerHwSim {
    StaticMemSpace* mem;
    int*  lock_step;
    bool* shadow_staged;
    Word* shadow_val;
    int*  slew_commits;

    [[nodiscard]] Word read(uintptr_t off) const noexcept {
        if (off == reg_adcs_safe_lock::kOffset) {
            return static_cast<Word>(((*lock_step) << 1) | ((*lock_step == 3) ? 1 : 0));
        }
        if (off == reg_mode_alias::kOffset) off = reg_adcs_mode_ctrl::kOffset;
        return mem->load(off);
    }

    void write(uintptr_t off, Word val) const noexcept {
        if (off == reg_adcs_safe_lock::kOffset) {
            constexpr Word kSeq[3] = {0x53U, 0x54U, 0x41U};
            if (*lock_step < 3 && (val & 0xFFU) == kSeq[*lock_step]) ++(*lock_step);
            else *lock_step = 0;
            return;
        }
        if (off == reg_adcs_mode_ctrl::kOffset || off == reg_pid_kp::kOffset) {
            if (*lock_step != 3) return; // Blocked while locked!
            *lock_step = 0;              // Auto-relock after 1 protected write!
        }
        if (off == reg_power_switches::kOffset) {
            const Word mask = (val >> 16U) & 0xFFFFU;
            const Word cur  = read(off);
            mem->store(off, (cur & ~mask) | (val & mask));
            return;
        }
        if (off == reg_thruster_arm::kOffset) {
            if (!(*shadow_staged)) { *shadow_staged = true; *shadow_val = val; return; }
            *shadow_staged = false;
            if (*shadow_val == val) mem->store(off, val);
            return;
        }
        if (off == reg_target_commit::kOffset) ++(*slew_commits);
        mem->store(off, val);
    }
};

struct FlightTraceSink {
    uint32_t* events;
    void operator()(bool is_write, uintptr_t off, Word val) const noexcept {
        (void)is_write; (void)off; (void)val;
        ++(*events);
    }
};

using GuardedBus = RangeGuardBus<StarTrackerHwSim>;
using TracedBus  = LoggingBus<GuardedBus, FlightTraceSink>;
using AdcsDevice = Device<TracedBus>;

REGFORGE_ASSERT_STATIC_TYPE(StaticMemSpace);
REGFORGE_ASSERT_STATIC_TYPE(StarTrackerHwSim);
REGFORGE_ASSERT_STATIC_TYPE(GuardedBus);
REGFORGE_ASSERT_STATIC_TYPE(TracedBus);
REGFORGE_ASSERT_STATIC_TYPE(AdcsDevice);

int main() {
    static StaticMemSpace mem{};
    mem.store(reg_rf_magic_id::kOffset,    BlockInfo::kMagicId);
    mem.store(reg_rf_schema_hash::kOffset, BlockInfo::kSchemaHash);
    mem.store(reg_adcs_mode_ctrl::kOffset, reg_adcs_mode_ctrl::kResetValue);
    mem.store(reg_power_switches::kOffset, reg_power_switches::kResetValue);
    mem.store(reg_pid_kp::kOffset,         reg_pid_kp::kResetValue);
    mem.store(reg_thruster_arm::kOffset,   reg_thruster_arm::kResetValue);

    int lock_step = 0, slew_commits = 0;
    bool shadow_staged = false;
    Word shadow_val = 0;
    uint32_t trace_events = 0;

    // Compose zero-heap Decorator Stack: LoggingBus -> RangeGuardBus -> StarTrackerHwSim!
    StarTrackerHwSim hw{&mem, &lock_step, &shadow_staged, &shadow_val, &slew_commits};
    GuardedBus guarded{hw};
    TracedBus  logged{guarded, FlightTraceSink{&trace_events}};
    AdcsDevice adcs{logged};

    // 1. Boot BIST & Fingerprint Check
    assert(adcs.verify_reset_defaults());
    assert(adcs.verify_fingerprint());

    // 2. RangeGuard Decorator blocks unaligned & out-of-bounds accesses safely (zero HardFault!)
    (void)adcs.read_raw(0x003U);     // unaligned -> caught by RangeGuardBus!
    (void)adcs.read_raw(0x10000U);   // out-of-range -> caught by RangeGuardBus!

    // 3. Atomic Upper-Half Write-Mask: power on Star-Tracker Camera & all 3 Reaction Wheels in 1 bus write!
    adcs.write_power_switches_masked(
        reg_power_switches::CAM_PWR::kMask | reg_power_switches::RW_PWR::kMask,
        reg_power_switches::CAM_PWR::encode(1U) | reg_power_switches::RW_PWR::encode(0x7U));
    auto pwr = adcs.read_power_switches_packed();
    assert(pwr.get_cam_pwr() == 1U);
    assert(pwr.get_rw_pwr() == 7U);
    assert(pwr.get_gyro_pwr() == 1U);   // Preserved without RMW!
    assert(pwr.get_heater_en() == 1U);  // Preserved without RMW!

    // 4. Load 16-entry Star Catalog LUT Burst Memory Window
    for (uintptr_t i = 0; i < 16U; ++i) {
        adcs.write_raw(reg_star_catalog_lut::kOffset + i * BlockInfo::kAddrStride, static_cast<Word>(0x57A00000U + i));
    }
    assert(adcs.read_raw(reg_star_catalog_lut::kOffset + 15U * 4U) == 0x57A0000FU);

    // 5. Verify 3-Byte ADCS_SAFE_LOCK blocks write while locked, then unlocks via RAII ScopedUnlock!
    auto targetMode = reg_adcs_mode_ctrl::Packed{}
                          .set_wheel_en(1U)
                          .set_mode(AttitudeMode::STAR_LOCK)
                          .set_kalman_en(1U);
    adcs.write_adcs_mode_ctrl(targetMode); // Locked -> ignored!
    assert(adcs.read_adcs_mode_ctrl_packed().get_mode() == AttitudeMode::SAFE);

    {
        AdcsDevice::ScopedUnlock_ADCS_SAFE_LOCK guard(adcs);
        adcs.write_adcs_mode_ctrl(targetMode);
    }
    assert(adcs.read_adcs_mode_ctrl_packed().get_mode() == AttitudeMode::STAR_LOCK);
    assert(adcs.read_mode_alias() == targetMode.raw()); // Zero-flop alias matches!

    // 6. Shadowed Dual-Write Thruster Arming
    auto arm = reg_thruster_arm::Packed{}.set_arm_sig(0xA55AU).set_valve_en(1U);
    adcs.write_thruster_arm(arm);
    assert(adcs.read_thruster_arm_packed().get_valve_en() == 1U);

    // 7. Launch 96-Bit Atomic CDC Slew Maneuver + Strongly Typed Dimensional Units (1200.0_mdeg_s == 1.2_deg_s!)
    using namespace regforge::startracker_g4::units;
    static_assert(reg_target_commit::MAX_RATE_MDPS::in_range(1200U));
    static_assert(!reg_target_commit::MAX_RATE_MDPS::in_range(9999U));
    static_assert(reg_target_commit::MAX_RATE_MDPS::to_deg_s(1200U) > 1.19);
    static_assert(reg_target_commit::MAX_RATE_MDPS::from_deg_s(1.2) == 1200U);
    static_assert(reg_target_commit::MAX_RATE_MDPS::from_qty(1200.0_mdeg_s) == 1200U);
    static_assert(reg_target_commit::MAX_RATE_MDPS::from_qty(1.2_deg_s) == 1200U);
    static_assert(reg_target_commit::MAX_RATE_MDPS::from_deg_s(999.0) == 5000U); // Auto-clamped (zero wraparound!)
    adcs.send_mbox_slew_target(101287155U, 16716116U, reg_target_commit::Packed{}.set_max_rate_mdps(reg_target_commit::MAX_RATE_MDPS::from_qty(1200.0_mdeg_s)).set_maneuver_id(7U).raw());
    assert(adcs.read_target_commit_max_rate_mdps_qty().value > 1.19 && adcs.read_target_commit_max_rate_mdps_qty().value < 1.21);
    assert(slew_commits == 1);
    assert(adcs.read_target_ra() == 101287155U);

    // 8. Bounded MISRA poll & Health check
    assert(adcs.poll_until_set(reg_power_switches::kOffset, reg_power_switches::CAM_PWR::kMask, 16U));
    assert(adcs.read_health().is_healthy());
    assert(trace_events > 30U);

    std::printf("StarTracker-G4 E2E C++20 Static-Alloc Flight Software PASSED (%u traced bus ops, Schema 0x%08X)\n",
                trace_events, BlockInfo::kSchemaHash);
    return 0;
}
