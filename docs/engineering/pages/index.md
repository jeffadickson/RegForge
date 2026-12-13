# RegForge verification manual

This manual follows a register from source text through a generated driver to a bus transaction. The examples use the calibration probe, GPIO and SpaceWire examples and masked event fixture. Each check answers a different engineering question.

## Reproduce the checks

Start at the RegForge checkout root. Use the pinned .NET 11 SDK and the existing Release build. The software checks require GCC, G++, Python 3 and Rust. The HDL comparison uses Icarus Verilog, GHDL and Yosys. On Windows the harness uses Ubuntu-24.04 under WSL, with a Windows Rust compiler fallback.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Use the checkout root' }
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Missing tests' }
$root = $env:CODEX_ARTIFACT_ROOT
if (!$root) { $root = [IO.Path]::GetTempPath() }
if (!(Test-Path -LiteralPath $root -PathType Container)) { throw 'Missing artifact root' }
$out = Join-Path $root ('regforge-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
dotnet test tests/RegForge.Tests -c Release
if ($LASTEXITCODE) { throw 'Release tests failed' }
./scripts/check_conformance.ps1 -Results $out
```

The xUnit suite exercises the C# client and checks selected files against the reviewed examples. The conformance script compiles the probe for the other software targets and replays three independent traces on both HDL backends. The SystemVerilog adapter probe adds four paths with a shared byte-array reference. Regenerate examples deliberately after a generator change and inspect the patch before accepting new reference output.

## Reading failures

- A different code for the same physical input points to calibration, saturation or rounding. See [physical conversion](calibration.md).
- A failing transaction number identifies a read, write or response mismatch. See [bus replay](rtl.md).
- Use [structured events](logging.md) to correlate validation and file generation.
- Consult [compiler contracts](traceability.md) and [verification evidence](evidence.md) for scope and limitations.
