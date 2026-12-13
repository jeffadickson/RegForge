# RegForge engineering manual

Start with a register you can trace all the way from source to bus. In [minimal GPIO](design-03.md), pin 2 is one bit of a 16-bit field. The write that sets it is a 32-bit transaction. The upper half tells the block which pins may change. Following that one bit through the map, driver and RTL gives you a way to check a new integration.

## Choose a path

| Goal | Start here | Then check |
| --- | --- | --- |
| Minimize register count | [Optimal packing](packing.md) | [Review the resulting ABI](diff.md) |
| Bring up a first block | [GPIO walkthrough](design-03.md) | [Atomic writes](masks.md) and [direct RTL](out-rtl.md) |
| Port an existing spec | [SystemRDL](rdl.md) or [YAML](yaml.md) | [ABI comparison](diff.md) |
| Build a family of devices | [Parameters](variants.md) and [groups](groups.md) | [Programmatic Cameo](cameo-input.md) |
| Integrate firmware | [C99](out-c.md), [C++20](out-cpp.md) or [Rust](out-rust.md) | [Physical conversion](calibration.md) |
| Connect a bus | [I/O hub](design-08.md) and [clock crossings](crossing.md) | [Bus replay](rtl.md) |
| Diagnose a failed build | [LogForge events](logging.md) | Search the message code in the diagnostic reference below |
| Assess release evidence | [Compiler contracts](traceability.md) | [Measured results and limits](evidence.md) |

## Checkout setup

Use PowerShell from the checkout root with the repository submodules available and an SDK compatible with global.json. Run the build once per source revision. The examples below use the Release CLI directly so every command operates on the same compiler.

```powershell
foreach ($dir in @('src/RegForge.Cli','examples','docs/engineering')) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet build src/RegForge.Cli -c Release
if ($LASTEXITCODE) { throw 'Build failed' }
$bin = 'src/RegForge.Cli/bin/Release/net11.0'
if (!(Test-Path -LiteralPath $bin -PathType Container)) { throw $bin }
$cli = Join-Path $bin 'regforge.dll'
dotnet $cli validate examples/03_minimal_direct.rfg
if ($LASTEXITCODE) { throw 'Invalid GPIO example' }
```

Choose a new destination for each independent generation. An old file left by another selector can make a missing output look present.

```powershell
$root = $env:CODEX_ARTIFACT_ROOT
if (!$root) { $root = [IO.Path]::GetTempPath() }
if (!(Test-Path -LiteralPath $root -PathType Container)) { throw $root }
$out = Join-Path $root ('regforge-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) {
    New-Item -ItemType Directory -Path $out | Out-Null
}
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
```

## First build and readback

```powershell
dotnet $cli generate examples/03_minimal_direct.rfg -o $out --emit rtl,json,c
if ($LASTEXITCODE) { throw 'Generation failed' }
$config = Join-Path $out 'config'
if (!(Test-Path -LiteralPath $config -PathType Container)) { throw $config }
$map = Get-Content -LiteralPath (Join-Path $config 'minimal_gpio.regmap.json') -Raw | ConvertFrom-Json
$map.registers | Select-Object name,offset_hex,reset_hex
```

Look for GPIO_OUT at byte zero, GPIO_DIR at four, GPIO_IN at eight and PWM_CFG at twelve. Compute the PWM reset from its two nonzero fields. The period contributes 0x03FF0000 and the duty cycle contributes 0x8000. Check the sum against the final row. This verifies the generated map. To observe a transfer, run the independent replay below.\n\n## Reproduce the checks

