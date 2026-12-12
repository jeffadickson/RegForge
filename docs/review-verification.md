# RegForge review verification, 2026-12-12

[Seven requirements and test mappings](review.sdoc) cover GitHub issues 1–7. Base revision `b5b1eaae573b6439e3caca0a24d614236ff0d0d4`. The implementation uses the existing register model, CRC-32, JSON, Cameo and xUnit dependencies. Integer window checks use subtraction and division to avoid overflow. The tests use an independent UInt128 sum.

## Reproductions and results

- The initial 17 regression cases on the original production code gave 16 failures and one pass (duplicate raw coordinates). The original 32-test suite had passed. The final Release run passed 56 of 56 with no skips.
- In a copy of `examples/11_cameo_script_phased_array.cameo`, replace `2048:25.0` with `2048:50.0` and compare original to copy using `regforge diff` with `--md`. Baseline returned 0 with the same CRC. Fixed CLI returned 3 with one breaking change, CRC F7498B30 to 2660E94E.
- Compose two copies of `examples/03_minimal_direct.rfg` using `regforge soc` with byte base/size pairs (0,4) and (4,16). Baseline emitted both A.GPIO_DIR and B.GPIO_OUT at address 4. Fixed CLI returned 2 with SOC005 for A.GPIO_DIR, A.GPIO_IN and A.PWM_CFG. The supplied three-peripheral manifest composed successfully.
- The Cameo runtime executed generated scripts against a simulated 32-bit bus. Bad magic and bad CRC each yielded an error with zero writes. Normal and failed readback each produced the write sequence ABCD0800, ABCD0123 from initial ABCD0123. No physical device or embedded VM was exercised. Restoration assumes exclusive access and successful bus operations.
- Seed 121226 covers 64 ordered and malformed curve pairs. Seed 71212 covers 48 address windows near the unsigned 64-bit limit. Five malformed CSV cases, single points, duplicates, NaN, infinity and nonmonotonic curves are covered. These are bounded checks.

## Scope and reproduction

Windows, .NET SDK 11.0.100, xUnit 2.9.3, Coverlet collector 10.1.1 and StrictDoc 0.33.1. The collector was supplied from the local NuGet cache. From the checkout root with the indicated tools installed, use a fresh existing results directory in `$a`.

```powershell
if (!(Test-Path -LiteralPath $a -PathType Container)) { throw 'Missing results directory' }
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Run from the checkout root' }
$adapter=Join-Path $env:USERPROFILE '.nuget\packages\coverlet.collector\10.1.1\build\net8.0'
if(!(Test-Path -LiteralPath $adapter -PathType Container)){throw 'adapter'}
dotnet test tests/RegForge.Tests -c Release --no-restore --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*'
if (!(Test-Path -LiteralPath 'docs' -PathType Container)) { throw 'Missing docs directory' }
strictdoc export docs/review.sdoc --formats html --output-dir "$a\requirements" --no-parallelization
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Missing scripts directory' }
.\scripts\verify_all.ps1
```

Coverlet measured 11,306/12,259 lines (92.22%) and 5,372/7,457 branches (72.03%) across RegForge.Core and RegForge.Cameo. The CLI, HSE, external dependencies and generated artifacts are excluded from those percentages.

| Class | Lines | Branches |
| --- | ---: | ---: |
| CameoEmbedGenerator | 100% | 94.23% |
| SocComposer | 97.81% | 87.50% |
| SpecDiffAnalyzer | 65.33% | 56.75% |
| DesignRuleChecker | 88.70% | 83.80% |
| FieldDef | 100% | 69.04% |
| RegForgeScriptBuilder | 77.05% | 49.86% |

Tested Git blob IDs

```
42eda11ffca0f733980ba4249466e5a49779a741  src/RegForge.Cameo/CameoRegScriptHost.cs
648e2a6e1564bfb7dd359aa4e101c2db98a9aaf9  src/RegForge.Core/Analysis/SocComposer.cs
2fb6e18d0de00e7d6d28826f000450a456df2fa9  src/RegForge.Core/Analysis/SpecDiffAnalyzer.cs
afce5f34dcbf051c3746f91b69f5a9afd6ef6503  src/RegForge.Core/Generators/Software/CameoEmbedGenerator.cs
50812d9f4887e8c6af14cb26e634e3d73b71640f  src/RegForge.Core/Model/RegModel.cs
e376ac822a07a50074a58c1aa6fd200c6cfb47b2  src/RegForge.Core/Validation/DesignRuleChecker.cs
dc53317ad64dadd101d23df6d5c355714ebca1d0  tests/RegForge.Tests/ReviewRegressionTests.cs
```

## Repository gates

The repository verification script reached all eight gates and the SharpTestBench compile check. It regenerated 11 examples. The SoC manifest was also composed into the checked-in example directory. The generated changes include CRC values across targets and updated bring-up scripts.

- SystemVerilog simulation passed 381 generated checks and 1,194 directed checks, GHDL passed 53 checks, and all eight multi-HDL co-simulations passed.
- VeloFormal reported 10 PROVED, 20 REACHED and 38 NON-VACUOUS entries for existing contracts. These results do not prove the new compiler behavior.
- The Python suite passed 11 tests. The generated C# physical suites passed 40 checks. C99, C++20 static-allocation checks, Rust compilation, Verilator lint and Yosys checks completed.
- The run was not warning-free. Five CS1591 warnings came from the external Cameo dependency. GHDL reported a time-zero numeric_std metavalue and Yosys reported two sync_pipe memory replacements. No changes to third-party code or warning settings were made.

