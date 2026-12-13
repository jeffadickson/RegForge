# Amaranth integration

[Manual](index.md) · RTL and integration targets

Inspect the instance connections and the distinction between input and output signals. Include the generated HDL files in the platform build so synthesis can resolve the instance.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit amaranth
```

Open [`rtl/amaranth/spacecraft_ctrl_amaranth.py`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/amaranth/spacecraft_ctrl_amaranth.py) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Use the Python syntax check as a first pass. Then elaborate the parent and inspect a simulated register access. Parsing the Python wrapper alone leaves wiring and external RTL behavior untested.

## Compiler reference

- CLI spellings include `amaranth`, `nmigen`. In C# select `EmitTargets.Amaranth`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-AMARANTH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
