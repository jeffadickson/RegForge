# Symbolic values and reset encoding

[Manual](index.md) · Register design

Use a named enum when codes have stable meanings across software and RTL. A u3 enum reserves three bits. A symbolic reset such as OpMode::SAFE binds the initial code to the enum declaration.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 42](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L42)

```text
    enum OpMode : u3 {
        SAFE     = 0 /// Safe hold mode — actuators disabled
        STANDBY  = 1 /// Telemetry & beacon active only
        NOMINAL  = 2 /// Full closed-loop attitude control active
        CALIB    = 3 /// Star-tracker and gyro calibration
        TEST     = 4 /// Ground support loopback verification
    }
```

## Work through the case

Compare the numeric values with any existing firmware constants before reordering entries. Distinguish duplicate names from two labels that intentionally encode the same number. Check that the destination slice can hold the declared width.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC020 · Names, enums and reserved words](names.md)
- [Register map manifest](out-json.md)
