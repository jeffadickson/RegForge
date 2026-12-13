# Exercise routing or adapter templates in isolation. Compile support sources
# separately so Stryker does not instrument unrelated parsers and templates.
param([Parameter(Mandatory)][string]$Results, [switch]$NativeOnly, [switch]$Adapters, [string]$RetryReport)
if($NativeOnly -and $Adapters){throw 'Select one mutation scope'}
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
$excluded=if($Adapters){''}else{";$escaped/RegForgePipeline.cs;$escaped/Analysis/SocComposer.cs"}
@"
<Project Sdk="Microsoft.NET.Sdk">
$props
<ItemGroup><Compile Include="$escaped/**/*.cs" Exclude="$escaped/bin/**;$escaped/obj/**$excluded" /></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath "$work/Support/Support.csproj"
if($Adapters){
    # Project the two unchanged wrapper methods and shared read slot into the
    # subject assembly. Helper calls use the same internal support implementation.
    $rtl=Join-Path $src 'Generators/Rtl'
    if(!(Test-Path -LiteralPath $rtl -PathType Container)){throw $rtl}
    $template=Get-Content -LiteralPath "$rtl/VerilogGenerator.cs" -Raw
    $start=$template.IndexOf('internal static void EmitReadSlot(')
    $stop=$template.IndexOf('    /// <summary>', $template.IndexOf('public static string GenerateApb4Wrapper('))
    if($start -lt 0 -or $stop -le $start){throw 'Missing wrapper boundaries'}
    '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Subject")]' | Set-Content -LiteralPath "$work/Support/Friend.cs"
    @"
using System.Text;
using RegForge.Core.Model;
using static RegForge.Core.Generators.Rtl.VerilogGenerator;
namespace RegForge.Core.Generators.Rtl;
public static class AdapterSubject {
    $($template.Substring($start,$stop-$start))
}
"@ | Set-Content -LiteralPath "$work/Subject/AdapterSubject.cs"
    $test=Get-Content -LiteralPath "$tests/AdapterContractTests.cs" -Raw
    $alias='using Generator = RegForge.Core.Generators.Rtl.VerilogGenerator;'
    if(!$test.Contains($alias)){throw 'Missing adapter alias'}
    $test.Replace($alias,$alias.Replace('VerilogGenerator','AdapterSubject')) | Set-Content -LiteralPath "$work/Tests/AdapterContractTests.cs"
}else{
    Copy-Item -LiteralPath "$src/RegForgePipeline.cs" -Destination "$work/Subject"
    Copy-Item -LiteralPath "$tests/GeneratorContractTests.cs" -Destination "$work/Tests"
}
"<Project Sdk='Microsoft.NET.Sdk'>$props<ItemGroup><ProjectReference Include='../Support/Support.csproj'/></ItemGroup></Project>" | Set-Content -LiteralPath "$work/Subject/Subject.csproj"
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
$pattern=if($Adapters){'**/AdapterSubject.cs'}else{"**/RegForgePipeline.cs{$begin..$end}"}
# Revisit only lines with undetected changes if the exact subject is unchanged.
# Starting at column one also includes other operators on the affected line.
$filters=@('-m',$pattern)
$pending=@()
if($RetryReport){
    if(!$Adapters){throw 'RetryReport requires -Adapters'}
    $prior=Get-Item -LiteralPath $RetryReport
    if(!(Test-Path -LiteralPath $prior.DirectoryName -PathType Container)){throw $RetryReport}
    $previous=(Get-Content -LiteralPath $prior.FullName -Raw | ConvertFrom-Json).files.PSObject.Properties.Value
    $current=Get-Content -LiteralPath "$work/Subject/AdapterSubject.cs" -Raw
    if($previous.source.ReplaceLineEndings() -cne $current.ReplaceLineEndings()){throw 'Adapter source changed. Run a full campaign.'}
    $pending=@($previous.mutants | Where-Object status -in 'Survived','NoCoverage','Timeout')
    if(!$pending.Count){throw 'No undetected mutations in report'}
    $offsets=[regex]::Matches($current,'(?m)^')
    $filters=@()
    foreach($line in ($pending.location.start.line | Sort-Object -Unique)){
        $first=$offsets[$line-1].Index
        $last=$offsets[$line].Index
        $filters+=@('-m',"**/AdapterSubject.cs{$first..$last}")
    }
}
Push-Location -LiteralPath "$work/Tests"
try {
    dotnet test -c Debug
    if($LASTEXITCODE){throw 'Contract test failed'}
    dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail @filters -r Dots -r Json -r ClearText -O $Results
    if($LASTEXITCODE){throw 'Mutation run failed'}
    $report=Join-Path $Results 'reports/mutation-report.json'
    if(!(Test-Path -LiteralPath (Split-Path -Parent $report) -PathType Container)){throw 'Missing report directory'}
    $mutants=(Get-Content -LiteralPath $report -Raw | ConvertFrom-Json).files.PSObject.Properties.Value.mutants
    $mutants | Group-Object status | Select-Object Name,Count
    foreach($original in $pending){
        $match=$mutants | Where-Object id -eq $original.id
        if(!$match -or $match.status -ne 'Killed' -or $match.replacement -cne $original.replacement -or
            $match.location.start.line -ne $original.location.start.line -or
            $match.location.start.column -ne $original.location.start.column){
            throw "Mutation $($original.id) was not matched and detected"
        }
    }
    if(!($mutants | Where-Object status -eq 'Killed')){throw 'No detected mutations'}
} finally { Pop-Location }
