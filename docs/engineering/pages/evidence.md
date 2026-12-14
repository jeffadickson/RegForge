# Verification evidence

## Group placement verification

RF-PACK-GROUPS is Draft. The Windows checks used .NET SDK 11.0.101 on source tree `5f0cbdd51caf00466b2a7446b2bc4c3c0b07ac91` based on cf73ecf before this evidence entry. The existing native solver and Z3 cross-check were extended. No new package is required. Physical field positions feed the existing register model, so subsequent generation uses the ordinary bus, clock and shadow logic.

- Run the [two group examples](packing.md) from the root. For each source use `dotnet $cli generate $source -o $out --packing-mode verified --emit all` with a distinct output directory and Z3 on PATH. Z3 5.5.0 agreed with the native objectives. The settings manifests had the same SHA-256 digest `3D418997D2C946DD9A1F5166B2CBFF5618E93C0E6D8D3DA6A85EEA481B46FF7A`. Both read-only audits returned two words, six fields and no preferred splits. The verified 8-bit example with widths 5, 5, 3, 3 used two words with one split or three words with the pair held together.
- PackingGroupTests exercises malformed declarations, fast and optimal modes, reserved holes, ABI replay, rule changes and independent AUD102 fault injections for gaps, wrong order, shared exclusive words and avoidable splits. Seed 7419 generated 64 four-field inventories. Each optimum matched an independent enumeration of 256 word assignments. Seed 72961 generated 32 invalid option names, all rejected. These finite checks found no counterexample.
- After a Release build, put the OSS CAD Suite on PATH and use the Coverlet 10.1.1 adapter directory and an existing results directory. Run `dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --filter 'FullyQualifiedName~Packing' --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*'`. All 84 passed with no skips. Reported line/branch coverage was 93.87%/81.35% for NativeSolver, 100%/81.70% for PackingAudit, 97.89%/78.72% for PackingSession and 100%/100% for NativePack. LayoutSolver recorded 2.8%/0% because the external Z3 runs were separate.
- StrictDoc exported both inputs with `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$a/requirements" --no-parallelization`.
- Stryker.NET 5.2.0 ran in an isolated net11.0 Subject project with NativeSolver.cs, LayoutSolver.cs and the packing request records. The sibling xUnit Tests assembly had internal access. The mutation span starts at the exclusive word guard and ends before the move is yielded. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/NativeSolver.cs{$start..$end}" -r Dots -r Json -r ClearText -O $m` with those character offsets from the Tests directory. Probes exercised all eight combinations of ordering, contiguity and exclusivity, a three-member ordered exclusive run with a late pin and reversed pinned positions. Adding the last probe improved detection from 50 to 51 of 56 (91.07%). Five survived — a non-strict comparison after overlap rejection, two changes to an early adjacency check, XOR on disjoint masks and unsigned shift on an unsigned value. These appear redundant under current invariants, without a formal equivalence proof. The isolated build also reported nine compile errors and 520 ignored mutations. This scope excludes the frontends and audit.
- The repository run `./scripts/verify_all.ps1` passed all eight gates including 226 .NET tests (zero failed or skipped) and 11 Python tests. Yosys reported memory-to-register conversion of sync_pipe in the existing watchdog and spacecraft CDC examples. No tracked generated examples changed.

## C# host and serial verification

RF-HSE-SERIAL and RF-HSE-PARITY remain Draft. Based on ea9f123, tested source tree `996e08ece08627457cec1f5868c58cfcd5096108` before this evidence entry. SDK 11.0.101, Windows Release, System.IO.Ports 11.0.0. Python and the existing CI workflow are unchanged.

