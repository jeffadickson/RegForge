# Find a stalled AXI transfer and a recovered fault

Use the [spacecraft design](01_spacecraft_telemetry.rfg) and its [generated bench](output/spacecraft_ctrl/tb/spacecraft_ctrl_tb.sv). Run in Bash at the checkout root after building the Release CLI. You need Icarus Verilog. The final two commands use the optional WaveForge CLI.

```bash
set -eu
rtl=examples/output/spacecraft_ctrl/rtl
tb=examples/output/spacecraft_ctrl/tb/spacecraft_ctrl_tb.sv
cli=src/RegForge.Cli/bin/Release/net11.0/regforge.dll
test -d "$rtl" && test -f "$tb" && test -f "$cli" || exit 1
out=$(mktemp -d)
echo "$out"
iverilog -g2012 -DWAVEFORGE_TAGS -s spacecraft_ctrl_tb -o "$out/sim.vvp" "$rtl"/*.sv "$tb"
vvp "$out/sim.vvp" "+rf_wave=$out/run.vcd"
dotnet "$cli" wave-check "$tb" "$out/run.vcd" "$out/report.json"
Cli study "$out/run.vcd" tags - "$tb" 0 "1 transaction"
Cli study "$out/run.vcd" tags - "$tb" 0 "1 checkpoint"
```

1. Check the simulator summary for 54 passing comparisons. Confirm the report records 54 passing assertions, 59 completed transactions, no unmatched ends and no open requests.
2. Locate the first AXI4-Lite read in the transaction view. In the reference Icarus run the read took 60,000 ticks at 1 ps per tick, or 60 ns. The following write took 70 ns. Look at the response ready signal to see where the extra time went. Transaction numbers repeat across independent scopes.
3. Find checkpoint 15 in the FLIGHT_CTRL channel. It marks restored triplicate agreement. Compare the subsequent read with the expected value before concluding that the contents survived the fault.
4. Review `unhitBins` in the report. Use each available source reference to find its declaration. Decide whether the goal needs new stimulus or represents an operation you deliberately exclude.

For the smaller GPIO example, event conventions and scope limits, see the [simulation manual](../docs/engineering/pages/out-tb.md).
