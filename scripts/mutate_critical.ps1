# G95. Use the real test project and source files. Run one Stryker process at a time in this checkout.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('verilog','vhdl','bus','software','soc','verification','sample','all')][string]$Profile,
    [string]$Results = $env:CODEX_ARTIFACT_ROOT,
    [switch]$Plan,
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $root -PathType Container)) { throw $root }
$core = Join-Path $root 'src/RegForge.Core'
$tests = Join-Path $root 'tests/RegForge.Tests'
foreach ($directory in @($PSScriptRoot,$core,$tests)) {
    if (!(Test-Path -LiteralPath $directory -PathType Container)) { throw $directory }
}
if (!$Plan) {
    if (!$Results -or !(Test-Path -LiteralPath $Results -PathType Container)) { throw 'Supply an existing -Results directory' }
    $Results = (Resolve-Path -LiteralPath $Results).Path
}
# The smoke campaign spans real production expressions, including bus widths,
# emitted constants and fabric alignment. Derive UTF-16 offsets on this checkout
# to accommodate CRLF and LF. A moved or ambiguous expression fails closed.
$bounded = [ordered]@{
    'Generators/Rtl/VerilogGenerator.cs' = @('ports.Add($"input  wire [{aw - 1}:0]           req_addr"','aw - 1')
    'Generators/Rtl/VhdlGenerator.cs' = @('req_addr         : in  std_logic_vector({aw - 1} downto 0)','aw - 1')
    'Generators/Rtl/BusAdaptersGenerator.cs' = @('input  wire [{bw - 1}:0]           s_axi_wstrb,','bw - 1')
    'Generators/Software/CHeaderGenerator.cs' = @('ulong dataMask = block.DataWidth >= 64 ? ulong.MaxValue : (1UL << block.DataWidth) - 1UL;', '(1UL << block.DataWidth) - 1UL')
    'Generators/Software/CppHeaderGenerator.cs' = @('ulong dataMask = block.DataWidth >= 64 ? ulong.MaxValue : (1UL << block.DataWidth) - 1UL;', '(1UL << block.DataWidth) - 1UL')
    'Generators/Software/RegMapJsonGenerator.cs' = @('schema = "regforge.regmap.v1",','"regforge.regmap.v1"')
    'Analysis/SocFabric.cs' = @('req_addr & 64''h{stride - 1:X}','stride - 1')
    'Analysis/SocModules.cs' = @('Prefix(owners[leaf.Block]) + "_regblock"','"_regblock"')
    'Generators/Rtl/FormalContractGenerator.cs' = @("// Unmapped address check`n        ulong unmapped = (1UL << block.AddrWidth) - (ulong)block.ByteWidth;", '(1UL << block.AddrWidth) - (ulong)block.ByteWidth')
    'Generators/Rtl/TestbenchGenerator.cs' = @('reg  [{aw - 1}:0] req_addr  = {aw}''d0;', 'aw - 1')
}
$scopes = if ($Profile -eq 'all') { 'verilog','vhdl','bus','software','soc','verification' } else { $Profile.ToLowerInvariant() }
foreach ($scope in $scopes) {
    $config = Join-Path $PSScriptRoot "stryker-$scope.json"
    if ($scope -eq 'sample') {
        $settings = [pscustomobject]@{
            project = 'RegForge.Core.csproj'
            'target-framework' = 'net11.0'
            mutate = @($bounded.Keys | ForEach-Object { "**/$_" })
            'test-case-filter' = 'FullyQualifiedName~RegForge.Tests.CriticalGeneratorTests.'
            reporters = @('dots','json','cleartext')
            concurrency = 1
            # Allow a bounded margin for launching VSTest and the normal HDL audit.
            'additional-timeout' = 180000
            configuration = 'Release'
        }
    } else {
        $settings = (Get-Content -LiteralPath $config -Raw | ConvertFrom-Json).'stryker-config'
    }
    if (!$settings.mutate -or !$settings.'test-case-filter' -or $settings.concurrency -ne 1) { throw $config }
    $subjects = foreach ($glob in $settings.mutate) {
        if (!$glob.StartsWith('**/')) { throw $glob }
        $file = Join-Path $core $glob.Substring(3)
        if (!(Test-Path -LiteralPath (Split-Path -Parent $file) -PathType Container) -or
            !(Test-Path -LiteralPath $file -PathType Leaf)) { throw $file }
        Get-FileHash -LiteralPath $file -Algorithm SHA256
    }
    if ($scope -eq 'sample') {
        $settings.mutate = @(foreach ($path in $bounded.Keys) {
            $marker,$expression = $bounded[$path]
            $text = [IO.File]::ReadAllText((Join-Path $core $path))
            if ($text.Contains("`r`n")) { $marker = $marker.ReplaceLineEndings("`r`n") }
            $anchor = $text.IndexOf($marker, [StringComparison]::Ordinal)
            $offset = $marker.IndexOf($expression, [StringComparison]::Ordinal)
            if ($offset -lt 0 -or $anchor -lt 0 -or $anchor -ne $text.LastIndexOf($marker, [StringComparison]::Ordinal)) {
                throw "Review bounded selector in $path near $marker"
            }
            $start = $anchor + $offset
            '**/' + $path + '{' + $start + '..' + ($start + $expression.Length) + '}'
        })
        $settings.mutate
    }
    Write-Output "Profile $scope"
    $subjects | Select-Object Hash,Path
    if ($Plan) { continue }
    $out = Join-Path $Results ("RegForge-stryker-$scope-" + [Guid]::NewGuid().ToString('N'))
    if (Test-Path -LiteralPath $out) { throw $out }
    New-Item -ItemType Directory -Path $out | Out-Null
    if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
    Write-Output "Stryker output $out"
    $subjects | ConvertTo-Json -AsArray | Set-Content -LiteralPath (Join-Path $out 'subjects.json')
    if ($scope -eq 'sample') {
        $config = Join-Path $out 'stryker-sample.json'
        @{ 'stryker-config' = $settings } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $config
    } else {
        Copy-Item -LiteralPath $config -Destination $out
    }
    Push-Location -LiteralPath $tests
    try {
        $extra = @()
        if ($NoBuild) { $extra += '--no-build' }
        dotnet test RegForge.Tests.csproj -c Release -m:1 @extra --filter $settings.'test-case-filter' --results-directory $out --logger 'trx;LogFileName=baseline.trx'
        if ($LASTEXITCODE) { throw "Baseline tests failed for $scope" }
        [xml]$trx = Get-Content -LiteralPath (Join-Path $out 'baseline.trx') -Raw
        if ([int]$trx.TestRun.ResultSummary.Counters.passed -lt 1) { throw "No baseline passes for $scope" }
        dotnet stryker -f $config -O $out 2>&1 | Tee-Object -FilePath (Join-Path $out 'run.log')
        if ($LASTEXITCODE) { throw "Mutation failed for $scope" }
    } finally { Pop-Location }
    $reports = Join-Path $out 'reports'
    if (!(Test-Path -LiteralPath $reports -PathType Container)) { throw $reports }
    $files = (Get-Content -LiteralPath (Join-Path $reports 'mutation-report.json') -Raw | ConvertFrom-Json).files
    $missing = @()
    foreach ($source in $subjects) {
        $name = Split-Path -Leaf $source.Path
        $entry = @($files.PSObject.Properties | Where-Object { (Split-Path -Leaf ($_.Name.Replace('\','/'))) -eq $name })
        if ($entry.Count -ne 1) { throw "Missing or ambiguous mutation subject $name" }
        $mutants = @($entry[0].Value.mutants)
        Write-Output "Report for $name"
        $mutants | Group-Object status | Select-Object Name,Count
        if (!($mutants | Where-Object status -eq 'Killed')) { $missing += $name }
    }
    if ($missing) { throw "No detected mutation for $($missing -join ', ')" }
}
