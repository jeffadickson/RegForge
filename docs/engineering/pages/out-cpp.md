# Freestanding C++20 driver

[Manual](index.md) · Software targets

Compile the header with the same language level, exception and RTTI settings as the firmware. Read the typed field operations before choosing how the bus object will perform each transfer.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit cpp
```

Open [`sw/cpp/spacecraft_ctrl_regs.hpp`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/sw/cpp/spacecraft_ctrl_regs.hpp) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Run the static allocation audit on the final linked example as well as the source checks. A clean header cannot rule out allocation in a custom bus adapter. Test the build with the target compiler and linker script too.

## Compiler reference

- CLI spellings include `cpp`, `c++`, `hpp`. In C# select `EmitTargets.Cpp`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/CppHeaderGenerator.cs) and [draft contract RF-EMIT-CPP](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
