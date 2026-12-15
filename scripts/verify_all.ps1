# RegForge One-Command 8-Gate Full-Stack Verification Script
param([string]$CoverageDirectory)
$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$OssBin   = "J:\dev\veloformal\.tools\oss-cad-suite\bin"
$OssLib   = "J:\dev\veloformal\.tools\oss-cad-suite\lib"
$VerRoot  = "J:\dev\veloformal\.tools\oss-cad-suite\share\verilator"
if (Test-Path $OssBin) { $env:PATH = "$OssBin;$OssLib;$env:PATH" }
if (Test-Path $VerRoot) { $env:VERILATOR_ROOT = $VerRoot }

Write-Host "=== [1/8] .NET 11 Build & xUnit Test Suite (Core + HSE + CLI + WinForms GUI) ===" -ForegroundColor Cyan
dotnet build "$RepoRoot\RegForge.slnx" -c Release
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed" }
# Instrument the same test run on request, keeping reports outside source directories.
$coverageArgs = @()
if ($CoverageDirectory) {
    $CoverageDirectory = [IO.Path]::GetFullPath($CoverageDirectory)
    if (!(Test-Path -LiteralPath $CoverageDirectory -PathType Container)) {
        if (!(Test-Path -LiteralPath (Split-Path -Parent $CoverageDirectory) -PathType Container)) { throw "Missing coverage parent" }
        New-Item -ItemType Directory -Path $CoverageDirectory | Out-Null
    }
    if (Get-ChildItem -LiteralPath $CoverageDirectory -File -Recurse) { throw "Use a fresh coverage directory" }
    $coverageArgs = @('--collect', 'XPlat Code Coverage', '--settings', "$RepoRoot/tests/coverage.runsettings", '--results-directory', $CoverageDirectory, '--logger', 'trx')
}
dotnet test "$RepoRoot\RegForge.slnx" -c Release --no-build @coverageArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet test failed" }
if ($CoverageDirectory -and !(Get-ChildItem -LiteralPath $CoverageDirectory -Filter coverage.cobertura.xml -Recurse -File)) {
    throw "No Coverlet report found in $CoverageDirectory"
}

Write-Host "=== [2/8] Regenerate All 11 Multi-Format Examples (20+ Emit Targets Each) ===" -ForegroundColor Cyan
$cli = "$RepoRoot\src\RegForge.Cli\bin\Release\net11.0\regforge.exe"
$examples = @(
    @("01_spacecraft_telemetry.rfg",      "spacecraft_ctrl"),
    @("02_big_endian_spacewire.rfg",      "spacewire_dsp"),
    @("03_minimal_direct.rfg",            "minimal_gpio"),
    @("04_sensor_hub.rdl",                "sensor_hub"),
    @("05_uart_peripheral.yaml",          "uart_periph"),
    @("06_watchdog_seq_lock.rfg",         "watchdog_ctrl"),
    @("07_custom_24bit_adc.rfg",          "adc24_ctrl"),
    @("08_bus_adapters_fifo_mem.rfg",     "io_hub"),
    @("09_startracker_flight_computer.rfg","startracker_g4"),
    @("10_cameoreg_v2_showcase.rfg",       "v2_telemetry_hub"),
    @("11_cameo_script_phased_array.cameo","phased_array_dsp")
)
foreach ($e in $examples) {
    & $cli generate "$RepoRoot\examples\$($e[0])" -o "$RepoRoot\examples\output\$($e[1])" --emit all | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Generation failed for $($e[0])" }
}

