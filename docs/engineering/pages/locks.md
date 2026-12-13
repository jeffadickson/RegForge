# Timing a protected write

[Manual](index.md) · Register design

Separate the interval allowed to finish the sequence from the interval available to use an unlocked register. The first lock uses cycle counts. With a 50 MHz clock each cycle is 20 ns, including cycles during which a master is stalled.

## In the specification

[examples/06_watchdog_seq_lock.rfg, line 38](https://github.com/jeffadickson/RegForge/blob/main/examples/06_watchdog_seq_lock.rfg#L38)

```text
        name                  = "WDT_LOCK",
        offset                = 0x000,
        key_bytes             = [0xA5, 0x5A, 0xC3],
        mode                  = "auto_relock_after_write",
        seq_timeout_cycles    = 24,
        unlock_timeout_cycles = 40
    )
```

## Work through the case

In simulation issue a correct sequence and two protected writes. Check the result of each independently because auto-relock consumes the authorization after one write. Then repeat with an expired sequence and verify that the protected value is unchanged.

Inspect the [complete register map](design-06.md) for the reset values and offsets used here.

## Follow the design

- [DRC010 · Lock declarations and references](lock.md)
- [Register map manifest](out-json.md)
