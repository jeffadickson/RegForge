# WaveDrom descriptions

[Manual](index.md) · Publishing and exchange

Inspect the JSON structure and select the individual drawing expected by your renderer. Check bit widths and ordering against a register with reserved gaps before embedding the drawing.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit wavedrom
```

Open [`docs/spacecraft_ctrl_wavedrom.json`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_wavedrom.json) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Render one sparse layout and verify the location of the high bit. Drawings describe the supplied data. Use simulation traces for timing claims and preserve the JSON beside exported images.

## Compiler reference

- CLI spellings include `wavedrom`. In C# select `EmitTargets.WaveDrom`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-WAVEDROM](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
