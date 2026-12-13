# Clash integration

[Manual](index.md) · RTL and integration targets

Keep widths explicit across the Haskell boundary. Trace a value with the high bit set through the packed vectors and compare its bit pattern with the block manifest.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit clash
```

Open [`rtl/clash/SpacecraftCtrlRegBlock.hs`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/clash/SpacecraftCtrlRegBlock.hs) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Check the generated HDL binding against the actual module. Verify that the parent supplies the expected clock and reset. A Haskell simulation with a substitute model does not exercise the instantiated RTL.

## Compiler reference

- CLI spellings include `clash`, `haskell`. In C# select `EmitTargets.Clash`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-CLASH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
