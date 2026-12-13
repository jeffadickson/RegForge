# Cocotb harness

[Manual](index.md) · Verification targets

Match the simulator top to the names used by the Python harness. Check where the clock is started and which edge releases reset before adding transactions.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit cocotb
```

Open [`tb/test_spacecraft_ctrl_cocotb.py`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/tb/test_spacecraft_ctrl_cocotb.py) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Sample after signal updates have settled. A one-cycle disagreement between Python and a waveform can arise from scheduling. Save the simulator version, top name and first differing cycle for replay.

## Compiler reference

- CLI spellings include `cocotb`. In C# select `EmitTargets.Cocotb`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/TestbenchGenerator.cs) and [draft contract RF-EMIT-COCOTB](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