Start at the RegForge checkout root. Use the pinned .NET 11 SDK and the existing Release build. The full .NET tests require Z3 on PATH. The software checks require GCC, G++, Python 3 and Rust. The HDL comparison uses Icarus Verilog, GHDL and Yosys. On Windows the harness uses Ubuntu-24.04 under WSL, with a Windows Rust compiler fallback.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Use the checkout root' }
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Missing tests' }
$root = $env:CODEX_ARTIFACT_ROOT
if (!$root) { $root = [IO.Path]::GetTempPath() }
if (!(Test-Path -LiteralPath $root -PathType Container)) { throw 'Missing artifact root' }
$out = Join-Path $root ('regforge-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
dotnet test tests/RegForge.Tests -c Release
if ($LASTEXITCODE) { throw 'Release tests failed' }
./scripts/check_conformance.ps1 -Results $out
```

The xUnit suite exercises the C# client and checks selected files against the reviewed examples. The conformance script compiles the probe for the other software targets and replays three independent traces on both HDL backends. The SystemVerilog adapter probe adds four paths with a shared byte-array reference. Regenerate examples deliberately after a generator change and inspect the patch before accepting new reference output.

## Reading failures

- A different code for the same physical input points to calibration, saturation or rounding. See [physical conversion](calibration.md).
- A failing transaction number identifies a read, write or response mismatch. See [bus replay](rtl.md).
- Use [structured events](logging.md) to correlate validation and file generation.
- Consult [compiler contracts](traceability.md) and [verification evidence](evidence.md) for scope and limitations.

## Building this manual

From the repository root, use the native DocForge CLI with `docforge build --config docs/engineering/docforge.json --diagnostics json`. The configuration defines both the site navigation and the ordered chapters for the print and EPUB editions. Serve the site at the web root so its absolute links resolve. The book editions can be read offline. Links to source on GitHub require network access.

When updating a block, compare its worked example with the regenerated manifest. For a new target, run it in isolation on an eligible block and check the actual paths before adding a guide. Update both ordered lists in the configuration. Diagnostic codes can have several messages, so compare the complete text and severity with DesignRuleChecker.cs.

## Compiler and host workflows

- [Importing SystemRDL](rdl.md)
- [Importing YAML](yaml.md)
- [Programmatic Cameo specifications](cameo-input.md)
- [Translating a legacy map](translate.md)
- [Reviewing an ABI change](diff.md)
- [Composing a system address map](soc.md)
- [Connecting a host client](hse.md)
- [Decoding an RFGP frame](protocol.md)
- [Replaying a randomized failure](properties.md)
- [Using the compiler from C#](pipeline.md)

## Register design

- [Planning an address space](block.md)
- [Offsets, register numbers and stride](stride.md)
- [Optimal packing and explicit field positions](packing.md)
- [Logical values and physical byte lanes](lanes.md)
- [Software ownership and live inputs](access.md)
- [Atomic lower-half writes](masks.md)
- [Event capture and acknowledgment](events.md)
- [Symbolic values and reset encoding](enumerations.md)
- [Repeated register banks](banks.md)
- [Imports and reusable groups](groups.md)
- [Parameter-controlled builds](variants.md)
- [Two addresses for shared storage](aliases.md)
- [Splitting a wide declaration](wide.md)
- [FIFO direction and backpressure](fifo.md)
- [Memory window boundaries](windows.md)
- [Saturating counters](counter.md)
- [Timing a protected write](locks.md)
- [Interpreting a parity fault](parity.md)
- [Correcting a single upset](secded.md)
- [Reading a majority vote](tmr.md)
- [Staged and committed writes](shadow.md)
- [Choosing a clock crossing](crossing.md)
- [Committing an atomic message](mailboxes.md)
- [Reviewing an invariant](invariants.md)

## Worked designs

- [01 · Telemetry across clock domains](design-01.md)
- [02 · Tracing a reversed bit layout](design-02.md)
- [03 · First GPIO transaction](design-03.md)
- [04 · Checking a SystemRDL import](design-04.md)
- [05 · Reviewing a YAML peripheral](design-05.md)
- [06 · Separating two watchdog timeouts](design-06.md)
- [07 · A 24-bit word on a four-byte stride](design-07.md)
- [08 · Bus adapters and a memory window](design-08.md)
- [09 · Combining aliases and wide values](design-09.md)
- [10 · Elaborating reusable channels](design-10.md)
- [11 · From a Cameo loop to a register map](design-11.md)

## RTL and integration targets

- [SystemVerilog register block](out-rtl.md)
- [VHDL register block](out-vhdl.md)
- [Chisel integration](out-chisel.md)
- [SpinalHDL integration](out-spinal.md)
- [Amaranth integration](out-amaranth.md)
- [Clash integration](out-clash.md)
- [AXI4-Lite slave](out-axi.md)
- [AXI4 burst slave](out-axi4.md)
- [TileLink-UL interface](out-tlul.md)
- [APB4 peripheral](out-apb.md)
- [Debug UART bridge](out-uart.md)
- [Timing constraints](out-constraints.md)
- [Whole-block clock bridge](out-cdc_bridge.md)
- [AXI to native RISC bridge](out-risc.md)
- [Wishbone slave](out-wishbone.md)
- [SPI slave interface](out-spi.md)
- [External chip adapter](out-ext_chip.md)

## Software targets

- [Cameo bring-up script](out-cameo.md)
- [CMSIS-SVD device description](out-svd.md)
- [Rust driver](out-rust.md)
- [Freestanding C++20 driver](out-cpp.md)
- [C99 register header](out-c.md)
- [Register map manifest](out-json.md)

## Verification targets

- [SystemVerilog testbench](out-tb.md)
- [Cocotb harness](out-cocotb.md)
- [SharpTestBench integration](out-stb.md)
- [UVM register model](out-uvm.md)
- [Formal contracts](out-formal.md)

## Publishing and exchange

- [HTML datasheet](out-html.md)
- [Markdown datasheet](out-md.md)
- [AsciiDoc datasheet](out-adoc.md)
- [reStructuredText datasheet](out-rst.md)
- [LaTeX datasheet](out-tex.md)
- [CSV register inventory](out-csv.md)
- [WaveDrom descriptions](out-wavedrom.md)
- [IP-XACT exchange](out-ipxact.md)
- [SVG diagrams](out-svg.md)

## Diagnostic reference

Find a code in the table, then use the message text to choose the repair. Some identifiers have more than one meaning. For example, DRC065 can describe an inverted range or an unknown enum.

| Reported codes | Investigation |
| --- | --- |
| DRC001, DRC002, DRC024 | [Block and register widths](width.md) |
| DRC021, DRC022, DRC023 | [Alignment and collisions](address.md) |
| DRC020, DRC061, DRC070, DRC071, DRC072, DRC073, DRC074, DRC075 | [Names, enums and reserved words](names.md) |
| DRC035, DRC036, DRC037, DRC038 | [Aliases and special registers](kinds.md) |
| DRC010, DRC030, DRC076 | [Lock declarations and references](lock.md) |
| DRC040, DRC041, DRC042 | [Clock domain selection](clocks.md) |
| DRC050, DRC051 | [Storage and hardening](protection.md) |
| DRC052, DRC053 | [Write-enable overlap](mask.md) |
| DRC060, DRC062, DRC063, DRC064 | [Missing, overlapping or oversized fields](fields.md) |
| DRC065, DRC066, DRC067 | [Ranges and enum widths](range.md) |
| DRC068, DRC069 | [Calibration and signed fields](numeric.md) |
| DRC080, DRC081, DRC082, DRC083 | [Inconsistent mailbox members](mailbox.md) |

## Verification and evidence

- [Physical conversion](calibration.md)
- [Independent bus replay](rtl.md)
- [LogForge event inspection](logging.md)
- [Compiler contracts](traceability.md)
- [Z3 and Dafny proofs](proofs.md)
- [Verification evidence](evidence.md)