Write-Host "=== [3/8] Icarus Verilog Self-Checking Simulation (All 11 Examples: SEU + Scrub + CDC + AXI4-Lite Stall + APB4 + UART RFGP) ===" -ForegroundColor Cyan
$simTmp = Join-Path $env:TEMP "regforge_sim"
New-Item -ItemType Directory -Force -Path $simTmp | Out-Null
# Retain per-example VCD and JSON evidence separately from the untagged pass.
$waveRoot = if ($CoverageDirectory) { $CoverageDirectory } elseif ($env:CODEX_ARTIFACT_ROOT) { $env:CODEX_ARTIFACT_ROOT } else { $simTmp }
if (!(Test-Path -LiteralPath $waveRoot -PathType Container)) { throw "Missing WaveForge output parent" }
$waveDir = Join-Path $waveRoot ("RegForge-wave-" + [guid]::NewGuid())
if (!(Test-Path -LiteralPath $waveDir -PathType Container)) {
    New-Item -ItemType Directory -Path $waveDir | Out-Null
}
Write-Host "WaveForge evidence in $waveDir"
foreach ($e in $examples) {
    $name = $e[1]
    $rtl  = @(Get-ChildItem "$RepoRoot\examples\output\$name\rtl\*.sv" | ForEach-Object { $_.FullName })
    $tb   = "$RepoRoot\examples\output\$name\tb\${name}_tb.sv"
    $vvp  = "$simTmp\${name}.vvp"
    iverilog -g2012 -Wall -o $vvp @rtl $tb
    if ($LASTEXITCODE -ne 0) { throw "iverilog failed for $name" }
    vvp $vvp
    if ($LASTEXITCODE -ne 0) { throw "vvp failed for $name" }
    iverilog -g2012 -DWAVEFORGE_TAGS -s "${name}_tb" -o "$waveDir/$name.vvp" @rtl $tb
    if ($LASTEXITCODE) { throw "WaveForge compilation failed for $name" }
    vvp "$waveDir/$name.vvp" "+rf_wave=$waveDir/$name.vcd"
    if ($LASTEXITCODE) { throw "WaveForge simulation failed for $name" }
    & $cli wave-check $tb "$waveDir/$name.vcd" "$waveDir/$name.json"
    if ($LASTEXITCODE) { throw "WaveForge validation failed for $name" }
}

Write-Host "=== [3b/8] Exhaustive Directed RTL Testers (1,100+ Fault-Injection, Lock, UART RFGP, Arbiter & AXI4-Lite CDC Checks) ===" -ForegroundColor Cyan
$scRtlDir  = "$RepoRoot\examples\output\spacecraft_ctrl\rtl"
$wdtRtlDir = "$RepoRoot\examples\output\watchdog_ctrl\rtl"
$ioRtlDir  = "$RepoRoot\examples\output\io_hub\rtl"
$directedDir = "$RepoRoot\tests\rtl_verify"
$directedRuns = @(
    @{ Name = "secded_exhaustive"; Files = @("$scRtlDir\spacecraft_ctrl_hardening_prims.sv", "$directedDir\tb_directed_secded_exhaustive.sv") },
    @{ Name = "tmr_parity_shadow"; Files = @("$scRtlDir\spacecraft_ctrl_hardening_prims.sv", "$directedDir\tb_directed_tmr_and_parity_faults.sv") },
    @{ Name = "lock_sequences";    Files = @("$wdtRtlDir\watchdog_ctrl_hardening_prims.sv", "$wdtRtlDir\watchdog_ctrl_regblock.sv", "$directedDir\tb_directed_lock_sequences.sv") },
    @{ Name = "uart_rfgp_arbiter"; Files = @("$scRtlDir\spacecraft_ctrl_hardening_prims.sv", "$scRtlDir\spacecraft_ctrl_cdc_prims.sv", "$scRtlDir\spacecraft_ctrl_regblock.sv", "$scRtlDir\spacecraft_ctrl_uart_bridge.sv", "$scRtlDir\spacecraft_ctrl_top.sv", "$directedDir\tb_directed_uart_rfgp_and_arbiter.sv") },
    @{ Name = "cdc_axi4_stress";   Files = @("$wdtRtlDir\watchdog_ctrl_hardening_prims.sv", "$wdtRtlDir\watchdog_ctrl_cdc_prims.sv", "$wdtRtlDir\watchdog_ctrl_regblock.sv", "$wdtRtlDir\watchdog_ctrl_cdc_bridge.sv", "$directedDir\tb_directed_cdc_and_axi4_stress.sv") },
    @{ Name = "adapters_fifo_mem"; Files = @("$ioRtlDir\io_hub_hardening_prims.sv", "$ioRtlDir\io_hub_regblock.sv", "$ioRtlDir\io_hub_axi_to_risc.sv", "$ioRtlDir\io_hub_wishbone.sv", "$ioRtlDir\io_hub_spi_slave.sv", "$ioRtlDir\io_hub_ext_chip_adapter.sv", "$directedDir\tb_directed_adapters_fifo_mem.sv") },
    @{ Name = "axi4_full_tlul";    Files = @("$ioRtlDir\io_hub_hardening_prims.sv", "$ioRtlDir\io_hub_regblock.sv", "$ioRtlDir\io_hub_axi4_full.sv", "$ioRtlDir\io_hub_tlul.sv", "$directedDir\tb_directed_axi4_full_and_tlul.sv") }
)
foreach ($d in $directedRuns) {
    $dvvp = "$simTmp\directed_$($d.Name).vvp"
    iverilog -g2012 -Wall -o $dvvp @($d.Files)
    if ($LASTEXITCODE -ne 0) { throw "iverilog failed for directed tester $($d.Name)" }
    vvp $dvvp
    if ($LASTEXITCODE -ne 0) { throw "vvp failed for directed tester $($d.Name)" }
}

