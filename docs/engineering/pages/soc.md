# Composing a system address map

[Manual](index.md) · Compiler and host workflows

The SoC manifest assigns three 4096-byte windows. Each instance combines a source path with a base address and size. The first window ends at 0x40000FFF. The gap before the next base is outside that instance.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session. Choose a fresh output directory for this run.

```powershell
dotnet $cli soc examples/12_flight_soc.soc.json -o $out
```

## What to check

For IO_HUB, translate WAVE_RAM index 15 by adding 0x7C to 0x40020000. Expect 0x4002007C. Compare the resulting system address with a peripheral-local direct bus transaction at 0x7C. Apply the base once at the system boundary.

## Inside the example

[examples/12_flight_soc.soc.json, line 5](https://github.com/jeffadickson/RegForge/blob/main/examples/12_flight_soc.soc.json#L5)

```text
  "peripherals": [
    {
      "instance": "STARTRACKER_ADCS",
      "spec": "09_startracker_flight_computer.rfg",
      "base_address": "0x40000000",
      "size_bytes": 4096
    },
    {
      "instance": "PHASED_ARRAY_DSP",
      "spec": "11_cameo_script_phased_array.cameo",
      "base_address": "0x40010000",
      "size_bytes": 4096
    },
    {
      "instance": "IO_HUB",
      "spec": "08_bus_adapters_fifo_mem.rfg",
      "base_address": "0x40020000",
      "size_bytes": 4096
    }
  ]
```

Continue with [08 · Bus adapters and a memory window](design-08.md).
