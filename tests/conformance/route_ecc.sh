# Only the SystemVerilog implementation contains the SECDED primitive.
set -eu
test -d tests/conformance
bench="$PWD/tests/conformance/route_ecc.sv"
test -d "$1/rtl"
cd "$1"
work=$(mktemp -d ./route-ecc.XXXXXXXX)
test -d "$work"
compile() {
    iverilog -Wall -g2012 -s route_ecc -o "$work/run.vvp" "$1" rtl/spacewire_dsp_regblock.sv "$bench"
}
source=rtl/spacewire_dsp_hardening_prims.sv
compile "$source"
vvp "$work/run.vvp" > "$work/good.log" || { cat "$work/good.log"; exit 1; }
grep -F 'SpaceWire SECDED passed 39 single and 741 double faults' "$work/good.log"

# Suppress data repair while keeping the pulse and corrected output.
# A read-only checker would miss the persistent corruption.
sed 's/data_q *<= data_corr;/data_q <= data_q;/' "$source" > "$work/broken.sv"
compile "$work/broken.sv"
if vvp "$work/run.vvp" > "$work/bad.log" 2>&1; then exit 1; fi
grep -F 'route storage failed mask=0000000001' "$work/bad.log"
