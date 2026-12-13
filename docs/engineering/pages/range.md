# DRC065 · Ranges and enum widths

[Manual](index.md) · Diagnostic reference

Read the message after the code. The range and enumeration paths reuse some identifiers. Confirm lower bound, upper bound, representable raw maximum and the reset code in that order.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC065 | Error | `Field '{reg.Name}.{f.Name}' has inverted range ({fMin}..{fMax}).` |
| DRC065 | Error | `Field '{reg.Name}.{f.Name}' references undefined enum '{f.EnumType}'.` |
| DRC066 | Error | `Field '{reg.Name}.{f.Name}' range max ({fMax}) exceeds {f.Width}-bit capacity (0x{f.RawMask:X}).` |
| DRC066 | Warning | `Enum '{ed.Name}' width ({ed.Width}) is wider than field '{reg.Name}.{f.Name}' ({f.Width} bits).` |
| DRC067 | Warning | `Field '{reg.Name}.{f.Name}' reset value ({f.ResetValue}) lies outside declared valid range ({fMin}..{fMax}).` |

## Repair and retest

A four-bit unsigned field permits codes 0 through 15. A configured range 2 through 10 excludes reset zero. Choose a meaningful reset within that range or revise the actual contract. For an enum, inspect the declared width even if current entries use only small values.

## Trace the cause

- [Symbolic values and reset encoding](enumerations.md)
- [LogForge event inspection](logging.md)
