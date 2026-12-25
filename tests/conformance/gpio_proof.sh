# Compare the public synchronous observations after a common reset.
# Run from the checkout root. The caller supplies a fresh work directory.
set -eu
test -d "$1"
test -d tests/conformance
test -d "$1/rtl/vhdl"
proof=$(mktemp -d "$1/gpio-proof.XXXXXXXX")
test -d "$proof"
cp tests/conformance/comparison.sv tests/conformance/comparison.ys "$proof/"
cp "$1/rtl/minimal_gpio_regblock.sv" "$proof/source.sv"
ghdl --synth --std=08 --out=verilog "$1/rtl/vhdl/minimal_gpio_regblock.vhd" -e minimal_gpio_regblock > "$proof/netlist.v"
cd "$proof"
sed 's/^module minimal_gpio_regblock/module minimal_gpio_regblock_vhdl/' netlist.v > translated.v
yosys -s comparison.ys > proof.log 2>&1 || { tail -25 proof.log; exit 1; }
grep -F 'Induction step proven: SUCCESS!' proof.log

# Require a reachable counterexample in the base case. An induction failure
# alone could reflect a weak invariant. A synthesis error is never a witness.
sed "s/assign gpio_dir_dir_o = .*;/assign gpio_dir_dir_o = 16'b0;/" source.sv > broken.sv
sed 's/source.sv/broken.sv/;s/-seq 2 -tempinduct -maxsteps 5/-seq 3/;s/ -verify / -falsify /' comparison.ys > broken.ys
yosys -s broken.ys > broken.log 2>&1 || { tail -25 broken.log; exit 1; }
grep -F 'SAT proof finished - model found: FAIL!' broken.log
