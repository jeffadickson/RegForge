# AGENTS.md — RegForge Instructions for LLMs & AI Coding Agents

This file tells LLMs and autonomous coding agents how to author valid **RegForge** register specifications (`.rfg`), generate verified Verilog/SystemVerilog/C++/Python/C#/Docs artifacts, and maintain or extend the RegForge codebase without hallucinating syntax or violating DRC rules.

---

## 1. Golden Workflow for Authoring a New Register Block

1. **Write a Cameo-Reg `.rfg` file** (see `docs/LLM_AUTHORING_GUIDE.md` or run `regforge llm-guide` for the complete grammar).
2. **Validate with DRC first** (catches overlaps, alignment, missing locks, CDC/write-mask conflicts):
   ```powershell
   dotnet run --project src/RegForge.Cli -c Release -- validate my_block.rfg
   ```
3. **Generate all artifacts** (RTL, AXI4-Lite, APB4, Debug UART, Constraints, SV + Cocotb Testbenches, Formal Suite, C++20, C99, `.regmap.json`, HTML/MD/AsciiDoc/RST/LaTeX/CSV/WaveDrom/IP-XACT/SVGs):
   ```powershell
   dotnet run --project src/RegForge.Cli -c Release -- generate my_block.rfg -o out/my_block --emit all
   ```
4. **Simulate generated RTL with Icarus Verilog** (runs live SEU fault injection, CDC, AXI4-Lite backpressure, and UART RFGP bit-banging):
   ```bash
   iverilog -g2012 -Wall -o sim.vvp out/my_block/rtl/*.sv out/my_block/tb/my_block_tb.sv && vvp sim.vvp
   ```
5. **Lint & Synthesis-Check** with Verilator & Yosys:
   ```bash
   verilator --lint-only --top-module my_block_regblock out/my_block/rtl/*.sv
   yosys -q -p "read_verilog -sv out/my_block/rtl/*.sv; hierarchy -check -top my_block_regblock; proc; opt; check -assert"
   ```
6. **Prove Formal Contracts with VeloFormal** (unbounded PDR + non-vacuity):
   ```bash
   veloformal contract out/my_block/rtl/my_block_hardening_prims.sv out/my_block/rtl/my_block_regblock.sv \
     --top my_block_regblock --spec out/my_block/formal/my_block_regblock.vfc --vacuity --depth 8
   ```

---

## 2. Hard DRC Rules LLMs MUST Obey When Writing `.rfg` Files

| Rule | Requirement |
| :--- | :--- |
| **Word Alignment** | Every register/lock `offset` MUST be a multiple of `data_width / 8` (e.g., 4 bytes for 32-bit) and fit inside `addr_width`. |
| **No Field Overlap** | Bit ranges `[msb:lsb]` inside a register MUST NOT overlap and must stay within `[0 .. data_width-1]`. |
| **Upper-Half Write Mask** | If `write_mask = "upper_half"`, ALL fields MUST reside in the lower half `[data_width/2 - 1 : 0]` (e.g., `[15:0]` for 32-bit); bits `[31:16]` are reserved as atomic bit write-enables. |
| **Clock Domains** | Any `domain = "foo_clk"` on `@reg` MUST be declared earlier via `@clock_domain(name = "foo_clk", reset = "foo_rst_n", freq_mhz = ...)`. `cdc_stages` must be `2`, `3`, or `4`. |
| **CDC Mode Selection** | Use `cdc = "mailbox"` for backpressured ready/valid command/data mailboxes, `cdc = "mcp_handshake"` for multi-bit RW/RO words, `cdc = "gray"` ONLY for monotonic RO counters, `cdc = "toggle_pulse"` for `w1p` strobes, and `cdc = "sync_ff"` for single-bit status. |
| **Locks** | Any `lock = "LOCK_NAME"` on `@reg` MUST match a `@lock(name = "LOCK_NAME", ...)` declaration. Modes `"sticky"` and `"auto_relock_after_write"` require non-empty `keys = [0x..., ...]`. |
| **ECC Scrubbing** | Use `hardening = "secded", scrub_mode = "auto"` for immediate 1-cycle SEU healing or `scrub_mode = "periodic", scrub_period = N` for background timer scrubbing. `RF_SCRUB_CTRL` is auto-generated when `auto_health = true`. |
| **Bit Order (`msb0`)** | When `bit_order = "msb0"`, bit `[0]` is the physical MSB (`data_width - 1`) and `[data_width - 1]` is physical bit `0`. Do NOT mix `lsb0` and `msb0` within one block. |

---

## 3. Repository Development Rules

- **Language / SDK**: `.NET 11` / `C# 15` (`TreatWarningsAsErrors = true`, nullable enabled).
- **Zero-Warning Policy**: All builds (`dotnet build`), simulations (`iverilog -g2012 -Wall`), lints (`verilator --lint-only`), and C++20 compiles (`g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti`) MUST produce **0 warnings and 0 errors**.
- **Verification Command**: Always run `.\scripts\verify_all.ps1` before committing changes.
- **No Hand-Edited Generated Files**: Edit generators under `src/RegForge.Core/Generators/` and regenerate `examples/output/` via CLI; never hand-patch files in `examples/output/`.