- The final Windows Release run of `./scripts/verify_all.ps1` passed all eight gates, with 201 .NET tests passed, zero failed or skipped, and all 11 Python tests passed. The generated examples had no tracked differences. DocForge built all 101 chapters.
- HseParityTests covers nine Python scenarios on checked-in maps. These exercise PING, lock sequencing, masked fields, shadow and burst, bad CRC status, mailbox writes, transport decorators and scrub, the StarTracker console, and scaled DAC and temperature conversions. HseAndDecoratorTests checks CRC-16 against 0x29B1 and both word orders. Top3UtilityTranslators checks the three translator fixtures, including hardening, enum and lock declarations.
- Run `dotnet run --project examples/startracker_e2e_demo -c Release` from the root. Two retries recovered across 68 logical requests. The C# simulator CLI on spacecraft_ctrl printed only PING and HEALTH by default. A separate --dump returned 28 rows.
- Linux x64 under WSL passed the private pseudo-terminal scenario. Publish with `dotnet publish tests/RegForge.SerialLoopback -r linux-x64 --self-contained true -c Release --artifacts-path "$a/linuxbuild" -o "$a/pty"` for a verified scratch directory $a and run RegForge.SerialLoopback on Linux. Verified the exact request, noisy reply, timeout, reopen at 9600 baud and disposal. Physical UART, baud accuracy and Windows COM drivers remain unmeasured.
- HseWireTests uses seed 47131 for payload and chunk fuzzing over 133 cases including the maximum 65535-byte payload, every truncated prefix of a short reply and an inflated length. CsCheck 5.0.2 also sampled 128 chunk sizes in 1..128 on one thread. No counterexample was reported. The successful CsCheck seed was not emitted. An initial TCP test timed out waiting for a thread-pool continuation under load. The test now queues the response first and checks request bytes independently.
- For Coverlet Collector 10.1.1 put OSS CAD Suite on PATH. After the Release build set $adapter to the collector build/net8.0 directory and use a verified empty results directory $a. Run `dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --filter 'FullyQualifiedName~Hse|FullyQualifiedName~Top3Utility' --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'`. All 36 passed, none skipped. Hse line/branch coverage was 86.60%/65.34%, RegForgeClient 92.14%/76.92%, RfgpWire and TcpRfgpTransport 100%/100%. SerialRfgpTransport covered 25% of lines on Windows. Its reported 100% branch figure excludes OS behavior. The Linux run is separate. One write-timeout assertion was strengthened after this coverage build.
- Stryker.NET 5.2.0 isolated SerialRfgpTransport.cs with Transport.cs, RfgpProtocol.cs and RegMapManifest.cs copied to a net11.0 Subject project with System.IO.Ports and internal access for Tests. A sibling Tests project referenced Subject and used HseWireTests with the main test package versions. From Tests run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/SerialRfgpTransport.cs" -r Dots -r Json -r ClearText -O $m` with $m the isolated project parent. After strengthening argument, diagnostic and timeout checks, 30 killed, three timed out, six uncovered and one survived (remaining time exactly zero). Stryker reported 82.50% including timeouts. 730 ignored and 36 compilation failures across the isolated build. This is a file-level campaign.
- StrictDoc 0.33.1 exported both documents with `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$a/requirements" --no-parallelization`.

## Mandatory audit verification

RF-AUDIT-GATE, RF-AUDIT-HDL and RF-AUDIT-PUBLISH use the [mandatory audit rules](packing.md). The Windows source tree before evidence edits was `57a6426abb43f9851ce26e9ef38b822633f6e6cc`. The implementation uses C# for the compiler model and independent bit ownership, field placement, interval and consumer checks. This keeps both frontends on a single policy and avoids another runtime dependency. For RTL, [Icarus Verilog](https://steveicarus.github.io/iverilog/usage/command_line_flags.html) 14.0 development build s20260301-1318-g8b25229ed-dirty elaborated the selected bundle, while Yosys 0.71+164 ran [netlist checks](https://yosyshq.readthedocs.io/projects/yosys/en/v0.53/cmd/check.html) and [SAT](https://yosyshq.readthedocs.io/projects/yosys/en/latest/cmd/index_formal.html). Both are existing external toolchain programs. RegForge does not redistribute them. Full-hierarchy processing of one UART example was stopped after over 80 seconds. The implemented check elaborates the whole selected SystemVerilog bundle with Icarus and synthesizes the core for the structural checks.

- .NET SDK 11.0.101 and Coverlet 10.1.1 passed 172 tests with zero skips including 19 fault cases. The four-assembly measurement below recorded 12,853 of 14,429 lines and 6,557 of 9,379 branches. CLI process calls are outside this measurement. DeepAudit measured 100% line and 71.87% branch coverage, HardwareAudit 97.14% and 89.87%, AuditPublisher 76% and 61.36%. The fault suite includes missing artifacts, reversed shadow commit comparison, altered strobe lanes, duplicate assignments and stale publication. Recovery under a crash or failed rollback is unmeasured.
- Stryker.NET 5.2.0 tested two mutations of the required-file guard in ArtifactChecks. A focused build copied the artifact comparator and its two shared helpers into a separate namespace against Release Core. The probe exercised a valid, changed and missing JSON manifest. Removing the guard or blanking its message initially survived because a later lookup also threw an exception. The strengthened probe required InvalidDataException and the exact path. It killed both mutations, with 227 filtered and one compilation failure. The main tests now require AUD103 and the specific missing artifact after the recorded coverage run. This score applies only to that guard.
- Use `./scripts/check_audit.ps1 -Results $out` with a verified existing results directory after the Release build. It checks the example's file hashes, removes HDL tools from the child search path, retries generation with a reviewed lock and compares every output byte by digest. It passed. StrictDoc exported both requirements files. The new entries remain Draft.
- Testing the initial audit found that rebuilding dependencies could mask a missing requested core. The inventory gate now rejects that omission before the hardware checks. The read-only audit of examples/packing/audit.rfg reported 41 artifacts. All 11 numbered specifications generated successfully with all targets. The 74-file example recorded 9.31 seconds in the HDL step on this machine. This is one observation with other builds running.

## Native optimizer verification

RF-PACK-SEARCH and RF-PACK-MIN were exercised on Windows with .NET SDK 11.0.101. Source tree `01508b68b0b9ec15b29af351248264769ef3ce66` includes the code, tests and examples before these evidence notes.

The production search reuses .NET 64-bit operations and RegForge's existing constraints. [OR-Tools 9.15.6755](https://www.nuget.org/packages/Google.OrTools/9.15.6755) offers [bin assignment](https://developers.google.com/optimization/pack/bin_packing) under Apache 2.0. Its standard capacity model still needs interval, pin and group constraints and native runtime packages. The existing [Z3](https://github.com/Z3Prover/z3) 5.5.0 process remains a useful MIT-licensed reference but adds a deployment dependency. The bounded word representation makes native bit masks a practical way to avoid both dependencies in ordinary use. OR-Tools was evaluated from documentation only. [FsCheck 3.6.0](https://www.nuget.org/packages/FsCheck/3.6.0) is a private test dependency.

