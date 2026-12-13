# StarTracker-G4 Autonomous ADCS — Killer End-to-End RegForge Showcase

**StarTracker-G4** (`examples/09_startracker_flight_computer.rfg`) is a complete flight-grade Attitude Determination & Control System (ADCS) register subsystem demonstrating **every** RegForge capability working together from a single Cameo-Reg specification:

## Run the C# mission console

From the repository root, run `dotnet run --project examples/startracker_e2e_demo -c Release`. The C# and Python consoles use the same generated StarTracker manifest. The C# example runs entirely in memory. Expect two retries, successful readback and an unchanged snapshot after the scrub. Any mismatch fails the run.

For a read-only connection example see the [host manual](../../docs/engineering/pages/hse.md). Keep simulated fault injection separate from live equipment.

## What Is Generated from `09_startracker_flight_computer.rfg`
1. **Silicon-Grade Documentation (`examples/output/startracker_g4/docs/`)**
   - `startracker_g4_datasheet.html` — Interactive HTML5 Silicon Reference Manual with DO-254 DAL-B `@banner` header/footer, Visual Address Space Memory Map SVG, Architecture Block Diagram SVG, Hsiao `(39,32)` SECDED XOR Fan-In Matrix, per-register interactive bitfield decoder with live C++20 / Python / C# snippets, Light/Dark mode, and Print-to-PDF layout.
   - Markdown, AsciiDoc, reStructuredText, LaTeX, CSV, WaveDrom, IP-XACT XML, CMSIS-SVD, and standalone SVGs.
2. **Multi-HDL Synthesizable RTL (`examples/output/startracker_g4/rtl/`)**
   - **SystemVerilog**: Direct native regblock, AXI4-Lite, AXI4-Full Burst, APB4, RISC/OBI + AXI→RISC, Wishbone B4, OpenTitan TileLink-UL, 4-Wire SPI Slave, Off-Chip SPI Master Adapter, Universal Whole-Block CDC Bus Bridge, RFGP v1 Debug UART Bridge + Dual-Master Top.
   - **VHDL-2008**: `rtl/vhdl/startracker_g4_regblock.vhd` (GHDL `--std=08` verified).
   - **Chisel 3/6**: `rtl/chisel/startracker_g4_chisel.scala` (`BlackBox` + `StartrackerG4Regs` object for RocketChip/Chipyard SoCs).
   - **SpinalHDL**: `rtl/spinalhdl/startracker_g4_spinal.scala` (typed `BlackBox` + `mapClockDomain` + `addRTLPath`).
   - **Amaranth / nMigen**: `rtl/amaranth/startracker_g4_amaranth.py` (typed Python `Elaboratable` `Instance` wrapper).
   - **Clash (Haskell HDL)**: `rtl/clash/StartrackerG4RegBlock.hs` (typed `BitVector` records + `InlineYamlPrimitive` Verilog BlackBox).
3. **Radiation Hardening, Safety Locks & CDC**
   - 3-byte timed sequence lock (`ADCS_SAFE_LOCK`: `0x53 -> 0x54 -> 0x41`, 10 ms sequence timeout, 60 s unlock timeout, auto-relock after write).
   - Every-cycle self-refreshing TMR (`ADCS_MODE_CTRL`), Hsiao `(39,32)` SECDED + auto & periodic scrubbing (`PID_KP`, `PID_KD`), Shadowed dual-write (`THRUSTER_ARM`), Atomic Upper-Half Write-Mask (`POWER_SWITCHES`).
   - 96-bit 3-register atomic CDC mailbox (`SLEW_TARGET`), RX/TX hardware FIFOs, 16-word burst `STAR_CATALOG_LUT` memory window, saturating `FRAME_COUNTER`, zero-flop `MODE_ALIAS`, and 128-bit auto-split `MISSION_AUTH_KEY`.
4. **Composable Decorator-Pattern Application Adaptation**
   - **Freestanding C++20 Flight Software (`flight_software.cpp`)**: Adapts the generated `startracker_g4_regs.hpp` with zero-heap composable bus decorators:
     ```cpp
     Device<LoggingBus<RangeGuardBus<StarTrackerHwSim>, FlightTraceSink>> adcs{logged};
     ```
     Compiled with `-std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti`.
   - **Python Ground Support Equipment (`gse_mission_console.py`)**: Adapts the Python HSE client with composable transport decorators (`MetricsTransport -> RetryTransport -> LoggingTransport -> FaultInjectTransport -> InMemorySimTransport`), proving automatic recovery from injected UART CRC faults.
   - **C# Ground Support Equipment (`tests/RegForge.Tests/HseAndDecoratorTests.cs`)**: Exercises the identical `MetricsTransport -> RetryTransport -> LoggingTransport -> FaultInjectTransport` stack in .NET 11.

## Quick Run
```bash
# Regenerate all artifacts (RTL, VHDL-2008, Chisel, Formal, C++20, C99, Rust, UVM, SVD, HTML5 Datasheet)
dotnet run --project src/RegForge.Cli -- generate examples/09_startracker_flight_computer.rfg -o examples/output/startracker_g4

# Run freestanding C++20 Flight Software with Bus Decorators
g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti \
    -Iexamples/output/startracker_g4/sw/cpp \
    examples/startracker_e2e_demo/flight_software.cpp -o /tmp/startracker_fsw && /tmp/startracker_fsw

# Run Python GSE Mission Console with Transport Decorators & Fault Recovery
python3 examples/startracker_e2e_demo/gse_mission_console.py
```
