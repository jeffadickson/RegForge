# 3-Round Paired System Review: Experienced FPGA Designer + Senior Embedded Software Engineer

Two senior domain specialists audited the entire **RegForge** hardware/software/verification/GSE stack across **3 full engineering rounds**:

- **Kenji Takahashi** — Principal FPGA Architect (20+ years Xilinx/Microsemi RTG4/Lattice RTL, timing closure, spaceflight TMR/ECC, CDC/RDC sign-off)
- **Hannah Morales** — Principal Embedded Software Architect (18+ years bare-metal ARM/RISC-V/PowerPC flight software, MISRA-C++20/C99, watchdog safety & GSE telemetry)

---

## Round 1 — Radiation Hardening Mechanics, Timed Watchdog Locks & Compiler Ordering Safety

### Expert Reports
- **FPGA Designer (Kenji)**:
  1. TMR scrubbing previously gated feedback on `disagree` — creating a single-point-of-failure on the comparator clock-enable path. **Recommendation:** unconditionally self-refresh `q_a <= voted; q_b <= voted; q_c <= voted;` on **every idle clock cycle** while keeping `scrub_pulse <= disagree` for telemetry counting.
  2. Multi-register cross-clock configurations need an **atomic multi-register CDC mailbox** (`@mailbox`) so N registers cross together in ONE coherent ready/valid handshake on commit rather than word-by-word.
  3. Timed sequence locks (`LK_*_SEQ_TIMEOUT` / `LK_*_UNLOCK_TIMEOUT`) were parameterized on `_regblock` only — `_axi4_lite`, `_apb4`, and `_top` wrappers must forward those parameters so integrators can override synthesis vs. simulation timeouts cleanly.
  4. `irq_o` aggregation OR'd all bits of an `irq = true` register, which falsely asserted `irq_o` when a non-interrupt `ro` status bit (e.g., `WDT_STATUS.ACTIVE = 1`) lived in the same register.
  5. Add an RDC-safe async-assert / sync-deassert reset bridge (`{name}_rst_sync`) to `*_cdc_prims.sv`.
- **Embedded Software Engineer (Hannah)**:
  1. Multi-register CDC mailboxes are vulnerable to `-O3` compiler write reordering — C++20 must emit a strongly-typed `send_mbox_<group>(...)` helper with `std::atomic_signal_fence(std::memory_order_release)` between staging writes and the commit write.
  2. Timed 3-byte watchdog locks need compile-time `LockInfo_*` metadata (`kKeyWidth`, `kKeyCount`, `kSeqTimeoutCycles`, `kUnlockTimeoutCycles`) and ordering fences inside `unlock_*()`.
  3. Flight firmware prohibits unbounded `while` spin loops — add MISRA-safe bounded `poll_until_set(offset, mask, max_iters)` and `poll_until_clear(...)`.

### Changes Implemented (Round 1)
- Upgraded `rf_tmr_reg` in `HardeningPrimitives.cs` to unconditional every-cycle majority-voted self-refresh.
- Implemented grouped multi-register atomic CDC Mailboxes (`@mailbox` + `mailbox_group` + `mailbox_commit`) across parser, DRC, RTL, testbench, C++, Python, and C# HSE (showcased by 96-bit `RF_PACKET` in `01_spacecraft_telemetry.rfg`).
- Implemented 3-byte timed sequence locks (`key_bytes`, `seq_timeout_cycles`/`seq_timeout_ms`, `unlock_timeout_cycles`/`unlock_timeout_s = 60.0`, `auto_relock_after_write`) with parameter forwarding through `_axi4_lite`, `_apb4`, and `_top` (showcased by `06_watchdog_seq_lock.rfg`).
- Restricted `irq_o` aggregation strictly to interrupt-clearable/HW-set fields (`w1c`, `w0c`, `rc`, `hw=set`).
- Added `{name}_rst_sync` to `CdcPrimitives.cs`.
- Added `send_mbox_*`, `LockInfo_*`, release fences, and bounded `poll_until_set`/`poll_until_clear` to `CppHeaderGenerator.cs`.

---

## Round 2 — Bus Fairness, Full Cameo.Formal Proof Coverage & Embedded BIST / C99 Ergonomics

