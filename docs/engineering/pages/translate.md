# Translating a legacy map

[Manual](index.md) · Compiler and host workflows

Start with a single address map and record the source format explicitly. Translate into a new directory. Keep the original file unchanged so the translated description can be checked against an independent reference.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session. Choose a fresh output directory for this run.

```powershell
dotnet $cli translate examples/translators/peakrdl_spi.rdl --from peakrdl --to cameo -o "$out/spi.rfg"
```

## What to check

Validate the resulting spi.rfg. Compare offset, access, reset, field width and any side effects for every register. If a vendor extension has no representation, document the missing behavior before accepting the conversion. A successful parse alone is insufficient.

## Inside the example

[examples/translators/peakrdl_spi.rdl, line 2](https://github.com/jeffadickson/RegForge/blob/main/examples/translators/peakrdl_spi.rdl#L2)

```text
addrmap peakrdl_spi {
    littleendian;
    lsb0;

    reg {
        desc = "SPI Master Control Register";
        paritycheck = true;
        field { sw = rw; hw = r; desc = "Enable SPI engine"; } ENABLE[0:0] = 0;
        field { sw = rw; hw = r; desc = "Clock polarity"; } CPOL[1:1] = 0;
        field { sw = rw; hw = r; desc = "Clock phase"; } CPHA[2:2] = 0;
        field { sw = rw; hw = r; desc = "Baud clock divider"; } CLK_DIV[15:8] = 4;
    } CTRL @ 0x00;

    reg {
        desc = "SPI Status & Interrupt Flags";
        field { sw = r; hw = w; desc = "Transfer busy"; } BUSY[0:0] = 0;
```

Continue with [Importing SystemRDL](rdl.md).
