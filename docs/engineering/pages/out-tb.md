# SystemVerilog testbench

[Manual](index.md) · Verification targets

Compile the testbench as the simulation top with the matching design files. Keep its timescale and stimulus visible when comparing expected and observed response cycles.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit tb
```

Open [`tb/spacecraft_ctrl_tb.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/tb/spacecraft_ctrl_tb.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Find the earliest failing comparison and trace back to its accepted request. A generated test and its design can share an error. Replay the independent byte model for additional coverage.

## Compiler reference

- CLI spellings include `tb`, `testbench`. In C# select `EmitTargets.Testbench`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/TestbenchGenerator.cs) and [draft contract RF-EMIT-TESTBENCH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
