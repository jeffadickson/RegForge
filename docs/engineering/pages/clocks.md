# DRC040 · Clock domain selection

[Manual](index.md) · Diagnostic reference

Start with the domain declaration and reset name. Verify that the register selects that domain, then inspect the number of synchronization stages. Gray sampling assumes a source whose transitions have the right structure.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC040 | Error | `Register '{reg.Name}' references undefined clock_domain '{reg.ClockDomain}'.` |
| DRC041 | Error | `Register '{reg.Name}' cdc_stages={reg.CdcStages} must be 2, 3, or 4.` |
| DRC042 | Warning | `Register '{reg.Name}' uses Gray CDC on a writable register; Gray CDC is intended for monotonic counters (RO).` |

## Repair and retest

For an arbitrary writable control word choose a coherent transfer. A warning about writable Gray data can signal a design mismatch even when artifacts are emitted. Test two unrelated successive values with several clock ratios.

## Trace the cause

- [Choosing a clock crossing](crossing.md)
- [LogForge event inspection](logging.md)
