# Interpreting a parity fault

[Manual](index.md) · Register design

Even parity chooses a check bit so that the complete stored word contains an even number of ones. One flipped bit changes that parity. Two flipped bits can preserve it. Treat a parity error as a detection event without a corrected value.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 96](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L96)

```text
    @reg(offset = 0x01C, hardening = "parity_even", lock = "BOOT_CFG_LOCK")
    reg SENSOR_CFG {
        /// ADC decimation divider
        field SAMPLE_DIV [15:0]  : rw = 100
        /// Enable digital anti-aliasing filter
        field FILTER_EN  [16]    : rw = 1
        /// Programmable gain amplifier setting
        field GAIN_SEL   [19:17] : rw = 2
    }
```

## Work through the case

In a simulation fixture flip one storage bit while the bus is idle. Compare fault indication, subsequent read status and recorded address. Repeat with a check-bit change. A successful reset test alone says little about monitoring during idle time.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC050 · Storage and hardening](protection.md)
- [Register map manifest](out-json.md)
