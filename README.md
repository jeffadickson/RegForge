# RegForge — Flagship Aerospace-Grade Register Generator & HSE Toolchain

**RegForge** is an open-source (MIT) register automation compiler, hardware safety suite, and Ground Support Equipment (HSE/GSE) toolchain for register design, RTL generation, verification and host integration. See the [translation guide](docs/engineering/pages/translate.md) for supported formats and their limits.

> **Complete Documentation:** Read the **[RegForge User Manual (`docs/USER_MANUAL.md`)](docs/USER_MANUAL.md)** (10 chapters covering Cameo-Reg v2, multi-HDL backends, radiation hardening, CDC, static-alloc C++20 Bus Decorators, Python/C# GSE Transport Decorators, formal verification, CLI reference, and the StarTracker-G4 end-to-end walkthrough) or open the **[Documentation Hub (`docs/index.html`)](docs/index.html)**.

From a single readable **Cameo-Reg (`.rfg`)**, **SystemRDL 2.0 subset (`.rdl`)**, **YAML**, or **JSON** specification, RegForge generates **simulated, linted, synthesis-checked Verilog/SystemVerilog**, **Doxygen-documented C++20 embedded headers**, **versioned `.regmap.json` manifests**, **Python & C# HSE/GSE libraries + sample C# GUI**, **a synthesizable Debug UART Verilog bridge (`RFGP v1`)**, **vendor timing constraints (XDC/SDC)**, **auto-generated self-checking testbenches**, **VeloFormal `.vfc` formal contracts**, and **interactive HTML5 + Markdown + vector SVG bitfield datasheets**.

---

## Feature Matrix vs. Existing Register Generators

| Capability | PeakRDL | hdl-registers | Axion-HDL | OpenTitan `reggen` | Agnisys IDesignSpec ($$$$) | **RegForge (MIT)** |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Input Languages** | SystemRDL, IP-XACT | TOML/YAML/JSON | HDL comments, YAML/TOML/JSON/XML | Hjson | SystemRDL+UDPs, Word/Excel | **Cameo-Reg DSL (`.rfg`), SystemRDL 2.0, YAML, JSON** |
| **Bus Protocols** | AXI4-Lite, APB, Avalon | AXI4-Lite | AXI4-Lite | TL-UL | AXI, APB, AHB, Wishbone | **Direct, AXI4-Lite, AXI4-Full Burst, APB4, RISC/OBI + AXI→RISC, Wishbone B4, OpenTitan TileLink-UL, 4-Wire SPI Slave, Off-Chip SPI Master, Debug UART** |
| **HDL & Verification** | SV, UVM | SV, VHDL | SV, VHDL | SV, UVM | SV, Verilog, VHDL, UVM | **SystemVerilog, VHDL-2008 (GHDL verified), Chisel 3/6, SpinalHDL, Amaranth/nMigen, Clash (Haskell HDL), UVM RAL, SV TB, Cocotb, SharpTestBench v0.8, VeloFormal `.vfc` & `Cameo.Formal` `.cameo`, SVA/SBY** |
| **Embedded & GSE Adaptation** | C (plugins) | C++, C, Py | C | C, Rust | C, C++ | **Freestanding Static-Alloc-Only C++20 (3-layer Heap Checker + Composable Bus Decorators: `LoggingBus`, `RangeGuardBus`, `HooksBus`), MISRA C99, Rust `#![no_std]`, Python & C# HSE (`RetryTransport`, `MetricsTransport`, `LoggingTransport`, `FaultInjectTransport`) + C# GUI** |
| **Parity Check (Even/Odd)** | Prop only | — | — | Integrity | ✓ | **✓ Continuous check + sticky flags + fault addr + IRQ** |
| **Hsiao SECDED + Scrubbing** | — | — | — | External | ✓ | **✓ Mathematical Hsiao (n,k) + Auto & Periodic ECC Scrubbing + SBE/DBE** |
| **Triple Modular Redundancy (TMR)** | — | — | — | — | ✓ | **✓ 3x `dont_touch`/`syn_preserve` FFs + Majority Voter + Mismatch + Auto-Scrub** |
| **Lock Sequence Registers** | — | — | — | `REGWEN` only | ✓ | **✓ Multi-step Key Sequence, Auto-Relock, Timeout, Lock-Until-Reset** |
| **Shadowed Dual-Write Regs** | — | — | — | ✓ | ✓ | **✓ 2-phase commit + continuous storage cross-check** |
| **Atomic Write-Masks** | `wstrb` | `wstrb` | `wstrb` | `wstrb` | ✓ | **✓ Full `wstrb` + Single-Cycle Atomic Upper-Half Write-Mask + RFGP RMW** |
| **Built-in Multi-Clock CDC** | — | — | 2–4 FF + XDC | Partial | ✓ | **✓ `sync_ff` (2–4s), `toggle_pulse`, `gray_sync`, `mcp_handshake` + XDC/SDC** |
| **Endianness & Bit Order** | Partial | LE only | LE only | LE only | ✓ | **✓ Independent Logical/Bus Endian (auto byte-lane & WSTRB swap) + `LSB0`/`MSB0`** |
| **Embedded C++20 HAL** | Plugin | ✓ | C only | C / Rust | ✓ | **✓ Freestanding Zero-Heap Doxygen C++20 + Configurable Bit-Packing + RAII Locks** |
| **Python & C# HSE/GSE + GUI** | Py plugin | Py consts | — | — | — | **✓ Shared `.regmap.json` + Python `regforge_hse` + C# `RegForge.Hse` + C# WinForms GUI** |
| **Debug UART Verilog Bridge** | — | — | — | — | — | **✓ Synthesizable UART RX/TX + CRC-16 Checked RFGP v1 Master + Bitstream Hash PING** |
| **Bitfield SVG + Interactive Docs** | HTML | HTML/MD | HTML/MD | WaveDrom | HTML/PDF | **✓ Standalone SVGs + Single-File HTML5 w/ Live Bitfield Decoder + Markdown** |
| **Auto-Verified RTL** | — | Sim pkg | GHDL | UVM | UVM | **✓ Auto Self-Checking TB (SEU fault inject + UART bit-bang) + Verilator + Yosys + VeloFormal** |

---

## Quick Start

### Cross-platform verification

When enabled, [RegForge CI](.github/workflows/ci.yml) runs the .NET test assembly with Coverlet and the Python runtime suite on Linux, Windows and macOS. Linux also runs the integration and hardware checks, and Windows builds the WinForms demo. The optional external compiler and schema tests require their own fixtures. On Windows the native driver test defaults to Ubuntu 24.04 under WSL. To use UCRT64 instead, put its compilers on PATH and set `REGFORGE_DRIVER_SHELL` to the absolute path of MSYS2's `usr/bin/sh.exe`.

### Mandatory generation audit

Run `regforge audit examples/packing/audit.rfg` to review a fresh build without writing files. Every generation runs the [audit](docs/engineering/pages/packing.md) automatically. Install Icarus Verilog and Yosys on PATH for SystemVerilog and default all-target generation. A failed check withholds the new artifacts. On success read `audit/<block>.audit.json` under the output root for evidence and SHA-256 hashes.

### Hierarchical systems

Keep register definitions beside their IP. The [BOARD example](examples/hierarchy/system.soc.rfg) imports a [parameterized sensor subsystem](examples/hierarchy/sensors.soc.cameo) twice. The [system workflow](docs/engineering/pages/soc.md) covers parallel evaluation, aligned automatic addresses, reserved space, reviewed locks, incremental RTL, the single-master direct bus and hierarchical C#, C++, Rust and Python APIs. Use `regforge soc examples/hierarchy/system.soc.rfg --audit` to verify without publishing. Native system generation requires Icarus and Yosys.

### Optimal register packing

Group fields in [Cameo-Reg](examples/packing/groups.rfg) or [Cameo-script](examples/packing/groups.cameo). The [packing guide](docs/engineering/pages/packing.md) covers together, contiguous, exclusive, prefer_together and ordered. The default keeps group members in one word.

Use [native packing](docs/engineering/pages/packing.md) in [Cameo-Reg](examples/packing/native.rfg) and [Cameo-script](examples/packing/native.cameo). Mix manual registers with optimized regions. Pin a bit or word, reserve ranges and group fields that must share a register. The built-in C# optimizer minimizes occupied words while separating incompatible access modes, clocks and shadow policies. No Z3 installation is needed for the default mode. Use `--packing-mode fast` for a greedy estimate or `--packing-mode verified` for an independent Z3 check on pack or generate.

Use `generate --freeze-layout new.json` to review utilization, policy minima and placements. Check in the report and use `generate --locked-layout new.json` to replay without Z3. Supply the input specification and output directory in both cases. External tools can still use `regforge pack` with a JSON inventory.

### 1. Build & Run .NET Tests (.NET 11 / C# 15)
```powershell
dotnet build RegForge.slnx -c Release
dotnet test RegForge.slnx -c Release --no-build
```

### 2. Generate Multi-Output Artifacts from a Cameo-Reg, SystemRDL, YAML, or JSON Spec
```powershell
# Generate EVERYTHING (Verilog, AXI4-Lite, APB4, Debug UART, XDC/SDC, TB, VeloFormal, C++20, .regmap.json, HTML, Markdown, SVGs)
dotnet run --project src/RegForge.Cli -c Release -- generate examples/01_spacecraft_telemetry.rfg -o out/spacecraft_ctrl --emit all

# Selective multi-output emission & configurable C++ bit-packing
dotnet run --project src/RegForge.Cli -c Release -- generate examples/02_big_endian_spacewire.rfg -o out/dsp --emit verilog,axi4_lite,cpp,json,docs --bit-packing bitfields

# Validate & inspect register map + Hsiao SECDED parameters
dotnet run --project src/RegForge.Cli -c Release -- inspect examples/01_spacecraft_telemetry.rfg
```

### 3. Launch the Sample C# HSE GUI Workbench
```powershell
dotnet run --project samples/RegForge.GuiDemo -c Release -- examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json
```

### Use the C# host from the checkout root

```powershell
dotnet run --project examples/startracker_e2e_demo -c Release
dotnet run --project src/RegForge.Cli -c Release -- hse examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json --sim
```

For a connected device, replace `--sim` with `--serial COM5 --baud 115200` or `--tcp localhost:9000`. PING and HEALTH run by default. Request `--dump` explicitly. See [Connecting a host client](docs/engineering/pages/hse.md) for the C# API and Linux examples.

### 4. Use the Python HSE/GSE Runtime
```bash
python -m unittest discover -s runtime/python/tests -v
PYTHONPATH=runtime/python python -m regforge_hse.cli examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json --ping --health --dump
```

### Engineering manual

The [RegForge engineering manual](docs/engineering/pages/index.md) has 101 pages covering register design, 11 worked blocks, all 38 output selectors including [sequence callbacks](docs/engineering/pages/wide.md), diagnostics and verification. Start with the [GPIO transaction](docs/engineering/pages/design-03.md), [SoC composition](docs/engineering/pages/soc.md) or [LogForge events](docs/engineering/pages/logging.md). See [Z3 and Dafny proofs](docs/engineering/pages/proofs.md) and the [verification record](docs/engineering/pages/evidence.md) for measured coverage and mutation scope. The [compiler contracts](docs/compiler.sdoc) and [review contracts](docs/review.sdoc) use StrictDoc.

### 5. Run Full-Stack Verification (C# + Icarus Verilog + Verilator + Yosys + G++20 + Python)
```powershell
.\scripts\verify_all.ps1
```

---

## Repository Layout

| Path | Description |
| :--- | :--- |
| `src/RegForge.Core/` | Cameo-Reg lexer/parser, SystemRDL 2.0 / YAML / JSON importers, DRC validator, mathematical Hsiao SECDED solver, RTL / CDC / UART / Constraints / Testbench / VeloFormal / C++20 / `.regmap.json` / SVG / HTML / Markdown generators |
| `src/RegForge.Hse/` | C# Ground Support Equipment (HSE/GSE) runtime: `.regmap.json` loader, wire-exact RFGP v1 CRC-16 codec, serial, TCP and in-memory simulator transports, high-level `RegForgeClient` |
| `src/RegForge.Cli/` | `regforge` CLI (`pack`, `generate`, `validate`, `inspect`, `hse`) |
| `runtime/python/` | Python `regforge_hse` package (`RegMapManifest`, `RfgpProtocol`, Serial/TCP/Sim transports, Pythonic `dev.regs.REG.FIELD.write(...)` client & CLI) |
| `samples/RegForge.GuiDemo/` | Buildable C# Windows Forms HSE Register Inspector & Bitfield Workbench (load `.regmap.json`, PING hash check, interactive bitfield & write-mask editor, auto-unlock, live health & SEU sim, RFGP packet monitor) |
| `examples/` | 5 diverse input specifications (`01_spacecraft_telemetry.rfg`, `02_big_endian_spacewire.rfg`, `03_minimal_direct.rfg`, `04_sensor_hub.rdl`, `05_uart_peripheral.yaml`) |
| `examples/output/` | Pre-generated outputs for the example designs (Verilog RTL, AXI4-Lite, APB4, UART Bridge, C++20 headers, `.regmap.json`, interactive HTML datasheets, Markdown + SVG bitfield diagrams, constraints, testbenches, `.vfc` contracts) |
| `tests/` | xUnit tests (`RegForge.Tests`), freestanding C++20 test harness (`cpp_verify/`), and end-to-end verification scripts (`scripts/verify_all.ps1`) |
| `docs/` | Research comparison, Cameo-Reg DSL specification, RFGP v1 UART packet protocol specification, and Safety/CDC architecture guide |

---

## Documentation Deep Dives

- [`AGENTS.md`](AGENTS.md) & [`docs/LLM_AUTHORING_GUIDE.md`](docs/LLM_AUTHORING_GUIDE.md) — Authoritative instructions, DRC rules, and templates for LLMs & coding agents
- [`docs/EXPERT_PANEL_REVIEW.md`](docs/EXPERT_PANEL_REVIEW.md) — 5-Iteration Expert FPGA Architect Review & Flagship Hardening Record
- [`docs/FPGA_EMBEDDED_3ROUND_REVIEW.md`](docs/FPGA_EMBEDDED_3ROUND_REVIEW.md) — 3-Round Paired System Review (Experienced FPGA Designer + Senior Embedded Software Engineer)
- **Top-3 Utility Translators (C# `regforge translate` & Python `regforge-translate`)**: Bidirectional migration between **PeakRDL / SystemRDL 2.0 (`.rdl`)**, **hdl-registers (`.toml`)**, **OpenTitan `reggen` (`.hjson`)**, and **Cameo-Reg (`.rfg`)** (`examples/translators/`)
- **6 Flagship Examples (`examples/`)**: `01_spacecraft_telemetry.rfg` (incl. 96-bit 3-register atomic CDC mailbox `RF_PACKET`), `02_big_endian_spacewire.rfg`, `03_minimal_direct.rfg`, `04_sensor_hub.rdl`, `05_uart_peripheral.yaml`, and `06_watchdog_seq_lock.rfg` (3-byte timed sequence lock w/ `seq_timeout` & 60s `unlock_timeout` + every-cycle self-refreshing TMR!)
- **Full `Cameo.Formal` (`.cameo`) & VeloFormal (`.vfc`) Proof Suite**: Proved unbounded & non-vacuous across `_regblock`, `_axi4_lite`, `_tmr_reg`, `_parity_reg`, `_secded_reg`, and `_shadow_reg`!
- [`docs/RESEARCH_COMPARISON.md`](docs/RESEARCH_COMPARISON.md) — Survey of 10 register generators and RegForge superset rationale
- [`docs/CAMEO_REG_SPEC.md`](docs/CAMEO_REG_SPEC.md) — Cameo-Reg DSL (`.rfg`) syntax & attribute reference
- [`docs/PROTOCOL_RFGP.md`](docs/PROTOCOL_RFGP.md) — RFGP v1 Checked Debug UART Packet Protocol specification
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — Parity, Hsiao SECDED + Auto/Periodic/On-Demand Scrubbing, TMR, Lock Sequences, Shadowed Regs, Write-Masks, Endianness & CDC internals
- [`schemas/regmap.v1.schema.json`](schemas/regmap.v1.schema.json) — JSON Schema Draft 2020-12 for `.regmap.json` manifests
- Multi-format generated example outputs (`examples/output/spacecraft_ctrl/`): HTML5 (`_datasheet.html`), Markdown (`_datasheet.md`), AsciiDoc (`_datasheet.adoc`), reStructuredText (`_datasheet.rst`), LaTeX (`_datasheet.tex`), CSV (`_registers.csv`), WaveDrom (`_wavedrom.json`), IEEE 1685 IP-XACT XML (`_ipxact.xml`), SVGs (`docs/svg/*.svg`), C++20 (`_regs.hpp`), C99 (`_regs.h`), **SystemVerilog + Cocotb + SharpTestBench v0.8 C# TBs**, and 6-file Formal Suite (`.vfc`, `.cameo`, `_sva_bind.sv`, `.sby`)!

---

## License

MIT License — see [`LICENSE`](LICENSE).
