# Staged and committed writes

[Manual](index.md) · Register design

A shadowed update separates the candidate word from the committed word. A matching second write commits the candidate. A mismatched pair should be visible as an update error. Serialize writers across the pair. A software read of the shadowed register cancels a pending first write in the SystemVerilog primitive. Keep debugger polling and readback outside the pair. The register exposes the committed state. A group of related registers that must update together needs a separate protocol such as a [mailbox](mailboxes.md).

## In the specification

[examples/01_spacecraft_telemetry.rfg, line 107](https://github.com/jeffadickson/RegForge/blob/main/examples/01_spacecraft_telemetry.rfg#L107)

```text
    @reg(offset = 0x020, hardening = "shadow")
    reg PYRO_ARM {
        /// Pyrotechnic arming signature code
        field ARM_CODE [15:0] : rw = 0x0000
        /// Master pyrotechnic arm enable
        field ARM_EN   [16]   : rw = 0
    }
```

## Work through the case

Use a disposable simulation. Record the original committed value, issue two different candidates and inspect the committed value and fault flags. Follow with a matching pair. Count bus completions so an unintended duplicate cannot appear to be a valid confirmation.

Inspect the [complete register map](design-01.md) for the reset values and offsets used here.

## Recover from an idle storage mismatch

The generated SystemVerilog primitive uses one committed word and one replica. During a first write the replica holds the proposed value, so the storage comparison is inactive during staging. A mismatched second write raises an update error and discards the candidate. With no candidate pending, unequal replicas instead assert `stg_err`. While that mismatch persists, reads and writes cannot repair the replica or start a new pair. Reset restores both copies. A write request alone is no evidence that the change committed. Check error status and use the system's reset and recovery procedure.

### Replay the OpenTitan comparison

Use a checkout of [OpenTitan revision 3310e7c](https://github.com/lowRISC/opentitan/tree/3310e7c95d005a0ef5b6e8a1576e52daae6b083a/hw/ip/prim/rtl) with the original RTL file bytes. Set `$prim` to its `hw/ip/prim/rtl` directory and `$out` to an empty directory. The runner verifies dependency hashes and generates RTL from `examples/hierarchy/effects.rfg`. It uses Verilator on Linux or the Ubuntu-24.04 WSL distribution on Windows. A regtool installation with only the generator files is insufficient.

```powershell
$bin = 'src/RegForge.Cli/bin/Release/net11.0'
foreach ($dir in @('scripts','tests/rtl_verify','examples/hierarchy',$bin,$prim,$out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet run --file scripts/CheckOpenTitanShadow.cs -- "$bin/regforge.dll" $prim $out
if ($LASTEXITCODE) { throw 'Shadow comparison failed' }
```

The test compares software-only, full-word 32-bit RW transactions, including cancellation, unequal pairs, replica corruption and reset. It samples OpenTitan's combinational update error before the edge and RegForge's registered pulse after it. This compares the event for the same accepted transaction. It does not establish identical timing, independent reset behavior, simultaneous hardware updates, partial writes or equivalence of the entire peripheral.

## Follow the design

- [DRC050 · Storage and hardening](protection.md)
- [Register map manifest](out-json.md)
