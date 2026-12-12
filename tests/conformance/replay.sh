# Replay fresh RegForge output, with a separate executable for each DUT.
set -eu
test -d tests/conformance
tests="$PWD/tests/conformance"
test -d "$1"
cd "$1"
test -d rtl/vhdl
test -s spacewire.txt
test -s transactions.txt
iverilog -Wall -g2012 -s contract -o oracle.vvp "rtl/minimal_gpio_regblock.sv" "$tests/contract.sv"
vvp oracle.vvp
iverilog -Wall -g2012 -s contract -Pcontract.DUT=1 -o space.vvp "rtl/spacewire_dsp_hardening_prims.sv" "rtl/spacewire_dsp_regblock.sv" "$tests/contract.sv"
vvp space.vvp
test -s events.txt
iverilog -Wall -g2012 -s contract -Pcontract.DUT=2 -o events.vvp rtl/masked_events_regblock.sv "$tests/contract.sv"
vvp events.vvp
# Isolate analysis even when replaying into a directory with an older work library.
work=$(mktemp -d ./ghdl.XXXXXXXX)
test -d "$work"
ghdl -a --std=08 --workdir="$work" rtl/vhdl/masked_events_regblock.vhd "rtl/vhdl/spacewire_dsp_regblock.vhd" "rtl/vhdl/minimal_gpio_regblock.vhd" "$tests/contract.vhd"
ghdl -r --std=08 --workdir="$work" contract --assert-level=error
ghdl -r --std=08 --workdir="$work" contract -gfixture=1 -gtrace_name=spacewire.txt -gtotal=8215 --assert-level=error
ghdl -r --std=08 --workdir="$work" contract -gfixture=2 -gtrace_name=events.txt -gtotal=1025 --assert-level=error
