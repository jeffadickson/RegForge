# Cameo-Reg DSL (`.rfg`) Specification

Cameo-Reg is a clean, declarative register-specification dialect styled after the **Cameo 1.0** language (`@attributes`, `const`, `enum`, `block`, `reg`, `field`, `///` docstrings, and constant expressions).

## Top-Level Attributes

```cameo
/// Optional block documentation
@regblock(
    name         = "my_block",          // Module prefix & C++ namespace
    version      = "1.0.0",             // Semantic version string
    addr_width   = 12,                  // Byte address bus width (4..32)
    data_width   = 32,                  // Register data width (8 | 16 | 32 | 64)
    bus          = "direct, axi4_lite, apb4",
    endian       = "little",            // Logical endianness: "little" | "big"
    bus_endian   = "little",            // Physical bus byte-lane endianness (auto byte-swap when != endian)
    bit_order    = "lsb0",              // "lsb0" (bit 0 = LSB) | "msb0" (bit 0 = MSB)
    bit_packing  = "packed_views",      // C++ packing: "none" | "packed_views" | "bitfields"
    vendor       = "XILINX",            // "GENERIC" | "XILINX" | "ACTEL" | "RTG4" | "RTAX" | "LATTICE" | "GOWIN"
    reset        = "async_low",         // "async_low" | "sync_low" | "async_high" | "sync_high"
    scrub_period = 0,                   // Default periodic ECC scrub interval (cycles, 0 = immediate)
    auto_health  = true                 // Emit RF_MAGIC_ID, RF_SCHEMA_HASH, RF_HEALTH_FLAGS, RF_FAULT_ADDR, counters
)
@uart_debug(
    enable     = true,
    clk_hz     = 50_000_000,
    baud       = 115_200,
    timeout_ms = 25
)
block my_block { ... }
```

## Declarations Inside `block`

- **Constants**: `const FOO = 0x10 + (1 << 3)` (usable in offsets, bit indices, reset values, keys)
- **Clock Domains**: `@clock_domain(name = "adc_clk", reset = "adc_rst_n", freq_mhz = 100.0)`
- **Enumerations**: `enum Mode : u3 { SAFE = 0 /// doc, NOMINAL = 1 }` (reference via `Mode::SAFE`)
- **Lock Controllers**:
  ```cameo
  @lock(name = "SYS_LOCK", offset = 0x000, keys = [0xCAFE_BABE, 0x1234_5678], mode = "auto_relock_after_write", timeout_cycles = 1024)
  ```
  Modes: `"sticky"`, `"auto_relock_after_write"`, `"lock_until_reset"`.
- **Registers**:
  ```cameo
  @reg(
      offset       = 0x010,
      hardening    = "none" | "parity_even" | "parity_odd" | "secded" | "tmr" | "shadow",
      scrub        = true,
      scrub_mode   = "auto" | "periodic",
      scrub_period = 16,
      write_mask   = "byte_strobe" | "upper_half",
      lock         = "SYS_LOCK",
      domain       = "adc_clk",
      cdc          = "sync_ff" | "toggle_pulse" | "gray" | "mcp_handshake",
      cdc_stages   = 3
  )
  reg CTRL {
      /// Field docstring
      field ENABLE [0]   : rw = 0, hw = r, strobe = true, units = "bool"
      field MODE   [3:1] : rw = Mode::SAFE
  }
  ```
- **Repeated Register Banks**:
  ```cameo
  @bank(name = "CH", count = 4, offset = 0x040, stride = 0x04)
  reg THRESHOLD { ... }
  ```
- **Supported Field SW Access Modes**: `rw`, `ro`, `wo`, `w1c`, `w1s`, `w0c`, `w0s`, `w1t`, `rc`, `rs`, `wrc`, `wrs`, `w1p`, `wo1`, `ro_const`.
- **Supported Field HW Access Modes**: `r`, `w`, `rw`, `set`, `clear`, `none`.
