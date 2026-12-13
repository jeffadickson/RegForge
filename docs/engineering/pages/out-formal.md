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

## Compiler reference

- CLI spellings include `formal`, `vfc`, `sva`. In C# select `EmitTargets.Formal`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/FormalContractGenerator.cs) and [draft contract RF-EMIT-FORMAL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
