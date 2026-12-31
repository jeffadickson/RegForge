# Hardware qualification checks

## Protocol traces

A network-enabled design emits `<name>_network_checks.sv` for simulation. Instantiate `rf_<name>_network_checks` on the native master pins and a `rf_<name>_<protocol>_checks` instance at each external master interface. Use the bridge signal names on each monitor and wire them to the corresponding `bus0_`, `bus1_` or other system bus slice. Do not add these procedural checks to synthesis inputs.

The native monitor tracks accepted tags in order, checks queue bounds and checks that a stalled request or reply stays stable. The AXI-Lite monitor matches separate write address and data acceptances, read ownership and stalled responses. The APB4 monitor checks setup, extended enable and error completion. Wishbone checks active-cycle termination, held payload and mutually exclusive ACK and ERR. AHB-Lite checks outstanding ownership and two-cycle errors. Avalon-MM checks direction and outstanding ownership of each response. These checks target the generated CSR profiles. They do not certify complete standard conformance.

`SocNetworkTests` runs the positive traces in `network_test.sv` and `bridge_test.sv` and repeats each profile with `+BAD_TRACE`. A negative probe must fail and print the matching `RF_PROTOCOL` assertion. A compilation error cannot count as detection. The tests include system reset during a pending transfer, independent request and response delays, contention, reserved or hidden addresses and byte strobes.

## Shared HDL reference

Build the Release CLI. From the repository root, run `pwsh -File scripts/check_conformance.ps1 -Results <empty-results-directory>` with WSL Ubuntu 24.04 on Windows or native Linux tools. It generates F# oracles for GPIO, big-endian SpaceWire and masked events, then runs independent SystemVerilog and VHDL simulations using the same rows. The replay also compiles private faulty copies that drop request ready. Each must fail on the first expected response. This is finite trace equivalence. Clock crossings, all possible backpressure schedules and complete state-space equivalence remain outside the comparison.

Chisel, SpinalHDL, Amaranth and Clash wrap the existing SystemVerilog module. `HdlBindingTests` checks request and response widths, directions and the module reference for the common GPIO fixture. Clash discards ready and therefore depends on the underlying always-ready register core. These checks do not elaborate the Scala, Python or Haskell wrappers, test hardware-side port completeness or qualify independent behavior for those languages.

## What the comparisons establish

| Observation | SystemVerilog | VHDL |
| --- | --- | --- |
| Direct requests, successful reads and reported errors | Shared GPIO, SpaceWire and masked-event traces | Same F# traces |
| GPIO pins and bus | Pairwise induction after reset and independent replay | Same comparison |
| Masked event state and responses | Induction against a per-bit model | Same model |
| SpaceWire control pins and lock progress | Induction against a bus-order model | Same model |
| SpaceWire route output | Shared replay plus fault injection | Shared replay of normal operation |
| SpaceWire SECDED correction and scrub | All one- and two-bit flips of one reset codeword | No matching SECDED primitive |
| AXI4-Lite, dual-clock AXI4-Lite, APB4 and the RISC bridge | Four adapter traces with a common request model | No matching adapter in this comparison |

The induction checks compare sampled two-state behavior. Replay does not establish general equivalence for FIFOs, indirect storage, CDC, interrupts, diagnostic counters, every bus timing or other register maps. Adapter simulation checks the scheduled clock edges and stalls. It cannot measure metastability. A passing wrapper interface test cannot substitute for native language elaboration.

## Third-party consumers

Generate an input with `regforge generate examples/03_minimal_direct.rfg --emit verilog,json -o build/gpio`. Run `dotnet run --file scripts/CheckHardware.cs -- consumers <generated-minimal_gpio-directory> <empty-results-directory>` from the repository root. Supply the directory containing `rtl` and `config`. The script verifies tool revisions before analyzing the exact same RTL with Slang and Yosys. It compares the elaborated port directions and widths with the emitted register manifest. It also compares Slang's evaluated local address constants with register byte offsets. The negative pass intentionally widens the request address and changes GPIO_DIR's offset in a scratch copy. The tools must still accept that syntactically legal design, and the comparison must detect the two port mismatches and the evaluated address mismatch. Keep JSON, stdout and stderr from every invocation. These checks cover this GPIO fixture and these consumers. IP-XACT, SVD, vendor tools and other register blocks need their own evidence.

## FPGA regression checkpoint

Use `dotnet run --file scripts/CheckHardware.cs -- timing <generated-minimal_gpio-directory> <empty-results-directory>`. Run the script separately for the two modes and preserve their distinct output directories. The pinned [Yosys](https://github.com/YosysHQ/yosys) revision 9e75a4385 maps the example with `synth_ice40 -noabc`. The built-in LUT mapper avoids an extra ABC tool dependency for this checkpoint. [nextpnr-ice40](https://github.com/YosysHQ/nextpnr) 0.11.1-144-g2b232794 targets HX8K CT256 with the checked placement fixture, seed 9701, one thread and a 30 MHz clock constraint. Results use occupied ICESTORM_LC cells and the estimated maximum frequency of the single registered clock domain.

The script calculates SHA-256 over UTF-8 fixture text after normalizing line endings to LF. It rejects changes to the checkpoint or pin assignment before synthesis. It reports a changed DUT digest and still measures the new design against the accepted limits. Each command log retains the raw RTL hash.

The baseline from the example and `gpio_checkpoint.sv` is 232 cells and 188.822 MHz. The checkpoint retains the register bus and hardware IO and folds telemetry into a parity bit. A controlled 128-bit accumulator changed the result to 359 cells and 48.149 MHz. Both results meet the 30 MHz timing constraint. The relative regression check rejects cell increases above 5 percent or a frequency drop greater than 10 percent. It must detect both regressions on the deliberately altered design. Review the raw synthesis log, placement report, tool builds, fixture and input hashes before updating `tests/conformance/ice40-baseline.json`.

The comparison covers synthesis and placement for one fixture. Silicon measurements, board pin assignments and timing sign-off need separate qualification. `tests/conformance/gpio.pcf` is an arbitrary fixed test assignment generated from the package pin identifiers in the [IceStorm 8k-ct256 package table](https://github.com/YosysHQ/icestorm/blob/main/icebox/icebox.py). See the [upstream license](https://github.com/YosysHQ/icestorm/blob/main/COPYING). No third-party implementation is bundled. Do not use this mapping for a physical board.
