# LLM Authoring Guide for RegForge (Cameo-Reg DSL)

Use this guide when prompting an LLM (Claude, Gemini, GPT, local models) to generate bulletproof FPGA register maps, Verilog/SystemVerilog RTL, formal contracts, C++20 drivers, and HSE configs with **RegForge**.

---

## 1. Decision Matrix: Choosing the Right Attributes

### Safety & Radiation Hardening
- **Critical state/control in radiation environment (zero-latency masking)**: `hardening = "tmr", scrub = true`
- **Dense 32/64-bit coefficients/keys (area-efficient SEC + DED)**: `hardening = "secded", scrub_mode = "auto"` (or `scrub_mode = "periodic", scrub_period = 16`)
- **Low-area error detection only**: `hardening = "parity_even"` or `"parity_odd"`
- **Fault-injection-resistant pyrotechnic / security arming**: `hardening = "shadow"` (requires 2 identical consecutive writes to commit)
- **Write protection against runaway firmware**: `@lock(..., mode = "auto_relock_after_write", keys = [0xCAFE_BABE, 0xA55A_1234])` or `mode = "lock_until_reset"`

### Clock Domain Crossing (CDC)
- **Backpressured ready/valid command/data mailbox (`bus_clk` ↔ peripheral)**: `domain = "periph_clk", cdc = "mailbox", cdc_stages = 2` (holds `dst_valid`/`dst_data` strictly stable while `!dst_ready`, rejects overwrites with bus `SLVERR` while full)
- **Multi-bit control register (`bus_clk` → peripheral)**: `domain = "periph_clk", cdc = "mcp_handshake", cdc_stages = 3`
- **Monotonic hardware counter (peripheral → `bus_clk`)**: `domain = "periph_clk", cdc = "gray", cdc_stages = 3`
- **Single-cycle command trigger (`w1p`)**: `domain = "periph_clk", cdc = "toggle_pulse", cdc_stages = 2`
- **Single-bit level status**: `domain = "periph_clk", cdc = "sync_ff", cdc_stages = 2`

### Bit Operations & Packing
- **Atomic lock-free GPIO/enable bit toggles**: `write_mask = "upper_half"` (fields in `[15:0]`; upper `[31:16]` = bit write-enable mask)
- **C++ bit packing**: `bit_packing = "packed_views"` (portable shift/mask `Packed` class, recommended) or `"bitfields"` (adds C++ `BitUnion` / `RawBits`) or `"none"`

---

## 2. Complete Copy-Paste Starter Template

```cameo
/// Brief summary of the hardware peripheral
@regblock(
    name        = "my_ip",
    version     = "1.0.0",
    addr_width  = 10,
    data_width  = 32,
    bus         = "direct, axi4_lite",
    endian      = "little",
    bus_endian  = "little",
    bit_order   = "lsb0",
    bit_packing = "packed_views",
    vendor      = "XILINX",
    reset       = "async_low",
    auto_health = true
)
@uart_debug(enable = true, clk_hz = 50_000_000, baud = 115_200, timeout_ms = 25)
block my_ip {
    @clock_domain(name = "core_clk", reset = "core_rst_n", freq_mhz = 125.0)

    enum RunMode : u2 {
        IDLE   = 0 /// Peripheral idle
        RUN    = 1 /// Active streaming
        BYPASS = 2 /// Diagnostic bypass
    }

    @lock(name = "CFG_LOCK", offset = 0x000, keys = [0x1234_5678, 0x8765_4321], mode = "auto_relock_after_write")

    @reg(offset = 0x004, hardening = "tmr", scrub = true, lock = "CFG_LOCK")
    reg CTRL {
        /// Master enable
        field EN    [0]   : rw = 0
        /// Operating mode
        field MODE  [2:1] : rw = RunMode::IDLE
        /// Soft reset pulse
        field SRST  [3]   : w1p = 0
    }

    @reg(offset = 0x008, hardening = "secded", scrub_mode = "auto")
    reg GAIN {
        field VALUE [31:0] : rw = 0x0001_0000
    }

    @reg(offset = 0x00C, write_mask = "upper_half")
    reg OUTPUT_MASKED {
        field BITS [15:0] : rw = 0x0000
    }

    @reg(offset = 0x010, domain = "core_clk", cdc = "gray", cdc_stages = 3)
    reg CORE_TICK_CNT {
        field TICKS [15:0] : ro = 0, hw = w
    }

    @reg(offset = 0x014, irq = true)
    reg IRQ_STATUS {
        field DONE [0] : w1c = 0, hw = set
        field ERR  [1] : w1c = 0, hw = set
    }
}
```

---

## 3. Common Mistakes LLMs Make (Avoid!)

1. **Putting fields above bit 15 in an `upper_half` 32-bit register** → fails `DRC053`. Keep all fields inside `[15:0]`.
2. **Leaving `hw = r` on an `ro` status register** → `ro` fields default to `hw = w` (hardware-driven input). Only set `ro_const` when the value is a fixed constant.
3. **Forgetting `@clock_domain(...)` before referencing `domain = "..."`** → fails `DRC040`.
4. **Using `cdc = "gray"` on a software-writable register** → triggers `DRC042`. Use `cdc = "mcp_handshake"` for multi-bit writable registers.
5. **Unaligned offsets** (`0x01`, `0x02` on a 32-bit bus) → fails `DRC021`. Always step by `data_width / 8`.
6. **Modifying generated files directly** → always edit the `.rfg` spec and rerun `regforge generate`.
