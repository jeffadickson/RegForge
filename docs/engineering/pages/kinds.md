# DRC035 · Aliases and special registers

[Manual](index.md) · Diagnostic reference

Build a two-column list of alias and storage owner. A target must exist, differ from the alias and identify original storage directly. Trace back through any convenience aliases introduced by a template.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC035 | Error | `Alias register '{reg.Name}' references undefined target register '{reg.AliasOf}'.` |
| DRC036 | Error | `Alias register '{reg.Name}' cannot alias itself.` |
| DRC037 | Error | `Alias register '{reg.Name}' cannot chain-alias another alias '{target.Name}'.` |
| DRC038 | Error | `Counter register '{reg.Name}' cannot combine kind='counter' with write_mask='upper_half'.` |

## Repair and retest

Replace a chain C to B to A with B to A and C to A. Verify readback through all three addresses. Treat a counter with an upper-half mask as a separate design question. Move individual controls to a dedicated register.

## Trace the cause

- [Two addresses for shared storage](aliases.md)
- [LogForge event inspection](logging.md)
