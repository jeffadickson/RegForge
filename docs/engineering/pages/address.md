# DRC021 · Alignment and collisions

[Manual](index.md) · Diagnostic reference

List occupied byte intervals after expansion, including lock registers, health registers and memory windows. Sort by start address. Compare both ends of each interval against the address limit.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC021 | Error | `Register '{reg.Name}' offset 0x{reg.Offset:X} requires a positive, aligned stride (configured {step}).` |
| DRC022 | Error | `Register '{reg.Name}' has invalid byte range [0x{reg.Offset:X}, 0x{end:X}) for addr_width={block.AddrWidth}.` |
| DRC023 | Error | `Address collision at 0x{reg.Offset:X} between '{owner}' and '{reg.Name}'.` |

DRC022 prints an exclusive end. DRC023 identifies one previous owner per overlapping register. See [address proofs](proofs.md) for the arithmetic and its limits.

## Repair and retest

A 16-entry window starting at 0x40 on a four-byte stride occupies bytes through 0x7F. A register at 0x7C collides even though it is aligned. Try 0x80 only after checking the next owner. In io_hub that address is already occupied.

## Trace the cause

- [Memory window boundaries](windows.md)
- [LogForge event inspection](logging.md)