- Run `dotnet run --file scripts/PackingCampaign.cs -c Release` from the repository root with Z3 on PATH. Seed 26593 generates 2,048 five-field cases on 8-bit and 16-bit words, one hole, varying widths, alignment and optional grouping and pins. A separate SMT encoding checks satisfiability at the reported count and unsatisfiability one lower. For a rejected case it checks all five available words. Its only fixed word label is zero, so dense numbering suffices. This campaign tests one access class. It does not establish global solver correctness.
- The final campaign matched all 1,808 feasible and 240 infeasible cases with 26,808 native placement probes. After one warm-up per mode, 25 calls to RegisterPacker.Pack on the JSON sensor produced five words and eight probes each. The totals were 18.2 ms optimal, 11.1 ms fast and 16,423.4 ms verified. These single-run observations include compilation of generated source, concurrent local verification activity and a fresh Z3 process for each verified call. They do not compare isolated solver throughput.
- With Z3 absent from PATH both native examples generated RTL and manifests. The JSON example produced five words in both optimal and fast modes. Verified rejected missing Z3 and fast rejected a freeze. With Z3 restored verified and optimal proposals were byte-identical. Both native testbenches and the external sensor simulation passed. Unlocked native examples gave schema 0xFD62EB32. The prior lock reproduced 0x5FBF7B33 and the exact manifest hash in the historical results below. Preserve reviewed locks when upgrading.
- The xUnit run passed 153 tests with no failures or skips. ExactPackingTests uses CsCheck, Hedgehog and FsCheck for unit flags, physical pins and group capacity. Those framework runs used automatic seeds with no failing counterexample. Coverlet 10.1.1 recorded 12,423 of 13,997 lines and 6,231 of 8,952 branches across the four assemblies. NativeSolver recorded 97.56% line and 78.26% branch coverage. CLI process tests and the separate Z3 campaign are outside those measurements.
- Stryker.NET 5.2.0 killed both selected mutations of the native mask collision test. The isolated subject compiled the two solvers and RegisterPacker in a separate namespace against the Release Core DLL. Ten tests ran, 630 mutations were filtered and ten failed compilation. This measures only the collision condition.
- StrictDoc exported both requirements files. The proof command below with Dafny 4.11.0 reported 11 verified, zero errors, compiled the reference to C# and passed the existing address and rounding comparisons. The new rollback, equivalent mask and capacity results apply to the [specified operations](proofs.md). The generated reference is separate from production. No proof of the complete search is claimed.

## Native packing verification

RF-PACK-NATIVE, RF-PACK-PINS and RF-PACK-LOCK use the [native and external workflows](packing.md). Windows source tree `f0f4a7cd3804bfceaa187bf4c020f4e7f661f7b4` includes the implementation, examples and tests before this evidence update. The changed code reuses the existing Z3 5.5.0 SMT-LIB process and System.Text.Json. No additional solver, scripting runtime or parser dependency was needed.

- With .NET SDK 11.0.101, the Release xUnit run passed 147 tests with no failures or skips. NativePackingTests checks mixed allocation, equivalent manifests, shadow separation, explicit offsets, named clocks, group placement, metadata, invalid scopes and lock drift. The malformed bit campaign uses seed 30571 for 128 out-of-range inputs. PinPackingTests includes sparse word labels and aligned boundaries. The independent small occupancy search in PackingTests retains seed 14803.
- Run the two native examples with the commands in the packing chapter. Both examples produced schema 0x5FBF7B33. Both replays with Z3 absent from PATH and both original generations gave SHA-256 `9FBFB21C0776689873972673170BB7B333D78CD1B0C0AD87F794C080A2439CAA` for sensor.regmap.json. Changing GAIN_WIDTH to 6 rejected the script lock. A second freeze to an existing file failed without changing its hash.
- Compile each generated sensor_hardening_prims.sv and sensor_regblock.sv with tests/conformance/native_packing_tb.sv using Icarus Verilog `-g2012 -Wall -s native_packing_tb`. Both vvp simulations passed. They exercise manual words, the pinned flag, the reserved nibble, the timing group and the shadow commit. These directed simulations do not prove general hardware correctness.
- Coverlet collector 10.1.1 measured 12,399 of 13,871 lines and 6,171 of 8,806 branches using the four-assembly filter below. LayoutSolver measured 93.18% lines and 79.03% branches. PackingSession measured 97.61% and 77.38%. The CLI assembly reported zero in-process coverage. CLI checks above used separate processes. StrictDoc exported compiler.sdoc and review.sdoc successfully. The new requirements remain Draft.