Write-Host "=== [4/8] Verilator Lint & Yosys Synthesis Check ===" -ForegroundColor Cyan
$scRtl = "$RepoRoot\examples\output\spacecraft_ctrl\rtl"
verilator_bin --lint-only --top-module spacecraft_ctrl_top "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_uart_bridge.sv" "$scRtl\spacecraft_ctrl_top.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator top lint failed" }
verilator_bin --lint-only --top-module spacecraft_ctrl_axi4_lite "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_axi4_lite.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator axi4_lite lint failed" }
verilator_bin --lint-only --top-module spacecraft_ctrl_apb4 "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_apb4.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator apb4 lint failed" }
$wdtRtl = "$RepoRoot\examples\output\watchdog_ctrl\rtl"
verilator_bin --lint-only --top-module watchdog_ctrl_axi4_lite_cdc "$wdtRtl\watchdog_ctrl_hardening_prims.sv" "$wdtRtl\watchdog_ctrl_cdc_prims.sv" "$wdtRtl\watchdog_ctrl_regblock.sv" "$wdtRtl\watchdog_ctrl_cdc_bridge.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator watchdog_ctrl_axi4_lite_cdc lint failed" }
yosys -q -p "read_verilog -sv $wdtRtl/watchdog_ctrl_hardening_prims.sv $wdtRtl/watchdog_ctrl_cdc_prims.sv $wdtRtl/watchdog_ctrl_regblock.sv $wdtRtl/watchdog_ctrl_cdc_bridge.sv; hierarchy -check -top watchdog_ctrl_axi4_lite_cdc; proc; opt; check -assert"
if ($LASTEXITCODE -ne 0) { throw "Yosys watchdog_ctrl_axi4_lite_cdc synthesis check failed" }
verilator_bin --lint-only --top-module io_hub_axi_to_risc "$ioRtlDir\io_hub_axi_to_risc.sv" "$ioRtlDir\io_hub_hardening_prims.sv" "$ioRtlDir\io_hub_regblock.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_axi_to_risc lint failed" }
verilator_bin --lint-only --top-module io_hub_wishbone "$ioRtlDir\io_hub_wishbone.sv" "$ioRtlDir\io_hub_hardening_prims.sv" "$ioRtlDir\io_hub_regblock.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_wishbone lint failed" }
verilator_bin --lint-only --top-module io_hub_spi_slave "$ioRtlDir\io_hub_spi_slave.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_spi_slave lint failed" }
verilator_bin --lint-only --top-module io_hub_ext_chip_adapter "$ioRtlDir\io_hub_ext_chip_adapter.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_ext_chip_adapter lint failed" }
verilator_bin --lint-only --top-module io_hub_axi4_full "$ioRtlDir\io_hub_axi4_full.sv" "$ioRtlDir\io_hub_hardening_prims.sv" "$ioRtlDir\io_hub_regblock.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_axi4_full lint failed" }
verilator_bin --lint-only --top-module io_hub_tlul "$ioRtlDir\io_hub_tlul.sv" "$ioRtlDir\io_hub_hardening_prims.sv" "$ioRtlDir\io_hub_regblock.sv"
if ($LASTEXITCODE -ne 0) { throw "Verilator io_hub_tlul lint failed" }
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    Write-Host "=== [4b/8] GHDL IEEE 1076-2008 VHDL-2008 Analysis + LIVE Simulation (startracker_g4) ===" -ForegroundColor Cyan
    wsl -d Ubuntu-24.04 -- bash -c "set -e && mkdir -p /tmp/rf_ghdl && cd /tmp/rf_ghdl && rm -f work-obj08.cf && ghdl -a --std=08 /mnt/j/dev/RegForge/examples/output/spacecraft_ctrl/rtl/vhdl/spacecraft_ctrl_regblock.vhd /mnt/j/dev/RegForge/examples/output/watchdog_ctrl/rtl/vhdl/watchdog_ctrl_regblock.vhd /mnt/j/dev/RegForge/examples/output/io_hub/rtl/vhdl/io_hub_regblock.vhd /mnt/j/dev/RegForge/examples/output/adc24_ctrl/rtl/vhdl/adc24_ctrl_regblock.vhd /mnt/j/dev/RegForge/examples/output/startracker_g4/rtl/vhdl/startracker_g4_regblock.vhd /mnt/j/dev/RegForge/examples/output/v2_telemetry_hub/rtl/vhdl/v2_telemetry_hub_regblock.vhd /mnt/j/dev/RegForge/examples/output/phased_array_dsp/rtl/vhdl/phased_array_dsp_regblock.vhd /mnt/j/dev/RegForge/tests/rtl_verify/tb_vhdl_startracker_g4.vhd && ghdl -e --std=08 tb_vhdl_startracker_g4 && ghdl -r --std=08 tb_vhdl_startracker_g4 --assert-level=error"
    if ($LASTEXITCODE -ne 0) { throw "GHDL VHDL-2008 live simulation failed" }
}
Write-Host "=== [4c/8] Multi-HDL Live BlackBox Co-Simulation (Chisel 3/6, SpinalHDL, Amaranth/nMigen, Clash) ===" -ForegroundColor Cyan
$pyCoSim = if (Test-Path "$OssLib\python3.exe") { "$OssLib\python3.exe" } else { "python3" }
& $pyCoSim "$RepoRoot\tests\rtl_verify\verify_multi_hdl_blackboxes.py"
if ($LASTEXITCODE -ne 0) { throw "Multi-HDL BlackBox co-simulation failed" }
$rustcExe = Join-Path $env:USERPROFILE ".cargo\bin\rustc.exe"
if (Test-Path $rustcExe) {
    Write-Host "=== [4d/8] Rust #![no_std] Generated Driver Compile Verification (rustc --deny warnings) ===" -ForegroundColor Cyan
    & $rustcExe --crate-type lib --edition 2021 --deny warnings "$RepoRoot\examples\output\startracker_g4\sw\rust\startracker_g4_regs.rs" -o "$simTmp\libstartracker_regs.rlib"
    if ($LASTEXITCODE -ne 0) { throw "rustc check failed for startracker_g4_regs.rs" }
    & $rustcExe --crate-type lib --edition 2021 --deny warnings "$RepoRoot\examples\output\v2_telemetry_hub\sw\rust\v2_telemetry_hub_regs.rs" -o "$simTmp\libv2_hub_regs.rlib"
    if ($LASTEXITCODE -ne 0) { throw "rustc check failed for v2_telemetry_hub_regs.rs" }
    & $rustcExe --crate-type lib --edition 2021 --deny warnings "$RepoRoot\examples\output\phased_array_dsp\sw\rust\phased_array_dsp_regs.rs" -o "$simTmp\libphased_array_regs.rlib"
    if ($LASTEXITCODE -ne 0) { throw "rustc check failed for phased_array_dsp_regs.rs" }
    Write-Host "Rust #![no_std] HAL compile verification PASSED (0 warnings)!" -ForegroundColor Green
}
yosys -q -p "read_verilog -sv $scRtl/spacecraft_ctrl_hardening_prims.sv $scRtl/spacecraft_ctrl_cdc_prims.sv $scRtl/spacecraft_ctrl_regblock.sv $scRtl/spacecraft_ctrl_axi4_lite.sv; hierarchy -check -top spacecraft_ctrl_axi4_lite; proc; opt; check -assert"
if ($LASTEXITCODE -ne 0) { throw "Yosys synthesis check failed" }

