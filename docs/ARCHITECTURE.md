# RegForge Hardware Safety, Hardening & CDC Architecture

## 1. Safety & Radiation-Hardening Primitives (`*_hardening_prims.sv`)

### Parity Check (`parity_even` / `parity_odd`)
- Stores parity bit `p_r` alongside register flops `q_r` with vendor preservation attributes (`dont_touch`/`keep`/`syn_preserve`).
- Continuously monitors `p_r ^ expected_parity(q_r)` every cycle (catches silent SEUs immediately, not only on bus read).
- Asserts `irq_fault_o`, sets `RF_HEALTH_FLAGS.PARITY_ERR`, latches failing offset in `RF_FAULT_ADDR`, increments saturating `PARITY_CNT`, and returns bus `SLVERR` on read.

### Hsiao Minimum Odd-Weight-Column SECDED + Scrubbing (`secded`)
- Mathematically synthesizes an optimal balanced-fan-in Hsiao parity-check matrix $H = [H_d \mid I_m]$ for any register width (`k=8→m=5`, `k=16→m=6`, `k=32→m=7`, `k=64→m=8`).
- **Guaranteed Distance $\ge 4$**:
  - Any 1-bit upset (data or check bit) produces a unique odd-weight syndrome → corrected combinationally on output (`q` and bus read stay 100% clean!).
  - Any 2-bit upset produces a non-zero even-weight syndrome → asserts `dbe_err` + `SLVERR` with zero false single-bit miscorrection!
- **ECC Scrubbing**:
  - `scrub_mode = "auto"` (`SCRUB_PERIOD = 0`): writes corrected `{cb_corr, data_corr}` back into storage flops on the very next cycle when no software write occurs, pulsing `ecc_scrub_pulse_o`.
  - `scrub_mode = "periodic"` (`SCRUB_PERIOD = N`): triggers background scrub healing on the periodic scrub tick so single upsets cannot accumulate into uncorrectable double upsets.

### Triple Modular Redundancy (`tmr`)
- Instantiates 3 physically preserved flop banks (`q_a`, `q_b`, `q_c`) with vendor `dont_touch`/`syn_preserve` attributes.
- Bitwise majority voter `(q_a & q_b) | (q_b & q_c) | (q_a & q_c)` masks any single-replica SEU seamlessly.
- Continuous disagreement detector `(|(q_a ^ q_b)) | (|(q_b ^ q_c))` increments `TMR_CNT` and with `scrub = true` automatically heals the corrupted replica on the next clock cycle.

### Lock Sequence Registers (`@lock`)
- **Multi-step key sequence** (`keys = [K0, K1, ...]`): exact sequential unlock FSM; any wrong write resets to `LOCKED`, sets `LOCK_VIOLATION`, returns `SLVERR`, and increments `LOCK_ERR_CNT`. Keys are NEVER readable over the bus.
- **`auto_relock_after_write`**: immediately returns to `LOCKED` after a single authorized write to any protected register.
- **`timeout_cycles`**: automatically re-locks if idle before completion/write.
- **`lock_until_reset`**: OpenTitan `REGWEN` write-once boot lock.

### Shadowed Dual-Write Registers (`shadow`)
- OpenTitan-inspired 2-phase commit (`q_shadow` + `q_committed`). First write stages `q_shadow`; matching second write commits `q_committed`; mismatched second write flags `SHADOW_UPD_ERR` and reverts `q_shadow`. Continuous comparator flags `SHADOW_STG_ERR` on idle replica upset.

## 2. Atomic Write-Masks (`write_mask = "upper_half"`)
- On a $2N$-bit register (e.g. 32-bit), bits `[31:16]` act as per-bit write enables for data bits `[15:0]`.
- Enables single-cycle, lock-free, interrupt-safe atomic bit set/clear without Read-Modify-Write (`write( (mask << 16) | (val & mask) )`).

## 3. Multi-Clock Domain Crossing (`*_cdc_prims.sv` + XDC/SDC)
- Follows Clifford E. Cummings (SNUG 2008) & CDCForge rules:
  - `sync_ff` (2–4 stages with `ASYNC_REG` / `SHREG_EXTRACT="NO"` / `syn_preserve`)
  - `toggle_pulse` (closed-loop toggle handshake, safe for any fast↔slow clock ratio)
  - `gray_sync` (registered Binary→Gray → N-FF sync → Gray→Binary for monotonic counters)
  - `mcp_handshake` (closed-loop Multi-Cycle Path coherent multi-bit word transfer with zero bitwise tearing)
  - `mailbox` (CDCForge-grade backpressured ready/valid CDC bus mailbox: holds `dst_valid`/`dst_data` strictly stable while `!dst_ready`; returns bus `SLVERR` on TX write-while-full so commands are never silently dropped)
- Emits scoped Vivado `.xdc` and portable Libero/RTG4/Lattice/Gowin `.sdc` timing constraints.
