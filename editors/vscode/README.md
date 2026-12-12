# RegForge VS Code Extension (Cameo-Reg `.rfg` & Cameo 1.0 `.cameo`)

Provides real-time interactive hardware register visualization directly inside Visual Studio Code:

- **Live Side-by-Side SVG Bitfield Preview**: Click the preview icon in the top-right editor toolbar (or run **RegForge: Open Live Register Bitfield Preview**) to view interactive color-coded SVG bitfield diagrams, physical ranges (`0..3.3 V`), and offsets updating live as you type!
- **ASCII Bitfield Hover Diagrams**: Hover over any register name to see its formatted ASCII bitfield box right over your code.
- **Register CodeLens**: Click `Preview <REG> Bitfield` directly above any `reg` or `rf.reg(...)` declaration to jump straight to its diagram.
- **Real-Time DRC Diagnostics**: Configure `regforge.cliPath` to show exact line/column DRC squiggles on save.

## Quick Install (Local Dev)
```powershell
# Symlink or copy editors/vscode into VS Code's extensions folder:
New-Item -ItemType SymbolicLink -Path "$env:USERPROFILE\.vscode\extensions\cameo-reg-vscode" -Target "J:\dev\RegForge\editors\vscode"
```
Reload VS Code (`Ctrl+Shift+P` → **Developer: Reload Window**) and open any `.rfg` or `.cameo` file!