The full `./scripts/verify_all.ps1` run passed all eight gates, including 11 Python tests. For Stryker.NET 5.2.0, a whole-Core project did not finish its initial phase in ten minutes and was stopped. The focused run compiled RegisterPacker.cs and LayoutSolver.cs in a separate namespace against the Release Core DLL with PinPackingTests and two workers. The mutation span covers the pin predicate from `if (f.Word < 0` up to the invalid-pin throw. Of 448 generated mutations, 425 were filtered out and nine failed compilation. Initially nine of 14 tested mutations were killed. The other five bypassed early validation but failed later. Requiring the specific validation error killed all 14 on the rerun at tree `9191f91b0dfe9e719d557ab9dab994d186691c21`. Only test assertions changed after coverage. This score covers that predicate alone.

## Optimal packing

The [planner](packing.md) was tested on Windows with SDK 11.0.101 and Z3 5.5.0. RegForge source tree `798862daef7ac8cdf2d98600cd29ea16c6b8d642` includes the example, solver and tests before final documentation edits. The planner uses the same Z3 executable as the proof runner through SMT-LIB. This reuses the existing tool without adding a native solver dependency to the compiler. A capacity-only bin packing model would miss bit positions, alignment and reserved holes.

- RF-PACK-MIN passed 23 cases in PackingTests. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~PackingTests` after checking the test directory. The independent exhaustive byte-mask search uses seed 14803 for 16 small inventories with varying widths, alignment and one excluded bit. No mismatch was found. A separate test with three five-bit fields in eight-bit words rejects the two-word capacity bound and finds three.
- RF-PACK-PUBLISH used the CLI instructions on the packing page. The eight-field example produced five words, one additional clock domain and schema 0x84777144 on this run. LogForge recorded eight fields and five registers. A second pack to the same destination failed and left the original hash unchanged. The proposal passed validation and generated SystemVerilog, C99 and JSON.
- Icarus Verilog compiled the three generated RTL files and tests/conformance/packing_tb.sv with `-g2012 -Wall -s packing_tb`. Simulation passed reserved bits, adjacent-word isolation, delivery of the timing group across two clocks, the live input and the two-write shadow commit. The RegForge CI workflow contains the full replay commands. This is a single simulation case. The optimizer certifies word count only for its declared constraints.
- Coverlet 10.1.1 ran 118 tests with zero failures or skips. LayoutSolver measured 92.00% line and 73.91% branch coverage. RegisterPacker measured 91.20% and 77.63%. The four-assembly measurement recorded 11,750 of 13,622 lines and 5,703 of 8,470 branches. Cameo and the CLI reported zero coverage in this run. A simultaneous build and test attempt conflicted with instrumentation of the shared Release directory. Avoid comparing aggregate percentages across runs. Run verify_all separately from coverage.

Stryker.NET 5.2.0 killed 8 of 10 selected search-bound mutations. Two survived. Subtraction in place of addition and Max in place of Sum weaken the starting bound. They can add unsuccessful probes while still reaching the correct minimum. The tests check the answer and do not assert a probe count. No broader mutation score is claimed.

To reproduce the focused mutation run, reference the other Core sources as a support assembly from an isolated net11.0 Subject project containing the two Packing files. In a matching xUnit project use PackingTests with the example path resolved against the checkout and omit the randomized oracle for this mutation pass. Set start and end to the character offsets of `int lower =` and the following push command's input.WriteLine statement in LayoutSolver.cs. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/LayoutSolver.cs{$start..$end}" -r Dots -r Json -r ClearText -O $results` from the test directory with an isolated destination.

## Solver and compiler verification

The [proof runner](proofs.md) and compiler changes use source tree `5b962611f6d1bc701d5ce5cdba08e45a71fd3b15` based on `7d4a3e2`. Manual edits are separate. The proof runner received a final whitespace cleanup. StrictDoc 0.33.1 exported the compiler and review documents. The four proof contracts remain inferred drafts.

- Running `./scripts/check_proofs.ps1 -Results $root` with Z3 5.5.0 and Dafny 4.11.0 verified seven Dafny obligations without errors. The compiled C# reference agreed with RegForge on two address cases and 1,041 signed quarter steps.
- All 80 Z3 counterexample queries returned unsat. Two model field operations, sixteen model wire order and length combinations, one establishes the syndrome parity implication and 61 check concrete Hsiao matrices. The implementation checks covered 2,080 field layouts and 61,836 one- or two-position corruptions of zero codewords.
- As negative controls in disposable copies, changing the size comparison in Fits from inclusive to strict caused a failed Dafny postcondition. Removing the clearing mask from updated in the SMT query yielded sat. A small reproducer is width one, position zero, original word one and replacement zero. OR alone leaves the selected bit high.
- The original Release CLI accepted a two-word memory at byte 0xFFFFFFFFFFFFFFFC with four-byte stride and eight address bits. The rebuilt CLI reports DRC022 and exits 2. AddressProofTests includes the malformed input, nested overlaps, zero stride, exact limits and 512 fresh CsCheck pairs compared with slot sets. Successful samples have no recorded seed. Preserve the printed seed if CsCheck fails.
- SDK 11.0.101 ran 94 Release tests, with no failures or skips. Using the Coverlet 10.1.1 command below, the four selected assemblies recorded 12,002 of 13,406 lines and 5,760 of 8,226 branches. DesignRuleChecker reached 90.22% line and 85.71% branch coverage. Solver executables, the standalone proof runner and generated Dafny code are outside this instrumentation.

### Address mutation follow-up

