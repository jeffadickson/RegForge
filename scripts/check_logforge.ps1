# Exercise the compiled RegForge CLI and validate its output with the actual LogForge protocol library.
param([Parameter(Mandatory)][string]$Results, [Parameter(Mandatory)][string]$LogForgeBin)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$bin=Join-Path $root 'src/RegForge.Cli/bin/Release/net11.0'
$fixture=Join-Path $root 'tests/conformance'
$examples=Join-Path $root 'examples'
foreach($dir in @($root,$Results,$LogForgeBin,$bin,$fixture,$examples)){
    if(!(Test-Path -LiteralPath $dir -PathType Container)){throw $dir}
}
$cli=Join-Path $bin 'regforge.dll'
$log=Join-Path $Results ('regforge-'+[guid]::NewGuid().ToString('N')+'.ndjson')
$inputSpec=Join-Path $fixture 'numeric.rfg'
$invalid=Join-Path $fixture 'invalid.rfg'
dotnet $cli generate $inputSpec -o $Results --emit cpp,c,rust,json --log-file $log
if($LASTEXITCODE){throw 'Generation failed'}
dotnet $cli diff $inputSpec $inputSpec --log-file $log
if($LASTEXITCODE){throw 'Self comparison failed'}
dotnet $cli soc "$examples/12_flight_soc.soc.json" -o $Results --log-file $log
if($LASTEXITCODE){throw 'Composition failed'}
dotnet $cli validate $invalid --log-file $log
if($LASTEXITCODE -ne 2){throw 'Invalid calibration was not rejected'}
dotnet fsi "--lib:$LogForgeBin" "$fixture/LogAudit.fsx" $log
if($LASTEXITCODE){throw 'LogForge rejected events'}
Write-Host $log
