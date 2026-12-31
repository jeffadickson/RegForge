# Compare both generated backends with a bit-level reference after reset.
# The caller supplies the fresh conformance output directory.
set -eu
test -d "$1/rtl/vhdl"
test -d tests/conformance
work=$(mktemp -d "$1/events-proof.XXXXXXXX")
test -d "$work"
cp tests/conformance/events_comparison.sv tests/conformance/events_comparison.ys "$work/"
cp "$1/rtl/masked_events_regblock.sv" "$work/source.sv"
ghdl --synth --std=08 --out=verilog "$1/rtl/vhdl/masked_events_regblock.vhd" -e masked_events_regblock > "$work/translated.v"
cd "$work"
check_model() {
    log=$1
    options=$2
    yosys -p "script events_comparison.ys; sat -set rst_n 1 -set-at 1 rst_n 0 -prove mismatch 0 -show-inputs -show-outputs $options" > "$log" 2>&1 ||
        { tail -25 "$log"; exit 1; }
}
check_model proof.log '-seq 2 -tempinduct -maxsteps 5 -verify'
grep -F 'Induction step proven: SUCCESS!' proof.log

# Two independent faults. Require a concrete mismatch after reset in each
# case, never accept a compiler error or an inconclusive induction result.
cp source.sv original.sv
sed 's/wdata_int\[31:16\] \& wmask\[31:16\]/wdata_int[31:16]/' original.sv > source.sv
check_model strobe.log '-seq 4 -falsify'
grep -F 'SAT proof finished - model found: FAIL!' strobe.log
cp original.sv source.sv
sed 's/v_next(15 downto 0) or status_flags_set_i/v_next(15 downto 0)/' ../rtl/vhdl/masked_events_regblock.vhd > dropped.vhd
ghdl --synth --std=08 --out=verilog dropped.vhd -e masked_events_regblock > translated.v
check_model priority.log '-seq 4 -falsify'
grep -F 'SAT proof finished - model found: FAIL!' priority.log
