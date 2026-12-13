# Exercise the real CLI in a fresh isolated destination. No tool settings escape this process.
param([Parameter(Mandatory)][string]$Results)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $repo -PathType Container)) { throw $repo }
$bin = Join-Path $repo 'src/RegForge.Cli/bin/Release/net11.0'
$examples = Join-Path $repo 'examples/packing'
foreach ($d in @($Results, $bin, $examples)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$cli = Join-Path $bin 'regforge.dll'
$exe = (Get-Command dotnet -CommandType Application).Source
$spec = Join-Path $examples 'audit.rfg'
$out = Join-Path $Results ('audit-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out | Out-Null }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
$lock = Join-Path $out 'layout.json'
& $exe $cli generate $spec -o $out --emit verilog,json,c,cpp,md --freeze-layout $lock
if ($LASTEXITCODE) { throw 'Initial generation failed.' }
$reports = Join-Path $out 'audit'
if (!(Test-Path -LiteralPath $reports -PathType Container)) { throw $reports }
$report = Get-Content -LiteralPath (Join-Path $reports 'audit_demo.audit.json') -Raw | ConvertFrom-Json
if (!$report.passed -or $report.checks.Count -ne 5) { throw 'Incomplete audit.' }
foreach ($property in $report.sha256.PSObject.Properties) {
    $path = Join-Path $out $property.Name
    if (!(Test-Path -LiteralPath (Split-Path -Parent $path) -PathType Container)) { throw $path }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $property.Value) { throw $path }
}
function Get-GenerationSnapshot {
    Get-ChildItem -LiteralPath $out -Recurse -File | Sort-Object FullName | ForEach-Object {
        $_.FullName + ' ' + (Get-FileHash -LiteralPath $_.FullName).Hash
    }
}
$before = @(Get-GenerationSnapshot)
$saved = $env:PATH
try {
    # Resolve dotnet before hiding HDL tools. A prior lock must never skip the audit.
    $env:PATH = Split-Path -Parent $exe
    $diagnostic = & $exe $cli generate $spec -o $out --emit verilog,json --locked-layout $lock 2>&1
    if (!$LASTEXITCODE -or ($diagnostic -join ' ') -notmatch 'AUD104') { throw 'Missing tool did not stop generation.' }
} finally { $env:PATH = $saved }
if (Compare-Object $before @(Get-GenerationSnapshot)) { throw 'Failed audit modified previous outputs.' }
Write-Host "PASS all digests and unchanged output after failed locked audit in $out"
