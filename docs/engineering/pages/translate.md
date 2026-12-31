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
property rf_hardening { type = string; component = reg; };
addrmap peakrdl_spi {
    littleendian;
    lsb0;

    reg {
        desc = "SPI Master Control Register";
        rf_hardening = "parity_even";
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

## Keep a hierarchy and review each loss

Use the `translate` command for an interchange operation. Native generation consumes a flat map. Translation additionally retains a scoped path for every register. Each parent records its absolute byte base. The register offset in the model is already absolute. Serializers subtract the containing base once when writing relative XML offsets.

The two hand-authored timer examples describe the same physical registers. The peripheral starts at 0x100, the cluster starts four bytes later, and the status register occupies byte offset four in each 16-byte element. The addresses are **0x108 and 0x118**. Both pending bits reset to one and clear on a software write of one.

```powershell
$examples = 'examples/interchange'
foreach ($dir in @($examples, $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet $cli translate "$examples/nested.svd" --to ipxact -o "$out/timers.ipxact.xml"
if ($LASTEXITCODE) { throw 'SVD import failed' }
dotnet $cli translate "$examples/nested.ipxact.xml" --to exchange -o "$out/timers.exchange.json"
if ($LASTEXITCODE) { throw 'IP-XACT import failed' }
# Inspect the three range losses before approving this example only.
dotnet $cli translate "$out/timers.exchange.json" --to svd
if (!$LASTEXITCODE) { throw 'Expected unrepresentable IP-XACT ranges' }
dotnet $cli translate "$out/timers.exchange.json" --to svd --allow-loss -o "$out/timers.svd"
if ($LASTEXITCODE) { throw 'SVD export failed' }
```

The `exchange` target is a versioned RegForge interchange document. It stores the flattened address, the ancestor list and typed extension values. It is separate from the runtime host register map. To convert to a flat format, first omit `--allow-loss`. Each lost path or changed property appears as a JSON diagnostic on standard error. The command fails before publishing if any loss needs approval. Retry with `--allow-loss` only after checking those diagnostics. Invalid dimensions, syntax, collisions and unsupported combinations still fail. A round trip compares the physical map, access and side effects, reset values, register paths, hardware connections and selected field metadata. This comparison does not establish equivalence of every target-language feature.

## Import profile boundaries

| Input | How to use it | Limits to check |
| --- | --- | --- |
| CSV | One field per row, as in `channels.csv`. Use RegOffset, Register, Field, MSB, LSB, SWAccess and FieldReset. | All repeated register metadata must agree. Block defaults to registers and DataWidth defaults to 32. Use explicit dimensions for other widths. |
| XLSX | Use the CSV columns on one worksheet. Select a sheet with `--top` when several exist. | Supply long integers as text to avoid spreadsheet rounding. Formula cells, external sheets, nonintegers and ambiguous headers fail. No binary XLS or macro evaluation. |
| SV, Verilog, VHDL | Put `// @regforge rw offset=0x10 reset=4` or `-- @regforge ro` after one scalar or constant descending vector declaration. | The scanner ignores strings and block comments. It does not elaborate parameter expressions or infer addresses from arbitrary HDL. |
| CMSIS-SVD | Import devices, peripherals, clusters, registers, and fields. Defaults flow to descendants. | Byte addressing, sibling derivedFrom, bounded zero-based dimensions and constant offsets. Unsupported overrides and unknown reset bits require review. |
| IP-XACT | Use a 1685-2014 component containing a single memoryMap with named address blocks and nested register files. | Numeric, byte-addressed offsets. Each register can be at most 64 bits. Mixed bus widths, conditional semantics and 2022 namespace input are outside this profile. |
| OpenTitan | Select `--from reggen-json` for upstream canonical JSON or `--from opentitan-full --tool ABSOLUTE_EXECUTABLE` for an executable regtool supporting `-j`. | Select a named interface with `--top`. Supports reserved slots, skipto, power-of-two windows and numeric multiregs. Compact arrays share a write enable and have one field per element. Noncompact arrays can use indexed one-bit REGWEN controls. Field reset `x` survives exchange. Unresolved expressions fail. Extension values and REGWEN metadata do not implement REGWEN hardware. |

Exchange v1 accepts the optional keys `buses`, `addr_width` and `addr_stride`. Older documents use the original Direct and Axi4Lite bus list, a 32-bit address width and the inferred natural stride. An explicit stride counts bytes. Bus entries use RegForge protocol names. Select at least one bus and list each name once. SystemRDL export declares the string property `rf_buses` on the root address map for a nondefault bus list. For example, `rf_buses = "Direct";` selects a direct-only interface. Both native and upstream readers restore this choice. The separate `rf_bus_big` property specifies bus byte order.

The exchange profile also records commit and snapshot group names, logical wide-register names, total bits and word indices. A target that drops these features reports a loss for each affected word.

The native lightweight `opentitan` path remains available. Use the reference-tool path on trusted projects requiring the upstream Hjson parser. Its name identifies the upstream parser, without promising complete target semantics. Inspect [the regtool field and window rules](https://opentitan.org/book/util/reggen/index.html) when reviewing losses.

### OpenTitan elaboration and register arrays

The executable must be an OpenTitan regtool that accepts `-j` and, for register arrays, `-D`. Use trusted source files because regtool evaluates expressions. A Windows registry utility with a similar name cannot elaborate OpenTitan files. Supply the absolute path explicitly. Set `REGFORGE_REGTOOL` for the external test or to reuse the command below. The [upstream pin](https://github.com/lowRISC/opentitan/tree/3310e7c95d005a0ef5b6e8a1576e52daae6b083a) identifies the source version tested. It reports Git version 3310e7c with Hjson 3.1.0 and Mako 1.3.10.

In PowerShell, provide a fresh existing scratch directory in `$out` and run from a Release checkout.

```powershell
$demo = 'examples/interchange'
$bin = 'src/RegForge.Cli/bin/Release/net11.0'
foreach ($dir in @($demo,$bin,$out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$tool = $env:REGFORGE_REGTOOL
if (!(Test-Path -LiteralPath $tool -PathType Leaf)) { throw 'Expected OpenTitan regtool' }
$probe = Join-Path $demo 'rfprobe.hjson'
& $tool -D $probe > "$out/probe.h"
if ($LASTEXITCODE) { throw 'OpenTitan header generation failed' }
dotnet "$bin/regforge.dll" translate $probe --from opentitan-full --tool $tool --to exchange -o "$out/probe.exchange.json"
if ($LASTEXITCODE) { throw 'OpenTitan translation failed' }
```

Compare the exchange map against byte addresses and reset values in the independently generated header. On Windows (Python 3.13.15) and Ubuntu 24.04 (Python 3.12.3), SHA-256 after normalizing line endings to LF was `e89d7a731be5df1fb4866ce2e0c9f815d51adc5dd724de7e10f33477e467f293` for the upstream `-j` JSON and `6419f7944a64bb17a1cc7ef5d999ab51261405ea5a01a2ee81333e298f63ae0c` for the upstream `-D` header. Replacing CTRL_REGWEN references with BAD_REGWEN caused the upstream elaborator to reject the block.

The upstream interrupt registers occupy 0, 4 and 8. ALERT_TEST occupies 0xC. CTRL_REGWEN resets enabled at 0x10 and CTRL_SHADOWED sits at 0x14. PORT_0 and PORT_1 at 0x18 and 0x1C share CTRL_REGWEN. Each physical PORT word has a separate field named RATE_0 or RATE_1.

The compact SLOT field spans bits 7 through 2. Each element consumes eight bits including its two low padding bits. SLOT_0 therefore holds DATA_0 through DATA_3 with low bits 2, 10, 18 and 26 at byte address 0x20. SLOT_1 at 0x24 holds DATA_4. With field reset 5, the two words reset to 0x14141414 and 0x14. The eight-word BUFFER aligns to 0x40 and TAIL begins at 0x60. This layout is checked by `OpenTitanInterchangeTests`, including invalid width, malformed count and missing REGWEN controls.

Use exchange JSON to retain write-enable links, alert routing and window descriptors. Other outputs report omitted metadata. A shadow flag records source intent. This translation does not simulate shadow confirmation, interrupt signaling, alert responses, or window transactions.

#### Indexed array resets

The upstream JSON contains one multireg template. Reading that JSON directly with `reggen-json` repeats its resets for every element. For instance-dependent resets, pass the original HJSON to `opentitan-full`. When a multireg is present, RegForge runs regtool a second time on the same input bytes. It checks the `-D` header's physical byte offsets and extracts each field reset from its word. Missing, duplicate or malformed required defines, disagreement with ordinary registers and set padding bits stop translation even with `--allow-loss`.

In the PowerShell session above, compare the two upstream representations with the exchange output.

```powershell
$indexed = Join-Path $demo 'indexed_reset.hjson'
& $tool -j $indexed > "$out/indexed.json"
if ($LASTEXITCODE) { throw 'OpenTitan JSON generation failed' }
& $tool -D $indexed > "$out/indexed.h"
if ($LASTEXITCODE) { throw 'OpenTitan header generation failed' }
dotnet "$bin/regforge.dll" translate $indexed --from opentitan-full --tool $tool --to exchange -o "$out/indexed.exchange.json"
if ($LASTEXITCODE) { throw 'Indexed array translation failed' }
```

`PORT` uses `multireg_idx + 2`. Its two words at offsets 0 and 4 reset to 2 and 3. `SLOT` uses `multireg_idx + 5`. Its five field values 5 through 9 pack into words at offsets 8 and 12 with resets `0x201c1814` and `0x24`. The upstream JSON template alone shows only 2 and 5.

#### Preserve unknown reset bits

Use `examples/interchange/unknown_reset.hjson` to distinguish requirements on reset from incidental values in generated headers. Following the [pinned OpenTitan field rules](https://github.com/lowRISC/opentitan/blob/3310e7c95d005a0ef5b6e8a1576e52daae6b083a/util/reggen/field.py), an explicit numeric register reset supplies unspecified field values. Otherwise an ordinary omitted field defaults to zero, while an omitted external field or an explicit field `x` remains unknown. A conflicting numeric field is invalid.

```powershell
foreach ($dir in @($demo, $out, $bin)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$source = Join-Path $demo 'unknown_reset.hjson'
dotnet "$bin/regforge.dll" translate $source --from opentitan-full --tool $tool --to exchange -o "$out/resets.json"
if ($LASTEXITCODE) { throw 'Reset translation failed' }
(Get-Content -LiteralPath "$out/resets.json" -Raw | ConvertFrom-Json).registers[0].fields
```

| Register | Unknown physical bits | Expected values |
|---|---|---|
| LOCAL | 0x00000001 | UNSPEC is x, DEFAULTED is zero, MODE is 10 |
| SENSE | 0x0000001F | RAW and VALID are x, ID is 18 |
| SLOT_0 | 0xF0F0F0F0 | Four packed fields are x |
| SLOT_1 | 0x000000F0 | The final field is x |
| INHERIT | 0 | LOW is 5, HIGH is 3 |

The lightweight Hjson profiles also preserve field-level x and reject unsupported reset expressions. Use the full importer for multiregs and whole-register resets. A simple Hjson writer can preserve x where the remaining metadata fits. Check the loss ledger for other properties before publication.

Exchange represents an unknown field with `"reset":"x"`. A missing exchange reset is invalid. Keep the unknown explicit until a hardware specification supplies a value. The C header may show zero placeholders at those positions. In C#, inspect `FieldDef.ResetOrUnknown` and `RegisterDef.UnknownResetMask` before reading a numeric `ResetValue`. Its getter throws for unresolved data. Assign a justified field-local `ResetValue` to resolve it.

Native generation rejects these unknowns before computing hashes. Numeric exports also stop with a field-specific diagnostic even under `--allow-loss`. Device tree output describes only the window. Individual fields are entirely known or entirely unknown. Split a field if its bits require distinct reset semantics.

#### Check one write enable per port

Use `examples/interchange/indexed_regwen.hjson` in the same session as the indexed reset example. Each software enable starts at one and can be cleared by writing zero. The two PORT words have independent enable bits.

```powershell
foreach ($dir in @($demo, $out, $bin)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$source = Join-Path $demo 'indexed_regwen.hjson'
dotnet "$bin/regforge.dll" translate $source --from opentitan-full --tool $tool --to exchange -o "$out/gated.json"
if ($LASTEXITCODE) { throw 'Indexed enable translation failed' }
(Get-Content -LiteralPath "$out/gated.json" -Raw | ConvertFrom-Json).properties.PORT_1
```

Expect `regwen_template` to retain PORT_REGWEN and `regwen` to select PORT_REGWEN_1. Singletons keep the unsuffixed name. The reader checks the referenced word after recovering physical resets. It accepts one bit at position zero with software RW0C reset to one or hardware-written RO. It rejects unresolved targets, compact indexed gates and unsupported control encodings. Use the original OpenTitan RTL for gated hardware. The Vivado and Platform Designer writers reject REGWEN metadata even with `--allow-loss` because their generated register blocks cannot enforce that gate. Device tree output describes the address range only.

## Opt in to external SystemRDL elaboration

The native `peakrdl` reader remains available without Python. To use the upstream compiler's own parameter resolution, array expansion, nested register files and user-defined property rules, supply an existing interpreter with [systemrdl-compiler 1.33.0](https://pypi.org/project/systemrdl-compiler/1.33.0/) installed. Use trusted source files and include directories because the upstream preprocessor can run Perl. RegForge does not install or discover this tool automatically.

```powershell
foreach ($dir in @('examples/interchange', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$python = $env:REGFORGE_RDL_PYTHON
if (!$python -or !(Test-Path -LiteralPath $python -PathType Leaf)) { throw 'Set REGFORGE_RDL_PYTHON' }
dotnet $cli translate examples/interchange/channels.rdl --from systemrdl2 --tool $python --top channels --to exchange -o "$out/channels.exchange.json"
if ($LASTEXITCODE) { throw 'External elaboration failed' }
```

Check the two expanded CTRL registers at 0x104 and 0x114, each with DIV equal to seven and the field property owner equal to firmware. Non-scalar native properties can require an unsupported reference representation. The bridge currently accepts maps, register files, registers and fields. It fails on memory and signal nodes. The compiler itself lists [limits on constraints, heterogeneous arrays and references](https://systemrdl-compiler.readthedocs.io/en/stable/known_issues.html). Keep the source alongside any exchange document. The document preserves elaborated values rather than the original declarations and expressions.

### Check physical bit positions and storage

Try the two readers on the same register. Use the preceding session with the pinned compiler enabled.

```powershell
foreach ($dir in @('examples/interchange', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
foreach ($reader in 'rdl','systemrdl2') {
    $opts = @()
    if ($reader -eq 'systemrdl2') { $opts = @('--tool', $python) }
    dotnet $cli translate examples/interchange/numbering.rdl --from $reader @opts --to exchange -o "$out/$reader.json"
    if ($LASTEXITCODE) { throw $reader }
    (Get-Content -LiteralPath "$out/$reader.json" -Raw | ConvertFrom-Json).registers[0].fields
}
```

Both paths place MODE in physical bits 31 through 28 and FLAG at bit zero, giving a reset word of `0xA0000001`. Exchange v1 stores physical `lsb` and `msb`. Its optional `bit_order` records how to display the original indices and defaults to `lsb0`. Never reverse physical indices again on import. The compiler bridge rejects mixed register numbering within a single block.

In `examples/interchange/alias_tiles.rdl`, use the external reader and top `fabric`. The two SECOND words alias TILE_0_CTRL and TILE_1_CTRL respectively. The bridge also preserves external register storage. Native SystemRDL diagnostics report the original declaration in one-based UTF-16 coordinates. Repeated instances share the source position of the defining field.

## Check against independent schemas

Use an unpacked trusted local schema set. Pin the release and checksum before using it in CI. Use the [Accellera archive dated 2025-02-13](https://www.accellera.org/downloads/standards/ip-xact) for IEEE 1685-2014 and the [Open-CMSIS-Pack SVD schema](https://github.com/Open-CMSIS-Pack/svd-spec/blob/main/schema/CMSIS-SVD.xsd). Set `REGFORGE_SVD_XSD` and `REGFORGE_IPXACT_XSD` to absolute paths to the entry schemas. Keep relative schema dependencies in place.

```powershell
foreach ($dir in @('examples/interchange', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$svd = $env:REGFORGE_SVD_XSD
$ip = $env:REGFORGE_IPXACT_XSD
foreach ($schema in @($svd, $ip)) {
    if (!$schema -or !(Test-Path -LiteralPath $schema -PathType Leaf)) { throw 'Missing external schema' }
}
dotnet $cli translate examples/interchange/nested.svd --input-schema $svd --to ipxact --schema $ip -o "$out/checked.xml"
if ($LASTEXITCODE) { throw 'Forward schema gate failed' }
dotnet $cli translate "$out/checked.xml" --input-schema $ip --to svd --schema $svd -o "$out/checked.svd"
if ($LASTEXITCODE) { throw 'Reverse schema gate failed' }
```

A schema gate verifies XML structure. Use separate address and access tests to establish behavior. Without these options, no independent schema validation is implied.

## Device trees and FPGA package recipes

Supply a Linux binding and explicit aperture in bytes. For a system layout use `--from soc-layout --to dtsi --bindings bindings.json` on the serialized layout. The bindings file associates each dotted leaf path with one compatible string. Each leaf gets its physical base, size and two cells for each value. Include the fragment in a root using the same cell widths. A binding can also be an object with `compatible` and optional `clock` and `interrupt` providers. Each provider supplies a DTS label and its external binding's cell list. Supply no clock arguments for a fixed clock. Supply at least one interrupt specifier cell. The exporter emits `clocks` and `interrupts-extended` properties using label references. Keep exactly one binding per leaf. The board source owns the provider declarations. Verify the composed DTS using dtc and check device-specific bindings separately.

```powershell
foreach ($dir in @('examples/interchange', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$spec = 'examples/interchange/channels.rfg'
dotnet $cli translate $spec --to dtsi --compatible acme,channels --base 0x100000000 --size 0x1000 -o "$out/channels.dtsi"
if ($LASTEXITCODE) { throw 'DTSI generation failed' }
dotnet $cli generate $spec -o $out --emit verilog,axi
if ($LASTEXITCODE) { throw 'RTL generation failed' }
dotnet $cli translate $spec --to vivado -o "$out/package.tcl"
if ($LASTEXITCODE) { throw 'Vivado recipe failed' }
dotnet $cli translate $spec --to platform-designer -o "$out/channels_axi4_lite_hw.tcl"
if ($LASTEXITCODE) { throw 'Platform Designer recipe failed' }
```

Keep the recipes beside the generated rtl directory. Pass the FPGA part and a new output directory as Tcl arguments to Vivado. Add the component directory to the Platform Designer IP search path. The recipes use the generated AXI4-Lite wrapper, clocks, reset and peripheral ports. Confirm interface discovery, matching pin directions and widths, catalog loading and elaboration in each vendor tool. Generating Tcl does not verify the packaged component.

### Check a fresh Vivado catalog

The recipe requires two unused paths. With output `packaged` it creates the packaging project in `packaged.project`. It keeps the audited AXI4-Lite implementation and adds a Verilog top with a one-to-one connection for each signal, following [AMD UG1118](https://docs.amd.com/r/2025.1-English/ug1118-vivado-creating-packaging-custom-ip/Top-Level-HDL-Requirements). The component name remains `channels_axi4_lite`. The top inside the package is `channels_axi4_lite_ip`.

For the channels example above, set `$vivado` to the installed executable and choose an installed part. Start in the repository root with a new output directory containing the generated `package.tcl` and `rtl` files.

```powershell
foreach ($d in @('examples/interchange', $out, (Split-Path -Parent $vivado))) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
if (!(Test-Path -LiteralPath $vivado -PathType Leaf)) { throw $vivado }
$probe = Resolve-Path -LiteralPath examples/interchange/check_catalog.tcl
Push-Location -LiteralPath $out
try {
    & $vivado -mode batch -source $probe -tclargs xc7a12ticsg325-1L
    if ($LASTEXITCODE) { throw 'Vivado catalog check failed' }
} finally { Pop-Location }
```

The probe checks all 28 names, directions and bit widths, 19 AXI mappings and the clock and reset interfaces. It reopens the result from another project, creates an IP instance and generates the instantiation, synthesis and simulation targets. Expect `REGFORGE_CATALOG_PASS`. This check does not run place and route. Set the clock constraint from board requirements. Platform Designer still needs its own import check.

## Preserve sparse enum encodings and window placement

With REGFORGE_RDL_PYTHON and REGFORGE_REGTOOL configured, run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~ElaboratedLayoutTests`. Check for tool skips. In encoded_tiles.rdl, two tiles each contain two channel instances. The MODE field has legal enum members 0, 3 and 7. A parameter expression gives reset value 3, or 0x30 at bits 6 through 4. The reference importer preserves the enum in rdl:encode metadata. Consumers must inspect translation diagnostics before relying on a destination to retain it.

In windowdemo.hjson, BUF occupies five 32-bit words with 17 valid data bits per word. Its start is aligned to 32 bytes and its actual span is 20 bytes. CTRL follows at byte address 0x34. The test uses regtool's C header as a second view of the implicit offsets. This verifies layout, with bus behavior checked separately.

OpenTitanDecodeTests uses the pinned regtool RTL for rfprobe.hjson. It extracts the register decoder, byte permit checks, gate expressions and read mux. Icarus checks 8,192 cases across 32 aligned offsets, all 16 strobe masks, read/write, two independent enable states and an integrity error input. Manually supplied storage outputs isolate the logic from TL-UL routing, interrupt delivery and two-write shadow updates. Those paths need their own tests.

## Trace translation losses and audit package ports

The reference importer uses regtool for semantic validation. Source locations refer back to the original Hjson, including multireg templates and named interrupt and alert declarations where identifiable. When regtool supplies a property that cannot be linked to a unique Hjson token, the filename `generated:<input>#regtool-j` identifies the line and column in the generated JSON. Use the same regtool version and options to reproduce it. For a strict CSV export, check the access and window diagnostics before expecting an output file.

For channels.rfg the independent port list covers 28 pins, including 19 AXI signals. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~PlatformDesignerTests` to compare the generated Tcl with the list. Run the vendor import probe in the example instructions to test the installed catalog. A static match alone leaves vendor acceptance open.

## Register an extension

A host can register its own readers and writers on one instance of `TranslationRegistry.Standard()`. Implement `IRegisterImporter.Read` over the caller-owned stream and `IRegisterExporter.Write` over an `ExchangeMap`. Use a distinct format identifier. Duplicate registrations fail. An adapter can implement `RequiredApiVersion` to specify its expected host contract. Version 1 is the default. An incompatible adapter raises `NotSupportedException` before registration. The `examples/interchange/plugin` sample compiles in a separate directory against the released assembly alone. The host chooses which code to load. Built-in CLI formats are statically registered. `ExchangeTests.ThirdPartyAdapterRegistersWithoutChangingBuiltins` demonstrates the extension contract.

```csharp
var formats = TranslationRegistry.Standard();
formats.AddImporter(myReader);
formats.AddExporter(myWriter);
var result = formats.Translate(sourceStream, myReader.Format, myWriter.Format);
if (!result.Success) throw new InvalidDataException(result.Error);
Console.Write(result.Output);
```

## Reuse a worksheet row group

In CSV and XLSX, define one register with one row per field. After its last field, a new row can copy the completed definition by setting `CopyOf` to the earlier register name. Supply the new `Register`, `RegOffset`, and matching block name and width. Leave field and policy cells empty. The copy has independent storage. Appending fields to either the copy or the referenced definition is an error. See `examples/interchange/typed.csv` for two fields, a quoted description and a copy. A malformed typed spreadsheet value names its source cell, such as `Map!H2`.

## Locate an unsupported operation

For HDL, use a single constant-range or scalar declaration per annotated line. The SystemVerilog and VHDL examples in `examples/interchange/channels.sv` and `channels.vhd` assign the same divisor and busy bit. Multiple names in one declaration, duplicate names and computed ranges are rejected. Translation loss entries include a `Location` when the source format supplies a file, line and column. XML omissions point to the element. Register and field comparisons use the source declaration where available. A null location means no reliable position was supplied.

### Find the property that triggered a loss

Try the fixture with a fresh output directory and a Release CLI. The two `owner` keys describe different objects. The field's `label` contains a non-ASCII symbol before its `owner` key.

```powershell
$examples = 'examples/interchange'
foreach ($dir in @($out, $examples)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$output = Join-Path $out 'located.csv'
if (Test-Path -LiteralPath $output) { throw 'Choose an unused path' }
dotnet $cli translate "$examples/located.exchange.json" --from exchange --to csv -o $output
if (!$LASTEXITCODE -or (Test-Path -LiteralPath $output)) { throw 'Expected a withheld CSV' }
```

Expect a loss on CTRL.owner at line 4, column 13. On line 5, CTRL.MODE.label begins at column 18 and CTRL.MODE.owner at 34. Text positions are one-based, counting UTF-16 code units for columns. The JSON index reads the actual property tokens, including escaped keys, before any names are flattened. Reopening an exchange file identifies that file as the source. Its contents cannot override the diagnostic URI. The opt-in SystemRDL compiler can report the original declaration in an included source file. Only the temporary root input is mapped back to the caller's source identifier.

Extension readers can register a precise `SourceSpan` in `ExchangeMap.PropertyLocations[(path, property)]`. An existing explicit loss location takes precedence. Otherwise the registry looks up the property token and falls back to a declaration span on both normal and exceptional export paths. The TOML, YAML and lightweight OpenTitan readers track individual keys within their supported profiles. An extension that cannot supply either a token or a declaration should leave the position unknown. Use `reggen-json` to inspect positions in a saved regtool result.

### Check every registered direction

Run `TranslationMatrixTests` and `TranslationLocationTests` with the compiler and hardware prerequisites in [verification evidence](evidence.md). Include the external reader rows by setting `REGFORGE_RDL_PYTHON` and `REGFORGE_REGTOOL` to their absolute executables. The latter reads `examples/interchange/matrix.hjson`.

The matrix enumerates the registry at runtime. The current 25 in-process readers exercise all 18 outputs directly, including aliases and malformed inputs. The two optional readers each elaborate one fixed source and reject a malformed control. Their validated exchange bytes are then decoded afresh for all 18 writers to avoid shared state and repeated external compilation. These are 450 direct cases and 36 cases via exchange. The test checks RW offsets, access, masks and resets. A second sweep exercises nonzero offsets and write-one-to-clear effects across bidirectional formats that can encode them. It checks explicit rejection where an effect cannot survive. A 64-bit workbook exercises native SystemRDL width preservation and rejection by the fixed 32-bit hdl-registers profile.

A device tree identifies the address and size of an aperture. The packaging outputs identify an audited wrapper and RTL file references. Those three output-only formats cannot be read back as register maps. The tests inspect their own contracts. They do not verify a vendor import, each possible input value, or complete language conformance.

See [interchange qualification](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/qualification.md) for the typed SystemRDL fixture, independent IP-XACT consumer, compiled device tree and extension replay.

## Preserve gated and indirect access

A gated alias and an indexed bank carry more information than register offsets and fields. Exchange JSON retains the original `read_when` and `write_when` expressions, alias target, bank names, member indices and selector field. Converting the gated and indexed examples in `examples/relationships` to CSV would drop those relationships. Strict mode returns a loss ledger and withholds the flat file. Preserve the source or exchange JSON whenever downstream generation needs those rules. A successful exchange round trip checks the modeled properties and does not substitute for elaboration and hardware verification.

## Check declaration effects before exporting SVD

The [effects example](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/effects.svd) declares a peripheral disable condition and a protected status word with write-one-to-clear and clear-on-read behavior. Flattening that word to ordinary storage would change software behavior. The importer reports each unsupported declaration once, even when an array or derived peripheral reuses it. A field with a representable access effect still uses the existing field mapping.

Run the commands in [interchange qualification](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/qualification.md). Expect TR201, no replacement output and four diagnostics. The source columns refer to the first letter of the element name. Review the original declarations before approving any loss. Approval permits output while preserving the ledger. It cannot repair malformed XML.

## Check specialized banks and OpenTitan steering

For [matrix_banks.rdl](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/matrix_banks.rdl), select the systemrdl2 reader and matrix_banks as the top. Both banks use the same named register type. In each bank the second row starts 24 bytes after the first. NARROW reads a reset of 0xA0 at 0x110. WIDE reads 0x860 at 0x210. A two-byte slot cannot hold a 32-bit register. Elaboration must reject it even with loss approval. This test covers the external compiler path.

OpenTitanSignalTests compares six interrupt and alert write data signals and the rfprobe window selector with the serialized exchange map. It extracts the upstream logic and replaces the inclusive SystemVerilog range with two inclusive comparisons for Icarus. With good integrity, addresses 0x40 through 0x5F select the window. Integrity errors steer to the register path. The comparison checks 128 addresses with both integrity states and rotating one-hot write data. It excludes TL-UL handshakes, interrupt delivery and alert escalation.

## Review CPU and peripheral metadata

In [device.svd](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/device.svd), the CPU uses big-endian byte order. The peripheral places ENABLE at bit zero of CTRL. These describe different interfaces. CPU byte order alone cannot select a register bus swap or MSB0 numbering. The importer keeps ENABLE at bit zero for little, big, selectable and other CPU settings. Configure the bus and field numbering explicitly in the target design.

The exchange register model cannot enforce a reserved aperture, configure the security attribution unit (SAU) or connect an interrupt controller. Strict translation stops with TR201. Read the location and original value for each omitted declaration. Address-block paths use the declared offset in bytes relative to the peripheral. SAU region indices start at zero. An @ prefix identifies an XML attribute. Numeric source locations point to the first character of the XML name.

For LINK at 0x100, the block with offset 16 reserves 0x110 through 0x11F. The SAU region spans 0x100 through 0x11F and the RX interrupt uses number 7. Review these assignments in the system integration files before allowing loss. An approved register map alone does not restore these settings. The reader reports explicit declarations, including standard CPU scalar properties. Use schema validation to check the structure of an unfamiliar file.

## Find an inherited reset mask

The path in a reset-mask diagnostic identifies the physical field affected. Its source location identifies the XML declaration to review. One mask shared across eight fields produces eight paths and one source location. In [the inherited timer example](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/qualification.md), a mask on STATUS applies to both TIMER and MIRROR. A mask specified only on MIRROR overrides the device default for that peripheral when no more specific mask is present.

The SVD reader shifts the register mask by the field's low bit and reports the bits known within that field. An IP-XACT field reset mask already uses field-relative bit positions. When no reset value is supplied, the reader points to the field or, for a synthesized whole-word field, to the register. Strict translation withholds the output. Approving the conversion permits the reported assumption about unknown bits. It does not establish their hardware reset values.

## Find the cell that supplied a property

For a CSV loss, read `Location.Line` as the logical record number, counting the header as 1. Read `Column` as the position under that header, starting at 1. Embedded newlines and commas inside quoted descriptions stay inside their cell. Blank lines skipped by the CSV reader do not count. For XLSX, use the selected worksheet and the actual row and column numbers. A location of (19, 7) means G19, even if rows 2 through 18 are empty.

In [located.csv](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/located.csv), both CTRL and MIRROR lose parity protection in the compact CSV output. Both diagnostics point to record 2, column 10. MIRROR.DIV gets its units from CTRL.DIV at record 3, column 9. Review the template before editing it because changes affect both registers.

When a writer rejects an access mode, RF212 names the software and hardware modes together. The location identifies the rejected operand when the input supplies that cell. A missing explicit value can fall back to the declaration. Allowing loss cannot make an unsupported access mode encodable.

## Review a conversion before publishing it

Start with [loss-review.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/loss-review.rfg). COUNT saturates, and LIMIT has a periodic scrub interval of eight cycles. Run `regforge translate examples/interchange/loss-review.rfg --to exchange` from the checkout. Six JSON records go to standard error. TR201 withholds the converted map. If you specify an existing destination with `-o`, strict rejection leaves its bytes unchanged.

| Source | What the exchange reader would see |
| --- | --- |
| COUNT.kind and COUNT.saturate | An ordinary register without the saturating counter behavior |
| COUNT.VALUE.format | No u16 display format |
| LIMIT.scrub, LIMIT.scrub_mode and LIMIT.scrub_period | Scrubbing disabled, with no periodic schedule |

The strict comparison decodes the output in memory. It checks register and field semantics, clock domains, locks, enumerations, invariants and implementation settings such as reset style, bus choices, UART timing and clock crossings. Equal declaration counts can hide different values. An IP-XACT range extending past the final word also matters. In `nested.ipxact.xml`, converting to SVD loses the extra space reserved by TIMER and both CHANNEL instances. The register offsets still agree. A range equal to the footprint inferred from the last word needs no extra approval.

The three output-only platform formats describe an address window or an integration recipe. Their contracts do not include a round trip of the whole register model. The loss gate still applies to reported input omissions and hardware packaging still rejects an unimplemented REGWEN gate.

### Read the source location

- Follow the path to the affected object and the location to its declaration. Inherited or expanded properties can share one source location. Cameo-Reg reports unconsumed named arguments such as `reg.owner`. Native RDL reports unsupported scalar assignments in the enclosing scope. HDL annotations reject unknown or duplicate options.
- A JSON extension key can share a spelling with an access mode. The two positions stay separate. Use the exchange `properties` bag for application metadata. Unknown structural members produce a loss. A duplicate key or a mix of nested RDL access and flat access fails even with approval.
- XML readers report unrecognized elements and attributes at their owning scope. Vendor extension containers are opaque. A private tag inside one cannot act as a register declaration. Schema validation remains a separate check.
- Use the documented subsets of YAML, TOML and lightweight OpenTitan. Use `opentitan-full` for address directives, multiregs and register-wide resets. Generated manifest hashes and redundant formatting mirrors are report data.

Review the original and replacement values before using `--allow-loss`. Approval retains the same ledger and permits the representable output. It cannot resolve an unknown numeric reset, malformed document or unencodable access mode. Keep the original file as the hardware source when a reduced map omits behavior.