All eight local gates passed on the production changes, including 94 .NET and 11 Python tests. A GHDL initialization warning and Yosys sync_pipe expansion warning remain. The later test-only revision of AddressProofTests.cs (Git blob `ce8fdf0b93bb6182e94b375766856d885dfb46e3`) passed all 95 .NET tests with zero skips. Final coverage was 12,003 of 13,406 lines (89.53%) and 5,761 of 8,226 branches (70.03%). DesignRuleChecker reached 90.45% and 86.05% respectively.

Stryker.NET 5.2.0 tested 34 mutations in the address loop. Both the full Core source assembly and a smaller subject detected 28 initially. After adding diagnostic assertions and a direct model test for empty windows and scalar depth, the smaller subject detected 33 of 34 (97.06%). The remaining change replaces greater-than with greater-than-or-equal when recording the largest exclusive end. On a tie it can change the name in a later collision diagnostic, while keeping the same extent and rejection decision.

To repeat, use isolated net11.0 Subject and Tests projects with the same package versions as RegForge.Tests. Copy AddressProofTests.cs into Tests. For the focused run keep DesignRuleChecker.cs and RegForgePipeline.cs in Subject. Reference a support assembly with the remaining Core sources excluding SocComposer.cs, granting Subject internal access and inlining the unchanged MagicId value 0x52464731u in the five software generators to avoid a circular dependency. In the checker text set start to the character offset of `ulong step = block.AddrStride` and end to the following `if (reg.Width != block.DataWidth)`. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/DesignRuleChecker.cs{$start..$end}" -r Dots -r Json -r ClearText -O $results` from the checked Tests directory with a separate output directory. Excluded and noncompiling mutants are outside the score.

## Engineering manual validation

The expanded edition uses the compiler at `d04fe42` with SDK 11.0.101. The [index](index.md) originally grouped 100 pages into workflows, design topics, worked maps, target guides, diagnostics and verification. DocForge built all pages in strict mode with zero diagnostics. Navigation order also determines the intended book order. Keep the two lists synchronized.

- Each of the 37 output guides names a single selector and an eligible input. RegForge generated each selection into a separate directory. Each named output was present. These checks establish file selection for the stated examples. They do not certify downstream integration.
- The 11 inspect commands completed on the default block inputs. The worked maps use the default checked-in manifests. Parameter changes can alter the maps.
- Additional CLI checks covered GPIO validation and generation, YAML validation, the two-channel Cameo override, PeakRDL translation and validation of the result, a same-input ABI comparison, SoC composition and a simulated PING and HEALTH exchange. The exercises that suggest changing a design or driving a simulator are instructions for the reader unless separate evidence records their execution.
- The diagnostic reference groups 52 message templates from DesignRuleChecker.cs. Parser, frontend and downstream tool messages have separate sources.

## Calibration and error correction properties

