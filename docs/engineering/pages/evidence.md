# Verification evidence

## Tested revision

The 2026-12-12 Windows run tested the RegForge source represented by Git tree `5b9164ca77cfbbe79128a22eaaa49e0a9b77b80d` in commit `cc7b2d3` on base `87f0aaa`. The tree includes regenerated examples, test sources, the CI step and compiler requirements. Manual pages, README and the focused mutation runner option were added separately. Use the .NET 11.0.100 SDK, initialized submodules and the repository's normal tool setup. Keep raw reports outside the checkout.

## Results and scope

All eight local verification gates passed. The run included 71 .NET tests and 11 Python runtime tests, regeneration, simulation, synthesis checks and the native and generated host suites. Existing tool warnings included GHDL startup metavalues and Yosys replacing sync_pipe with registers. [Linux CI run 20](https://github.com/jeffadickson/RegForge/actions/runs/49036372468) passed on the same revision.

- RF-NEGATIVE and RF-WIDE reproduced the two reported errors. The first eight numeric test cases had six failures before correction. The C# property checks enumerate unsigned widths 1–16 and signed widths 2–16 at slopes +1 and −1 with offset 3. Wider widths use 256 exactly representable samples per width and direction, seed 82209. Explicit cases include 2^52 + 1, 2^63, saturation at 2^64 and the binary64 predecessor of 0.5.
- RF-DRC exercised 96 duplicate-knot inputs with seed 87009 and four invalid slopes. Each produced errors without artifacts. This is a bounded grammar test. It does not explore arbitrary syntax.
- RF-LANGUAGES passed 27 shared bidirectional cases per client across C99, C++20, Rust, Python and C#. GCC and G++ 13.3.0 ran with undefined-behavior and floating-cast-overflow sanitizers. Python was 3.12.3 and rustc was 1.99.1. Native tests ran under Ubuntu 24.04 on WSL with the Windows Rust fallback.
- RF-BUS first diverged at row 3. VHDL read zero instead of 0x4137. Icarus 12.0 and GHDL 4.1.0 each passed all 8,197 transactions after correction, seed 31831. The independent model covers one direct GPIO block. This is finite simulation. It provides no proof for other register modes or bus protocols.
- RF-LOG passed offline ingestion with LogForge.Core from LogForge `2fc016c`. The parser accepted 56 records grouped into four runs, including the rejected validation. The HTTP sink was outside this check.
- StrictDoc 0.33.1 exported both requirement documents, including 52 new draft contracts and eight earlier review contracts. The selector inventory checks 37 emitter IDs. Requirements remain subject to engineering acceptance.

## Coverage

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

## Mutation campaigns

The supplemental F# driver injected an empty return at the entry of each public block-bodied Generate, Render or Wrap method in a disposable copy. It checked the unmodified baseline against committed artifacts before activating one fault at a time. All 55 replacements were detected across eight RFG inputs. This catches gross output loss. A golden file may share a semantic error with its generator.

Stryker.NET 5.2.0 selected 226 pipeline routing mutants. Repeated VSTest cancellation and session failures left eight console processes for two workers. The run was stopped after about 22 minutes. No overall score is available. The focused retry disables early cancellation and restricts mutation to the C99 and Rust selection and path construction statements. The first focused run caught six of eight mutations. Empty category strings at lines 222 and 225 survived because isolated and combined output were equally wrong. The test now verifies each category against its artifact directory, with a specific mapping from tb to testbench. The repeat caught all eight selected mutations, with zero survivors or timeouts. Stryker classified 388 as ignored and 42 as compile errors. Neither group contributes to the score. The rerun used Git blobs `3d7ef6ced9980ba5ebb0d65628e8a4ba34b4b7ac` for GeneratorContractTests.cs and `95488283bef4d03c79e64e7f17286b1b06bc35f3` for mutate_generators.ps1.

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

Use DocForge CLI from `c075304` built with SDK 10.0.404. Set DOCFORGE_BIN to the directory containing DocForge.Cli.dll. The strict six-page build writes to the ignored docs/engineering/site directory. Serve that directory as the website root because navigation and assets use root-relative paths.

```powershell
if (!(Test-Path -LiteralPath 'docs/engineering' -PathType Container)) { throw 'Use the repository root' }
if (!(Test-Path -LiteralPath $env:DOCFORGE_BIN -PathType Container)) { throw 'Missing DocForge build' }
dotnet (Join-Path $env:DOCFORGE_BIN 'DocForge.Cli.dll') build --config docs/engineering/docforge.json --diagnostics json
if ($LASTEXITCODE) { throw 'Manual build failed' }
```

## Implementation choices

The host uses [Math.Round](https://learn.microsoft.com/en-us/dotnet/api/system.math.round?view=net-11.0) with explicit midpoint behavior. Freestanding targets must support constexpr or no_std use. They compare against limits before casts and round the fractional remainder. See the [Rust cast rules](https://doc.rust-lang.org/reference/expressions/operator-expr.html) and [Stryker.NET configuration](https://stryker-mutator.io/docs/stryker-net/configuration/). No additional production library is required.
