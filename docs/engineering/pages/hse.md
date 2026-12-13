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
