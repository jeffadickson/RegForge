# Programmatic Cameo specifications

[Manual](index.md) · Compiler and host workflows

Use a programmatic specification when a family of register blocks follows a repeated construction rule. Inputs flow from named parameters through typed variables to calls on rf. The clock quantities carry dimensions. A rate and a time interval have different roles.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli validate examples/11_cameo_script_phased_array.cameo -P NUM_CHANNELS=2
```

## What to check

Validate a two-channel configuration, then generate it with the identical override. Check the resulting register names and schema against the default four-channel build. Keep the parameter set with each artifact bundle. A default inspection alone does not describe the overridden configuration.

## Inside the example

[examples/11_cameo_script_phased_array.cameo, line 9](https://github.com/jeffadickson/RegForge/blob/main/examples/11_cameo_script_phased_array.cameo#L9)

```text
let numChannels: integer = rf.param("NUM_CHANNELS", 4)
let enableEcc: boolean   = rf.param_bool("ENABLE_ECC", true)

// Physical clocks & timeouts validated by SharpUnits ISO 80000 dimensions!
let busClock  = 100MHz
let rfDspClk  = 250MHz
let seqWindow = 5ms
let unlWindow = 30s

rf.block(
    "phased_array_dsp",
    "1.0.0",
    10,
    32,
    busClock,
    "direct, axi4_lite, tlul",
    "little",
    "lsb0",
    "packed_views",
    "XILINX",
    "async_low",
```

Continue with [11 · From a Cameo loop to a register map](design-11.md).
