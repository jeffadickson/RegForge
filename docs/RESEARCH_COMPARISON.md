# Landscape Research: Verilog/HDL Register Generators & Why RegForge Exists

Before designing **RegForge**, we surveyed 10 prominent open-source and commercial register-generation tools across aerospace, FPGA, and ASIC workflows:

1. **PeakRDL** (SystemRDL 2.0 + Accellera IP-XACT): Best-in-class SystemRDL 2.0 compiler & plugin ecosystem, great HTML docs, SystemVerilog regblock (AXI4-Lite/APB/Avalon). *Gaps*: No built-in CDC, no SECDED/TMR/multi-step lock sequences, no Debug UART bridge, no C# HSE stack, SystemRDL verbosity for quick FPGA specs.
2. **hdl-registers**: Blazing fast (~10 ms), clean TOML/YAML/Python API, VHDL + SystemVerilog + C++ + HTML. *Gaps*: AXI4-Lite only, fixed little-endian, no CDC, no radiation/safety hardening, no Debug UART bridge or C# GSE.
3. **Axion-HDL**: Inline VHDL/SV annotations, YAML/TOML/JSON/XML input, built-in 2–4 stage CDC + XDC, free Web GUI. *Gaps*: AXI4-Lite only, no hardening (Parity/SECDED/TMR/Lock/Shadow), no endianness control, no C++ or Debug UART bridge.
4. **OpenTitan `reggen`**: Industry benchmark for hardware security countermeasures (`REGWEN`, shadowed dual-write registers, alerts, integrity checks, WaveDrom docs). *Gaps*: Tightly coupled to OpenTitan TileLink-UL (`tlul`) & `prim_*` cells, fixed little-endian, no TMR/SECDED register scrubbing, no AXI4-Lite/Direct/UART GSE stack.
5. **Agnisys IDesignSpec** (Commercial): Most feature-rich commercial tool (~400 SystemRDL UDPs including lock, shadow, TMR, parity, ECC, CDC, wide bus support). *Gaps*: Expensive proprietary license, closed source, no open Debug UART RFGP bridge or unified Python+C# GSE config runtime.
6. **RgGen**: Ruby plugin architecture, SystemVerilog/Verilog/VHDL/Veryl, APB/AXI4-Lite/Wishbone/Avalon, Excel/CSV/YAML/SystemRDL input, UVM RAL. *Gaps*: No CDC, no safety hardening, no C++20 HAL, no Debug UART/HSE.
7. **Corsair / Marauder**: Simple YAML/JSON/TXT input, Verilog/VHDL, AXI4-Lite/APB/Avalon, Markdown/AsciiDoc, cocotb TB (Marauder fork). *Gaps*: Fixed little-endian, no CDC, no safety hardening, no C++20/C# HSE.
8. **Cheby (CERN)**: Battle-tested in high-energy physics (Wishbone & AXI4, hierarchical maps, endianness). *Gaps*: VHDL-first, partial SV, no CDC or radiation hardening primitives.
9. **SpinalHDL RegIf**: 28 UVM access types embedded in Scala HDL, automatic allocation & HTML/JSON/RALF generation. *Gaps*: Requires Scala/SpinalHDL flow, no CDC or safety hardening.
10. **airhdl** (Commercial $199/yr): Polished browser UI, VHDL/SV, DRC. *Gaps*: Closed-source SaaS, no CDC, no hardening, no Debug UART/HSE.

## Design Decisions for RegForge

To build a true **superset flagship**, RegForge combines:
- **Cameo-Reg DSL (`.rfg`)** inspired by Jeff's Cameo 1.0 language (`@attributes`, `const`, `enum`, `///` docstrings, arithmetic expressions, `@bank` arrays) PLUS importers for **SystemRDL 2.0**, **YAML**, and **JSON**.
- **Complete Aerospace / Hi-Rel Hardening Suite**: Parity (even/odd), mathematically balanced **Hsiao SECDED with immediate & periodic ECC scrubbing**, **TMR with synthesis-safe preservation attributes + voter + auto-scrub**, **Multi-Step Lock Sequence / Auto-Relock / Timeout / Lock-Until-Reset**, **OpenTitan-style Shadowed Dual-Write**, and **Auto-Generated Health/Diagnostic CSRs** (`RF_MAGIC_ID`, `RF_SCHEMA_HASH`, `RF_HEALTH_FLAGS`, `RF_FAULT_ADDR`, `RF_ERR_COUNTERS`, `RF_SEC_COUNTERS`).
- **Cummings SNUG / CDCForge-Grade Multi-Clock CDC** (`sync_ff`, `toggle_pulse`, `gray_sync`, `mcp_handshake`) with vendor attributes (`XILINX`, `ACTEL`, `RTG4`, `RTAX`, `LATTICE`, `GOWIN`) and scoped XDC/SDC constraints.
- **Full Endianness & Bit-Order Control** (`endian`, `bus_endian`, `bit_order = lsb0 | msb0`) plus **Atomic Upper-Half Write-Masks** for single-cycle lock-free bit operations.
- **End-to-End HSE/GSE Stack**: Synthesizable **Debug UART Verilog Bridge (`RFGP v1`, CRC-16/CCITT-FALSE, bitstream schema-hash PING)** + Dual-Master Bus Arbiter + Canonical **`.regmap.json`** consumed dynamically by **Python (`regforge_hse`)**, **C# (`RegForge.Hse`)**, and a **C# WinForms GUI Inspector** + freestanding **Doxygen C++20 header** with configurable **bit packing**.
- **Zero-Trust Verification**: Every generated design emits its own **self-checking SystemVerilog testbench** (including live SEU fault injection & bit-banged UART packets) and **VeloFormal `.vfc` contract**, verified with Icarus Verilog, Verilator, Yosys, G++20, .NET xUnit, and Python unittest.
