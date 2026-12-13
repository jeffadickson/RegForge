# IP-XACT exchange

[Manual](index.md) · Publishing and exchange

Inspect the XML namespace and address units expected by the receiving tool. Match the memory map and address block to the intended instance before assigning a system base.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit ipxact
```

Open [`docs/spacecraft_ctrl_ipxact.xml`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/spacecraft_ctrl_ipxact.xml) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Import into a temporary project and compare address offsets, access policies and reset values. Vendor-specific metadata can disappear on round trip. Retain the original source and record any translation losses.

## Compiler reference

- CLI spellings include `ipxact`, `ip-xact`, `xml`. In C# select `EmitTargets.IpXact`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/MultiFormatDocGenerators.cs) and [draft contract RF-EMIT-IPXACT](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
