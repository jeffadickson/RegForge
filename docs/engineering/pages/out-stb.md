# SharpTestBench integration

[Manual](index.md) · Verification targets

Build the generated C# against the repository-compatible SharpTestBench project. Check the declared ports and data widths when changing the register definition.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit stb
```

Open [`tb/spacecraft_ctrl_SharpTestBench.cs`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/tb/spacecraft_ctrl_SharpTestBench.cs) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

The last stage of verify_all compiles generated testbenches. A successful compile establishes API compatibility. Record the simulator, design and executed assertions separately for a runtime claim.

## Compiler reference

- CLI spellings include `stb`, `sharptestbench`. In C# select `EmitTargets.SharpTestBench`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/TestbenchGenerator.cs) and [draft contract RF-EMIT-SHARPTESTBENCH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
