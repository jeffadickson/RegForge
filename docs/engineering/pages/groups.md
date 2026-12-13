# Imports and reusable groups

[Manual](index.md) · Register design

A group repeats a set of declarations. The import supplies TelemChannel and the instantiation supplies its prefix and spacing. Keep the imported file with the top-level spec when moving the example.

## In the specification

[examples/10_cameoreg_v2_showcase.rfg, line 50](https://github.com/jeffadickson/RegForge/blob/main/examples/10_cameoreg_v2_showcase.rfg#L50)

```text
    align 0x20;
    reserve 0x10;

    /// Instantiate reusable TelemChannel group from imported library!
    instantiate TelemChannel CH[NUM_CHANNELS] @ 0x40 += 0x10;

    /// First-class Safety Invariant emitted to Formal contracts, RegMap JSON, and HTML5 Datasheet!
    invariant "Channels cannot activate in SAFE_MODE":
        !(MASTER_CTRL.SAFE_MODE == 1 && CH0_CTRL.STATE == ChannelState::ACTIVE);
```

## Work through the case

Subtract the first group base from every member address to find the relative layout. Its occupied span must fit within 0x10 before a second instance can be placed. Reserve space inside the group if a future member must preserve later addresses.

Inspect the [complete register map](design-10.md) for the reset values and offsets used here.

## Follow the design

- [Parameter-controlled builds](variants.md)
- [Register map manifest](out-json.md)
