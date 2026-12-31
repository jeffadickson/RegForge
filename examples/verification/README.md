# Verification examples

## Compare two HDL implementations

From the checkout root after building the Release CLI, run the same command used by CI. Windows needs the Ubuntu-24.04 WSL toolchain. Linux uses the local tools. Use a directory visible to both operating systems on Windows.

```powershell
$base = [IO.Path]::GetTempPath()
if (!(Test-Path -LiteralPath $base -PathType Container)) { throw $base }
if (!(Test-Path -LiteralPath scripts -PathType Container)) { throw 'Run from repository root' }
$out = Join-Path $base ([guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
./scripts/check_conformance.ps1 -Results $out
```

For [minimal GPIO](../03_minimal_direct.rfg), inspect transactions.txt. The first response reads zero at address zero. The output column ends in `000000FF03FF8000`, including the eight enabled direction bits. Both simulators should reject a scratch copy with the direction pin tied low on row one. The expected fault messages are separate from the passing runs.

## Check a field spanning byte lanes

[The field specification](field_cross.rfg) fixes an eight-bit value at physical bits 11 through 4. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~FieldCrossTests`. The test compiles eight variants and runs [the independent bench](field_cross_tb.sv) on each. When both byte orders agree, enabling only lane zero changes at most the low nibble of that value. For upper-half masking, lane two also needs to carry the corresponding mask bits.

## Stop and restart a peripheral clock

Use [the contention bench](../cdc_contention.sv) with the generated watchdog design. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~CdcContentionTests`. Expect 50 reads, 48 writes, 12 kick pulses, 153 overlapping stall cycles and one intentional timeout per run. Follow the queued address through the stalled request to check that a late response never completes the wrong read.

## Compare elaborated layouts

Use [encoded_tiles.rdl](../interchange/encoded_tiles.rdl) with systemrdl-compiler 1.33.0. Expect four CTRL addresses in hexadecimal, 124, 134, 224 and 234. The encoded MODE field resets to RUN. [windowdemo.hjson](../interchange/windowdemo.hjson) exercises a five-word OpenTitan buffer. Check the BUF offset of 0x20 and CTRL offset of 0x34 with regtool -D. The manual's translation chapter describes the reference tool settings.

## Check OpenTitan loss locations and package metadata

Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~HjsonOriginTests` with the configured regtool. Inspect [rfprobe.hjson](../interchange/rfprobe.hjson) at the reported REGWEN and window properties. A strict CSV translation must withhold output when required semantics would be lost.

Compare the generated channels component with [channels.ports](../interchange/channels.ports). With Intel Platform Designer installed, use a fresh generated component directory. Verify the directory exists and run `qsys-script '--search-path=.,$' --script=/absolute/path/to/examples/interchange/check_platform_designer.tcl` from it. Use the absolute path to [the probe](../interchange/check_platform_designer.tcl) in your checkout. Check for REGFORGE_PD_IMPORT_PASS and rf_import.qsys. A Tcl interpreter alone cannot validate a vendor import.

## Prove the GPIO comparison

Run the shared replay at the start of this page. The GPIO proof uses GHDL synthesis and Yosys SAT induction. Inspect proof.log and broken.log under the run's gpio-proof directory. Expect induction success for the generated pair and a reachable mismatch for the disconnected direction pin. A synthesis error or inconclusive induction cannot satisfy the negative check.

## Check simultaneous set and clear

The shared replay above also runs [the masked event proof](../../tests/conformance/events_proof.sh). In [events.rfg](../../tests/conformance/events.rfg), FLAGS resets to 0x1234. Writing 0x00040004 with strobes 0x5 clears bit 2 to give 0x1230. Repeat from reset with hardware input 0x0004 on the write edge and expect 0x1234. The hardware event wins.

Check the events-proof directory under the run output. Expect induction success in proof.log and counterexamples in strobe.log and priority.log. The independent [F# simulation model](../../tests/conformance/Events.fsx) also exercises all 16 byte masks with a rotating per-bit truth table.

## Trace a SpaceWire write from the bus to the pins

Run the shared replay above for [the big-endian register example](../02_big_endian_spacewire.rfg). In spacewire.txt, row one reads LINK_CTRL as `34120A40` on the little-endian bus. The last column is `400A1234ABCD0102`, the control and route outputs in physical register order. Both simulators must detect a disconnected route output on this row even though the control read succeeds.

To set LINK_START from reset, write `52575053` to byte address 0, then write `000000C0` with strobe `1` to address 4. Expect LINK_CTRL pins `C00A1234` and bus readback `34120AC0`. MSB0 places LINK_START at physical bit 31. Byte swapping puts it in bus lane zero. The [induction check](../../tests/conformance/spacewire_proof.sh) also covers every other write data and strobe combination.

## Distinguish a corrected read from a repaired word

The shared command also runs [route_ecc.sv](../../tests/conformance/route_ecc.sv). Row two of spacewire.txt reads ROUTE_KEY at byte address 8. Expect bus data `0201CDAB` and physical output `ABCD0102`. The test flips each of the 32 data and seven check bits between clock edges, then each distinct pair. The next edge must restore the original stored bits only for a single fault. A second read checks that the pulse clears and a double error persists.

Check good.log and bad.log under route-ecc. The deliberate repair fault leaves the corrected pin intact. The storage comparison must fail at mask `0000000001`. This experiment applies to the generated SystemVerilog primitive only. See the [comparison table](../../docs/HDL_CHECKS.md) for the VHDL and wrapper limits.
