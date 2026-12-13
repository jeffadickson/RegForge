# DRC050 · Storage and hardening

[Manual](index.md) · Diagnostic reference

Determine whether the generated block owns storage. A live external status field may have no local flip-flops for the selected hardening primitive to protect. The checker also enforces the minimum SECDED width.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC050 | Error | `SECDED on '{reg.Name}' requires width >= 4.` |
| DRC051 | Warning | `Hardening '{reg.Hardening}' on '{reg.Name}' has no storage flip-flops to protect.` |

## Repair and retest

Follow the data path from the external input through the read mux. Identify where persistent state actually lives. Apply the appropriate policy there, then inspect the generated instance and demonstrate detection using the relevant test fixture.

## Trace the cause

- [Correcting a single upset](secded.md)
- [LogForge event inspection](logging.md)