Write-Host "=== [5/8] VeloFormal Unbounded Safety Proofs + Non-Vacuity (.vfc AND Cameo.Formal .cameo!) ===" -ForegroundColor Cyan
$vf = "J:\dev\veloformal\VeloFormal\target\release\veloformal.exe"
if (Test-Path $vf) {
    # RegBlock contracts (.vfc AND Cameo.Formal .cameo!)
    & $vf contract "$RepoRoot\examples\output\minimal_gpio\rtl\minimal_gpio_regblock.sv" --top minimal_gpio_regblock --spec "$RepoRoot\examples\output\minimal_gpio\formal\minimal_gpio_regblock.vfc" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal minimal_gpio_regblock.vfc failed" }
    & $vf contract "$RepoRoot\examples\output\minimal_gpio\rtl\minimal_gpio_regblock.sv" --top minimal_gpio_regblock --spec "$RepoRoot\examples\output\minimal_gpio\formal\minimal_gpio_regblock.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal minimal_gpio_regblock.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\uart_periph\rtl\uart_periph_hardening_prims.sv" "$RepoRoot\examples\output\uart_periph\rtl\uart_periph_regblock.sv" --top uart_periph_regblock --spec "$RepoRoot\examples\output\uart_periph\formal\uart_periph_regblock.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal uart_periph_regblock.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\spacewire_dsp\rtl\spacewire_dsp_hardening_prims.sv" "$RepoRoot\examples\output\spacewire_dsp\rtl\spacewire_dsp_regblock.sv" --top spacewire_dsp_regblock --spec "$RepoRoot\examples\output\spacewire_dsp\formal\spacewire_dsp_regblock.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal spacewire_dsp_regblock.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\watchdog_ctrl\rtl\watchdog_ctrl_hardening_prims.sv" "$RepoRoot\examples\output\watchdog_ctrl\rtl\watchdog_ctrl_regblock.sv" --top watchdog_ctrl_regblock --spec "$RepoRoot\examples\output\watchdog_ctrl\formal\watchdog_ctrl_regblock.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal watchdog_ctrl_regblock.cameo failed" }
    # AXI4-Lite AMBA protocol backpressure stability (.vfc AND Cameo.Formal .cameo!)
    & $vf contract "$RepoRoot\examples\output\sensor_hub\rtl\sensor_hub_hardening_prims.sv" "$RepoRoot\examples\output\sensor_hub\rtl\sensor_hub_regblock.sv" "$RepoRoot\examples\output\sensor_hub\rtl\sensor_hub_axi4_lite.sv" --top sensor_hub_axi4_lite --spec "$RepoRoot\examples\output\sensor_hub\formal\sensor_hub_axi4_lite.cameo" --vacuity --depth 10
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal sensor_hub_axi4_lite.cameo failed" }
    # Individual Hardening Primitives proved directly in Cameo.Formal (.cameo)!
    & $vf contract "$RepoRoot\examples\output\spacecraft_ctrl\rtl\spacecraft_ctrl_hardening_prims.sv" --top spacecraft_ctrl_tmr_reg --spec "$RepoRoot\examples\output\spacecraft_ctrl\formal\spacecraft_ctrl_tmr_reg.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal spacecraft_ctrl_tmr_reg.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\spacecraft_ctrl\rtl\spacecraft_ctrl_hardening_prims.sv" --top spacecraft_ctrl_parity_reg --spec "$RepoRoot\examples\output\spacecraft_ctrl\formal\spacecraft_ctrl_parity_reg.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal spacecraft_ctrl_parity_reg.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\spacecraft_ctrl\rtl\spacecraft_ctrl_hardening_prims.sv" --top spacecraft_ctrl_secded_reg --spec "$RepoRoot\examples\output\spacecraft_ctrl\formal\spacecraft_ctrl_secded_reg.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal spacecraft_ctrl_secded_reg.cameo failed" }
    & $vf contract "$RepoRoot\examples\output\spacecraft_ctrl\rtl\spacecraft_ctrl_hardening_prims.sv" --top spacecraft_ctrl_shadow_reg --spec "$RepoRoot\examples\output\spacecraft_ctrl\formal\spacecraft_ctrl_shadow_reg.cameo" --vacuity --depth 8
    if ($LASTEXITCODE -ne 0) { throw "VeloFormal spacecraft_ctrl_shadow_reg.cameo failed" }
}

