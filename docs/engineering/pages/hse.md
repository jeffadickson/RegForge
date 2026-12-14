# Connecting a host client

[Manual](index.md) · Compiler and host workflows

## Choose one transport

Run from the repository root. The first command uses a simulator. The other two show alternatives for an available serial device or TCP bridge. Replace the example endpoint and match the UART baud rate to the bridge.

```powershell
$map = 'examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json'
dotnet $cli hse $map --sim
dotnet $cli hse $map --serial COM5 --baud 115200 --ping
dotnet $cli hse $map --tcp localhost:9000 --ping --health
```

With no transport, C# uses simulation. With no operation, both host CLIs run PING and HEALTH. **Use --dump explicitly** to read all registers. Earlier C# versions included a dump by default. Reads can clear status or cancel pending shadow writes. Review those effects first.

Use a local port name such as COM5 on Windows or /dev/ttyUSB0 on Linux. The serial default is 115200 baud, eight data bits, no parity, one stop bit and no flow control. Only --serial accepts --baud. The rate must be positive and supported by the driver. Close other applications using the port and check access permissions if opening fails.

## Connect from C#

Reference RegForge.Hse. The project brings in [System.IO.Ports 11.0.0](https://www.nuget.org/packages/System.IO.Ports/11.0.0), which matches the .NET 11 target and provides synchronous reads and writes with millisecond timeouts. [SerialPortStream 3.0.5](https://www.nuget.org/packages/RJCP.SerialPortStream/3.0.5) would add a separate buffering implementation that this request-response protocol does not require. Python keeps its optional pyserial dependency.

```csharp
using RegForge.Hse;

var map = RegMapManifest.LoadFromFile("examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json");
using var device = new RegForgeClient(map, new SerialRfgpTransport("COM5"));
var ping = device.Ping();
if (!ping.SchemaMatchesManifest || ping.DataBytes != map.ByteWidth)
    throw new InvalidDataException("Check the manifest and device image.");
Console.WriteLine(device.ReadHealth());
```

Disposing the client closes the port. Use one client per link and issue commands in sequence. The transport writes once and allows 1000 ms by default for the exchange. To change the per-attempt budget, use the third RegForgeClient argument, for example `timeoutMs: 2500`. For direct frame calls, pass a positive timeoutMs to ExchangeFrame. Serial and TCP both scan for A5 5A, accept fragmented replies and consume exactly one length-delimited frame. Noise does not restart the timeout. The client checks CRC, direction, protocol version, command, sequence, status and minimum reply size.

A timeout leaves the outcome of a write uncertain. Reconcile device state before repeating an operation with side effects. RetryTransport is optional. Place LoggingTransport inside it to observe each attempt and MetricsTransport outside it to count logical requests.

## Compare the host workflows

| Python | C# |
| --- | --- |
| dev.regs.GPIO_ATOMIC.HEATERS.read() | device.ReadField("GPIO_ATOMIC", "HEATERS") |
| dev.regs.DAC_CTRL.VBIAS.write_mV(1650) | device.WriteFieldPhysical("DAC_CTRL", "VBIAS", 1650, "mV") |
| dev.send_mailbox_group(name, values) | device.SendMailboxGroup(name, values) |
| dev.diff_snapshot(snapshot) | device.DiffAgainstSnapshot(snapshot) |

The DAC example uses the phased_array_dsp manifest. C# takes explicit unit strings and checks dimensions. FieldManifest.ConvertUnit converts without quantization. Raw addresses above 0xFFFFFFFF fail before transmission because RFGP carries four address bytes. The following simulator exercises field writes, a mailbox, two injected CRC failures, readback and a scrub with snapshot comparison.

```powershell
dotnet run --project examples/startracker_e2e_demo -c Release
```

On Linux, run the isolated serial integration check with the .NET 11 SDK. It creates a private pseudo-terminal and requires no USB adapter.

```bash
dotnet run --project tests/RegForge.SerialLoopback -c Release
```

A pseudo-terminal tests the OS serial interface. Physical timing, adapter drivers, cable quality and the hardware image require separate checks.

Continue with [Decoding an RFGP frame](protocol.md).

## Use an editor with Cameo-Reg

Start `regforge lsp` as a language server using standard input and output. For the development build choose `dotnet` as the executable and pass the absolute path of regforge.dll followed by `lsp`. Associate the server with local .rfg files. It implements [LSP 3.17](https://microsoft.github.io/language-server-protocol/specifications/lsp/3.17/specification/) full-document synchronization, parser diagnostics, completion and definition lookup.

Open a source file and one of its imports. Change a constant in the imported file without saving. The server checks the open parents against that buffer and navigates to the edited declaration. Closing the buffer restores the file on disk. Completion and navigation use the first matching declaration in the current document and its import walk. Duplicate names can be ambiguous. Save and run the compiler for the complete design and hardware audit. The server accepts file URIs, UTF-16 cursor positions and UTF-8 messages up to 16 MiB.

## Run the explorer without a window

Use a generated system .hse.json index. The CLI explorer retains a simulated device for the lifetime of one process. The example below takes a snapshot and samples a watched field in the same session. Set `$index` to the full path of the BENCH index. Run the [checkout setup](index.md) first.

```powershell
if (!(Test-Path -LiteralPath (Split-Path -Parent $index) -PathType Container)) { throw $index }
if (!(Test-Path -LiteralPath $index -PathType Leaf)) { throw $index }
if (!(Test-Path -LiteralPath 'examples/hierarchy' -PathType Container)) { throw 'Missing examples' }
Get-Content -LiteralPath 'examples/hierarchy/explorer.jsonl' | dotnet $cli explorer $index
if ($LASTEXITCODE) { throw 'Read the failed command in the reply stream' }
```

Each input line produces a reply. Use `explorer.compare` to preview changes and pass the returned configuration and receipt to `explorer.restore`. A restore changes device state. Capture the previous values and compare again if a reversal is needed. A history read does not trigger another sample. A new process starts a fresh simulation.

## Connect an MCP client

Use the same executable with `mcp` as its argument. This is a stdio server using [ModelContextProtocol.Core 2.4.1](https://www.nuget.org/packages/ModelContextProtocol.Core/2.4.1). Set the working directory to the project root. Invoke `tools/list` for the current input schemas. To validate an existing block, send this object as the parameters of `tools/call`.

```json
{"name":"regforge.validate","arguments":{"input":"examples/03_minimal_direct.rfg"}}
```

Compiler tools share the registered CLI handlers. Use `input` and an optional array of separate switch and value strings named `options`. For `regforge.pack`, provide `output` as well. The diff tool takes `before`, `after`, `system` and `markdown`. Measurement takes an objective, an empty directory and a list of candidates. Check the returned success flag, exit code, output and diagnostics even when the protocol call succeeds. Published file writes persist. Cancellation before dispatch prevents a command from starting. An accepted compiler operation runs through publication.

Explorer tools take an `index` path and an `arguments` object. For example, call `explorer.map` with an empty arguments object. The GUI, CLI and MCP tools dispatch the same typed explorer operations. Each MCP session retains one active simulated index. Selecting a different index replaces it. The compiler tools can write files and the separate HSE command can open real transports, so use a trusted local client and review requested paths and transport options.
