# Keep solver tools optional and all generated C#, assemblies and SMT outside the checkout.
param([Parameter(Mandatory)][string]$Results)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tests/RegForge.Proofs'
foreach ($d in @($root, $project, $Results)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw "Missing directory $d" }
}
$z3 = (Get-Command z3 -CommandType Application).Source
$dafny = (Get-Command dafny -CommandType Application).Source
$run = Join-Path (Resolve-Path -LiteralPath $Results).Path ('proof-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $run -PathType Container)) { New-Item -ItemType Directory -Path $run | Out-Null }
if (!(Test-Path -LiteralPath $run -PathType Container)) { throw $run }
Write-Host "Proof artifacts in $run"
Copy-Item -LiteralPath (Join-Path $project 'RegisterMath.dfy') -Destination $run
Push-Location -LiteralPath $run
try {
    & $z3 --version
    if ($LASTEXITCODE) { throw 'Z3 unavailable' }
    & $dafny --version
    if ($LASTEXITCODE) { throw 'Dafny unavailable' }
    # Verify before executing and retain the C# backend output for comparison.
    & $dafny run --target cs --verbose --solver-path $z3 RegisterMath.dfy > 'reference.log'
    if ($LASTEXITCODE) { Get-Content -LiteralPath 'reference.log' -Tail 20; throw 'Dafny verification or execution failed' }
    Get-Content -LiteralPath 'reference.log' -First 6
    if (!(Test-Path -LiteralPath 'RegisterMath.dll' -PathType Leaf)) { throw 'Missing compiled reference' }
} finally { Pop-Location }
Push-Location -LiteralPath $root
try {
    dotnet run --project $project -c Release -- $run
    if ($LASTEXITCODE) { throw 'Register proof checks failed' }
} finally { Pop-Location }
