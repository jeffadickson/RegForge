# Use only freshly compiled probe RTL. The four simulations have independent state.
set -eu
test -d tests/conformance
bench="$PWD/tests/conformance/adapters.sv"
test -d "$1"
cd "$1"
test -d rtl
test -s adapters.txt
for mode in 0 1 2 3; do
    iverilog -Wall -g2012 -s adapters -Padapters.MODE="$mode" -o "adapter$mode.vvp" rtl/adapter_probe_*.sv "$bench"
    vvp "adapter$mode.vvp"
done

# AMBA IHI 0022H A3.2. Check all eight AXI output ports after lowering
# processes. Walk input cones only through combinational cells. A register
# terminates the walk, including for the bridge with separate clocks.
for top in adapter_probe_axi4_lite adapter_probe_axi4_lite_cdc adapter_probe_axi_to_risc; do
    yosys -q -p "read_verilog -sv rtl/adapter_probe_*.sv; hierarchy -check -top $top; proc; flatten; opt; check -assert; select -assert-count 8 $top/o:s_axi_*; select -assert-none $top/o:s_axi_* %cie* $top/i:* %i"
    echo "$top: checked eight AXI output cones"
done
