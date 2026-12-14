# UVM register model

[Manual](index.md) · Verification targets

Connect the register model to a bus adapter and set the map base to the system instance address. Match byte addressing and reset values before starting a predictor.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit uvm
```

Open [`uvm/spacecraft_ctrl_uvm_ral.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/uvm/spacecraft_ctrl_uvm_ral.sv) in the complete [example 01](design-01.md) bundle. The isolated selection produced 1 file for this input.

## Integration check

Exercise a hardware-updated field and compare the mirror with an observed bus read. A mirror mismatch can arise from a missing monitor event or a volatile field. Check both before changing RTL.

## Hierarchical RAL and functional coverage

Generate the nested smoke example with `regforge soc examples/uvm/rack.soc.rfg -o build/uvm`. The file `soc/rack_uvm_ral.sv` defines leaf packages followed by `rf_rack_ral_pkg::rf_rack_root`. Construct the root, call `build()` and then `reset()`. The root owns the physical byte map. Each group attaches its immediate children at offsets relative to that group. The root attaches its children at absolute byte addresses and calls `lock_model()` once after building all descendants. Master-specific address views are separate from this map.

The first and second `CONTROL` registers are at 0x1204 and 0x1304. Each `GAIN` field resets to 0x5A. Each RAM has eight 32-bit words beginning at 0x1240 or 0x1340. The example checks RAM geometry only. Accesses in arbitrary designs can require adapter-specific handling of side effects, aliases, guards, indexed selectors, nonstandard stride or shadow sequences. The model does not implement those sequences itself.

The generated per-instance covergroups record successful register operations and zero versus nonzero values. Read/write fields cross those bins with direction. This tracks transaction coverage. It excludes hardware toggles and HDL line coverage. The verification fixture uses the frontdoor interface to read, write, and reread the two independent registers, then deliberately corrupts the second reset read. The check requires both a clean run with per-instance coverage and a negative run with the expected readback failure.

For an existing licensed Questa installation and an existing Accellera [UVM 1800.2-2020.3.1](https://github.com/accellera-official/uvm-core/releases/tag/2020.3.1) source tree, run `dotnet run --file scripts/CheckUvm.cs -- <Release-CLI-DLL> <empty-results-directory> <UVM-source-root>` from the repository root. Keep the simulator logs and `normal.ucdb`. A missing simulator, compile failure or missing coverage database leaves the execution requirement open. A structural map check alone cannot qualify a UVM run.

### Running on Windows with Vivado 2026.1

The alternative XSim gate uses the precompiled UVM 1.2 library included with
Vivado. Run the following from the repository root after the Release build. Set
`XILINX_VIVADO` to the Vivado product directory that contains `bin`, `lib`,
`tps` and `data`. Keep the RegForge audit tools on PATH.

```powershell
$root = $env:CODEX_ARTIFACT_ROOT
$vivado = $env:XILINX_VIVADO
$bin = 'src/RegForge.Cli/bin/Release/net11.0'
foreach ($dir in @($root, $vivado, $bin, 'scripts', 'examples/uvm', 'tests/rtl_verify')) {
    if (!$dir -or !(Test-Path -LiteralPath $dir -PathType Container)) { throw "Missing directory $dir" }
}
$out = Join-Path $root ('RegForge-uvm-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
$cli = Join-Path $bin 'regforge.dll'
dotnet run --file scripts/CheckUvmXsim.cs -- $cli $out $vivado
if ($LASTEXITCODE) { throw 'Check simulator and coverage logs in the output directory.' }
```

The single frontdoor sequence owns this bus. It enables automatic prediction
on the root map so each successful transaction updates the mirror and invokes
the generated register's sampling method. Designs with an external predictor
should avoid predicting each transaction twice. The XSim build defines
`RF_UVM12` for the older register item API. The Questa build uses IEEE accessors.

Inspect `normal.log` for four reads, two writes and 100% functional coverage on
each lane. Each GAIN field has zero and nonzero bins crossed with read and write
direction. `injected.log` must report `RF_READBACK` on the second reset read. The
gate checks the live per-instance covergroup results and saves XSim's native
`xsim.covdb/normal` database separately from the injected run. The optional
XCRG report converter is outside this gate and can require an additional
license.

## Compiler reference

- CLI spellings include `uvm`, `ral`. In C# select `EmitTargets.UvmRal`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Software/EcosystemGenerators.cs) and [draft contract RF-EMIT-UVMRAL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
