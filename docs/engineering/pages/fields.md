# DRC060 · Missing, overlapping or oversized fields

[Manual](index.md) · Diagnostic reference

Mark each occupied bit in physical order. Include automatically packed fields. For each reset code, compare the unshifted value with the field width. A legal register-wide reset can be too large for a single field.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC060 | Error | `Register '{reg.Name}' has no fields.` |
| DRC062 | Error | `Field '{reg.Name}.{f.Name}' bit range [{f.Msb}:{f.Lsb}] is out of register bounds [0..{reg.Width - 1}].` |
| DRC063 | Error | `Field '{reg.Name}.{f.Name}' [{f.Msb}:{f.Lsb}] overlaps another field.` |
| DRC064 | Error | `Field '{reg.Name}.{f.Name}' reset value 0x{f.ResetValue:X} exceeds {f.Width}-bit range (max 0x{f.RawMask:X}).` |

## Repair and retest

A three-bit field at bits 5 through 3 can hold codes 0 to 7. Use reset code 5 to contribute 0x28 to the word. Supplying 0x28 as the field reset shifts it twice conceptually. Recheck the emitted reset image.

## Trace the cause

- [Optimal packing and explicit field positions](packing.md)
- [LogForge event inspection](logging.md)
