# Optional G85–89 system gate. Run after the normal release build with the repository toolchain on PATH.
param([Parameter(Mandatory)][string]$Results)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tests/RegForge.Proofs'
foreach ($dir in @($root, $Results, $project, "$root/tests/RegForge.Tests", "$root/examples/coherent", "$root/examples/hierarchy")) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw "Missing directory $dir" }
}
foreach ($exe in @('dotnet','z3','dafny','yosys','iverilog','vvp')) {
    Get-Command $exe -CommandType Application | Select-Object -First 1 -ExpandProperty Source
}
$run = Join-Path (Resolve-Path -LiteralPath $Results).Path ('system-proof-' + [guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $run -PathType Container)) { New-Item -ItemType Directory -Path $run | Out-Null }
if (!(Test-Path -LiteralPath $run -PathType Container)) { throw $run }
Write-Host "System proof artifacts in $run"
Copy-Item -LiteralPath "$project/Allocation.dfy" -Destination $run
$solver = (Get-Command z3 -CommandType Application | Select-Object -First 1).Source
Push-Location -LiteralPath $run
try {
    z3 --version
    if ($LASTEXITCODE) { throw 'Z3 unavailable' }
    yosys -V
    if ($LASTEXITCODE) { throw 'Yosys unavailable' }
    dafny --version
    if ($LASTEXITCODE) { throw 'Dafny unavailable' }
    dafny run --target cs --verbose --cores 1 --solver-path $solver Allocation.dfy > allocation.log
    if ($LASTEXITCODE) { Get-Content -LiteralPath allocation.log -Tail 20; throw 'Allocation verification failed' }
    if (!(Test-Path -LiteralPath 'Allocation.dll' -PathType Leaf)) { throw 'Missing compiled allocation reference' }
} finally { Pop-Location }
Push-Location -LiteralPath $root
try {
    dotnet run --project $project -c Release -- --system $run
    if ($LASTEXITCODE) { throw 'System proof failed' }
    dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~PackingDomainTests --logger 'console;verbosity=detailed' --results-directory $run
    if ($LASTEXITCODE) { throw 'Packing model check failed' }
} finally { Pop-Location }
