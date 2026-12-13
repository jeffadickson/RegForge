# Debug UART bridge

[Manual](index.md) · RTL and integration targets

Enable uart_debug in the spec and match clk_hz to the actual input clock. Use PING as the first exchange. Verify the sequence number, status and schema before interpreting register data.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.UartDebug.Enabled`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit uart
```

Open [`rtl/spacecraft_ctrl_uart_bridge.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/rtl/spacecraft_ctrl_uart_bridge.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 2 files for this input. See the file list below.

- `rtl/spacecraft_ctrl_top.sv`
- `rtl/spacecraft_ctrl_uart_bridge.sv`

## Integration check

If synchronization fails, first compare the configured baud and clock. For a complete frame check length and CRC independently. A valid frame carrying a bus error needs register-level diagnosis.

## Compiler reference

- CLI spellings include `uart`, `debug_uart`. In C# select `EmitTargets.Uart`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/UartDebugGenerator.cs) and [draft contract RF-EMIT-UART](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
