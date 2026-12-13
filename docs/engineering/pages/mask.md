# DRC052 · Write-enable overlap

[Manual](index.md) · Diagnostic reference

An upper-half mask requires an even data width of at least 16. Reserve the entire upper half for enable bits. Resolve declared indices to physical positions before deciding whether a field fits.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC052 | Error | `Register '{reg.Name}' write_mask='upper_half' requires an even data_width >= 16.` |
| DRC053 | Error | `Field '{reg.Name}.{f.Name}' [{f.Msb}:{f.Lsb}] occupies upper write-mask half [{reg.Width - 1}:{half}].` |

## Repair and retest

In a 32-bit word, a field spanning bits 16 through 8 crosses the boundary. Move it entirely below bit 16 or allocate another register. Retest both selected and unselected writes. A silent truncation would alter the interface.

## Trace the cause

- [Atomic lower-half writes](masks.md)
- [LogForge event inspection](logging.md)