## Focused mutation test

Stryker.NET 5.2.0 killed 19 of 20 selected mutants (95%). The sole survivor, ID 560, changes `delta > 0` to `delta >= 0` at DesignRuleChecker.cs line 314. It is equivalent by inspection because the preceding condition already rejects zero, including negative zero. Retain the measured score. Of 1,535 generated candidates, 80 failed compilation and 1,435 were filtered out.

The first whole-project attempt failed framework detection. The explicit net11.0 retry generated 22,412 candidates and was stopped during slow rollback of unrelated compilation failures. An isolated Debug project used unchanged copies of the five Core files listed above plus the GeneratedFile record from RegForgePipeline.cs, targeting net11.0 with nullable and implicit usings enabled. Its xUnit project used the same test package versions, referenced the built Cameo.Language and Cameo.Runtime assemblies and ran the 19 regression cases outside the CSV frontend. All 19 passed before mutation. The CSV frontend was covered in the full Release suite only. The first line-number filter selected zero mutants. Use character offsets with the tested Windows checkout, recalculating for different line endings. From the isolated test project with the results directory checked as above, the successful invocation was

```powershell
dotnet stryker -p Core.csproj -c 2 --target-framework net11.0 -m "**/SocComposer.cs{4153..4226}" -m "**/SpecDiffAnalyzer.cs{6030..6067}" -m "**/DesignRuleChecker.cs{18002..18106}" -m "**/CameoEmbedGenerator.cs{1458..1551}" -r Json -r ClearText -O "$a\spans"
```

## Linux overlap fixture correction

[GitHub Actions run 17](https://github.com/jeffadickson/RegForge/actions/runs/49031146889) on 8cb2468 passed 55 tests and failed the existing SoC overlap fixture. A literal backslash caused SOC002 on Linux before the intended SOC003 assertion. The corrected fixture uses Path.Combine and System.Text.Json on each platform. It retains the overlap assertion. Tested ProductionSuiteTests.cs Git blob 7fe157a444c7b5b12f2674de80e31e7e44c10fc5.

The subsequent Windows run passed all 56 tests with no skips. Repeating the same Coverlet invocation with --no-build in place of --no-restore measured 11,306/12,259 lines (92.22%) and 5,374/7,457 branches (72.06%). This follow-up only changes the fixture and documentation. The focused mutation results above apply to the unchanged production files.

## UART portability during CI verification

[GitHub Actions run 18](https://github.com/jeffadickson/RegForge/actions/runs/49031423388) passed all 56 .NET tests and stopped when Icarus 12 vvp crashed in the directed UART bench. WSL Ubuntu 24.04 with Icarus 12 reproduced exit 139. Changing only the lifetime of xfer_rfgp fixed the crash. Its calls are serialized and already share packet arrays. The forked send and receive branches retain separate counters and concurrency.

Verilator 5.020 also diagnosed BLKANDNBLK for tx_total and tx_idx in the UART top. The frame builder now schedules these two registers with the transition to P_TX_SEND. Their next consumer runs on the next clock. Seven regenerated UART files differ only in these two assignments. WSL lint passed for both spacecraft_ctrl_top and spacecraft_ctrl_axi4_lite. The directed UART test passed all nine checks in three consecutive runs on final RTL. The repository verification script passed all eight gates again. Repeating Coverlet with --no-build passed 56 tests, 0 failed, 0 skipped, with 11,306/12,259 lines and 5,372/7,457 branches in the same two assemblies. The Stryker subset excludes the UART generator.

Tested Git blobs

```
d9fd265d4872e131f8ca9db5c8e61e712b635bde src/RegForge.Core/Generators/Rtl/UartDebugGenerator.cs
33d5cebf76ed7ebec884888fe6233f44e54aa227 tests/RegForge.Tests/RegForgeTests.cs
718e03b06a0e6e9b8352a84641b012b9135c4d55 tests/rtl_verify/tb_directed_uart_rfgp_and_arbiter.sv
```

Additional checks from the repository root under WSL Bash

```bash
set -eu; ulimit -c 0; test -d /tmp; d=$(mktemp -d /tmp/rf-final.XXXXXXXX); test -d "$d"; echo "$d"; test -d tests/rtl_verify; rtl=examples/output/spacecraft_ctrl/rtl; test -d "$rtl"; tb=tests/rtl_verify/tb_directed_uart_rfgp_and_arbiter.sv
grep 'tx_total <=' "$rtl/spacecraft_ctrl_uart_bridge.sv"
files=( "$rtl"/spacecraft_ctrl_{hardening_prims,cdc_prims,regblock,uart_bridge,top}.sv )
iverilog -g2012 -Wall -o "$d/test.vvp" "${files[@]}" "$tb"
for i in 1 2 3; do vvp "$d/test.vvp"; done
verilator --lint-only --top-module spacecraft_ctrl_top "${files[@]}"
verilator --lint-only --top-module spacecraft_ctrl_axi4_lite "$rtl"/spacecraft_ctrl_{hardening_prims,cdc_prims,regblock,axi4_lite}.sv
yosys -V
yosys -q -p "read_verilog -sv ${files[*]}; hierarchy -check -top spacecraft_ctrl_top; proc; opt; check -assert"
```
