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

## Compiler reference

- CLI spellings include `tb`, `testbench`. In C# select `EmitTargets.Testbench`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/TestbenchGenerator.cs) and [draft contract RF-EMIT-TESTBENCH](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
