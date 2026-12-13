# Reviewing an invariant

[Manual](index.md) · Register design

The example forbids a conjunction. Evaluate the expression with SAFE_MODE set and CH0_CTRL.STATE equal to ACTIVE. That combination should violate the rule. With SAFE_MODE clear the same state no longer violates this particular expression.

## In the specification

[examples/10_cameoreg_v2_showcase.rfg, line 57](https://github.com/jeffadickson/RegForge/blob/main/examples/10_cameoreg_v2_showcase.rfg#L57)

```text
    invariant "Channels cannot activate in SAFE_MODE":
        !(MASTER_CTRL.SAFE_MODE == 1 && CH0_CTRL.STATE == ChannelState::ACTIVE);
```

## Work through the case

Check whether the constraint is intended for every channel. The example names CH0 only. Examine the emitted formal representation and look for a reachable witness to each condition before interpreting a successful solver result.

Inspect the [complete register map](design-10.md) for the reset values and offsets used here.

## Follow the design

- [Formal contracts](out-formal.md)
- [Register map manifest](out-json.md)
