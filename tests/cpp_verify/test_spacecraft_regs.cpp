// Embedded C++20 verification test compiled with:
//   g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti
#include <cassert>
#include <cstdio>
#include <cstdint>
#include <unordered_map>

#include "spacecraft_ctrl_regs.hpp"

using namespace regforge::spacecraft_ctrl;

// Zero-dependency mock bus proving pluggable transport concept
struct MockBus {
    std::unordered_map<uintptr_t, Word>* regs;
    int shadow_stage_count{0};
    Word shadow_pending{0};
    int unlock_step{0};

    Word read(uintptr_t off) const noexcept {
        auto it = regs->find(off);
        return it == regs->end() ? 0U : it->second;
    }

    void write(uintptr_t off, Word val) const noexcept {
        // Handle atomic upper-half write-mask for GPIO_ATOMIC
        if (off == reg_gpio_atomic::kOffset) {
            const Word mask = (val >> 16U) & 0xFFFFU;
            const Word cur  = read(off);
            (*regs)[off] = (cur & ~mask) | (val & mask);
            return;
        }
        (*regs)[off] = val;
    }
};

int main() {
    std::unordered_map<uintptr_t, Word> mem;
    mem[reg_rf_magic_id::kOffset]    = BlockInfo::kMagicId;
    mem[reg_rf_schema_hash::kOffset] = BlockInfo::kSchemaHash;
    mem[reg_gpio_atomic::kOffset]    = reg_gpio_atomic::kResetValue;
    mem[reg_flight_ctrl::kOffset]    = reg_flight_ctrl::kResetValue;
    mem[reg_pyro_arm::kOffset]       = reg_pyro_arm::kResetValue;

    Device<MockBus> dev{MockBus{&mem}};

    // 1. Fingerprint verification
    assert(dev.verify_fingerprint());

    // 2. Configurable Bit Packing (Packed fluent builder + RawBits BitUnion)
    auto packed = reg_flight_ctrl::Packed{}
                      .set_enable(1U)
                      .set_mode(OpMode::NOMINAL)
                      .set_pwm_lim(0xC8U);
    assert(packed.get_enable() == 1U);
    assert(packed.get_mode() == OpMode::NOMINAL);
    assert(packed.get_pwm_lim() == 0xC8U);

    reg_flight_ctrl::BitUnion u{};
    u.raw = packed.raw();
    assert(u.bits.enable == 1U);
    assert(u.bits.mode == static_cast<Word>(OpMode::NOMINAL));
    assert(u.bits.pwm_lim == 0xC8U);

    // 3. RAII ScopedUnlock + write
    {
        Device<MockBus>::ScopedUnlock_FLIGHT_LOCK guard(dev);
        dev.write_flight_ctrl(packed);
    }
    assert(dev.read_flight_ctrl_packed().get_mode() == OpMode::NOMINAL);

    // 4. Atomic upper-half write-mask single-write bit operations
    assert(dev.read_gpio_atomic() == 0x530U);
    dev.write_gpio_atomic_masked(reg_gpio_atomic::HEATERS::kMask, reg_gpio_atomic::HEATERS::encode(0x9U));
    assert(dev.read_gpio_atomic() == 0x539U);
    dev.set_bits(reg_gpio_atomic::kOffset, 0x0002U, /*upper_half_mask=*/true);
    assert(dev.read_gpio_atomic() == 0x53BU);
    dev.clear_bits(reg_gpio_atomic::kOffset, 0x0001U, /*upper_half_mask=*/true);
    assert(dev.read_gpio_atomic() == 0x53AU);

    // 5. Shadowed dual-write helper
    dev.write_pyro_arm(0x0001A55AU);
    assert(dev.read_pyro_arm() == 0x0001A55AU);

    // 6. Multi-Register Atomic CDC Mailbox sender + bounded MISRA polling + BIST metadata
    dev.send_mbox_rf_packet(0x0010U, 0x12345678U, 0x0001U);
    assert(dev.read_rf_pkt_hdr() == 0x0010U);
    assert(dev.read_rf_pkt_data() == 0x12345678U);
    assert(dev.read_rf_pkt_commit() == 0x0001U);
    assert(dev.poll_until_set(reg_rf_pkt_commit::kOffset, 0x0001U, 10U));
    assert(dev.poll_until_clear(reg_rf_pkt_commit::kOffset, 0x8000U, 10U));
    assert(dev.verify_reset_defaults());
    static_assert(Device<MockBus>::kRegisterCount > 10U);
    static_assert(Device<MockBus>::LockInfo_FLIGHT_LOCK::kKeyCount == 2U);

    // 7. Health snapshot
    auto h = dev.read_health();
    assert(h.is_healthy());

    std::printf("C++20 embedded verification PASSED (Schema 0x%08X)\n", BlockInfo::kSchemaHash);
    return 0;
}
