# DRC068 · Calibration and signed fields

[Manual](index.md) · Diagnostic reference

Separate invalid table shape from a bad linear scale. Check ordered keys, finite differences, direction of readings and any declared physical limits. Signed fields require room for both sign and magnitude information.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC068 | Error | `Field '{reg.Name}.{f.Name}' calibration LUT must have at least 2 (raw, phys) points.` |
| DRC068 | Error | `Field '{reg.Name}.{f.Name}' requires finite physical values and raw points fitting {f.Width} bits.` |
| DRC068 | Error | `Field '{reg.Name}.{f.Name}' calibration LUT has duplicate raw point {f.CalibrationLut[li].Raw}.` |
| DRC068 | Error | `Field '{reg.Name}.{f.Name}' calibration LUT must be strictly monotonic with finite differences (point {li}).` |
| DRC068 | Error | `Field '{reg.Name}.{f.Name}' phys_range must have min < max ({pMin}..{pMax}).` |
| DRC069 | Error | `Field '{reg.Name}.{f.Name}' with signed=true requires width >= 2 bits.` |
| DRC069 | Error | `Field '{reg.Name}.{f.Name}' physical mapping must be finite with nonzero slope.` |

## Repair and retest

A table with raw keys 0, 7, 7 and 15 makes the exact reading ambiguous. Resolve the repeated measurement at its source. Then test every exact key and at least one midpoint. Include both directions of the conversion.

## Trace the cause

- [Physical conversion](calibration.md)
- [LogForge event inspection](logging.md)
