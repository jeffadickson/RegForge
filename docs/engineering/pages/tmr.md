# Reading a majority vote

[Manual](index.md) · Register design

For a single bit, replicas 1, 1 and 0 vote to 1 while also indicating disagreement. A correct bus read can therefore coexist with a reported fault. Check both signals when reviewing a scrub policy.

## In the specification

[examples/06_watchdog_seq_lock.rfg, line 57](https://github.com/jeffadickson/RegForge/blob/main/examples/06_watchdog_seq_lock.rfg#L57)

```text
    @reg(offset = 0x010, hardening = "tmr", scrub = true, lock = "WDT_LOCK")
    reg WDT_CTRL {
        /// Watchdog master enable (1 = armed)
        field ENABLE     [0]   : rw = 1
        /// Reset system on timeout (1 = hard reset, 0 = IRQ only)
        field RESET_EN   [1]   : rw = 1
        /// Windowed watchdog mode enable
        field WINDOW_EN  [2]   : rw = 0
```

## Work through the case

Perturb one replica in simulation and capture the voted output and disagreement before and after refresh. Compare this with a normal software write. Physical separation and preservation after synthesis require implementation evidence beyond the RTL test.

Inspect the [complete register map](design-06.md) for the reset values and offsets used here.

## Follow the design

- [DRC050 · Storage and hardening](protection.md)
- [Register map manifest](out-json.md)
