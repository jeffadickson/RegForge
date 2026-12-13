# C99 register header

[Manual](index.md) · Software targets

Compare each field mask with its unshifted width and position. Use unsigned values for shifts. Separate pure encoding from volatile bus access so a macro invocation does not accidentally repeat an access.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit c
```

Open [`sw/c/spacecraft_ctrl_regs.h`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/sw/c/spacecraft_ctrl_regs.h) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Compile at the actual target word size with warnings enabled. Exercise the highest bit and the full-width case. A clean host compile and sanitizer run are useful evidence but do not constitute a MISRA assessment.

## Compiler reference

- CLI spellings include `c`, `c99`, `h`. In C# select `EmitTargets.CHeader`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/CHeaderGenerator.cs) and [draft contract RF-EMIT-CHEADER](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
