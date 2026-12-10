# CLAUDE.md — RegForge Quick Guide

Read [`AGENTS.md`](AGENTS.md) and [`docs/LLM_AUTHORING_GUIDE.md`](docs/LLM_AUTHORING_GUIDE.md) before modifying code or generating register specifications.

## Fast Verification Checklist
1. `dotnet build RegForge.slnx -c Release` (must be 0 warnings, 0 errors)
2. `dotnet test RegForge.slnx -c Release --no-build`
3. `.\scripts\verify_all.ps1` (runs .NET + Icarus Verilog + Verilator + Yosys + VeloFormal + Python HSE + Freestanding C++20)