[Issue #16](https://github.com/jeffadickson/RegForge/issues/16) came from a Hedgehog failure. The first case shrank four times to exponent 53 and raw key 1. C#, C++ and Python returned 0 for a stored 1. The test now runs that case unconditionally before sampling fresh tables. Both slopes, unit conversion and interpolation at representable midpoints are checked. The [calibration corpus](calibration.md) preserves the same failure across all five clients.

- RF-PROP-KNOT replay tokens from the failing property were `0_7138870178949033722_8091252983329210377_2-4-5-6` and `0_10114475555886301257_1678304777469709527_6`. The literal regression is independent of the original shrink path.
- RF-PROP-BOUNDARIES uses [CsCheck 5.0.2](https://www.nuget.org/packages/CsCheck/5.0.2) for two single-threaded samples of 4,096 cases each. The integer reference rounds quarter steps and clamps to a signed or unsigned width of 2 through 32 bits. The second sample varies 64-bit data, a damaged data bit and an additional check bit. It supplements the fixed-word exhaustive position tests.
- [Hedgehog 2.0.4](https://www.nuget.org/packages/Hedgehog/2.0.4) supplies shrinking for table inputs and malformed source. Repeated raw keys with increasing readings must yield DRC068 and no files. The fixed malformed corpus retains seed 87009. Both packages are private test dependencies under Apache-2.0. Hedgehog adds F# dependencies to the test runner.
- Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~RegisterPropertyTests` from the checkout after checking that the test directory exists. Keep the CsCheck seed printed on failure for the Sample seed argument, or the Hedgehog token for Recheck with unchanged generators. Successful random samples use fresh seeds. The shared corpus and minimized case run on every invocation of the full suite.

Verification used tree `57f07ad94663618d7a162337eb3af833e53bf2dd` based on `216ddf4` before adding this evidence. SDK 11.0.101 ran 83 Release tests with zero failures or skips. All 30 shared vectors passed per client after regenerating with the rebuilt CLI. A run started during the build used the previous C++ header and reproduced the original failure. Confirm the CLI build has completed before running check_conformance.ps1. LogForge accepted 56 records from four invocations. StrictDoc exported both requirements documents.

Coverlet collector 10.1.1 reported 11,995 of 13,403 lines (89.49%) and 5,750 of 8,222 branches (69.93%). FieldManifest reached 95.23% and 90.00%, CppHeaderGenerator 97.99% and 77.55%. CLI subprocesses contributed no coverage. These percentages exclude Python and generated clients. To repeat after a Release build, set adapter to the collector's build/net8.0 directory and a to a fresh results directory.

```powershell
foreach ($path in @('tests/RegForge.Tests', $adapter, $a)) {
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw $path }
}
dotnet test tests/RegForge.Tests -c Release --no-build -p:BuildProjectReferences=false -m:2 --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'
```

Stryker.NET 5.2.0 killed 6 of 8 mutations in the exact-key branch and following comparison (75%). The surviving change from less-than to less-than-or-equal only affects equality, which the preceding branch already handles. Removing the break recomputes the same sample at the next segment's lower bound. No difference appeared for these inputs. Signed zero was not distinguished. This score excludes 222 ignored mutations and 23 compile errors outside the selected lines.

To reproduce that narrow scope, copy RegMapManifest.cs alone to a net11.0 Subject project and reference it from an isolated xUnit project with the same package versions as RegForge.Tests. Keep only InteriorKnotRetainsStoredValue and its ExactKnot helper, omitting both RegForge.Core imports. Set start and end to the character offsets of the first exact-key condition and the next double t declaration in the copied file. From the isolated test directory run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/RegMapManifest.cs{$start..$end}" -r Dots -r Json -r ClearText -O $m` with a checked output directory. No mutation score is claimed for other clients or properties.

## AXI4-Lite and APB4 verification

The adapter checks use RegForge source tree `b5fafbbdc9f4de7244c0db6f8fb79219a0e2c128` based on `b278f57`, with the pinned SDK 11.0.100. Manual updates are separate. All eight local gates passed, including 79 .NET and 11 Python tests. The two builds reported 5 and 440 CS1591 documentation warnings in Cameo and SharpTestBench respectively. The verification script accepts these warnings. Use the [setup commands](index.md) to run the adapter fixture. It runs at the end of check_conformance.ps1 and in the existing Linux CI job.

- RF-ADAPTER-AR reproduced issue #15 before the fix. The idle read slot was unavailable and the Yosys combinational fan-in check rejected the original io_hub AXI4-Lite slave, watchdog_ctrl AXI4-Lite CDC slave and io_hub AXI-to-RISC bridge. The previous bridge included the native grant in the output cone. The same three checked-in designs passed after regeneration. The script repeats the check on all eight AXI output ports of each generated probe. Yosys 0.33 reports register expansion of the CDC sync_pipe array.
- RF-ADAPTER-TRANSFER and RF-ADAPTER-APB used seed 51972 for 2,053 byte-model requests per path. Icarus passed 8,212 replay requests. In addition, each AXI path completed 64 reads and 64 writes with both sources saturated. Measured durations for that burst were 320 bus cycles on the direct wrapper, 1,436 across the clock crossing and 513 with the throttled native grant. These figures describe the [test conditions](rtl.md) only. APB ran consecutive transfers and finished its trace including setup in 4,116 cycles.
- Coverlet 10.1.1 reported 79 .NET tests passed, zero failed and zero skipped. It measured 11,990/13,399 lines (89.48%) and 5,745/8,222 branches (69.87%) in Core, Cameo, HSE and CLI. The in-process collector reports zero for the separate CLI process. Both GenerateAxi4LiteWrapper and GenerateApb4Wrapper reached 100% lines and branches. GenerateCdcBusBridgeWrapper measured 95.75% and 79.62%, GenerateAxiToRisc 92.45% and 50%. These percentages describe C# methods, not RTL coverage.
- StrictDoc 0.33.1 exported both files with 58 compiler contracts and eight review contracts. The three adapter contracts are inferred drafts. The separate empty-return campaign detected 55/55 faults on eight inputs.

### Adapter mutation scope

The isolated Stryker.NET 5.2.0 subject contains the original source of EmitReadSlot, GenerateAxi4LiteWrapper and GenerateApb4Wrapper. Other helper methods remain in the support assembly. The test compares complete outputs against reviewed examples and checks reset expressions and parameter lists. CDC and RISC wrapper bodies are outside this Stryker scope. The traffic simulations run separately from Stryker.

The first full run detected 507 mutations. Eight survived and four were uncovered. All twelve involved comma placement when a wrapper passes multiple timeout parameters. Three further mutations did not compile and 13 were excluded by Stryker. The test now exercises four parameters on both wrappers using the watchdog register model. A focused second run detected all 36 changes on the four affected lines, including the 12 that escaped the first run. The two reports account for 519 distinct detected mutations, with 24 overlapping detections. This is a combined result, not a single full rerun.

Run this from the checkout after [setup](index.md). Keep reference examples stable during the campaign.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Use the repository root' }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw 'Missing results directory' }
$adapters = Join-Path $out 'adapter-mutations'
if (!(Test-Path -LiteralPath $adapters -PathType Container)) { New-Item -ItemType Directory -Path $adapters | Out-Null }
./scripts/mutate_generators.ps1 -Adapters -Results $adapters
```

To retry after improving tests, keep the original JSON report and pass its path via `-RetryReport` alongside `-Adapters` and a fresh results directory. The script checks the subject text, reselects the affected lines and verifies that each formerly undetected mutation matches by ID, location and replacement and was killed. If the generated subject changes, start a new full campaign.

## Extended RTL and routing verification

On 2026-12-12 the extended checks used source tree `7772e774fb6916989ff492f6668a2be3067aecfb` on base `87458d7`. That tree includes the regenerated examples, tests and requirements. Manual pages are separate. All eight local verification gates passed, including 78 .NET and 11 Python tests. Use the commands below with the same tool versions. Run the full routing campaign without `-NativeOnly`. Finish regenerating the examples before starting the campaign and leave its reference files unchanged until it finishes.

- RF-BUS-ORDER reproduced read 1 of the SpaceWire trace returning 0x400A1234 instead of bus-ordered 0x34120A40. RF-BUS-STEP checks step 1 and the unlocked bit at row 11. RF-BUS-W1C reproduced row 13 returning 0x550000A8 instead of 0x550000A0 after read order was corrected.
- Icarus and GHDL each passed all 17,437 direct transactions on freshly generated code. GPIO contributed 8,197 (seed 31831), SpaceWire 8,215 (seed 74129) and masked events 1,025 (deterministic). See [bus replay](rtl.md) for the exhaustive single-bit truth table and the limits of this simulation. GHDL also analyzed the eleven example register blocks with `ghdl -a --std=08` in an isolated work library.
- MaskedEventSlicesRespectTheDataBoundary compiled 56 legal slices and required DRC053 without artifacts for 56 invalid extensions into the mask. Only 32-bit transactions were simulated. The 27 shared numeric cases passed again on each of the five clients.
- Coverlet 10.1.1 measured 11,971/13,383 lines (89.44%) and 5,736/8,224 branches (69.74%) for Core, Cameo, HSE and the CLI with 78 tests passed, zero failures and zero skips. VhdlGenerator itself measured 99.73% lines and 98.18% branches. This measures generator execution. The CLI still reports zero in this in-process scope and no HDL coverage metric was collected.
- Stryker.NET 5.2.0 with early cancellation disabled completed the previously interrupted routing scope on `87458d7`. Of 226 selected mutations, 187 were detected and 39 survived. Some removed a file from both individual and combined output. The new contract uses independent counts of 74, 57, 66 and 56 for the four reviewed example directories, checks each path and its content, exercises each storage protection separately and requires the static allocation diagnostic on both C++ files. The second run detected 226/226 with zero survivors and zero timeouts. The two JSON reports matched on selected IDs, lines and replacements. Both classified 42 compile errors and 170 ignored mutations outside the score. This score covers routing, not all generator internals. The separate empty-return campaign detected 55/55 replacements across eight inputs.
- StrictDoc 0.33.1 exported 55 inferred compiler contracts and eight review contracts. The three new contracts remain drafts. That run used the original six-page DocForge configuration.

## Earlier verification

The 2026-12-12 Windows run tested the RegForge source represented by Git tree `5b9164ca77cfbbe79128a22eaaa49e0a9b77b80d` in commit `cc7b2d3` on base `87f0aaa`. The tree includes regenerated examples, test sources, the CI step and compiler requirements. Manual pages, README and the focused mutation runner option were added separately. Use the .NET 11.0.100 SDK, initialized submodules and the repository's normal tool setup. Keep raw reports outside the checkout.

## Earlier results and scope

All eight local verification gates passed. The run included 71 .NET tests and 11 Python runtime tests, regeneration, simulation, synthesis checks and the native and generated host suites. Existing tool warnings included GHDL startup metavalues and Yosys replacing sync_pipe with registers. [Linux CI run 20](https://github.com/jeffadickson/RegForge/actions/runs/49036372468) passed on the same revision.

- RF-NEGATIVE and RF-WIDE reproduced the two reported errors. The first eight numeric test cases had six failures before correction. The C# property checks enumerate unsigned widths 1–16 and signed widths 2–16 at slopes +1 and −1 with offset 3. Wider widths use 256 exactly representable samples per width and direction, seed 82209. Explicit cases include 2^52 + 1, 2^63, saturation at 2^64 and the binary64 predecessor of 0.5.
- RF-DRC exercised 96 duplicate-knot inputs with seed 87009 and four invalid slopes. Each produced errors without artifacts. This is a bounded grammar test. It does not explore arbitrary syntax.
- RF-LANGUAGES passed 27 shared bidirectional cases per client across C99, C++20, Rust, Python and C#. GCC and G++ 13.3.0 ran with undefined-behavior and floating-cast-overflow sanitizers. Python was 3.12.3 and rustc was 1.99.1. Native tests ran under Ubuntu 24.04 on WSL with the Windows Rust fallback.
- RF-BUS first diverged at row 3. VHDL read zero instead of 0x4137. Icarus 12.0 and GHDL 4.1.0 each passed all 8,197 transactions after correction, seed 31831. The independent model covers one direct GPIO block. This is finite simulation. It provides no proof for other register modes or bus protocols.
- RF-LOG passed offline ingestion with LogForge.Core from LogForge `2fc016c`. The parser accepted 56 records grouped into four runs, including the rejected validation. The HTTP sink was outside this check.
- StrictDoc 0.33.1 exported both requirement documents, including 52 new draft contracts and eight earlier review contracts. The selector inventory checks 37 emitter IDs. Requirements remain subject to engineering acceptance.

## Earlier coverage

Coverlet 10.1.1 recorded 71 passed, 0 failed and 0 skipped. Across Core, Cameo, HSE and the CLI it reported 11,956/13,368 lines (89.43%) and 5,719/8,212 branches (69.64%). The in-process breakdown was as follows.

| Component | Lines | Branches |
| --- | ---: | ---: |
| RegForge.Core | 93.01% | 74.11% |
| RegForge.Cameo | 76.39% | 51.05% |
| RegForge.Hse | 83.09% | 66.12% |
| regforge CLI | 0% | 0% |
| FieldManifest within HSE | 95.06% | 87.77% |
| PhysicalCode within Core | 28.43% | 65.62% |

The CLI runs separately during conformance and event ingestion. The adapter does not record these executions, including native lookup-table emission. Native libraries, Python, F# drivers and HDL were exercised separately and have no coverage percentage here. A separate run limited to Core and Cameo reported 11,434/12,393 lines (92.26%) and 5,473/7,517 branches (72.80%).

## Earlier mutation campaigns

The supplemental F# driver injected an empty return at the entry of each public block-bodied Generate, Render or Wrap method in a disposable copy. It checked the unmodified baseline against committed artifacts before activating one fault at a time. All 55 replacements were detected across eight RFG inputs. This catches gross output loss. A golden file may share a semantic error with its generator.

Stryker.NET 5.2.0 selected 226 pipeline routing mutants. Repeated VSTest cancellation and session failures left eight console processes for two workers. The run was stopped after about 22 minutes. That interrupted attempt produced no score. The subsequent full results are recorded above. The focused retry disables early cancellation and restricts mutation to the C99 and Rust selection and path construction statements. The first focused run caught six of eight mutations. Empty category strings at lines 222 and 225 survived because isolated and combined output were equally wrong. The test now verifies each category against its artifact directory, with a specific mapping from tb to testbench. The repeat caught all eight selected mutations, with zero survivors or timeouts. Stryker classified 388 as ignored and 42 as compile errors. Neither group contributes to the score. The rerun used Git blobs `3d7ef6ced9980ba5ebb0d65628e8a4ba34b4b7ac` for GeneratorContractTests.cs and `95488283bef4d03c79e64e7f17286b1b06bc35f3` for mutate_generators.ps1.

Omit `-NativeOnly` to run the full routing campaign in a new results directory. Neither campaign enumerates every possible change inside every template.

## Reproduction

Run the [initial setup and conformance checks](index.md) and the [LogForge audit](logging.md). Use the same fresh results directory and the installed dotnet-stryker 5.2.0 tool. The Stryker project isolates the actual pipeline from unmutated support code. Its scratch assembly uses the system temporary directory. The second campaign compiles under the results directory.

```powershell
foreach ($dir in @('scripts', 'tests/conformance', 'tests/RegForge.Tests', 'docs/engineering', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
./scripts/verify_all.ps1
dotnet fsi tests/conformance/EmitterFaults.fsx $out
if ($LASTEXITCODE) { throw 'Emitter campaign failed' }
$routing = Join-Path $out 'routing'
if (!(Test-Path -LiteralPath $routing -PathType Container)) { New-Item -ItemType Directory -Path $routing | Out-Null }
./scripts/mutate_generators.ps1 -Results $routing -NativeOnly
$adapter = Join-Path $env:USERPROFILE '.nuget/packages/coverlet.collector/10.1.1/build/net8.0'
if (!(Test-Path -LiteralPath $adapter -PathType Container)) { throw 'Missing Coverlet adapter' }
dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $out -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'
if ($LASTEXITCODE) { throw 'Coverage run failed' }
strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir (Join-Path $out 'requirements') --no-parallelization
if ($LASTEXITCODE) { throw 'StrictDoc export failed' }
```

Use DocForge CLI from `c075304` built with SDK 10.0.404. Set DOCFORGE_BIN to the directory containing DocForge.Cli.dll. The strict 101-page build writes to the ignored docs/engineering/site directory. The ordered book editions are in `_docforge/book/print.html` and `_docforge/book/manual.epub` beneath that site. Serve that directory as the website root because navigation and assets use root-relative paths.

```powershell
if (!(Test-Path -LiteralPath 'docs/engineering' -PathType Container)) { throw 'Use the repository root' }
if (!(Test-Path -LiteralPath $env:DOCFORGE_BIN -PathType Container)) { throw 'Missing DocForge build' }
dotnet (Join-Path $env:DOCFORGE_BIN 'DocForge.Cli.dll') build --config docs/engineering/docforge.json --diagnostics json
if ($LASTEXITCODE) { throw 'Manual build failed' }
```

## Implementation choices

The host uses [Math.Round](https://learn.microsoft.com/en-us/dotnet/api/system.math.round?view=net-11.0) with explicit midpoint behavior. Freestanding targets must support constexpr or no_std use. They compare against limits before casts and round the fractional remainder. See the [Rust cast rules](https://doc.rust-lang.org/reference/expressions/operator-expr.html) and [Stryker.NET configuration](https://stryker-mutator.io/docs/stryker-net/configuration/). No additional production library is required.
