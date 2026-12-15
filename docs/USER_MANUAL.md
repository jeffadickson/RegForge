# RegForge User Manual

For worked examples, field maps, diagnostic messages and per-target integration checks, see the [101-page engineering manual](engineering/pages/index.md).

**Version:** 2.0 (Cameo-Reg v2)  
**Target Stack:** .NET 11 / C# 15, IEEE 1800-2012 SystemVerilog, IEEE 1076-2008 VHDL-2008, Chisel 3/6, SpinalHDL, Amaranth/nMigen, Clash, Freestanding C++20, MISRA C99, Rust `#![no_std]`, Python 3, VeloFormal / `Cameo.Formal`  
**Repository:** <https://github.com/jeffadickson/RegForge>

---

## Table of Contents

1. [Getting Started & 60-Second Quick Start](#1-getting-started--60-second-quick-start)
2. [Cameo-Reg v2 Specification Language (`.rfg`)](#2-cameo-reg-v2-specification-language-rfg)
3. [Importing & Translating Existing Register Specs](#3-importing--translating-existing-register-specs)
4. [Bus Protocols & Multi-HDL RTL Generation](#4-bus-protocols--multi-hdl-rtl-generation)
5. [Radiation Hardening, Safety Locks & Clock-Domain Crossing (CDC)](#5-radiation-hardening-safety-locks--clock-domain-crossing-cdc)
6. [Embedded Software Integration (Static-Alloc C++20, C99 & Rust)](#6-embedded-software-integration-static-alloc-c20-c99--rust)
7. [Ground Support Equipment (HSE/GSE) & Debug UART (RFGP v1)](#7-ground-support-equipment-hsegse--debug-uart-rfgp-v1)
8. [Formal Verification, Testbenches & Silicon Datasheets](#8-formal-verification-testbenches--silicon-datasheets)
9. [CLI Reference, VS Code Tooling & Diagnostics](#9-cli-reference-vs-code-tooling--diagnostics)
10. [End-to-End Walkthrough: StarTracker-G4 Autonomous ADCS](#10-end-to-end-walkthrough-startracker-g4-autonomous-adcs)

---

## 1. Getting Started & 60-Second Quick Start

**RegForge** compiles a single source-of-truth hardware register specification into verified multi-HDL RTL, radiation-hardening and CDC primitives, formal proof contracts, freestanding static-allocation embedded HALs, Python & C# Ground Support Equipment (GSE/HSE) libraries, and publication-grade silicon datasheets.

### Prerequisites
- **.NET 11 SDK** (to build and run the `regforge` CLI, C# HSE library, and WinForms GUI demo)
- **Optional Verification & Simulation Tools**:
  - Icarus Verilog (`iverilog` / `vvp`), Verilator (`verilator`), Yosys (`yosys`), GHDL (`ghdl --std=08`)
  - VeloFormal (`.vfc` & `Cameo.Formal` `.cameo` unbounded proofs)
  - `g++` (C++20) / `gcc` (C99) and Python 3.10+ (zero external pip packages required for `regforge_hse`)

### Build the CLI
```bash
dotnet build RegForge.slnx -c Release
```

### 60-Second Workflow
```bash
# 1. Scaffold a new Cameo-Reg specification
dotnet run --project src/RegForge.Cli -- init sensor_ctrl -o sensor_ctrl.rfg

# 2. Run Design Rule Checks (DRC) & inspect memory map
dotnet run --project src/RegForge.Cli -- validate sensor_ctrl.rfg
dotnet run --project src/RegForge.Cli -- inspect  sensor_ctrl.rfg

# 3. Generate all artifacts (RTL, VHDL-2008, Chisel/Spinal/Amaranth/Clash, C++20, C99, Rust, Formal, Docs, TBs)
dotnet run --project src/RegForge.Cli -- generate sensor_ctrl.rfg -o out/sensor_ctrl

# 4. Exercise the live in-memory RFGP v1 GSE simulator against the generated manifest
dotnet run --project src/RegForge.Cli -- hse out/sensor_ctrl/config/sensor_ctrl.regmap.json --sim --ping --health --dump
```

### Generated Output Layout
```text
out/<block>/
├── rtl/
│   ├── <block>_regblock.sv              # Core Direct-bus SystemVerilog RTL
│   ├── <block>_hardening_prims.sv       # TMR, Hsiao SECDED, Parity, Shadow primitives
│   ├── <block>_cdc_prims.sv             # Sync-FF, Toggle-Pulse, Gray, MCP, Mailbox, Req/Resp CDC
│   ├── <block>_axi4_lite.sv             # AMBA AXI4-Lite slave wrapper
│   ├── <block>_axi4_full.sv             # AMBA AXI4-Full burst slave wrapper
│   ├── <block>_apb4.sv                  # AMBA APB4 slave wrapper
│   ├── <block>_axi_to_risc.sv           # AXI4-Lite -> RISC/OBI bridge
│   ├── <block>_wishbone.sv              # Wishbone B4 classic slave
│   ├── <block>_tlul.sv                  # OpenTitan TileLink-UL slave
│   ├── <block>_spi_slave.sv             # 4-Wire SPI slave bridge
│   ├── <block>_ext_chip_adapter.sv      # Off-chip SPI master register proxy
│   ├── <block>_cdc_bridge.sv            # Universal whole-block CDC bus bridge
│   ├── <block>_uart_bridge.sv           # Hardware RFGP v1 Debug UART slave
│   ├── <block>_top.sv                   # Fair round-robin Dual-Master Top (Host + UART)
│   ├── vhdl/<block>_regblock.vhd        # IEEE 1076-2008 VHDL-2008 RTL
│   ├── chisel/<block>_chisel.scala      # Chisel 3/6 BlackBox & register constants
│   ├── spinalhdl/<block>_spinal.scala   # SpinalHDL BlackBox & clock-domain map
│   ├── amaranth/<block>_amaranth.py     # Amaranth / nMigen Python Elaboratable
│   └── clash/<Block>RegBlock.hs         # Clash (Haskell HDL) InlineYamlPrimitive BlackBox
├── sw/
│   ├── cpp/<block>_regs.hpp             # Freestanding Static-Alloc C++20 HAL + Bus Decorators
│   ├── c/<block>_regs.h                 # MISRA-clean C99 header
│   └── rust/<block>_regs.rs             # Rust #![no_std] MMIO driver
├── config/<block>.regmap.json           # Canonical runtime manifest for Python & C# HSE/GSE
├── formal/                              # VeloFormal .vfc, Cameo.Formal .cameo, SVA bind, .sby
├── tb/                                  # Self-checking SV TB, Cocotb, SharpTestBench v0.8
├── uvm/<block>_uvm_ral.sv               # UVM Register Abstraction Layer model
├── constraints/                         # Vivado .xdc & portable .sdc timing/CDC constraints
└── docs/                                # Silicon HTML5 Datasheet, Markdown, LaTeX, AsciiDoc, RST,
                                         # CSV, WaveDrom, IP-XACT XML, CMSIS-SVD & standalone SVGs
```

---

## 2. Cameo-Reg v2 Specification Language (`.rfg`)

**Cameo-Reg** is a clean, strongly typed, C/Rust-inspired DSL designed for both human FPGA architects and LLM-assisted generation.

### 2.1 Top-Level Attributes

#### `@regblock(...)`
Choose the logical word first. `bit_order` changes the field labels. `endian` sets byte order by address. `bus_endian` maps addresses to lanes and defaults to `endian`. For logical 0x4536271A with big logical and little bus order, expect bus word 0x1A273645 and strobe 1000 for the logical low byte. See the [lane table and worked examples](engineering/pages/lanes.md).

The block also controls geometry, bus selection, reset style, vendor attributes and whole-block CDC bridging.

| Attribute | Values / Example | Description |
| :--- | :--- | :--- |
| `name` | `"startracker_g4"` | Module / namespace prefix |
| `version` | `"2.4.0"` | Semantic version embedded in docs & manifest |
| `addr_width` | `8..32` (default `12`) | Byte-address bus width |
| `data_width` | `4..64` (default `32`) | Native register width (supports non-power-of-2 like `24`, `12`, `48`) |
| `addr_stride` | `4` (optional) | Explicit byte stride between sequential `reg_num` slots |
| `clk` / `clk_hz` | `50MHz` or `50_000_000` | Bus clock frequency (used for lock & UART timeout math) |
| `bus` | `[direct, axi4_lite, tlul]` or `"..."` | Enabled bus adapters: `direct`, `axi4_lite`, `axi4_full`, `apb4`, `risc`, `wishbone`, `tlul` |
| `endian` / `bus_endian` | `"little"` \| `"big"` | Logical vs. bus byte-lane endianness (auto-generates byte-swapper if different) |
| `bit_order` | `"lsb0"` \| `"msb0"` | Bit numbering convention (MSB0 auto-normalizes to Verilog LSB0) |
| `bit_packing` | `"none"` \| `"packed_views"` \| `"bitfields"` | C++20 register view style |
| `vendor` | `"GENERIC"`, `"XILINX"`, `"ACTEL"`, `"RTG4"`, `"RTAX"`, `"LATTICE"`, `"GOWIN"` | Emits vendor-specific `dont_touch` / `syn_preserve` / `ASYNC_REG` attributes |
| `reset` | `"async_low"`, `"sync_low"`, `"async_high"`, `"sync_high"` | Reset polarity and synchronism |
| `cdc_bridge` | `true` \| `false` | Emits universal whole-block CDC bus bridge with stopped-clock watchdog |
| `auto_health` | `true` \| `false` | Auto-appends `RF_MAGIC_ID`, `RF_SCHEMA_HASH`, and fault/scrub telemetry CSRs |

#### `@banner(...)`
Applies controlled copyright, license, author, DO-254/ASIL classification, and per-file-type header/footer comments (`rtl_header`, `cpp_header`, `docs_header`, `docs_footer`, etc.) using each target language's native comment syntax (`//`, `--`, `#`, `%`, `<!-- -->`).

#### `@uart_debug(...)`, `@spi_slave(...)`, `@ext_chip(...)`
- `@uart_debug(enable = true, clk_hz = 50_000_000, baud = 115_200, timeout_ms = 25)`: Emits hardware RFGP v1 UART bridge and fair round-robin dual-master top.
- `@spi_slave(enable = true)`: Emits 4-wire SPI Mode 0 slave bridge.
- `@ext_chip(enable = true, clk_div = 4)`: Emits off-chip SPI master proxy adapter.

### 2.2 Registers & Special Register Kinds

```rfg
/// Every-Cycle TMR register protected by 3-byte lock
@reg(reg_num = 1, hardening = "tmr", scrub = true, lock = "ADCS_SAFE_LOCK")
reg ADCS_MODE_CTRL {
    field WHEEL_EN    : rw = 0                            // auto-packed bit [0]
    field MODE (3)    : rw = AttitudeMode::SAFE           // auto-packed bits [3:1]
    field EXPOSE_TRIG : w1p = 0                           // auto-packed bit [4]
    field RATE [15:8] : rw = 100, range = 10..250, scale = 0.01, units = "deg/s", format = "u8"
}
```

| Register Feature | Syntax | Hardware Behavior |
| :--- | :--- | :--- |
| Explicit Offset / Index | `offset = 0x040` or `reg_num = 4` | Byte offset or `reg_num * addr_stride` |
| Wide Auto-Split (`>data_width`) | `width = 128` | Splits across consecutive words (`NAME_W0..W3`) respecting endianness |
| Hardware Counter | `kind = "counter", saturate = true` | Exposes `cnt_*_incr_i`, `cnt_*_decr_i`, `cnt_*_overflow_o`, `cnt_*_val_o` |
| Zero-Flop Alias | `alias_of = "HUB_CTRL"` | Shares storage & lock protection with zero extra flip-flops |
| Hardware FIFOs | `kind = "fifo_tx"` \| `"fifo_rx"` \| `"fifo_bi"` | Streaming valid/ready FIFO ports (`fifo_*_data`, `fifo_*_valid`, `fifo_*_ready`) |
| Burst Memory Window | `@mem_window(offset = 0x080, depth = 16) mem_window LUT;` | Contiguous `depth`-word SRAM/BRAM window port |
| Atomic Write-Mask | `write_mask = "upper_half"` | Upper half bits mask lower half bits in 1 bus write (zero RMW race!) |
| IRQ Aggregator | `irq = true` | OR-reduces active W1C/RO status bits onto top-level `irq_o` |
| External Register | `external = true` | Routes read/write strobes to user logic (`ext_*_wr_o`, `ext_*_rdata_i`) |

### 2.3 Field Access Modes
- **SW Access**: `rw`, `ro`, `wo`, `w1c`, `w1s`, `w0c`, `w0s`, `w1t`, `rc`, `rs`, `wrc`, `wrs`, `w1p` (write-1 single-cycle pulse), `wo1` (write-once after reset), `ro_const` (hardwired constant, 0 flip-flops).
- **HW Access**: `hw = r`, `w`, `rw`, `set`, `clear`, `none`.
- **Field Modifiers**: `enum = EnumName`, `range = min..max`, `scale = 0.001`, `units = "mV"`, `format = "q16.16"`, `strobe = true`, `precedence = sw|hw`, `desc = "..."`.

### 2.4 Cameo-Reg v2 Modularity, Parameters, Units & Safety Invariants

```rfg
import "common/flight_common.rfg";         // Share @banner, const, param, enum, and group libraries

param NUM_CHANNELS = 2;                    // Overridable via CLI: -P NUM_CHANNELS=4
param ENABLE_ECC   = true;

@regblock(name = "v2_hub", clk = 50MHz, bus = [direct, axi4_lite, tlul])
block v2_hub {
    @lock(name = "ARM_LOCK", reg_num = 0, key_ascii = "ARM",
          mode = "auto_relock_after_write", seq_timeout = 10ms, unlock_timeout = 60s)

    if (ENABLE_ECC) {
        @reg(hardening = "secded", scrub_mode = "auto")
        reg CAL { field K [31:0] : rw = 0x10000, format = "q16.16" }
    } else {
        @reg() reg CAL { field K [31:0] : rw = 0x10000 }
    }

    align 0x20;                            // Round auto-offset up to 32-byte boundary
    reserve 0x10;                          // Leave explicit 16-byte reserved gap

    instantiate TelemChannel CH[NUM_CHANNELS] @ 0x40 += 0x10;

    invariant "Safe mode interlock":
        !(MASTER_CTRL.SAFE_MODE == 1 && CH0_CTRL.STATE == ChannelState::ACTIVE);
}
```

- **Physical Unit Suffixes**: Frequency (`Hz`, `kHz`, `MHz`, `GHz`), Time (`ns`, `us`, `ms`, `s`), Size (`B`, `KiB`/`KB`, `MiB`/`MB`).
- **Safety `invariant`**: Propagated to VeloFormal `.vfc`, RegMap JSON, and a dedicated **Safety Invariants & Interlocks** table in the HTML5 datasheet.

### 2.5 Programmatic Cameo 1.0 (`Cameo-script`) Frontend (`RegForge.Cameo`)
For full programmatic register generation with real functions, `for` loops, `record`s, `match`, and compile-time **ISO 80000 `SharpUnits`** dimensional safety, write `.cameo` scripts powered by **`RegForge.Cameo`** (`external/Cameo-script` via `CameoEngine.CreateHermetic`):

```cameo
let numChannels: integer = rf.param("NUM_CHANNELS", 4)
rf.block("phased_array_dsp", "1.0.0", 10, 32, 100MHz, "direct, axi4_lite, tlul")
rf.clock_domain("rf_dsp_clk", 250MHz, "rf_dsp_rst_n")
rf.lock("RF_TX_LOCK", 0x00, "RDR", "auto_relock_after_write", 5ms, 30s)

fn addChannel(ch: integer, baseOff: integer) {
    rf.reg($"CH{ch}_CTRL", baseOff, 32, "secded", "auto")
    rf.field("PHASE_DEG", 11, 0, "rw", 0, "", "", 0, 3600, 0.1, "deg", "u12")
    rf.end_reg()
}
for ch in 0..numChannels { addChannel(ch, 0x20 + ch * 16) }
```
- Dimensional mismatches (e.g., passing `50MHz` for a timeout in seconds) fail closed via `SharpUnits`.
- Infinite loops abort deterministically via hermetic `MaxSteps`.
- See `examples/11_cameo_script_phased_array.cameo` for the full phased-array radar showcase.

---

## 3. Importing & Translating Existing Register Specs

RegForge natively ingests 7 input formats and translates losslessly across ecosystems:

| Source Format | Extension | Direct `generate` | `regforge translate` | Python Translator |
| :--- | :--- | :---: | :---: | :---: |
| **Cameo-Reg v2** | `.rfg`, `.cameo` | Yes | Yes | Yes |
| **PeakRDL / SystemRDL 2.0 subset** (`enum`, `regfile`, arrays, `counter`, `alias`) | `.rdl` | Yes | Yes | Yes |
| **hdl-registers** | `.toml` | Yes | Yes | Yes |
| **OpenTitan `reggen`** (incl. `regwen` & `shadowed`) | `.hjson` | Yes | Yes | Yes |
| **YAML / JSON** | `.yaml`, `.yml`, `.json` | Yes | Yes | Yes |
| **Inline HDL Comments** (`// @regforge` SV & `-- @regforge` VHDL) | `.sv`, `.v`, `.vhd` | Yes | — | — |

```bash
# Convert an existing PeakRDL, hdl-registers TOML, or OpenTitan HJSON file to Cameo-Reg v2:
regforge translate legacy_spi.rdl   --to cameo -o legacy_spi.rfg
regforge translate dma_regs.toml    --to cameo -o dma_regs.rfg
regforge translate opentitan.hjson  --to cameo -o opentitan.rfg
```

---

## 4. Bus Protocols & Multi-HDL RTL Generation

### Supported Bus Adapters
Enable any combination in `bus = [direct, axi4_lite, axi4_full, apb4, risc, wishbone, tlul]`:
- **Direct Native Bus**: Single-cycle `req_valid`/`req_ready`/`req_write`/`req_addr`/`req_wdata`/`req_wstrb` → `resp_valid`/`resp_rdata`/`resp_err`.
- **AMBA AXI4-Lite**: Full skid-buffered handshake compliant with simultaneous or independent `AW`/`W` arrival and `BREADY`/`RREADY` backpressure stalls.
- **AMBA AXI4-Full Burst**: Supports `AWID`/`ARID` echoing, `INCR`/`FIXED` bursts up to 256 beats, `WLAST`/`RLAST`, and per-beat error accumulation.
- **AMBA APB4**: 2-phase `PSEL`/`PENABLE`/`PREADY`/`PSLVERR` slave.
- **RISC/OBI + AXI-to-RISC Bridge**: Lightweight single-cycle RISC slave plus standalone `{name}_axi_to_risc.sv` bridge.
- **Wishbone B4 Classic**: `wb_cyc_i`/`wb_stb_i`/`wb_ack_o`/`wb_err_o`.
- **OpenTitan TileLink-UL**: `PutFullData`, `PutPartialData`, `Get` → `AccessAck`/`AccessAckData`, `a_source`→`d_source`, `d_error`.
- **4-Wire SPI Slave & Off-Chip SPI Master Adapter**: Control internal registers over SPI OR proxy off-chip SPI IC registers into the internal memory map.

### Multi-HDL Targets
- **SystemVerilog (`--emit verilog`)**: Synthesizable IEEE 1800-2012, verified with Icarus Verilog `-g2012 -Wall`, Verilator `--lint-only`, and Yosys.
- **VHDL-2008 (`--emit vhdl`)**: Synthesizable IEEE 1076-2008 (`rtl/vhdl/{name}_regblock.vhd`), verified with `ghdl -a --std=08`.
- **Chisel 3/6 (`--emit chisel`)**: `rtl/chisel/{name}_chisel.scala` (`{Name}Regs` constants + `BlackBox with HasBlackBoxResource`).
- **SpinalHDL (`--emit spinalhdl`)**: `rtl/spinalhdl/{name}_spinal.scala` (`BlackBox` + `mapClockDomain` + `addRTLPath`).
- **Amaranth / nMigen (`--emit amaranth`)**: `rtl/amaranth/{name}_amaranth.py` (typed `Elaboratable` wrapping `Instance(...)`, syntax-checked with `py_compile`).
- **Clash (`--emit clash`)**: `rtl/clash/{Name}RegBlock.hs` (typed `BitVector` records + `InlineYamlPrimitive` Verilog BlackBox).

---

## 5. Radiation Hardening, Safety Locks & Clock-Domain Crossing (CDC)

### Radiation Hardening Modes (`hardening = "..."`)
- **`tmr` (Triple Modular Redundancy)**: Triplicates storage into `q_a`/`q_b`/`q_c` with vendor `dont_touch`/`syn_preserve` attributes, bitwise majority voter, mismatch flag, and **unconditional every-cycle self-refresh** (`q_a/b/c <= voted` every idle cycle so single-bit upsets self-heal in 1 clock!).
- **`secded` (Hsiao SECDED)**: Minimum odd-weight-column Hsiao `(N+k, N)` ECC generated automatically for **any** `data_width` from 4 to 64 bits. Corrects 100% of single-bit upsets combinationally, detects 100% of double-bit upsets (`SECDED_DBE` + bus `SLVERR`), and supports `scrub_mode = "auto"`, `"periodic"` (`scrub_period = N`), and on-demand software sweeps via `RF_SCRUB_CTRL.SCRUB_FORCE`.
- **`parity_even` / `parity_odd`**: Stores parity bit alongside data; detects single-bit upsets and latches fault address.
- **`shadow` (Shadowed Dual-Write)**: Requires two identical consecutive writes before committing; mismatched writes or intervening reads abort staging and flag `SHADOW_STG_ERR`.

### Timed Sequence Safety Locks (`@lock`)
- Supports arbitrary 1..N-step full-word keys (`keys = [0xCAFE_BABE, 0xA55A_1234]`) or compact byte sequences (`key_bytes = [0x53, 0x54, 0x41]` / `key_ascii = "STA"`).
- Independent **sequence window timer** (`seq_timeout = 10ms`) and **unlock watchdog timer** (`unlock_timeout = 60s`).
- Modes: `auto_relock_after_write` (auto-relocks after 1 protected write), `sticky`, and `lock_until_reset` (OpenTitan REGWEN style).

### Two-Tier Clock-Domain Crossing (CDC)
1. **Universal Whole-Block CDC Bus Bridge (`cdc_bridge = true`)**: Bridges an asynchronous host bus clock (`bus_clk`) to the register block clock (`reg_clk`) via toggle req/ack handshake with a **stopped-clock watchdog** that returns `SLVERR` instead of hanging the SoC bus if `reg_clk` stalls.
2. **Per-Register & Multi-Register Atomic CDC**:
   - Single-register modes: `sync_ff`, `toggle_pulse`, `gray`, `mcp_handshake`.
   - Multi-register atomic `@mailbox`: Stages arbitrary multi-word payloads (e.g., 96-bit attitude quaternion/slew command) and launches all words coherently across the clock boundary in **one** MCP handshake when the `mailbox_commit = true` register is written (with busy backpressure).

---

## 6. Embedded Software Integration (Static-Alloc C++20, C99 & Rust)

### 6.1 Static-Allocation-Only Discipline & 3-Layer Heap Checker
RegForge's generated C++20 headers are **100% freestanding and strictly statically allocated** (`-fno-exceptions -fno-rtti`, zero heap, zero virtual dispatch, `sizeof(Device<MmioBus>) == sizeof(uintptr_t)`).

RegForge enforces this at **three independent layers**:
1. **Generator AST/Source Checker (`CppStaticAllocChecker`)**: Runs automatically inside `RegForgePipeline` on every generated `*_regs.hpp`, forbidding dynamic STL headers (`<vector>`, `<string>`, `<unordered_map>`, `<memory>`, `<new>`) and heap calls (`new`, `delete` expressions, `malloc`, `calloc`, `realloc`, `free`).
2. **Compile-Time Guard (`-DREGFORGE_FORBID_DYNAMIC_ALLOCATION` & `tests/cpp_verify/static_alloc_checker.hpp`)**: Poisons `malloc`/`calloc`/`realloc`/`free` at compile time and asserts `std::is_trivially_copyable_v` / `std::is_trivially_destructible_v`.
3. **Link-Time ELF Binary Audit (`tests/cpp_verify/verify_static_alloc.sh`)**: Audits compiled binaries with `nm -u` (proving zero heap symbols) and `size` (enforcing minimal `.bss` static RAM footprint).

### 6.2 Adapting Generated Code to Your Application (Composable Bus Decorators)
Every generated `*_regs.hpp` includes zero-heap **Decorator Pattern** wrappers that stack cleanly around `MmioBus` or your own custom SPI/I2C/DMA/Mock bus without ever editing generated files:

```cpp
#include "startracker_g4_regs.hpp"
using namespace regforge::startracker_g4;

struct FlightLogger {
    void operator()(bool is_write, uintptr_t offset, Word value) const noexcept {
        // Record to static ring buffer or ITM/SWO trace port
    }
};

// Stack decorators freely — zero heap, zero vtables, completely inlined by g++ -O2!
using GuardedBus = RangeGuardBus<MmioBus>;                      // Bounds & alignment guard
using TracedBus  = LoggingBus<GuardedBus, FlightLogger>;        // Bus telemetry hook
using AdcsDevice = Device<TracedBus>;

// Or wrap RTOS mutex locking / cache barriers via HooksBus<Inner, LockFn, UnlockFn>!
void configure_adcs(uintptr_t base_addr) {
    AdcsDevice adcs{TracedBus{GuardedBus{MmioBus{base_addr}}, FlightLogger{}}};

    // Compile-time Cameo-Reg v2 field range & physical-unit helpers
    static_assert(reg_target_commit::MAX_RATE_MDPS::in_range(1200U));
    constexpr double rate_dps = reg_target_commit::MAX_RATE_MDPS::to_physical(1200U);

    // Atomic single-write upper-half bit mask (zero RMW race!)
    adcs.write_power_switches_masked(
        reg_power_switches::CAM_PWR::kMask,
        reg_power_switches::CAM_PWR::encode(1U));

    // RAII 3-byte sequence unlock -> protected write -> auto-relock
    {
        AdcsDevice::ScopedUnlock_ADCS_SAFE_LOCK guard(adcs);
        adcs.write_adcs_mode_ctrl(
            reg_adcs_mode_ctrl::Packed{}.set_wheel_en(1U).set_mode(AttitudeMode::STAR_LOCK));
    }

    // Compiler-fenced 96-bit atomic CDC mailbox launch
    adcs.send_mbox_slew_target(101287155U, 16716116U, 1200U);
}
```

### 6.3 MISRA C99 & Rust `#![no_std]`
- **C99 (`sw/c/{name}_regs.h`)**: Zero-dependency bit-shift/mask macros, lock key arrays, and atomic upper-half packing macros (`*_WMASK_PACK(mask, val)`). Verified with `gcc -std=c99 -Wall -Wextra -Werror -pedantic`.
- **Rust (`sw/rust/{name}_regs.rs`)**: `#![no_std]` volatile MMIO driver with strongly typed offsets and field masks.

---

## 7. Ground Support Equipment (HSE/GSE) & Debug UART (RFGP v1)

RegForge generates a schema-hashed runtime manifest (`config/{name}.regmap.json`) consumed directly by both **Python (`runtime/python/regforge_hse`)** and **C# (`src/RegForge.Hse`)** with zero code generation needed on the host side.

### RFGP v1 Binary Framing
`[0xA5, 0x5A] [VER_FLAGS] [SEQ] [CMD] [LEN_L, LEN_H] [PAYLOAD...] [CRC16_H, CRC16_L]` (CRC-16/CCITT-FALSE, polynomial `0x1021`, init `0xFFFF`).
- Commands: `PING (0x01)`, `READ (0x02)`, `WRITE (0x03)`, `BURST_READ (0x04)`, `BURST_WRITE (0x05)`, `RMW (0x06)`, `HEALTH (0x07)`.
- PING returns the live schema hash. Check it and the word size before using the device.

### Choose one transport

Run from the repository root. The first command uses a simulator. The other two show alternatives for an available serial device or TCP bridge. Replace the example endpoint and match the UART baud rate to the bridge.

```powershell
$cli = 'src/RegForge.Cli/bin/Release/net11.0/regforge.dll'
$map = 'examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json'
dotnet $cli hse $map --sim
dotnet $cli hse $map --serial COM5 --baud 115200 --ping
dotnet $cli hse $map --tcp localhost:9000 --ping --health
```

With no transport, C# uses simulation. With no operation, both host CLIs run PING and HEALTH. **Use --dump explicitly** to read all registers. Earlier C# versions included a dump by default. Reads can clear status or cancel pending shadow writes. Review those effects first.

Use a local port name such as COM5 on Windows or /dev/ttyUSB0 on Linux. The serial default is 115200 baud, eight data bits, no parity, one stop bit and no flow control. Only --serial accepts --baud. The rate must be positive and supported by the driver. Close other applications using the port and check access permissions if opening fails.

The [host chapter](engineering/pages/hse.md) covers timeouts, driver setup, the Python to C# API mapping and the Linux pseudo-terminal test. Run the offline C# example with `dotnet run --project examples/startracker_e2e_demo -c Release`.

### Composable Transport Decorators (Python & C#)
Stack resilience, telemetry, logging, and fault injection around any transport (`Serial`, `TCP`, or `InMemorySim`):

**Python (`regforge_hse`)**:
```python
from regforge_hse import (
    RegMapManifest, RegForgeDevice, SerialRfgpTransport,
    RetryTransport, MetricsTransport, LoggingTransport
)

manifest = RegMapManifest.load("examples/output/startracker_g4/config/startracker_g4.regmap.json")
raw      = SerialRfgpTransport("COM5", baudrate=115200)
logged   = LoggingTransport(raw, lambda tx, rx, ms: print(f"RFGP {len(tx)}B -> {len(rx)}B ({ms:.2f} ms)"))
retried  = RetryTransport(logged, max_retries=3)
metrics  = MetricsTransport(retried)

dev = RegForgeDevice(manifest, metrics)
assert dev.ping().matches_manifest
print(dev.read_health())
metrics.close()
```

**C# (`RegForge.Hse`)**:
```csharp
using RegForge.Hse;

var manifest = RegMapManifest.LoadFromFile("examples/output/startracker_g4/config/startracker_g4.regmap.json");
IRfgpTransport link = new MetricsTransport(
    new RetryTransport(
        new LoggingTransport(
            new SerialRfgpTransport("COM5", 115200),
            (tx, rx, ms) => Console.WriteLine($"RFGP {tx.Length}B -> {rx.Length}B ({ms:F2} ms)")),
        maxRetries: 3));

using var client = new RegForgeClient(manifest, link);
var ping = client.Ping();
if (!ping.SchemaMatchesManifest || ping.DataBytes != manifest.ByteWidth) throw new InvalidDataException();
Console.WriteLine(client.ReadHealth());
```

A live interactive **WinForms GSE GUI** (`samples/RegForge.GuiDemo`) is also included for visual register inspection, field editing, health telemetry, and snapshot diffs.

---

## 8. Formal Verification, Testbenches & Silicon Datasheets

### Formal Verification Suite (`formal/`)
- **VeloFormal (`.vfc`) & `Cameo.Formal` (`.cameo`)**: Generates unbounded k-induction safety proofs + non-vacuity checks covering direct bus handshakes, unmapped address errors, read-only protection, AXI4-Lite `BVALID`/`RVALID` stability under backpressure, TMR self-refresh coherence, Parity/SECDED integrity, and Shadow 2-phase commit cancellation.
- **IEEE 1800 SVA Bind + SymbiYosys (`.sby`)**: Ready for formal runs in SymbiYosys, JasperGold, or VC Formal.

### Automated Verification Testbenches
- **Self-Checking SystemVerilog TB (`tb/{name}_tb.sv`)**: Automatically exercises reset defaults, locks, SEU fault injection + scrub healing, CDC mailboxes, AXI4-Lite stalls, APB4, whole-block CDC stopped-clock recovery, and RFGP v1 UART frames.
- **Cocotb (`tb/test_{name}_cocotb.py`)**, **SharpTestBench v0.8 (`tb/{name}_SharpTestBench.cs`)**, and **UVM RAL (`uvm/{name}_uvm_ral.sv`)**.

### Publication-Grade Silicon Datasheets (`docs/`)
Open `docs/{name}_datasheet.html` in any browser:
- Controlled `@banner` document header & footer block
- **Architecture Block Diagram SVG** and **Visual Address Space Memory Map SVG**
- **Hsiao SECDED Check-Bit XOR Fan-In Matrix** table
- **Safety Invariants & Interlocks** table (from Cameo-Reg v2 `invariant` declarations)
- Per-register **SVG Bitfield Diagram**, field Range/Scale/Format/Units badges, and **Interactive Live Hex Bitfield Decoder** with copy-paste **C++20, Python, and C#** snippets
- **Light / Dark mode** toggle and clean **Print / Save as PDF** (`@media print`) layout
- Also emits Markdown (`.md`), LaTeX (`.tex`), AsciiDoc (`.adoc`), Sphinx RST (`.rst`), CSV, WaveDrom JSON, IP-XACT XML, and CMSIS-SVD (`.svd`).

---

## 9. CLI Reference, VS Code Tooling & Diagnostics

### Core Commands
```bash
regforge generate  <spec> -o <dir> [--freeze-layout new.json] [--locked-layout reviewed.json] [--emit <targets>] [-P KEY=VAL] [--bit-packing <mode>] [--diagnostics-format json]
regforge validate  <spec> [-P KEY=VAL] [--diagnostics-format json]
regforge inspect   <spec>
regforge translate <input> [--from peakrdl|hdl-registers|opentitan|yaml|json|cameo] [--to cameo|...] [-o out]
regforge hse       <manifest.regmap.json> [--sim | --tcp host:port | --serial PORT [--baud N]] [--ping] [--health] [--dump]
regforge wave-check <bench.sv> <capture.vcd> <new-report.json>
regforge init      <block_name> [-o new-file.rfg]
regforge llm-guide
```

Use a new file for `init`. It refuses to overwrite an existing source. Generation and audit reject unknown switches, empty entries in the emission list and invalid diagnostic formats. Use `--header-file` or `--footer-file` for literal content starting with two hyphens. See [verification scope and reproduction](test-audit.md).

For tagged simulations see [WaveForge traces and functional coverage](engineering/pages/out-tb.md). The default simulation remains untagged. The full verification script checks both modes and prints the evidence directory.

### Useful CLI Options
- `--emit <list>`: Comma-separated subset of `verilog, vhdl, chisel, spinalhdl, amaranth, clash, axi4_lite, axi4_full, apb4, risc, wishbone, tlul, spi_slave, ext_chip, uart, cdc_bridge, constraints, tb, cocotb, sharptestbench, formal, uvm, cpp, c, rust, svd, json, html, md, adoc, rst, tex, csv, wavedrom, ipxact, svg, docs, all`.
- `-P KEY=VAL` / `--param KEY=VAL`: Override Cameo-Reg v2 `param` values (repeatable; accepts integers, hex `0x...`, `true`, `false`).
- `--out-rtl`, `--out-cpp`, `--out-c`, `--out-docs`, `--out-config`, `--out-tb`, `--out-formal`: Route artifact categories directly into your existing repo directories.
- `--diagnostics-format json`: Emit machine-readable JSON diagnostics (`severity`, `code`, `message`, `file`, `line`, `column`) for IDEs & CI.
- `--debug`, `--trace`, `--log-file <path.ndjson>`, `--logforge-url <url>`: Structured LogForge NDJSON pipeline telemetry.

### VS Code Extension (`editors/vscode/`)
Copy or symlink `editors/vscode` into `~/.vscode/extensions/cameo-reg-vscode` for full `.rfg` syntax highlighting (attributes, Cameo-Reg v2 keywords, unit literals, access modifiers, doc comments, and auto-closing brackets).

### Common Diagnostic Codes
| Code | Meaning |
| :--- | :--- |
| `RF001..RF005` | Lexer errors (unterminated string, invalid hex/decimal literal) |
| `RF100..RF112` | Parser errors (expected token, missing `import` file, unknown `group` in `instantiate`, unknown enum/const) |
| `DRC064` | Field reset value exceeds bit width capacity |
| `DRC065` / `DRC066` | Inverted field `range = min..max` or range max exceeds field bit width |
| `DRC067` | Warning: field reset default lies outside declared `range = min..max` |
| `RF_CPP_HEAP_HDR` / `RF_CPP_HEAP_OP` | Static-allocation checker detected forbidden dynamic STL header or heap operator in C++ |

---

## 10. End-to-End Walkthrough: StarTracker-G4 Autonomous ADCS

The flagship end-to-end showcase lives in **`examples/09_startracker_flight_computer.rfg`** and **`examples/startracker_e2e_demo/`**, uniting every RegForge capability in a single flight-grade Attitude Determination & Control System:

1. **Inspect the Specification**: `examples/09_startracker_flight_computer.rfg` (3-byte `"STA"` lock, every-cycle TMR, Hsiao `(39,32)` SECDED + scrubbing, shadowed thruster arm, upper-half atomic power switches, 96-bit atomic CDC slew mailbox, RX/TX FIFOs, 16-word Star Catalog LUT, 128-bit auth key, safety invariants).
2. **Open the Generated Silicon Datasheet**: `examples/output/startracker_g4/docs/startracker_g4_datasheet.html`.
3. **Run the Static-Alloc C++20 Decorated Flight Software**:
   ```bash
   bash tests/cpp_verify/verify_static_alloc.sh
   ```
   Compiles `examples/startracker_e2e_demo/flight_software.cpp` with `-std=c++20 -O2 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -DREGFORGE_FORBID_DYNAMIC_ALLOCATION`, executes 46 traced bus operations through `LoggingBus<RangeGuardBus<StarTrackerHwSim>>`, and verifies via `nm -u` and `size` that **zero heap symbols** exist and `.bss` is only **416 bytes**.
4. **Run the Python Decorated GSE Mission Console**:
   ```bash
   python3 examples/startracker_e2e_demo/gse_mission_console.py
   ```
   Injects 2 UART CRC corruptions and proves `RetryTransport` recovers seamlessly while `MetricsTransport` and `LoggingTransport` capture complete link telemetry.
5. **Run the Full 8+1 Gate Hardware/Software/Formal Verification Suite**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/verify_all.ps1
   ```

## Compatibility and bring-up checks

- `regforge diff old.rfg new.rfg --md` returns 3 on a breaking change. The calibration report includes both offsets and raw-sorted lookup points. A reordered table represents the same mapping. A changed interior point can alter the reading even when both endpoints stay fixed.
- The schema CRC now includes physical calibration. Regenerate hardware, manifests, firmware headers and the SoC package together when upgrading calibrated maps. Older bitstreams may fail the new identity check. A CRC is a compatibility check and can collide.
- For inverse interpolation, provide two or more distinct raw codes within the field width. After sorting by raw code, finite physical values must strictly increase or strictly decrease with finite segment differences. Flat segments, reversals and malformed CSV entries produce DRC068.
- `regforge soc` uses byte addresses. Allocate enough space for every register including generated identification registers and the full depth of memory windows. SOC004 indicates a zero-sized or wrapping window. SOC005 identifies a register outside its allocation. Either error prevents generation.
- The generated Cameo bring-up script assumes exclusive access and a 32-bit bus with matching byte order. Confirm the generated BASE constant matches the target before running it. Without supported automatic identity registers it skips all writes. Failed magic, schema or masked health checks return an error before the first write. A zero result alone does not establish that any writable fields were exercised.
- Eligible ordinary RW words are saved, modified under a field mask, checked and restored even on a readback mismatch. This temporarily changes the field. A transport failure, interruption or concurrent writer can prevent restoration. Exercise the script only where those temporary changes are acceptable.

See the [requirements](review.sdoc) and [regression evidence](review-verification.md) for the tested scope.

## Mandatory generation audit

Use `regforge audit examples/packing/audit.rfg` to check a fresh generation in memory. Normal generation always runs the same applicable checks and publishes a report in the output root under `audit/<block>.audit.json`. Install iverilog and yosys on PATH for SystemVerilog or all-target generation. See the [audit rules and proof scope](engineering/pages/packing.md). An ABI lock and an audit report serve separate purposes. The lock fixes field positions. The audit report records measured evidence for one run.

## Hierarchical projects

Keep local register files with each IP block. Use [system.soc.rfg](../examples/hierarchy/system.soc.rfg) to assign address windows to modules and [sensors.soc.cameo](../examples/hierarchy/sensors.soc.cameo) to reuse a local definition with parameter overrides. The [system manual](engineering/pages/soc.md) explains locks, address allocation, output reuse, direct port wiring, host callbacks and verification. The example command `regforge soc examples/hierarchy/system.soc.rfg --jobs 3 -o board` produces the fabric, shared RTL per distinct parameter variant, an ordered rtl.json manifest, field APIs, SVD, headers, lockable layout and navigable reference. Check that board is the intended output location. Existing generated files there may be replaced.

## Optimal register packing

Use [the Cameo-Reg group example](../examples/packing/groups.rfg) or [its Cameo-script equivalent](../examples/packing/groups.cameo) to keep related fields together. Inside a pack region write the following for an uninterrupted sequence.

```text
@group(together = true, contiguous = true, ordered = true)
group TIMING {
    field DIVIDER (4) : rw = 0
    field PERIOD (12) : rw = 0
}
```

For Cameo-script call `rf.pack_group("TIMING", true, true, false, false, true)` before declaring the members. The flags are together, contiguous, exclusive, preferTogether and ordered. Exclusive gives the group its own word. Ordered uses increasing physical starting bits. To allow splitting, use `@group(prefer_together = true)` or `rf.pack_group("TIMING", false, false, false, true, false)`. The optimizer minimizes words first and then split groups per policy. See the [grouping rules and audit examples](engineering/pages/packing.md).

Use [native packing](engineering/pages/packing.md) in [Cameo-Reg](../examples/packing/native.rfg) and [Cameo-script](../examples/packing/native.cameo). Mix manual registers with optimized regions. Pin a bit or word, reserve ranges and group fields that must share a register. The built-in C# optimizer minimizes occupied words while separating incompatible access modes, clocks and shadow policies. No Z3 installation is needed for the default mode. Use `--packing-mode fast` for a greedy estimate or `--packing-mode verified` for an independent Z3 check on pack or generate.

Use `generate --freeze-layout new.json` to review utilization, policy minima and placements. Check in the report and use `generate --locked-layout new.json` to replay without Z3. Supply the input specification and output directory in both cases. External tools can still use `regforge pack` with a JSON inventory.
