# Interchange qualification

Use a Release build and a new output directory. The optional external programs below exercise the example corpus. The compiler's normal native import path has no dependency on these tools.

## Source and semantic checks

| Scope | Fixture and independent expectation |
| --- | --- |
| G53–54 | With `systemrdl-compiler==1.33.0` and top `fabric`, `hierarchy.rdl` yields four CTRL registers at 0x124, 0x134, 0x224 and 0x234. BASE plus one gives 7. MODE sets bit 8, producing reset 0x107. Each register has integer channel_count 2. RATE inherits the declared owner default on bare assignment. MODE overrides owner with logic. Invalid property types, component restrictions, unknown names and an invalid stride must fail. |
| G55–58 | `inherited.svd` declares TIMER and a peripheral inheriting the nested clusters, reset and access rules. The two bases differ by 0x200. Add a bank offset of 0x10 or 0x50, a channel offset of 4 or 20, then 4 for STATUS. All eight PENDING fields are write-one-to-clear with reset 1. A missing or cyclic base reference fails. |
| G59–61 | `typed.csv` demonstrates row reuse. `ExchangeTests.SpreadsheetCopiesInheritTypedFieldsAndRetainCellReferences` builds a typed XLSX fixture with a sparse ninth row. It checks a 64-bit reset and negative cells H2 and I9. `channels.vhd` and `channels.sv` exercise the HDL readers. |
| G63–65 | `InterchangeQualificationTests` checks unapproved loss, source positions and the bidirectional registry matrix. The two XSD environments are described in [schema evidence](schema-evidence.md). These cases cover selected effects and do not exhaust each source language. |

From the checkout root in PowerShell 7, set `$out` to an existing empty scratch directory. Use the interpreter and XSD variables described in the schema evidence.

```powershell
$demo = 'examples/interchange'
$dir = 'src/RegForge.Cli/bin/Release/net11.0'
foreach ($path in @($out, $demo, $dir)) {
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw $path }
}
$cli = Join-Path $dir 'regforge.dll'
dotnet $cli translate "$demo/hierarchy.rdl" --from systemrdl2 --tool $env:REGFORGE_RDL_PYTHON --top fabric --to exchange -o "$out/fabric.exchange.json"
if ($LASTEXITCODE) { throw 'RDL elaboration failed' }
dotnet $cli translate "$demo/inherited.svd" --input-schema $env:REGFORGE_SVD_XSD --to ipxact --schema $env:REGFORGE_IPXACT_XSD -o "$out/inherited.xml"
if ($LASTEXITCODE) { throw 'Schema-checked translation failed' }
dotnet $cli soc "$demo/board.soc.rfg" --jobs 1 --freeze-layout "$out/board.layout.json" -o "$out/soc"
if ($LASTEXITCODE) { throw 'Composition failed' }
dotnet $cli translate "$out/board.layout.json" --from soc-layout --to dtsi --bindings "$demo/board.bindings.json" -o "$out/board.dtsi"
if ($LASTEXITCODE) { throw 'DTSI export failed' }
Copy-Item -LiteralPath "$demo/board.dts" -Destination $out
```

## Independent IP-XACT consumer

