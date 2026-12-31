# Compare the protected link controls after the synchronous reset edge.
set -eu
test -d tests/conformance
test -d "$1/rtl/vhdl"
work=$(mktemp -d "$1/spacewire-proof.XXXXXXXX")
test -d "$work"
cp tests/conformance/spacewire_comparison.* "$work/"
cp "$1/rtl/spacewire_dsp_hardening_prims.sv" "$work/primitives.sv"
cp "$1/rtl/spacewire_dsp_regblock.sv" "$work/source.sv"
cp "$1/rtl/vhdl/spacewire_dsp_regblock.vhd" "$work/source.vhd"
cd "$work"
synthesize() {
    ghdl --synth --std=08 --out=verilog "$1" -e spacewire_dsp_regblock > translated.v
}
compare() {
    # Step one precedes the first synchronous reset update.
    yosys -p "script spacewire_comparison.ys; sat -set rst_n 1 -set-at 1 rst_n 0 -prove mismatch 0 -show-inputs -show-outputs $2" > "$1" 2>&1 ||
        { tail -25 "$1"; exit 1; }
}
synthesize source.vhd
compare proof.log '-seq 2 -tempinduct -maxsteps 5 -verify'
grep -F 'Induction step proven: SUCCESS!' proof.log

# Scratch mutations must produce actual witnesses after reset.
cp source.sv original.sv
sed 's/wstrb_int\[3\] = req_wstrb\[0\]/wstrb_int[3] = req_wstrb[3]/' original.sv > source.sv
compare strobe.log '-seq 4 -falsify'
grep -F 'SAT proof finished - model found: FAIL!' strobe.log
cp original.sv source.sv
sed 's/link_ctrl_link_start_o <= reg_link_ctrl_q(31)/link_ctrl_link_start_o <= reg_link_ctrl_q(29)/' source.vhd > wrong_pin.vhd
synthesize wrong_pin.vhd
compare pin.log '-seq 4 -falsify'
grep -F 'SAT proof finished - model found: FAIL!' pin.log
