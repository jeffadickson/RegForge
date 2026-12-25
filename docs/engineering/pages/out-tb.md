# SystemVerilog testbench

[Manual](index.md) · Verification targets

Compile the testbench as the simulation top with the matching design files. Keep its timescale and stimulus visible when comparing expected and observed response cycles.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit tb
```

Open [`tb/spacecraft_ctrl_tb.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/tb/spacecraft_ctrl_tb.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.\n\n## Integration check

Find the earliest failing comparison and trace back to its accepted request. A generated test and its design can share an error. Replay the independent byte model for additional coverage.

## Capture a WaveForge trace

Generate the full bundle with `--emit all` when you need both the RTL and bench. From a Bash shell at the checkout root, use a fresh output folder. This example needs Icarus Verilog and optionally the WaveForge CLI.

```bash
set -eu
base=examples/output/minimal_gpio
test -d "$base/rtl" && test -d "$base/tb" || exit 1
out=$(mktemp -d)
tb="$base/tb/minimal_gpio_tb.sv"
iverilog -g2012 -DWAVEFORGE_TAGS -s minimal_gpio_tb -o "$out/test.vvp" "$base"/rtl/*.sv "$tb"
vvp "$out/test.vvp" "+rf_wave=$out/run.vcd"
Cli study "$out/run.vcd" tags - "$tb" 0 "1 all"
```

Without the define, the generated bench makes no waveform dump. With it, the default output is the top name followed by .vcd. Use a different output path for each run. Check for the reset note and checkpoint 1 at successful completion. The ordinary self-check counters and fatal exit still decide test success.

