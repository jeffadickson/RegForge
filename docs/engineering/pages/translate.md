# Translating a legacy map

[Manual](index.md) · Compiler and host workflows

Start with a single address map and record the source format explicitly. Translate into a new directory. Keep the original file unchanged so the translated description can be checked against an independent reference.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session. Choose a fresh output directory for this run.

```powershell
dotnet $cli translate examples/translators/peakrdl_spi.rdl --from peakrdl --to cameo -o "$out/spi.rfg"
```

## Check a repeated SystemRDL instance

From the checkout, inspect examples/rdl_gaps/two_devices.rdl. Its peripheral type has a local control register at zero. The final address map instantiates the peripheral at two byte offsets. Inspect must report west_control at 0x100 and east_control at 0x200.

```powershell
if (!(Test-Path -LiteralPath 'examples/rdl_gaps' -PathType Container)) { throw 'Missing examples' }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw 'Missing output directory' }
dotnet $cli inspect examples/rdl_gaps/two_devices.rdl
if ($LASTEXITCODE) { throw 'Hierarchy import failed' }
dotnet $cli translate examples/rdl_gaps/side_effects.rfg --to peakrdl -o "$out/events.rdl"
if ($LASTEXITCODE) { throw 'Translation failed' }
dotnet $cli translate "$out/events.rdl" --to cameo -o "$out/events.rfg"
if ($LASTEXITCODE) { throw 'Reverse translation failed' }
```

The importer flattens explicitly addressed named instances in little-endian LSB0 groups. Each group contains only child maps and each leaf contains local registers. All declared maps must be reachable from the final map. Instance arrays, mixed groups and registers, and enums inside repeated leaves are outside this subset. RF211 reports unsupported declarations, duplicate names and cycles. Use native system composition when the output must preserve subsystem boundaries.

## Check software access and side effects

In events.rdl confirm that ARM has `onwrite = woset`, ACK has `onwrite = woclr`, FLIP has `onwrite = wot` and SEEN has `onread = rclr`. Check the reverse translation for the original field modes. See [SystemRDL 2.0, Appendix E](https://www.accellera.org/images/downloads/standards/systemrdl/SystemRDL_2.0_Jan2018.pdf) for permission and side-effect combinations.

| Destination | Software field modes in the translation subset |
| --- | --- |
| Cameo-Reg | All 15 native modes |
| SystemRDL | All native modes with a one-bit, reset-zero constraint on singlepulse. A readable write-once field maps to rw1. |
| [OpenTitan](https://opentitan.org/book/util/reggen/index.html) | rw, ro, wo, w1c, w1s, w0c and rc with representable hardware access |
| [hdl-registers](https://hdl-registers.com/rst/basic_feature/basic_feature_register_modes.html) | One uniform mode per register from rw, ro, wo or w1p with matching implicit hardware access |

RF212 identifies field access that a target cannot represent. For example, exporting a mixed RO and W1C register to TOML fails before opening the destination. Split the behavior in the source only after reviewing the resulting ABI. The CLI does not automatically convert pulse commands to ordinary writes.

Validate the resulting spi.rfg. Compare offset, access, reset, field width and any side effects for every register. Review lock policies, calibration, optional vendor properties and address gaps separately. Field access checks alone do not establish lossless format conversion.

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
