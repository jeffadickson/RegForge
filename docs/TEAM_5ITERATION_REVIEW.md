# 5-Iteration Combined Team Review: FPGA Developers & Embedded Software Developers

A combined cross-functional team of **FPGA developers** and **embedded software developers** conducted **5 structured iterations** over both existing and newly added RegForge features, identifying real usability, hardware, and firmware gaps and implementing verified fixes in every round.

---

## Iteration 1 — Arbitrary Register Widths (`4..64` Bits) & Non-Power-of-Two Address Strides
- **FPGA & Embedded Findings**:
  - Real instrumentation and DSP designs routinely use 12-bit, 20-bit, 24-bit, or 48-bit registers (e.g., 24-bit sigma-delta ADCs, 48-bit DDS phase accumulators). Restricting `data_width` to `{8, 16, 32, 64}` forced manual bit-masking boilerplate.
  - `ByteWidth` needed `ceil(DataWidth / 8)` and `AddrStride` needed clean power-of-2 alignment (`NextPow2(ByteWidth)` with optional `addr_stride` override), while `wmask` top byte slices in Verilog had to clamp cleanly to `[DATA_WIDTH-1 : b*8]` to avoid out-of-range slice errors.
  - Hsiao SECDED, UART RFGP `unpack_word`/`word_byte`, C++20/C99 container selection + `kDataMask`, and SVG bitfield lane sizing all needed native non-power-of-two width support.
- **Implemented & Verified**:
  - Enabled arbitrary `data_width` (`4..64` bits) across DRC, Hsiao SECDED (e.g. Hsiao `(30,24)` with 6 check bits!), Verilog `wmask`, UART bridge, C++20 (`kDataMask`, `kAddrStride`), C99 (`*_DATA_MASK`), SVG renderer, HTML docs, and testbenches.
  - Added and verified `examples/07_custom_24bit_adc.rfg` (24-bit width) end-to-end.

---

## Iteration 2 — Per-File-Type Comment Headers, Footers & Complete Generated Comments
- **FPGA & Embedded Findings**:
  - Regulated aerospace/defense/automotive projects (DO-254, ISO 26262, ECSS) mandate legal copyright notices, SPDX license headers, classification markings, and file-type-specific lint/tool headers & footers on every generated artifact — using each language's exact comment syntax without breaking JSON/XML/HTML doctypes.
- **Implemented & Verified**:
  - Built `BannerConfig` + `FileBannerFormatter` supporting `@banner(...)` in Cameo-Reg DSL (global `copyright`, `license`, `author`, `classification`, `header`, `footer` PLUS per-file-type overrides `rtl_header`/`rtl_footer`, `cpp_header`/`cpp_footer`, `c_header`, `py_header`, `cs_header`, `formal_header`, `constraints_header`, `docs_header`/`docs_footer`) AND CLI overrides (`--header-file`, `--footer-file`, `--copyright`, `--license`, `--author`, `--classification`).
  - Automatically renders native comment delimiters (`//`, `#`, `%`, `..`, `<!-- -->`, visible HTML header/footer, and structured `_banner` JSON metadata).

---

## Iteration 3 — Register Number Addressing (`reg_num`), Auto-Addressing & Auto-Bit-Packing
- **FPGA & Embedded Findings**:
  - Manually calculating byte offsets (`0x00, 0x04, 0x08...` or `0x00, 0x08, 0x10...`) and counting bit indices (`[0]`, `[1]`, `[5:2]`, `[8:6]`) is the #1 source of human spec typos.
  - Developers want to write either `@reg(offset = 0x10)`, `@reg(reg_num = 4)` (word index!), OR omit both for automatic sequential allocation — and optionally omit `[msb:lsb]` on fields (`field EN : rw = 1`, `field OSR (4) : rw = 4`) for automatic LSB-upward bit-packing!
- **Implemented & Verified**:
  - Added `reg_num` / `index` support on `@reg`, `@lock`, and `@bank`, full auto-offset sequencing when omitted, and auto-bit-packing (`field NAME : acc = rst` for 1-bit, `field NAME (W) : acc = rst` for W-bit) in `CameoRegParser.cs`.
  - Upgraded `DRC021` alignment diagnostics to suggest the exact next aligned hex offset and `reg_num`.

---

## Iteration 4 — Multi-Directory Output Routing & HTML Documentation Portal
- **FPGA & Embedded Findings**:
  - Real monorepos keep RTL in `fpga/rtl/`, firmware headers in `fw/include/`, docs in `docs/icd/`, and GSE manifests in `gse/config/`. Dumping everything into one flat folder forces fragile post-copy scripts.
  - Teams also want a top-level HTML documentation portal (`docs/index.html`) linking every datasheet and guide, plus `Reg #` displayed alongside hex offsets in every HTML memory map.
- **Implemented & Verified**:
  - Added `--out-rtl`, `--out-cpp`, `--out-c`, `--out-docs`, `--out-config`, `--out-tb`, `--out-formal` to `regforge generate`.
  - Created `docs/index.html` interactive documentation hub linking all 7 generated example HTML datasheets and engineering specs, and added `Reg #` + visible `@banner` Header/Footer blocks to `HtmlDocGenerator.cs`.

---

## Iteration 5 — Exhaustive Verification Across All 7 Examples & 5 Directed Testers
- **FPGA & Embedded Findings**:
  - Verify all new features (24-bit width, Hsiao `(30,24)` SECDED, `@banner` per-file-type comments, `reg_num`, auto-bit-pack, multi-dir output) do not introduce any regressions across Verilog simulation, Verilator lint, Yosys synthesis, VeloFormal `.cameo`/`.vfc` proofs, SharpTestBench, C++20, C99, or Python HSE.
- **Implemented & Verified**:
  - Added xUnit tests verifying 24-bit Hsiao `(30,24)` SECDED, `reg_num`, auto-bit-pack, per-file-type `@banner` comments across `.sv`, `.hpp`, `.py`, `.html`, `.tex`, `.regmap.json`, and multi-directory output routing.
  - Verified all **7 example testbenches** + all **5 exhaustive directed RTL testers** + Verilator + Yosys + VeloFormal + SharpTestBench + Python + C++20 + C99 with **0 warnings, 0 errors**.
