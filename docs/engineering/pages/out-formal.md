# Formal contracts

[Manual](index.md) · Verification targets

Pair each assertion with its assumptions, reset sequence, clock and top module. Identify the transaction that makes its guard true. Inspect associated bindings before submitting a proof.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit formal
```

Open [`formal/spacecraft_ctrl_regblock.vfc`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/formal/spacecraft_ctrl_regblock.vfc) in the complete [example 01](design-01.md) bundle. The isolated selection produced 11 files for this input. See the file list below.

- `formal/spacecraft_ctrl_axi4_lite.cameo`
- `formal/spacecraft_ctrl_axi4_lite.vfc`
- `formal/spacecraft_ctrl_hardening.vfc`
- `formal/spacecraft_ctrl_parity_reg.cameo`
- `formal/spacecraft_ctrl_regblock.cameo`
- `formal/spacecraft_ctrl_regblock.vfc`
- `formal/spacecraft_ctrl_secded_reg.cameo`
- `formal/spacecraft_ctrl_shadow_reg.cameo`
- `formal/spacecraft_ctrl_sva_bind.sv`
- `formal/spacecraft_ctrl_tmr_reg.cameo`
- `formal/spacecraft_ctrl.sby`

## Integration check

Save the solver outcome and a reachability result for the guard. Distinguish bounded exploration, an unbounded proof and an inconclusive run. An unreachable antecedent can hide a broken property.

## Prove the GPIO backend comparison

The GPIO proof synthesizes the VHDL-2008 implementation through GHDL and reads the SystemVerilog block in Yosys. A common input vector drives both. After one reset step the reset is held inactive. A registered read qualifier selects response data only for successful reads. The proof checks ready, response valid, error, interrupts and 57 hardware output bits. Yosys simplifies constant state bits before temporal induction. The second run disconnects the direction output and requires an actual counterexample in a short sequence.

This result applies to the sampled two-state GPIO model after reset, with asynchronous reset converted to clocked behavior for analysis. It excludes subcycle glitches, unknowns, timing closure, sideband outputs unique to one language and other designs. Agreement between implementations can miss a shared mistake. The F# reference replay supplies an independent functional check.

## Prove masked event updates

Run the shared conformance check in examples/verification/README.md. For masked_events, each flag has its own enable in the upper half of the word. Clearing bit 0 requires write data 0x00010001 and strobes 0 and 2. With only strobe 0 asserted, the bit keeps its value. A hardware set wins even when the software clear is fully enabled. A read concurrent with a set returns the previous flags.

The proof compares the SystemVerilog and synthesized VHDL against an independent per-bit model. It observes stored state every cycle, including idle and rejected transfers, and checks ready, response valid, error and successful read values. The reset is asserted for the first sampled step and released thereafter. This two-state proof applies to the 16 flags of this direct, 32-bit example. It excludes physical timing, CDC and interrupt routing. Changing the internal register name requires updating the explicit state selection in events_comparison.ys.

In the events-proof directory, proof.log must show induction success. The two negative runs require concrete counterexamples within four steps. The SystemVerilog mutation ignores the mask strobe. The VHDL mutation drops the incoming event on writes. A tool error or inconclusive proof fails the check.

## Prove SpaceWire lock and byte selection

The SpaceWire comparison uses the same direct interface as the replay. The register is big-endian, the bus is little-endian and the field numbers use MSB0. These settings answer different questions. Field 0 is physical bit 31. That bit travels as bus data bit 7, so strobe 0 controls LINK_START. Strobe 1 controls TX_DIV. Strobes 2 and 3 control the high and low bytes of PKT_TAG respectively.

Both implementations must match the independent model on every sampled edge after the first synchronous reset. It checks the lock step and all 27 driven LINK_CTRL bits for arbitrary requests, including idle cycles, unaligned addresses, locked writes and partial writes. This example compares the entire lock key regardless of strobes. A write of bus word 0x52575053 while locked opens it. Any subsequent write to the key address closes it.

Run the shared conformance command in examples/verification/README.md. In spacewire-proof, proof.log records induction. The negative checks require a four-step witness for a swapped strobe in SystemVerilog and a miswired LINK_START in VHDL. The route output, bus responses and status are checked by finite replay. This two-state proof excludes the route storage, ECC recovery, health registers, interrupts and adapter timing.

## Check SpaceWire error recovery in simulation

The [route fault test](https://github.com/jeffadickson/RegForge/blob/main/tests/conformance/route_ecc.sv) checks the original 39-bit stored codeword, the corrected physical value, the byte-swapped read, the error flag and the scrub pulse. The 39 single and 741 double faults cover every position for the reset word with no concurrent write. The test mutates the repair assignment in a scratch copy so a corrected bus response alone cannot pass.

This finite simulation supplements the lock proof. The VHDL implementation has ordinary route storage. It shares the fault-free transactions only. The dual-clock adapter is also checked separately in SystemVerilog. See the [comparison table](https://github.com/jeffadickson/RegForge/blob/main/docs/HDL_CHECKS.md) for language-specific limits.

## Compiler reference

- CLI spellings include `formal`, `vfc`, `sva`. In C# select `EmitTargets.Formal`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/FormalContractGenerator.cs) and [draft contract RF-EMIT-FORMAL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
