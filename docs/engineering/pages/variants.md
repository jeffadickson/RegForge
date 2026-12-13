# Parameter-controlled builds

[Manual](index.md) · Register design

A parameter can alter storage protection or layout before emission. Here the true branch supplies both a SECDED policy and conversion metadata. The alternate declaration retains the coefficient width.

## In the specification

[examples/10_cameoreg_v2_showcase.rfg, line 37](https://github.com/jeffadickson/RegForge/blob/main/examples/10_cameoreg_v2_showcase.rfg#L37)

```text
    if (ENABLE_ECC) {
        /// Conditionally included Hsiao SECDED calibration register (controlled by param ENABLE_ECC)
        @reg(hardening = "secded", scrub_mode = "auto")
        reg CAL_SCALE {
            field COEFF [31:0] : rw = 0x0001_0000, format = "q16.16", scale = 0.0000152587890625, units = "gain"
        }
    } else {
        @reg()
        reg CAL_SCALE {
            field COEFF [31:0] : rw = 0x0001_0000
        }
    }
```

## Work through the case

Generate variants with -P ENABLE_ECC=1 and -P ENABLE_ECC=0 into separate directories. Compare CAL_SCALE in each manifest and the physical helpers in each header. Keep a record of parameter values with the generated files so builds can be reproduced.

Inspect the [complete register map](design-10.md) for the reset values and offsets used here.

## Follow the design

- [Reviewing an ABI change](diff.md)
- [Register map manifest](out-json.md)
