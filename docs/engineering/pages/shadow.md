# Staged and committed writes

[Manual](index.md) · Register design

A shadowed update separates the candidate word from the committed word. A matching second write commits the candidate. A mismatched pair should be visible as an update error. Serialize writers across the pair. A software read of the shadowed register cancels a pending first write in the SystemVerilog primitive. Keep debugger polling and readback outside the pair. The register exposes the committed state. A group of related registers that must update together needs a separate protocol such as a [mailbox](mailboxes.md).

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 107](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L107)

```text
    @reg(offset = 0x020, hardening = "shadow")
    reg PYRO_ARM {
        /// Pyrotechnic arming signature code
        field ARM_CODE [15:0] : rw = 0x0000
        /// Master pyrotechnic arm enable
        field ARM_EN   [16]   : rw = 0
    }
```

## Work through the case

Use a disposable simulation. Record the original committed value, issue two different candidates and inspect the committed value and fault flags. Follow with a matching pair. Count bus completions so an unintended duplicate cannot appear to be a valid confirmation.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC050 · Storage and hardening](protection.md)
- [Register map manifest](out-json.md)
