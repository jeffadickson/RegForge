# Exercise emitter routing in isolation. Compile unmodified support sources separately
# so Stryker does not instrument the unrelated parser and every HDL template.
param([Parameter(Mandatory)][string]$Results, [switch]$NativeOnly)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
foreach($dir in @($root,$Results,[IO.Path]::GetTempPath())) {
    if(!(Test-Path -LiteralPath $dir -PathType Container)){throw $dir}
}
$env:REGFORGE_CONTRACT_ROOT=$root
$env:DOTNET_PROCESSOR_COUNT=4
$src=Join-Path $root 'src/RegForge.Core'
$tests=Join-Path $root 'tests/RegForge.Tests'
foreach($d in @($src,$tests)){if(!(Test-Path -LiteralPath $d -PathType Container)){throw $d}}
$work=Join-Path ([IO.Path]::GetTempPath()) ('regforge-campaign-'+[guid]::NewGuid().ToString('N'))
foreach($d in @($work,"$work/Support","$work/Subject","$work/Tests")){
    if(!(Test-Path -LiteralPath (Split-Path -Parent $d) -PathType Container)){throw $d}
    if(!(Test-Path -LiteralPath $d -PathType Container)){New-Item -ItemType Directory -Path $d | Out-Null}
    if(!(Test-Path -LiteralPath $d -PathType Container)){throw $d}
}
"Isolated sources: $work"
# Keep the same language, target and test dependencies as the checkout.
$props='<PropertyGroup><TargetFramework>net11.0</TargetFramework><LangVersion>15</LangVersion><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>'
$escaped=[Security.SecurityElement]::Escape($src.Replace('\','/'))
@"
<Project Sdk="Microsoft.NET.Sdk">
$props
<ItemGroup><Compile Include="$escaped/**/*.cs" Exclude="$escaped/bin/**;$escaped/obj/**;$escaped/RegForgePipeline.cs;$escaped/Analysis/SocComposer.cs" /></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath "$work/Support/Support.csproj"
Copy-Item -LiteralPath "$src/RegForgePipeline.cs" -Destination "$work/Subject"
"<Project Sdk='Microsoft.NET.Sdk'>$props<ItemGroup><ProjectReference Include='../Support/Support.csproj'/></ItemGroup></Project>" | Set-Content -LiteralPath "$work/Subject/Subject.csproj"
Copy-Item -LiteralPath "$tests/GeneratorContractTests.cs" -Destination "$work/Tests"
$project=Get-Content -LiteralPath "$tests/RegForge.Tests.csproj" -Raw
$project.Substring(0,$project.IndexOf('    <ProjectReference')).Replace('<PropertyGroup>',"$props<PropertyGroup>") + "<ProjectReference Include='../Subject/Subject.csproj'/></ItemGroup></Project>" | Set-Content -LiteralPath "$work/Tests/Tests.csproj"
# Stryker 5.2 uses character spans. Derive them from the actual checkout's line endings.
$source=Get-Content -LiteralPath "$src/RegForgePipeline.cs" -Raw
$begin=$source.IndexOf('if (targets.HasFlag(EmitTargets.Verilog))')
$end=$source.IndexOf('var wrapped =')
# A shorter integration check for the C99 and Rust generators sharing the new table lowering.
if($NativeOnly){
    $begin=$source.IndexOf('if (targets.HasFlag(EmitTargets.CHeader))')
    $end=$source.IndexOf('if (targets.HasFlag(EmitTargets.UvmRal))')
}
if($begin -lt 0 -or $end -le $begin){throw 'Missing emitter boundaries'}
Push-Location -LiteralPath "$work/Tests"
try {
    dotnet test -c Debug
    if($LASTEXITCODE){throw 'Contract test failed'}
    dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/RegForgePipeline.cs{$begin..$end}" -r Dots -r Json -r ClearText -O $Results
    if($LASTEXITCODE){throw 'Mutation run failed'}
    $report=Join-Path $Results 'reports/mutation-report.json'
    if(!(Test-Path -LiteralPath (Split-Path -Parent $report) -PathType Container)){throw 'Missing report directory'}
    $mutants=(Get-Content -LiteralPath $report -Raw | ConvertFrom-Json).files.PSObject.Properties.Value.mutants
    $mutants | Group-Object status | Select-Object Name,Count
    if(!($mutants | Where-Object status -eq 'Killed')){throw 'No detected mutations'}
} finally { Pop-Location }