[PeakRDL-IPXACT](https://peakrdl-ipxact.readthedocs.io/en/latest/importer.html) runs separately under its own license. No code from that importer ships in RegForge. With a Linux shell in the scratch directory, reuse a matching environment or provision a temporary one. The Ubuntu 24.04 run used Python 3.12.3.

```sh
set -eu
test -d /tmp
test -f inherited.xml
venv=$(mktemp -d /tmp/rf-ip-XXXXXX)
test -d "$venv"
python3 -m venv --without-pip "$venv"
python3 -m pip --python "$venv/bin/python" install --only-binary=:all: --no-compile --report "$venv/packages.json" peakrdl-ipxact==3.5.0 peakrdl-cli==1.5.0 systemrdl-compiler==1.33.0 antlr4-python3-runtime==4.13.2 colorama==0.4.6 Markdown==3.11.4 typing_extensions==4.16.0
"$venv/bin/peakrdl" dump -u -F inherited.xml
sed 's/>0x300</>0x100</' inherited.xml > overlap.xml
if "$venv/bin/peakrdl" dump -u -F overlap.xml > overlap.log 2>&1; then
    exit 1
fi
grep overlaps overlap.log
```

PeakRDL returned both named address blocks, two BANK scopes per block, two CHANNEL scopes per bank and eight STATUS.PENDING fields at 0x118, 0x128, 0x158, 0x168, 0x318, 0x328, 0x358 and 0x368. The injected overlapping address block failed elaboration. These checks cover this generated IEEE 1685-2014 component.

| Linux wheel | SHA-256 |
| --- | --- |
| peakrdl-ipxact 3.5.0 | 930460f2b95cf5be52d7fadad416f040b68defbc17c372a58c581ee7195be364 |
| peakrdl-cli 1.5.0 | e6d86a41f8e8cdf09021e0abfdad604f6213f8d3aaf7ea6579ccbb6f047c81ca |
| systemrdl-compiler 1.33.0 | fed38729f4c63a9234f8605808c673b85209644453fa491dc20c52dd50a01080 |

## G66 extension host

The sample references an existing RegForge.Core.dll and requires no project reference. Run from the checkout root in PowerShell 7 with the same scratch directory outside the checkout. The program exercises reader and writer discovery, malformed input, incompatible versions and isolation between registries.

```powershell
$coreDir = 'src/RegForge.Core/bin/Release/net11.0'
$sample = 'examples/interchange/plugin'
foreach ($path in @($out, $sample, $coreDir)) {
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw $path }
}
$core = (Resolve-Path -LiteralPath (Join-Path $coreDir 'RegForge.Core.dll')).Path
$outside = Join-Path $out 'outside'
if (Test-Path -LiteralPath $outside) { throw 'Use a fresh output directory' }
Copy-Item -LiteralPath $sample -Destination $outside -Recurse
if (!(Test-Path -LiteralPath $outside -PathType Container)) { throw $outside }
dotnet build "$outside/Outside.csproj" -c Release "-p:RegForgeCoreFile=$core"
if ($LASTEXITCODE) { throw 'External build failed' }
if (!(Test-Path -LiteralPath "$outside/bin/Release/net11.0" -PathType Container)) { throw 'Missing host' }
dotnet "$outside/bin/Release/net11.0/Outside.dll"
if ($LASTEXITCODE) { throw 'External host failed' }
```

## G67 compiled device tree

The system owns the leaf addresses and byte ranges. This synthetic board supplies the clock and interrupt provider references. The exercise compares those declared connections, without claiming automatic board wiring or driver binding validation. Ubuntu 24.04 `device-tree-compiler` 1.7.0-2build1 was extracted locally. The package SHA-256 was `b2c1e8c86f18b6bda26408f92bfb9ec1a1e40bfdc41f1034600ccd68e82d2ed7`. In a Linux shell in the scratch directory with `dtc` and `fdtget` on PATH, run the checks below.

```sh
set -eu
test -f board.dts
test -f board.dtsi
dtc -I dts -O dtb -o board.dtb board.dts
clk=$(fdtget -tx board.dtb /clock phandle)
irq=$(fdtget -tx board.dtb /interrupt-controller phandle)
test "$(fdtget -tu board.dtb /clock clock-frequency)" = "50000000"
test "$(fdtget -tx board.dtb /tile-uart@100000000 reg)" = "1 0 0 1000"
test "$(fdtget -tx board.dtb /tile-timer@100002000 reg)" = "1 2000 0 100"
test "$(fdtget -tx board.dtb /tile-uart@100000000 interrupts-extended)" = "$irq 5 4"
test "$(fdtget -tx board.dtb /tile-timer@100002000 interrupts-extended)" = "$irq 8 1"
test "$(fdtget -tx board.dtb /tile-uart@100000000 clocks)" = "$clk"
test "$(fdtget -tx board.dtb /tile-timer@100002000 clocks)" = "$clk"
sed 's/sys_clk: clock/wrong_label: clock/' board.dts > missing-clock.dts
if dtc -I dts -O dtb -o missing-clock.dtb missing-clock.dts 2> negative.log; then
    exit 1
fi
grep -F sys_clk negative.log
echo "Verified address, size, interrupt and clock cells and unresolved clock rejection."
```

These tests do not qualify upstream OpenTitan behavior, FPGA vendor package import or full SystemRDL language compatibility.

## Review register effects and parameterized banks

Use a Release build and set REGFORGE_RDL_PYTHON to the Python executable containing systemrdl-compiler. Run from the checkout root. The first translation deliberately fails.

```powershell
$bin = 'src/RegForge.Cli/bin/Release/net11.0'
$base = [IO.Path]::GetTempPath()
foreach ($d in @($bin, 'examples/interchange', $base)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$cli = Join-Path $bin 'regforge.dll'
$out = Join-Path $base ([guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
dotnet $cli translate examples/interchange/effects.svd --to exchange -o "$out/effects.json"
if (!$LASTEXITCODE -or (Test-Path -LiteralPath "$out/effects.json")) { throw 'Expected loss rejection' }
$python = $env:REGFORGE_RDL_PYTHON
if (!$python -or !(Test-Path -LiteralPath $python -PathType Leaf)) { throw 'Set REGFORGE_RDL_PYTHON' }
dotnet $cli translate examples/interchange/matrix_banks.rdl --from systemrdl2 --tool $python --top matrix_banks --to exchange -o "$out/banks.json"
if ($LASTEXITCODE) { throw 'Expected 12 registers' }
```

In [effects.svd](effects.svd), review disableCondition at 13:8, protection at 19:12, modifiedWriteValues at 20:12 and readAction at 21:12. In [matrix_banks.rdl](matrix_banks.rdl), check the six addresses in each bank at eight-byte intervals from 0x110 and 0x210. For [rfprobe.hjson](rfprobe.hjson), run OpenTitanSignalTests with REGFORGE_REGTOOL set. The last window byte is 0x5F. The first byte outside it is 0x60.

## Verify the device metadata boundary

Use [device.svd](device.svd) with the Release CLI and fresh output directory from the preceding example.

```powershell
foreach ($d in @('examples/interchange', $out, (Split-Path -Parent $cli))) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$target = Join-Path $out 'device.exchange.json'
if (Test-Path -LiteralPath $target) { throw 'Choose a fresh output path' }
dotnet $cli translate examples/interchange/device.svd --to exchange -o $target
if (!$LASTEXITCODE -or (Test-Path -LiteralPath $target)) { throw 'Expected strict loss rejection' }
```

Expect 20 losses. Check CPU endian at 8:6, the SAU enabled attribute at 11:23, the reserved address-block usage at 36:10 and RX interrupt number at 41:10. The protection declaration at 37:10 should appear once. The four CPU endian cases in XmlLossTests check that approval leaves the register at byte address 0x100 with field mask 1.

## Trace one mask through eight physical fields

Use the Release CLI and fresh output directory from the preceding examples. The scratch copy of [inherited.svd](inherited.svd) makes bit zero unknown on STATUS. Its two banks, two channels and two peripheral instances share one declaration.

```powershell
foreach ($d in @('examples/interchange', $out, (Split-Path -Parent $cli))) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$source = Join-Path $out 'masked.svd'
$target = Join-Path $out 'masked.exchange.json'
if ((Test-Path -LiteralPath $source) -or (Test-Path -LiteralPath $target)) { throw 'Use fresh paths' }
$xml = Get-Content -LiteralPath 'examples/interchange/inherited.svd' -Raw
$xml = $xml.Replace('<fields>', "<resetMask>0xFFFFFFFE</resetMask>`n            <fields>")
Set-Content -LiteralPath $source -Value $xml
dotnet $cli translate $source --to exchange -o $target
if (!$LASTEXITCODE -or (Test-Path -LiteralPath $target)) { throw 'Expected reset-mask rejection' }
```

Expect TR201 and eight distinct paths, including `TIMER_BANK_0_CHANNEL_0_STATUS.PENDING` and `MIRROR_BANK_1_CHANNEL_1_STATUS.PENDING`. All eight point to the resetMask name on line 33, column 14. The input value 1 is no longer fully specified for PENDING.

## Locate losses in a copied register

Run `regforge translate examples/interchange/located.csv --to csv -o review.csv` from the checkout. Strict translation should withhold the file and report four losses. CTRL and MIRROR each lose Hardening at J2 and their DIV fields each lose Units at I3. Use a CSV viewer that understands quoted newlines. The second field starts on physical line 4. The reference in K4 copies the register, so the diagnostic points back to the original value. Adding `--allow-loss` retains the warnings and writes the reduced CSV.

## Review behavior before exporting a register map

From the repository root run `regforge translate examples/interchange/loss-review.rfg --to exchange`. Expect TR201 and six diagnostics for the counter kind, saturation, display format, scrub enable, mode and period. Run again with `--allow-loss` to print the reduced map. The loss ledger stays on standard error. Do not use that map to reproduce the counter or the periodic scrubber.

For an independent address check, run `regforge translate examples/interchange/nested.ipxact.xml --to svd`. The source reserves 64 bytes for TIMER and 16 bytes for each channel. Strict conversion reports three range losses on lines 13 and 19. An approved SVD conversion still places STATUS at 0x108 and 0x118. Use `--to exchange` to keep the ranges.
