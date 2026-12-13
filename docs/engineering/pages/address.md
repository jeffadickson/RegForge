# DRC021 · Alignment and collisions

[Manual](index.md) · Diagnostic reference

List occupied byte intervals after expansion, including lock registers, health registers and memory windows. Sort by start address. Compare both ends of each interval against the address limit.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC021 | Error | `Register '{reg.Name}' offset 0x{reg.Offset:X} is not aligned to {block.AddrStride}-byte stride (try 0x{suggested:X} or use reg_num = {suggested / block.AddrStride}).` |
| DRC022 | Error | `Register '{reg.Name}' range [0x{reg.Offset:X}..0x{reg.Offset + regSpan - 1:X}] exceeds addr_width={block.AddrWidth} (max 0x{addrMax:X}).` |
| DRC023 | Error | `Address collision at 0x{off:X} between '{existing}' and '{reg.Name}'.` |

## Repair and retest

A 16-entry window starting at 0x40 on a four-byte stride occupies bytes through 0x7F. A register at 0x7C collides even though it is aligned. Try 0x80 only after checking the next owner. In io_hub that address is already occupied.

## Trace the cause

- [Memory window boundaries](windows.md)
- [LogForge event inspection](logging.md)
