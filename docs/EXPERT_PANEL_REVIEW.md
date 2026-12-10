# RegForge 5-Iteration Expert Panel Review & Flagship Hardening Record

RegForge underwent **five structured design-and-verification iterations** critiqued by a 3-member panel of seasoned FPGA architects and daily users of PeakRDL, Agnisys IDesignSpec, OpenTitan `reggen`, hdl-registers, Axion-HDL, and Corsair:

- **Dr. Elena Vance** — Principal Spaceflight / Rad-Hard FPGA Architect (RTG4, RTAX, Virtex-5QV; Agnisys IDesignSpec & OpenTitan user)
- **Marcus Chen** — Staff SoC & Formal Verification Lead (PeakRDL, SystemRDL 2.0, UVM, Cocotb, SymbiYosys & VeloFormal user)
- **Priya Nair** — Principal Flight Software & Ground Support Lead (hdl-registers, Axion-HDL, Corsair, MISRA C++20, Python & C# GSE user)

---

## Iteration 1 — Radiation-Hardened Silicon, ECC Scrubbing Control & Bus Completeness
**Panel Critique (Dr. Elena Vance):**
- `scrub_req` on `rf_secded_reg` was previously tied to `1'b0`; flight software and ground support had no way to enable/disable background scrubbing, trigger an on-demand scrub sweep, or monitor healed-upset counts (`SCRUB_CNT`).
- TMR registers needed matching `scrub_en` / `scrub_req` / `scrub_pulse` observability.
- Production IP blocks need an aggregated peripheral `irq_o` output and clean **external register/FIFO window** pass-through ports (`@reg(external = true)`).

**Implemented & Verified:**
- Auto-generated **`RF_SCRUB_CTRL`** CSR (`SCRUB_EN`, `SCRUB_FORCE` w1p, `SCRUB_CNT_CLR`, saturating `SCRUB_CNT`) wired into all `rf_secded_reg` and `rf_tmr_reg` instances.
- Implemented `@reg(external = true)` pass-through bus ports (`ext_*_wr_o`, `ext_*_rd_o`, `ext_*_wdata_o`, `ext_*_wstrb_o`, `ext_*_rdata_i`, `ext_*_err_i`) and `@reg(irq = true)` aggregation to `irq_o` across `_regblock`, `_axi4_lite`, `_apb4`, and `_top`.
- Added `TELEM_FIFO` (external) and `IRQ_STATUS` (`irq = true`) to `01_spacecraft_telemetry.rfg` and verified live in simulation.

---

## Iteration 2 — Multi-Tool Formal Verification Suite Generation
**Panel Critique (Marcus Chen):**
- Emitting only a single basic `.vfc` file leaves AXI4-Lite AMBA channel stability, hardening primitive invariants, Cameo.Formal parity, and SymbiYosys/SVA users uncovered.

**Implemented & Verified (`FormalContractGenerator.cs`):**
- Every block now generates a **6-file formal verification suite**:
  1. `formal/{name}_regblock.vfc` — Unbounded bus handshake, unmapped error, RO/magic/schema immutability.
  2. `formal/{name}_axi4_lite.vfc` — Proves AMBA AXI4-Lite A3.2.1 `BVALID`/`BRESP` and `RVALID`/`RDATA`/`RRESP` stability under arbitrary `BREADY=0`/`RREADY=0` stalls!
  3. `formal/{name}_hardening.vfc` — Dedicated formal contracts for `tmr_reg`, `parity_reg`, `secded_reg`, and `shadow_reg` primitives.
  4. `formal/{name}.cameo` — Cameo.Formal mirror specification.
  5. `formal/{name}_sva_bind.sv` — Portable IEEE 1800 SVA bind module (JasperGold / VC Formal / Questa / SBY).
  6. `formal/{name}.sby` — Turnkey SymbiYosys prove + cover configuration.
- Proved with **VeloFormal (`--vacuity`)**: unbounded k-induction `PROVED` + `100% NON-VACUOUS` + all covers `REACHED` across regblock, AXI4-Lite protocol, AND hardening primitives!

---

## Iteration 3 — Bulletproof Multi-Layer Testbenches
**Panel Critique (Marcus Chen & Dr. Elena Vance):**
- Testbenches must prove AXI4-Lite multi-cycle backpressure stalls (`BREADY=0`, `RREADY=0`), APB4 read/write phases, on-demand `RF_SCRUB_CTRL.SCRUB_FORCE`, external FIFO loopback, `irq_o` assertion/W1C clear, and multi-command UART RFGP exchanges (`PING`, `HEALTH`, `ERR_CRC`), plus emit Cocotb Python testbenches.

**Implemented & Verified (`TestbenchGenerator.cs`):**
- Upgraded `{name}_tb.sv` to test all of the above with zero `iverilog -g2012 -Wall` warnings across all 5 examples.
- Added auto-generated **Cocotb async Python testbench** (`tb/test_{name}_cocotb.py`) AND **SharpTestBench v0.8 C# HDL testbench** (`tb/{name}_SharpTestBench.cs`, compile-verified against `SharpTestBench` with `TreatWarningsAsErrors=true`).

---

## Iteration 4 — Publication-Grade Multi-Format Documentation & EDA Interchange
**Panel Critique (Priya Nair & Marcus Chen):**
- Aerospace and ASIC teams consume register docs in vastly different pipelines (HTML for engineers, Markdown for GitHub, AsciiDoc for Antora/PDF, RST for Sphinx, LaTeX for formal ICD PDFs, CSV for Excel/DOORS/Cameo, WaveDrom JSON, IEEE 1685 IP-XACT XML for Vivado/EDA, and C99 headers for bootloaders).

**Implemented & Verified (`MultiFormatDocGenerators.cs`, `CHeaderGenerator.cs`, `SvgBitfieldRenderer.cs`, `HtmlDocGenerator.cs`):**
- Added **AsciiDoc (`.adoc`)**, **reStructuredText (`.rst`)**, **LaTeX (`.tex`)**, **CSV (`.csv`)**, **WaveDrom JSON (`.wavedrom.json`)**, **IEEE 1685 IP-XACT XML (`.ipxact.xml`)**, and **C99 (`sw/c/{name}_regs.h`)** emitters.
- Added **Hardware Architecture & CDC Topology SVG** (`*_architecture.svg`) + **Light/Dark theme toggle** and **`@media print` PDF stylesheet** in the interactive HTML5 datasheet.

---

## Iteration 5 — LLM Agent Authoring Kit, JSON Schema, HSE/GUI Polish & 8-Gate Sign-Off
**Panel Critique (Priya Nair & Full Panel):**
- AI coding agents need concise, authoritative, zero-ambiguity instructions and machine-readable schemas to write Cameo-Reg specs without tripping DRC errors.
- Ground-support operators need one-click **ECC Scrub Trigger** and **Register Snapshot Export/Diff** in C# HSE, Python HSE, and the C# GUI.

**Implemented & Verified:**
- Added [`AGENTS.md`](../AGENTS.md), [`CLAUDE.md`](../CLAUDE.md), [`docs/LLM_AUTHORING_GUIDE.md`](LLM_AUTHORING_GUIDE.md), [`schemas/regmap.v1.schema.json`](../schemas/regmap.v1.schema.json), and CLI commands `regforge llm-guide` and `regforge init <name>`.
- Added `TriggerEccScrub()` & `DiffSnapshot()` to C# `RegForge.Hse` and Python `regforge_hse`, plus **Scrub ECC** & **Save Snapshot** controls in `samples/RegForge.GuiDemo`.
- Verified end-to-end across all **8 verification gates** (`scripts/verify_all.ps1`): `.NET 11` build/xUnit, Icarus Verilog (all 5 examples), Verilator lint (0 warnings), Yosys synthesis check, VeloFormal unbounded formal proofs (regblock + AXI4-Lite + hardening primitives!), Python HSE unittest, C++20 `-Werror -fno-exceptions -fno-rtti`, and C99 `-Wall -Wextra -Werror`!