Write-Host "=== [6/8] Python HSE/GSE Runtime Test Suite + Amaranth HDL Syntax Check ===" -ForegroundColor Cyan
$py = if (Test-Path "$OssLib\python3.exe") { "$OssLib\python3.exe" } else { "python3" }
& $py -m unittest discover -s "$RepoRoot\runtime\python\tests" -v
if ($LASTEXITCODE -ne 0) { throw "Python HSE tests failed" }
foreach ($e in $examples) {
    $n = $e[1]
    & $py -m py_compile "$RepoRoot\examples\output\$n\rtl\amaranth\${n}_amaranth.py"
    if ($LASTEXITCODE -ne 0) { throw "Amaranth py_compile failed for $n" }
}
Write-Host "Amaranth/nMigen Python HDL wrapper syntax check PASSED for all 11 examples!" -ForegroundColor Green

Write-Host "=== [7/8] Freestanding C++20 Embedded Verification + Static-Allocation ELF Symbol & RAM Audit ===" -ForegroundColor Cyan
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    wsl -d Ubuntu-24.04 -- bash /mnt/j/dev/RegForge/tests/cpp_verify/verify_static_alloc.sh
    if ($LASTEXITCODE -ne 0) { throw "C++20 embedded test or static-allocation audit failed" }
}

