# DRC080 · Inconsistent mailbox members

[Manual](index.md) · Diagnostic reference

Collect all members by mailbox group after expansion. Compare their crossing mode, domain, direction and commit flags. A single snapshot cannot represent unrelated transmit and receive interfaces.

## Messages and severity

These are [checker templates](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Validation/DesignRuleChecker.cs). Braces identify values supplied by the compiler.

| Code | Severity | Message template |
| --- | --- | --- |
| DRC080 | Error | `Mailbox group '{grp.Key}' member '{m.Name}' must use cdc='mailbox'.` |
| DRC081 | Error | `All registers in mailbox group '{grp.Key}' must target the same clock domain ('{dom}').` |
| DRC082 | Error | `Mailbox group '{grp.Key}' cannot mix TX (writable) and RX (RO) registers.` |
| DRC083 | Error | `Mailbox group '{grp.Key}' has {commits} commit registers; at most 1 is allowed.` |

## Repair and retest

Split requests and replies into separate groups. Keep each group in one destination domain and select one commit member. Verify that the snapshot survives receiver stalls and that new traffic receives an explicit result when full.

## Trace the cause

- [Committing an atomic message](mailboxes.md)
- [LogForge event inspection](logging.md)
