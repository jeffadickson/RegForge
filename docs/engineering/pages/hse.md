# Connecting a host client

[Manual](index.md) · Compiler and host workflows

Load a manifest from the same generation as the device. Start with the in-memory transport. PING checks identity, while HEALTH requests a snapshot. On real hardware verify the reported word size and schema before permitting writes.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli hse examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json --sim --ping --health
```

## What to check

A working simulator confirms host-side plumbing for that manifest. It cannot establish the serial baud rate or prove that an FPGA contains the intended image. Avoid a general register dump on an active peripheral until every read side effect has been reviewed.

## Inside the example

[src/RegForge.Cli/Program.cs, line 210](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Cli/Program.cs#L210)

```text
                case "--sim": transport = new InMemorySimTransport(manifest); break;
                case "--tcp":
                    var parts = args[++i].Split(':');
                    transport = new TcpRfgpTransport(parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture));
                    break;
                case "--ping": doPing = true; break;
                case "--health": doHealth = true; break;
                case "--dump": doDump = true; break;
            }
        }
        if (!doPing && !doHealth && !doDump) { doPing = doHealth = doDump = true; }
```

Continue with [Decoding an RFGP frame](protocol.md).