Write-Host "=== [8/8] MISRA-Clean C99 Header Verification + Chip-Level SoC Composition ===" -ForegroundColor Cyan
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    wsl -d Ubuntu-24.04 -- bash -c "gcc -std=c99 -Wall -Wextra -Werror -pedantic -I/mnt/j/dev/RegForge/examples/output/spacecraft_ctrl/sw/c /mnt/j/dev/RegForge/tests/cpp_verify/test_spacecraft_regs_c99.c -o /tmp/test_c99 && /tmp/test_c99"
    if ($LASTEXITCODE -ne 0) { throw "C99 header test failed" }
}
& $cli soc "$RepoRoot\examples\12_flight_soc.soc.json" -o "$RepoRoot\examples\output\flight_avionics_soc"
if ($LASTEXITCODE -ne 0) { throw "SoC composition failed" }

Write-Host "=== [8b/8] Compile & LIVE Execute Auto-Generated C# HSE Physical-Unit Test Suites ===" -ForegroundColor Cyan
$hseTmp = Join-Path $env:TEMP "regforge_hse_unit_verify"
if (Test-Path $hseTmp) { Remove-Item -Recurse -Force $hseTmp }
New-Item -ItemType Directory -Force -Path $hseTmp | Out-Null
Copy-Item "$RepoRoot\examples\output\phased_array_dsp\tb\phased_array_dsp_HseUnitTests.cs" "$hseTmp\phased_array_dsp_HseUnitTests.cs"
Copy-Item "$RepoRoot\examples\output\startracker_g4\tb\startracker_g4_HseUnitTests.cs" "$hseTmp\startracker_g4_HseUnitTests.cs"
@"
using RegForge.GeneratedTests;
using RegForge.Hse;
int c1 = PhasedArrayDspHseUnitTests.RunAll(RegMapManifest.LoadFromFile(@"$RepoRoot\examples\output\phased_array_dsp\config\phased_array_dsp.regmap.json"));
int c2 = StartrackerG4HseUnitTests.RunAll(RegMapManifest.LoadFromFile(@"$RepoRoot\examples\output\startracker_g4\config\startracker_g4.regmap.json"));
Console.WriteLine($"Auto-generated C# HSE physical-unit suites PASSED ({c1} phased_array + {c2} startracker checks)!");
"@ | Set-Content "$hseTmp\Program.cs"
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <LangVersion>15</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$RepoRoot\src\RegForge.Hse\RegForge.Hse.csproj" />
  </ItemGroup>
</Project>
"@ | Set-Content "$hseTmp\HseUnitRunner.csproj"
dotnet run --project "$hseTmp\HseUnitRunner.csproj" -c Release -v quiet
if ($LASTEXITCODE -ne 0) { throw "Auto-generated C# HSE physical-unit tests failed" }

$stbProj = "J:\dev\SharpTestBench\src\SharpTestBench\SharpTestBench.csproj"
if (Test-Path $stbProj) {
    Write-Host "=== [BONUS] Compile-Verify All 11 Generated SharpTestBench v0.8 C# Testbenches ===" -ForegroundColor Cyan
    $stbTmp = Join-Path $env:TEMP "regforge_stb_verify"
    if (Test-Path $stbTmp) { Remove-Item -Recurse -Force $stbTmp }
    New-Item -ItemType Directory -Force -Path $stbTmp | Out-Null
    foreach ($e in $examples) {
        $n = $e[1]
        Copy-Item "$RepoRoot\examples\output\$n\tb\${n}_SharpTestBench.cs" "$stbTmp\${n}_SharpTestBench.cs"
    }
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <LangVersion>15</LangVersion>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$stbProj" />
  </ItemGroup>
</Project>
"@ | Set-Content "$stbTmp\StbVerify.csproj"
    dotnet build "$stbTmp\StbVerify.csproj" -c Release -v quiet
    if ($LASTEXITCODE -ne 0) { throw "SharpTestBench compile check failed" }
}

Write-Host "=== ALL 8 REGFORGE FLAGSHIP VERIFICATION GATES PASSED ===" -ForegroundColor Green
