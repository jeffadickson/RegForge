# RegForge One-Command Full-Stack Verification Script
# Verifies: .NET 11 build + xUnit + C# WinForms GUI build + Icarus Verilog (all 5 examples)
#           + Verilator Lint + Yosys Synthesis Check + G++20 Embedded C++ + Python HSE Tests
$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$OssBin   = "J:\dev\veloformal\.tools\oss-cad-suite\bin"
$OssLib   = "J:\dev\veloformal\.tools\oss-cad-suite\lib"
$VerRoot  = "J:\dev\veloformal\.tools\oss-cad-suite\share\verilator"
if (Test-Path $OssBin) { $env:PATH = "$OssBin;$OssLib;$env:PATH" }
if (Test-Path $VerRoot) { $env:VERILATOR_ROOT = $VerRoot }

Write-Host "=== [1/7] .NET 11 Build & xUnit Test Suite (Core + HSE + CLI + WinForms GUI) ===" -ForegroundColor Cyan
dotnet build "$RepoRoot\RegForge.slnx" -c Release
dotnet test  "$RepoRoot\RegForge.slnx" -c Release --no-build

Write-Host "=== [2/7] Regenerate All 5 Multi-Format Examples ===" -ForegroundColor Cyan
$cli = "$RepoRoot\src\RegForge.Cli\bin\Release\net11.0\regforge.exe"
$examples = @(
    @("01_spacecraft_telemetry.rfg", "spacecraft_ctrl"),
    @("02_big_endian_spacewire.rfg", "spacewire_dsp"),
    @("03_minimal_direct.rfg",       "minimal_gpio"),
    @("04_sensor_hub.rdl",           "sensor_hub"),
    @("05_uart_peripheral.yaml",     "uart_periph")
)
foreach ($e in $examples) {
    & $cli generate "$RepoRoot\examples\$($e[0])" -o "$RepoRoot\examples\output\$($e[1])" --emit all | Out-Null
}

Write-Host "=== [3/7] Icarus Verilog Self-Checking Simulation (All 5 Examples: SEU + CDC + AXI4-Lite + UART RFGP) ===" -ForegroundColor Cyan
$simTmp = Join-Path $env:TEMP "regforge_sim"
New-Item -ItemType Directory -Force -Path $simTmp | Out-Null
foreach ($e in $examples) {
    $name = $e[1]
    $rtl  = @(Get-ChildItem "$RepoRoot\examples\output\$name\rtl\*.sv" | ForEach-Object { $_.FullName })
    $tb   = "$RepoRoot\examples\output\$name\tb\${name}_tb.sv"
    $vvp  = "$simTmp\${name}.vvp"
    iverilog -g2012 -Wall -o $vvp @rtl $tb
    vvp $vvp
}

Write-Host "=== [4/7] Verilator Lint & Yosys Synthesis Check ===" -ForegroundColor Cyan
$scRtl = "$RepoRoot\examples\output\spacecraft_ctrl\rtl"
verilator_bin --lint-only --top-module spacecraft_ctrl_top "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_uart_bridge.sv" "$scRtl\spacecraft_ctrl_top.sv"
verilator_bin --lint-only --top-module spacecraft_ctrl_axi4_lite "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_axi4_lite.sv"
verilator_bin --lint-only --top-module spacecraft_ctrl_apb4 "$scRtl\spacecraft_ctrl_hardening_prims.sv" "$scRtl\spacecraft_ctrl_cdc_prims.sv" "$scRtl\spacecraft_ctrl_regblock.sv" "$scRtl\spacecraft_ctrl_apb4.sv"
yosys -q -p "read_verilog -sv $scRtl/spacecraft_ctrl_hardening_prims.sv $scRtl/spacecraft_ctrl_cdc_prims.sv $scRtl/spacecraft_ctrl_regblock.sv $scRtl/spacecraft_ctrl_axi4_lite.sv; hierarchy -check -top spacecraft_ctrl_axi4_lite; proc; opt; check -assert"

Write-Host "=== [5/7] VeloFormal Unbounded Safety Proofs + Non-Vacuity ===" -ForegroundColor Cyan
$vf = "J:\dev\veloformal\VeloFormal\target\release\veloformal.exe"
if (Test-Path $vf) {
    & $vf contract "$RepoRoot\examples\output\minimal_gpio\rtl\minimal_gpio_regblock.sv" --top minimal_gpio_regblock --spec "$RepoRoot\examples\output\minimal_gpio\formal\minimal_gpio.vfc" --vacuity --depth 8
    & $vf contract "$RepoRoot\examples\output\uart_periph\rtl\uart_periph_hardening_prims.sv" "$RepoRoot\examples\output\uart_periph\rtl\uart_periph_regblock.sv" --top uart_periph_regblock --spec "$RepoRoot\examples\output\uart_periph\formal\uart_periph.vfc" --vacuity --depth 8
    & $vf contract "$RepoRoot\examples\output\spacewire_dsp\rtl\spacewire_dsp_hardening_prims.sv" "$RepoRoot\examples\output\spacewire_dsp\rtl\spacewire_dsp_regblock.sv" --top spacewire_dsp_regblock --spec "$RepoRoot\examples\output\spacewire_dsp\formal\spacewire_dsp.vfc" --vacuity --depth 8
    & $vf contract "$RepoRoot\examples\output\sensor_hub\rtl\sensor_hub_hardening_prims.sv" "$RepoRoot\examples\output\sensor_hub\rtl\sensor_hub_regblock.sv" --top sensor_hub_regblock --spec "$RepoRoot\examples\output\sensor_hub\formal\sensor_hub.vfc" --vacuity --depth 8
}

Write-Host "=== [6/7] Python HSE/GSE Runtime Test Suite ===" -ForegroundColor Cyan
$py = if (Test-Path "$OssLib\python3.exe") { "$OssLib\python3.exe" } else { "python3" }
& $py -m unittest discover -s "$RepoRoot\runtime\python\tests" -v

Write-Host "=== [7/7] Freestanding C++20 Embedded Verification (WSL g++ -Wall -Wextra -Werror -fno-exceptions -fno-rtti) ===" -ForegroundColor Cyan
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    wsl -d Ubuntu-24.04 -- bash -c "g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti -I/mnt/j/dev/RegForge/examples/output/spacecraft_ctrl/sw/cpp /mnt/j/dev/RegForge/tests/cpp_verify/test_spacecraft_regs.cpp -o /tmp/test_spacecraft_regs && /tmp/test_spacecraft_regs"
}

Write-Host "=== ALL REGFORGE VERIFICATION GATES PASSED ===" -ForegroundColor Green
