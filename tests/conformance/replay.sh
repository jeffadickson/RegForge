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

# Require independently compiled fault copies to fail on the first reference
# transaction. Distinguish simulator/compilation errors from detected mismatches.
fault=$(mktemp -d ./backend-fault.XXXXXXXX)
test -d "$fault"
sed "s/assign req_ready = 1'b1;/assign req_ready = 1'b0;/" rtl/minimal_gpio_regblock.sv > "$fault/gpio.sv"
sed "s/req_ready <= '1';/req_ready <= '0';/" rtl/vhdl/minimal_gpio_regblock.vhd > "$fault/gpio.vhd"
iverilog -Wall -g2012 -s contract -o "$fault/replay.vvp" "$fault/gpio.sv" "$tests/contract.sv"
if vvp "$fault/replay.vvp" > "$fault/verilog.log" 2>&1; then
    echo "SystemVerilog dropped-ready fault escaped" >&2
    exit 1
fi
grep -F 'row 1 addr=' "$fault/verilog.log"
ghdl -a --std=08 --workdir="$fault" rtl/vhdl/masked_events_regblock.vhd rtl/vhdl/spacewire_dsp_regblock.vhd "$fault/gpio.vhd" "$tests/contract.vhd"
if ghdl -r --std=08 --workdir="$fault" contract --assert-level=error > "$fault/vhdl.log" 2>&1; then
    echo "VHDL dropped-ready fault escaped" >&2
    exit 1
fi
grep -F 'row 1 addr=' "$fault/vhdl.log"
# Disconnect a physical output while preserving the correct bus readback.
sed "s/assign gpio_dir_dir_o = .*;/assign gpio_dir_dir_o = 16'b0;/" rtl/minimal_gpio_regblock.sv > "$fault/pin.sv"
sed "s/gpio_dir_dir_o <= .*;/gpio_dir_dir_o <= (others => '0');/" rtl/vhdl/minimal_gpio_regblock.vhd > "$fault/pin.vhd"
iverilog -Wall -g2012 -s contract -o "$fault/pin.vvp" "$fault/pin.sv" "$tests/contract.sv"
if vvp "$fault/pin.vvp" > "$fault/pin.log" 2>&1; then exit 1; fi
grep -F 'pin mismatch row 1 ' "$fault/pin.log"
pins=$(mktemp -d ./pin-fault.XXXXXXXX)
test -d "$pins"
ghdl -a --std=08 --workdir="$pins" rtl/vhdl/masked_events_regblock.vhd rtl/vhdl/spacewire_dsp_regblock.vhd "$fault/pin.vhd" "$tests/contract.vhd"
if ghdl -r --std=08 --workdir="$pins" contract --assert-level=error > "$pins/pin.log" 2>&1; then exit 1; fi
grep -E 'pin mismatch row 1$' "$pins/pin.log"
# Disconnect only the physical route output. Bus reads must still be correct.
route=$(mktemp -d ./route-fault.XXXXXXXX)
test -d "$route"
sed "s/assign route_key_key_word_o = .*;/assign route_key_key_word_o = 32'b0;/" rtl/spacewire_dsp_regblock.sv > "$route/route.sv"
grep -Fq "assign route_key_key_word_o = 32'b0;" "$route/route.sv"
iverilog -Wall -g2012 -s contract -Pcontract.DUT=1 -o "$route/route.vvp" rtl/spacewire_dsp_hardening_prims.sv "$route/route.sv" "$tests/contract.sv"
if vvp "$route/route.vvp" > "$route/sv.log" 2>&1; then exit 1; fi
grep -F 'SpaceWire pin mismatch row 1 ' "$route/sv.log"
sed "s/route_key_key_word_o <= reg_route_key_q(31 downto 0);/route_key_key_word_o <= (others => '0');/" rtl/vhdl/spacewire_dsp_regblock.vhd > "$route/route.vhd"
grep -Fq "route_key_key_word_o <= (others => '0');" "$route/route.vhd"
ghdl -a --std=08 --workdir="$route" rtl/vhdl/masked_events_regblock.vhd "$route/route.vhd" rtl/vhdl/minimal_gpio_regblock.vhd "$tests/contract.vhd"
if ghdl -r --std=08 --workdir="$route" contract -gfixture=1 -gtrace_name=spacewire.txt -gtotal=8215 --assert-level=error > "$route/vhdl.log" 2>&1; then exit 1; fi
grep -E 'SpaceWire pin mismatch row 1$' "$route/vhdl.log"
echo "Behavioral replay covers SystemVerilog and VHDL. Chisel, SpinalHDL, Amaranth and Clash are wrappers. See HdlBindingTests for interface checks only."
