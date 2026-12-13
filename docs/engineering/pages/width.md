# DRC001 · Block and register widths

[Manual](index.md) · Diagnostic reference

The checker accepts data widths from 4 to 64 and address widths from 4 to 32. A particular wrapper can impose further constraints. Check the elaborated width after any splitting step.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC001 | Error | `Unsupported data_width={block.DataWidth}; must be between 4 and 64 bits.` |
| DRC002 | Error | `addr_width={block.AddrWidth} must be between 4 and 32.` |
| DRC024 | Error | `Register '{reg.Name}' width ({reg.Width}) must match block data_width ({block.DataWidth}).` |

## Repair and retest

If a 24-bit ADC uses a 32-bit host type, keep the hardware width at 24 and handle padding in the adapter. Confirm the resulting stride and reset mask. A wider host integer alone is no reason to expand the device.

## Trace the cause

- [Offsets, register numbers and stride](stride.md)
- [LogForge event inspection](logging.md)