The standalone emitter implements [WaveForge WF-TAGS-01/02](https://github.com/jeffadickson/WaveForge/blob/1fcf4e1c57cafd7afc12fce741ae4121cbe3f70a/docs/verification/structured-tags.md). Compile one bench per simulation. Source ID 1 selects that exact generated file. Use the unmodified source from the run because line numbers change on regeneration. Each scope has one writer and at most one event per tick. Source lines must fit in 16 bits, and captions are limited to 32 printable ASCII bytes. The simulator fails on an event line overflow or same-channel collision.

## Read assertions and transaction latency

Select `1 assert` in WaveForge to see each generated check_eq comparison. Four channels keep simultaneous comparisons separate. An indeterminate equality reports unknown. This observation leaves the simulator's case-inequality self-check and exit status unchanged. A fifth simultaneous comparison fails explicitly.

Select `1 transaction` and match within one scope. A key is a local sequence number. Duration is in VCD ticks. Direct and CDC start on request acceptance. AXI4-Lite writes start with the first accepted address or data beat and finish when B is consumed. APB includes the setup phase. A UART frame and its internal register transactions have distinct lanes. An error response closes the interval and is labelled as such. When the last direct request is still active, a tagged run waits one additional sampling edge after the last check to record its response. Negative tests intentionally exercise some of these errors.

The normal bench instantiates the Direct core and its configured AXI4-Lite, APB4, CDC and UART instances. For adapters tested separately, compile the generated bench file and select your own simulation top. Instantiate the matching passive monitor beside the adapter, for example `io_hub_wf_wishbone trace (.*);` with identical pin names. Available suffixes include `_wf_axi4_full`, `_wf_risc_slave`, `_wf_wishbone` and `_wf_tlul`. Match ID and source widths to the adapter. The optional `_wf_spi_bus` monitor connects to either SPI adapter. SPI monitoring observes the register-side handshake. It does not measure serial bit timing. Dump the monitor hierarchy in your custom top.

## Interpret register coverage bins

Search the generated bench for `// RF_WF_BIN`. Each entry pairs a numeric bin with a readable name. The full name remains in the manifest when a waveform caption is shortened. A corresponding `RF_WF_SOURCE` comment records the escaped basename and one-based declaration line when available. A repeated script declaration can produce several registers. The reference identifies the declaration, not a particular loop iteration. Identical basenames in different folders require the original project to disambiguate. Synthetic words can lack a source.

- IDs 1 and 2 count read and write errors. IDs from 3 identify enabled physical write lanes. A full four-byte write can hit four lane bins at once.
- Word pairs start at 100 in address order. Only supported directions get bins. One memory window has one goal per supported direction. Compare results against the manifest from the same build.
- The sampler watches the primary register core, including requests routed through its UART arbiter. Separate adapter test instances are outside that scope. Use `1 cover` and select the rf_word_cov hierarchy. Keys in other scopes are independent.

A successful transaction is evidence of a bus operation. It cannot show which field changed, whether a masked write changed storage, or whether a missing bin is reachable. Check field comparisons and the independent byte-lane tests too.

## Trace state and fault recovery

Use `1 state` to inspect sampled transitions and `1 checkpoint` to locate recovery. State codes use the RTL encoding. A sampled return to a clean fault flag records clearance, not proof of data integrity. Compare readback with an independently known value. A shadow retry follows a mismatch and a matching commit. Reset establishes a new baseline.

The default view collects shared signals plus the first 24 detail channels. Use `-DRF_WF_STATE_PAGE=1` at compile time to capture the next 24, and continue for larger designs. The generated rf_wf scopes identify the lock, protection or shadow signal being observed. This keeps the ordinary view within WaveForge’s 64-channel default. For a custom top with extra monitor instances, select an individual wf_tag lane if needed. Sampled monitors cannot reconstruct a pulse that begins and ends between sampling edges.

| Scoped key | Fault observation | Recovery checkpoint |
| --- | --- | --- |
| 11 | Bus error | Later successful response |
| 12 | Parity error | Parity flag clear |
| 13 | SECDED single-bit error | Both ECC flags clear |
| 14 | SECDED double-bit error | Both ECC flags clear |
| 15 | TMR mismatch | Mismatch clear |
| 16 | Shadow update mismatch | Accepted matching retry |

In the spacecraft example, select a channel with an error and use its scope and key to find the later checkpoint. The same key can occur in several registers.

## Validate traces and review unhit bins

After running the first example on this page, point the Release CLI at the exact generated bench and the complete Icarus VCD. Use a new report path.

```bash
test -d "$out" && test -d src/RegForge.Cli/bin/Release/net11.0 || exit 1
dotnet src/RegForge.Cli/bin/Release/net11.0/regforge.dll wave-check "$tb" "$out/run.vcd" "$out/coverage.json"
```

The same command is available as MCP tool `regforge.wave-check` with string arguments `bench`, `trace` and `report`. It creates a file and refuses to overwrite an existing one. To undo, discard the newly created report. Exit 0 means validation passed. Exit 2 retains a rejected capture's diagnostic report. Exit 1 indicates an invocation or file error.

Check `valid` first. Compare `assertions` with the bench totals and inspect `transactions` for unmatched events. Review `unhitBins` for missing stimulus. In minimal_gpio the full-strobe writes hit each of the four WSTRB goals six times. GPIO_IN has one direct read. The deliberate invalid write hits WRITE_ERR and contributes no successful strobe hits. Coverage counts do not establish correctness. Inspect the full waveform in WaveForge for individual timing and source locations.

Use complete VCDs from the generated Icarus bench. The checker validates the recorded sequence, source macro and caption, observed verdicts, matching transactions and completion checkpoint. It does not authenticate build identity, recover changes discarded by the simulator or support arbitrary VCD dialects. The Ubuntu job publishes one JSON report per example in `waveforge-reports`.

## Trace the original register coverage goals

The reviewed inventory in `docs/waveforge-bins.csv` freezes 323 goals from the 11 example traces at revision 206cab5. Filter `baseline` for `unhit` to see each of the 122 original gaps and the stimulus used. A positive hit in a fresh valid report supplies execution evidence. Match by block and ID and check the full label because IDs repeat between blocks.

After the original directed scenarios, the bench drains responses, resets the block and its secondary domains, then reads unguarded scalar words. It checks the response independently of live data. The highest aligned unused slot supplies the negative write. Memory windows occupy their entire span. A fully mapped block skips this probe. Where auto-health is enabled, inspect bit 7 before and after the write-one-to-clear operation. The bench checks the latched address before clearing. The scrub control check enables scrubbing without a force pulse. These tests run with and without tags.

## Reproduce complete example coverage

The original 88 read gaps comprise 85 scalar reads and three FIFO pops. The 30 write gaps comprise nine health clears, two scrub enables, three FIFO pushes, two counter preloads, nine data writes, three write-one-to-clear operations and two pulse commands. Four rejected writes complete the 122. All are reachable in the shipped benches. There are no exclusions.

For FIFO transfers, look at the clock edge where the request is accepted. The bench captures push and pop signals together and checks the selected port and payload. It retries with full or empty asserted, expecting an error and no transfer. The RX data is supplied independently of TX. This checks the register interface, with no assumption of loopback.

For ordinary storage the bench writes patterns, then reads the batch under the implemented field masks before restoring reset values. Read the pulse count on the receiving clock for RF_TRIGGER. The test issues each command separately and checks that the other output stays quiet. For sticky fields with hardware set inputs, the bench drives the inputs before clearing. The sensor hub IRQ_STAT has no such input, so a clear from zero checks acceptance and absence of a spurious set.

Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~WaveClosureTests` with Icarus on PATH. Each case regenerates the example, compares the bench to the published copy, runs it and checks the JSON against the reviewed IDs and labels. A missing hit fails this regression. The general wave-check command still permits a valid partial trace. These 323 goals measure word operations, rejected accesses and byte strobes. Separate tests are needed for every field value, protocol ordering or timing corner.

## Exercise field values across byte orders and protection

Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~FieldCrossTests` from the checkout. The independent bench issues 24,576 writes and as many reads in each of eight configurations. Each policy sees all 256 values under all 16 lane masks in both protection states. For upper-half masking, the data lane and its corresponding enable lane must participate together. The W1C check includes simultaneous hardware events.

The example fixes the physical field at bits 11 through 4. With msb0 the source spelling becomes [20:27]. Only a mismatch between the register and bus byte orders reverses physical lanes. The resulting 196,608 write cases cover this chosen field and its controls. They do not enumerate every wider field or multi-register state.

## Check concurrent requests across asynchronous clocks

Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~CdcContentionTests`. The AXI clock period is 10 ns. Peripheral periods of 6, 10, 14 and 26 ns begin with phase offsets of 0, 2, 1 and 4 ns respectively. Each pair runs with two, three and four synchronizer stages. Each simulation issues 48 overlapping read and write pairs with three AW/W arrival orders and all 16 byte strobes. It holds responses under backpressure and checks the peripheral request and pulse counts.

The final sequence stops the peripheral clock and queues a different address before a late acknowledgment arrives. Expect one timeout and successful recovery. A stale address or duplicate pulse fails the test. These digital simulations cover selected clock relationships. Analog metastability and physical timing require separate analysis.

## Compiler reference

- CLI spellings include `tb`, `testbench`. In C# select `EmitTargets.Testbench`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/TestbenchGenerator.cs) and [draft contract RF-EMIT-TESTBENCH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
