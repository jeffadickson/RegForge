# Whole-block clock bridge

[Manual](index.md) · RTL and integration targets

Enable cdc_bridge and count time in the requesting domain. The source holds a transaction while the destination clock may be slower. Include synchronization and return latency in the timeout budget.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.CdcBridge`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/06_watchdog_seq_lock.rfg -o $out --emit cdc_bridge
```

Open [`rtl/watchdog_ctrl_cdc_bridge.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/watchdog_ctrl/rtl/watchdog_ctrl_cdc_bridge.sv) in the complete [example 06](design-06.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Stop the destination clock during a transfer in simulation. Observe the error response and then restart the clock. Check that a late acknowledgment cannot complete the next request. A timeout alone gives no guarantee about a pending write.

## Compiler reference

- CLI spellings include `cdc_bridge`, `cdc-bridge`. In C# select `EmitTargets.CdcBridge`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/VerilogGenerator.cs) and [draft contract RF-EMIT-CDCBRIDGE](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
