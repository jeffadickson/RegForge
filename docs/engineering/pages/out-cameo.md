# Cameo bring-up script

[Manual](index.md) · Software targets

Compare the generated operations with the original register descriptions. Identify accesses that need a transport or initialized target before running any script. Distinguish this output from the programmatic input in example 11.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit cameo
```

Open [`sw/cameo/spacecraft_ctrl_bringup.cameo`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/sw/cameo/spacecraft_ctrl_bringup.cameo) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Review which registers a sequence touches and in what order. Start in simulation and compare the returned identity with the manifest. Preserve any hand-written board setup outside the generated file.

## Compiler reference

- CLI spellings include `cameo`, `cameo_embed`, `bringup`. In C# select `EmitTargets.CameoEmbed`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/CameoEmbedGenerator.cs) and [draft contract RF-EMIT-CAMEOEMBED](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
