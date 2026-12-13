# Event capture and acknowledgment

[Manual](index.md) · Register design

A write-one-to-clear flag records an event until software acknowledges its bit. To acknowledge only bit 2, write 0x4. Echoing an entire status word can clear events belonging to a different handler.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 155](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L155)

```text
    reg IRQ_STATUS {
        field ADC_DONE   [0] : w1c = 0, hw = set
        field RF_LOCKED  [1] : w1c = 0, hw = set
        field WDT_EXPIRE [2] : w1c = 0, hw = set
        field OVER_TEMP  [3] : w1c = 0, hw = set
    }

    /// Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C
    @bank(name = "CH", count = 4, offset = 0x040, stride = 0x04)
    reg THRESHOLD {
```

## Work through the case

Set two flags in a fixture, clear one and read back the other. Then arrange a new hardware event on the acknowledgment cycle. Compare the priority rule with the independent event trace. Use the masked event fixture for the upper-half variation.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [Independent bus replay](rtl.md)
- [Register map manifest](out-json.md)
