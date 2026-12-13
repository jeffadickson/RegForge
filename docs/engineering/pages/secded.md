# Correcting a single upset

[Manual](index.md) · Register design

For 32 data bits the Hsiao code adds seven check bits. The syndrome distinguishes a single-bit correction from a detected double error in the supported model. Correcting the read value and writing back corrected storage are separate actions.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 82](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L82)

```text
    @reg(offset = 0x014, hardening = "secded", scrub = true, scrub_mode = "auto", lock = "FLIGHT_LOCK")
    reg NAV_GAIN {
        /// Q16.16 fixed-point proportional control gain
        field KP [31:0] : rw = 0x0001_0000
    }

    /// Hsiao (39,32) SECDED + Periodic Background Scrubbing Attitude Quaternion Scalar
    @reg(offset = 0x018, hardening = "secded", scrub_mode = "periodic", scrub_period = 8)
    reg ATTITUDE_REF {
        /// Reference attitude setpoint (Q1.30)
```

## Work through the case

There are 39 possible single-bit positions and 741 distinct pairs in a 39-bit word. Test data and check positions together. Inspect the storage after the next eligible scrub cycle. Do not extrapolate pair detection to arbitrary higher-weight faults.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [Replaying a randomized failure](properties.md)
- [Register map manifest](out-json.md)
