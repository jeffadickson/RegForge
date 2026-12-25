# Verification examples

## Compare two HDL implementations

From the checkout root after building the Release CLI, run the same command used by CI. Windows needs the Ubuntu-24.04 WSL toolchain. Linux uses the local tools. Use a directory visible to both operating systems on Windows.

```powershell
$base = [IO.Path]::GetTempPath()
if (!(Test-Path -LiteralPath $base -PathType Container)) { throw $base }
if (!(Test-Path -LiteralPath scripts -PathType Container)) { throw 'Run from repository root' }
$out = Join-Path $base ([guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
./scripts/check_conformance.ps1 -Results $out
```

For [minimal GPIO](../03_minimal_direct.rfg), inspect transactions.txt. The first response reads zero at address zero. The output column ends in `000000FF03FF8000`, including the eight enabled direction bits. Both simulators should reject a scratch copy with the direction pin tied low on row one. The expected fault messages are separate from the passing runs.

## Check a field spanning byte lanes

[The field specification](field_cross.rfg) fixes an eight-bit value at physical bits 11 through 4. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~FieldCrossTests`. The test compiles eight variants and runs [the independent bench](field_cross_tb.sv) on each. When both byte orders agree, enabling only lane zero changes at most the low nibble of that value. For upper-half masking, lane two also needs to carry the corresponding mask bits.
