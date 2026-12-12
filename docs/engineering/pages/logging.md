# LogForge event inspection

Use `--log-file` to request local NDJSON output. The normal compiler path needs no running collector. Each invocation receives a runId. File output includes the application, logger, level, stage and message. The completion record for each timed stage promotes elapsedMs to the event envelope for LogForge.

## Useful events

- generation includes schema, register count, number of physical fields, negative slopes, tables and emitted file count.
- diagnostic includes the code and source line when available. The full compiler diagnostic still goes to the selected console format.
- diff reports changes, additions and breaking changes.
- soc records instance count, file count and whether there were errors.
- result records the command and normal return code. Exceptions use the CLI error path.

## Reproduce the integration

Use the results directory from the first chapter. Set LOGFORGE_BIN to the Release directory containing LogForge.Core.dll. The adapter uses the actual LogForge event parser. It never starts a listener.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Use the checkout root' }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw 'Missing results directory' }
if (!(Test-Path -LiteralPath $env:LOGFORGE_BIN -PathType Container)) { throw 'Missing LogForge build' }
./scripts/check_logforge.ps1 -Results $out -LogForgeBin $env:LOGFORGE_BIN
```

An invalid calibration in this run deliberately returns exit code 2. The harness fails if that input succeeds. HTTP delivery remains best effort and is outside this offline ingestion check.
