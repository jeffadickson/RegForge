# DRC020 · Names, enums and reserved words

[Manual](index.md) · Diagnostic reference

Identify the namespace using the full message. A register name, field name, clock domain and enum entry have different scopes. The same numeric code can appear in more than one validation path.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC020 | Error | `Duplicate register name '{reg.Name}'.` |
| DRC061 | Error | `Duplicate field name '{f.Name}' in register '{reg.Name}'.` |
| DRC070 | Error | `Lock name '{lk.Name}' collides with a reserved HDL/C++/Rust keyword.` |
| DRC070 | Error | `Clock domain name '{cd.Name}' collides with a reserved HDL/C++/Rust keyword.` |
| DRC070 | Error | `Register name '{reg.Name}' collides with a reserved HDL/C++/Rust keyword.` |
| DRC070 | Error | `Clock domain must have a non-empty name.` |
| DRC071 | Error | `Duplicate lock name '{lk.Name}'.` |
| DRC071 | Error | `Duplicate clock domain '{cd.Name}'.` |
| DRC072 | Error | `Duplicate clock_domain name '{cd.Name}'.` |
| DRC073 | Error | `Duplicate enum name '{ed.Name}'.` |
| DRC074 | Error | `Duplicate enum entry '{ed.Name}::{en.Name}'.` |
| DRC075 | Warning | `Duplicate enum value {en.Value} in enum '{ed.Name}'.` |

## Repair and retest

Rename at the declaration and update references, including qualified enum resets. Check generated consumers for source compatibility. If two enum labels intentionally share a value, decide which spelling a debugger should present.

## Trace the cause

- [Symbolic values and reset encoding](enumerations.md)
- [LogForge event inspection](logging.md)
