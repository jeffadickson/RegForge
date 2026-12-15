# Test audit and reproduction

The review started at 4ae349c. It covered test discovery, the Windows verification script, the Ubuntu workflow, standalone checks and generated consumers. Source counts at that revision were 575 ordinary xUnit rows, 15 tool-dependent rows and 13 Python methods. The endian milestone added 100 xUnit rows including one tool-dependent check. A row can contain a matrix, a randomized campaign or an external simulation. For execution results, see [verification evidence](engineering/pages/evidence.md).

## Test discovery on 2026-12-14

The Release TRX recorded 749 results across all 71 first-party .NET test classes with external readers enabled. Each row belongs to one group. Class names omit the Tests suffix. This inventory checks discovery and scope. It does not certify the assertions in every test. The 22 Python runtime tests, standalone scripts and simulations outside the .NET runner are separate.

| Group | Rows | Classes |
| --- | ---: | --- |
| Endianness | 101 | EndianDriver, EndianInterchange, EndianRdl, EndianRtl, EndianRust, EndianUart |
| SoC and system integration | 101 | HierarchyStress, SocArray, SocBusCrossing, SocClient, SocDependencies, SocExport, SocHierarchy, SocNetwork, SocPackage, SocTop, SocUvm, SocVariant, SocView, SystemDiff, SystemExplorer |
| Packing | 91 | ExactPacking, NativePacking, PackingDomain, PackingGroup, Packing, PhysicalPacking, PinPacking |
| CLI and editor | 27 | CliPublication, CommandService, LanguageServer |
| Host clients | 48 | GeneratedHost, HseAndDecorator, HseBoundary, HseParity, HseWire |
| Translation and interchange | 186 | Exchange, InterchangeQualification, NativeRdlLocation, OpenTitanInterchange, OpenTitanRegwen, OpenTitanReset, OpenTitanUnknown, RdlGeometry, TranslationAccess, TranslationFuzz, TranslationLocation, TranslationMatrix |
| Generation and audits | 55 | ArtifactFamily, AuditBoundary, CriticalGenerator, DeepAudit, ExampleFreshness, GeneratorContract, HdlBinding |
| Register and bus behavior | 73 | AdapterContract, AddressProof, AliasView, AxiBurstWidth, BusContract, IndexedAccess, RegisterCondition, RegisterProperty, RegisterViewRtl, WideSequence |
| Language and cross-cutting regressions | 67 | CameoRegV2, CameoScriptFrontend, NumericContract, ProductionSuite, RegForge, ReviewRegression |

## Where an incorrect implementation could pass

| Area | Previous blind spot | Permanent check |
| --- | --- | --- |
| Endian handling | Read and write conversions could cancel each other. A full strobe hides lane reversal. | Inspect raw bus data and every strobe subset in both simulated HDLs. Compile drivers and compare their cells and logical reads independently. See [byte lanes](engineering/pages/lanes.md). |
| Protocol | A valid CRC could conceal a wrong command, direction or length. | Exercise malformed frames and check register state and UART bus activity. Compare paired strobes for masked writes. |
| Manifest | The block name survived even when parity and domain settings were lost. | Replay real YAML output, check protection and CDC values, mutate JSON, and reject conflicting aliases. |
| Publication | A misspelled generation option could silently select defaults. | Check failure codes, preserve existing bytes and verify successful output with a host client. |
| Examples | Selected files were compared, while a stale consumer elsewhere could still compile. | Regenerate all 11 blocks in memory and compare paths and normalized text before the script refreshes outputs. Ignore runtime audit reports and Python bytecode caches. |
| Consumers | One of seven directed benches was missing in CI. Wrapper simulation could exit early with status zero. Only two generated host suites ran locally. | Run the adapter bench, require one matching completion marker per wrapper, and compile and execute all three generated HSE suites with expected check counts. |

## Reproduce coverage

Use the [checkout setup](engineering/pages/index.md) and the same tool configuration for comparisons. From a Windows checkout, use a new output directory for each run. The collector is a test-only dependency. The Windows script also needs its configured HDL tools and Ubuntu WSL environment.

```powershell
foreach ($dir in @('scripts','tests/RegForge.Tests',$env:CODEX_ARTIFACT_ROOT)) {
    if (!$dir -or !(Test-Path -LiteralPath $dir -PathType Container)) { throw 'Check checkout and artifact root' }
}
$out = Join-Path $env:CODEX_ARTIFACT_ROOT ("RegForge-" + [guid]::NewGuid())
.\scripts\verify_all.ps1 -CoverageDirectory $out
```

To measure the managed suite alone, use the same setup and a fresh output path.

```powershell
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Missing tests' }
if (!(Test-Path -LiteralPath (Split-Path -Parent $out) -PathType Container)) { throw 'Missing output parent' }
if (Test-Path -LiteralPath $out) { throw 'Select an unused results directory' }
dotnet test tests/RegForge.Tests -c Release --collect "XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory $out --logger trx
if ($LASTEXITCODE) { throw 'Managed tests failed' }
```

Coverlet counts the four production assemblies loaded in the test host. It misses out-of-process CLI paths, the GUI, external tools, generated firmware and HDL activity. The Ubuntu workflow archives the Cobertura report. Inspect the test log for optional skips. The additional local cases require REGFORGE_RDL_PYTHON, REGFORGE_REGTOOL, REGFORGE_REGTOOL_INPUT, REGFORGE_SVD_XSD and REGFORGE_IPXACT_XSD. Replay importer properties with REGFORGE_FUZZ_SEED set to 0N0XIzNsQ0O2.

## Remaining risks

- The simulated lane sweep covers finite fixtures. The mask SAT check starts at internal strobes. Pin-level permutations rely on simulation.
- Generated wrapper co-simulation extracts port contracts. It does not elaborate every wrapper in its source language. Generated cocotb suites, Linux serial loopback, UVM, vendor tools and dedicated proof campaigns have separate prerequisites.
- Manifest replay checks selected properties. Aliases, conditional views, wide groups and complete system behavior still require the original source. Keep the source with the generated map.
- Coverage rates are diagnostic. Review uncovered branches and deliberate fault detection alongside percentages. Separate execution counts from tests discovered and distinguish assertion failures from infrastructure failures.
