# Committing an atomic message

[Manual](index.md) · Register design

Stage the header and payload before writing the commit member. In this group the destination receives one snapshot. A ready signal grants consumption of the pending message. Backpressure means the pending payload must remain stable.

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 187](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L187)

```text
    @mailbox(name = "RF_PACKET", domain = "rf_clk", cdc_stages = 2)
    mailbox RF_PACKET {
        /// Staging word 0: Packet header & destination ID
        @reg(offset = 0x060)
        reg RF_PKT_HDR {
            field DST_ID [7:0]  : rw = 0x00
            field LEN    [15:8] : rw = 0x00
        }
        /// Staging word 1: 32-bit payload data
        @reg(offset = 0x064)
        reg RF_PKT_DATA {
            field WORD [31:0] : rw = 0x0000_0000
        }
        /// Commit register: Writing this launches all 3 words atomically across CDC!
        @reg(offset = 0x068, mailbox_commit = true)
        reg RF_PKT_COMMIT {
            field LAUNCH_TAG [15:0] : rw = 0x0000
        }
```

## Work through the case

Drive the receiver busy, submit a message and attempt another transfer. Check error reporting and retain the original message until acceptance. If the group has no explicit commit the checker selects the last member. Name it explicitly when member order may change.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Follow the design

- [DRC080 · Inconsistent mailbox members](mailbox.md)
- [Register map manifest](out-json.md)
