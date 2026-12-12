# Replay checked-in generated artifacts or a separately regenerated checkout.
set -eu
test -d tests/conformance
test -d examples/output/minimal_gpio/rtl/vhdl
test -d "$1"
base=$PWD
rtl="$base/examples/output/minimal_gpio/rtl"
tests="$base/tests/conformance"
cd "$1"
test -s transactions.txt
iverilog -Wall -g2012 -s contract -o oracle.vvp "$rtl/minimal_gpio_regblock.sv" "$tests/contract.sv"
vvp oracle.vvp
ghdl -a --std=08 "$rtl/vhdl/minimal_gpio_regblock.vhd" "$tests/contract.vhd"
ghdl -r --std=08 contract --assert-level=error
