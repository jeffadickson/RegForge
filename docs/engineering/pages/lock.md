# DRC010 · Lock declarations and references

[Manual](index.md) · Diagnostic reference

Check which lock mode was selected. A missing reference and an empty sequence require different repairs. Inspect the active parameter branch and verify that it creates the lock before looking at the protected register.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC010 | Error | `Lock '{lk.Name}' with mode '{lk.Mode}' must specify at least one unlock key.` |
| DRC030 | Error | `Register '{reg.Name}' references undefined lock '{reg.LockName}'.` |
| DRC076 | Error | `Lock '{lk.Name}' ({lk.Mode}) must specify at least one unlock key.` |

## Repair and retest

Compare the declaration name and register reference character by character. Restore the intended sequence for a keyed mode and rerun validation. Also exercise a rejected write and a valid one in simulation to confirm the intended protection remains.

## Trace the cause

- [Timing a protected write](locks.md)
- [LogForge event inspection](logging.md)
