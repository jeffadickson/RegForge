# CMSIS-SVD device description

[Manual](index.md) · Software targets

Load the description in a debugger with automatic refresh disabled. Compare offsets, reset masks and field widths against the same manifest before enabling live views.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit svd
```

Open [`docs/spacecraft_ctrl.svd`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl.svd) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Test a register with mixed access policies. Avoid polling a read-sensitive field or FIFO through a watch window. Tool support for side effects varies and the XML alone cannot prevent an unintended read.

## Compiler reference

- CLI spellings include `svd`, `cmsis-svd`. In C# select `EmitTargets.CmsisSvd`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-CMSISSVD](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
