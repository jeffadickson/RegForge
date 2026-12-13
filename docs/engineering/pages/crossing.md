# Choosing a clock crossing

[Manual](index.md) · Register design

A coherent control word needs a stable bundle during transfer. A sampled monotonic count can use Gray coding, while a pulse needs a mechanism that preserves the event across clocks. Choose using the meaning of the data.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 127](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L127)

```text
    @reg(offset = 0x030, domain = "adc_clk", cdc = "mcp_handshake", cdc_stages = 3)
    reg ADC_CTRL {
        /// Start ADC acquisition
        field START    [0]    : rw = 0
        /// Channel enable mask
        field CH_MASK  [7:4]  : rw = 0xF
        /// Log2 hardware oversampling count
        field AVG_LOG2 [11:8] : rw = 2
    }

    /// Cross-Clock-Domain (CDC) Gray-Code Counter Readback (adc_clk -> bus_clk)
    @reg(offset = 0x034, domain = "adc_clk", cdc = "gray", cdc_stages = 3)
    reg ADC_SAMPLE_CNT {
```

## Work through the case

Vary clock ratios and phase in simulation. For a sampled counter, compare monotonicity between wraps rather than expecting every count. For a coherent word, alternate complementary bit patterns and look for a mixture of two transfers. Review physical timing separately.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC040 · Clock domain selection](clocks.md)
- [Register map manifest](out-json.md)