### Expert Reports
- **FPGA Designer (Kenji)**:
  1. The 2-to-1 bus arbiter in `{name}_top.sv` used strict Host priority, risking Debug UART starvation under 100%-duty-cycle CPU bursts. **Recommendation:** upgrade to a fair alternating **Round-Robin 2-to-1 arbiter** guaranteeing bounded latency for both masters.
  2. Formal verification should emit **full `Cameo.Formal` (`.cameo`) contracts** with 100% parity alongside `.vfc` — covering `_regblock.cameo`, `_axi4_lite.cameo`, AND standalone hardening primitive contracts (`_tmr_reg.cameo`, `_parity_reg.cameo`, `_secded_reg.cameo`, `_shadow_reg.cameo`) directly provable by VeloFormal!
- **Embedded Software Engineer (Hannah)**:
  1. Embedded bootloaders and telemetry shells need a compile-time `constexpr RegisterMeta kRegisterTable[]` descriptor array and a one-call `verify_reset_defaults()` boot BIST in `*_regs.hpp`.
  2. Bare-metal C99 headers (`*_regs.h`) should also provide `*_WMASK_PACK(mask, val)` and `*_KEY_0..N` lock sequence macros so C bootloaders match C++20 safety.

### Changes Implemented (Round 2)
- Upgraded `{name}_top.sv` in `UartDebugGenerator.cs` to fair alternating Round-Robin arbitration (`rr_prefer_uart`).
- Expanded `FormalContractGenerator.cs` & `RegForgePipeline.cs` to emit full `Cameo.Formal` `.cameo` contracts for `_regblock`, `_axi4_lite`, `_tmr_reg`, `_parity_reg`, `_secded_reg`, and `_shadow_reg` alongside `.vfc` — all proved unbounded & non-vacuous in `scripts/verify_all.ps1`.
- Added `kRegisterTable[]` + `verify_reset_defaults()` to `CppHeaderGenerator.cs` and `*_WMASK_PACK` / `*_KEY_N` macros to `CHeaderGenerator.cs`.

---

## Round 3 — Ecosystem Migration Translators (Top 3 Utilities in C# & Python) & Final Verification

### Expert Reports
- **FPGA Designer (Kenji) & Embedded Software Engineer (Hannah)**:
  1. Real teams adopting RegForge already own legacy register maps in the **top 3 open-source register utilities**: **PeakRDL / SystemRDL 2.0 (`.rdl`)**, **hdl-registers (`.toml`)**, and **OpenTitan `reggen` (`.hjson`)**.
  2. Providing turnkey **C# AND Python translators** (`regforge translate` + `regforge-translate`) that migrate those formats directly into Cameo-Reg (`.rfg`) — preserving OpenTitan `REGWEN` → `@lock(mode = "lock_until_reset")` and `shadowed: true` → `hardening = "shadow"`, hdl-registers enumerations/modes, and PeakRDL parity/access rules — eliminates migration friction.
  3. Ground-support clients (C# & Python HSE) need first-class `SendMailboxGroup` / `send_mailbox_group` so HSE scripts can exercise multi-register atomic CDC mailboxes cleanly.

### Changes Implemented (Round 3)
- Implemented bidirectional **C# (`src/RegForge.Core/Translators/UtilityTranslators.cs`)** and **Python (`runtime/python/regforge_hse/translators.py`)** translators for **PeakRDL (`.rdl`)**, **hdl-registers (`.toml`)**, and **OpenTitan `reggen` (`.hjson`)**, wired into `regforge translate` and `regforge-translate` plus automatic `.toml`/`.hjson` loading in `SpecImporters.LoadAuto`.
- Added 3 translator test fixtures (`examples/translators/peakrdl_spi.rdl`, `hdl_registers_dma.toml`, `opentitan_aes.hjson`) and conformance tests in both xUnit (`RegForgeTests.cs`) and Python (`test_regforge_hse.py`).
- Added `SendMailboxGroup` / `send_mailbox_group` to C# & Python HSE clients.
- Passed all **8+1 verification gates** across all **6 examples** (`spacecraft_ctrl`, `spacewire_dsp`, `minimal_gpio`, `sensor_hub`, `uart_periph`, `watchdog_ctrl`) with 0 warnings and 0 errors.
