# Rust driver

[Manual](index.md) · Software targets

Compile the generated module for the target integer widths and inspect the conversion functions independently of memory access. Keep platform-specific volatile access and ordering in the integration layer.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit rust
```

Open [`sw/rust/spacecraft_ctrl_regs.rs`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/sw/rust/spacecraft_ctrl_regs.rs) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

The conversion harness links the generated library and checks exact raw and decoded results. Repeat on the embedded target for alignment and peripheral ordering. Host compilation cannot verify a board memory map.

## Compiler reference

- CLI spellings include `rust`, `rs`. In C# select `EmitTargets.Rust`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-RUST](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
