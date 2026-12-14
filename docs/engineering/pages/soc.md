# Composing a system address map

[Manual](index.md) · Compiler and host workflows

The SoC manifest assigns three 4096-byte windows. Each instance combines a source path with a base address and size. The first window ends at 0x40000FFF. The gap before the next base is outside that instance.

## Keep definitions with their modules

The example in examples/hierarchy keeps adc.rfg beside its module, instantiates it twice in sensors.soc.cameo and reuses that subsystem twice in system.soc.rfg. Each leaf owns fields, packing and local register offsets. The parent allocates windows using byte addresses. A local address of 4 in EAST.ADC1 becomes 0x40002804. Subtract the instance base once when driving its local port.

```text
soc BOARD {
    origin = 0x40000000
    import "sensors.soc.cameo"
    import "../03_minimal_direct.rfg" as gpio
    reserved DEBUG (4KB, 4KB)
    instance WEST : sensors { address = auto alignment = 4KB size = 4KB }
    instance EAST : sensors { address = 8KB size = 4KB }
    instance IO : gpio { address = auto alignment = 256B }
}
```

An import is relative to the declaring file. The default alias removes the extension and any .soc suffix. For subsystems use .soc.rfg, .soc.cameo or .soc.json. Omit address for auto placement or supply a local byte offset from the parent's declared origin. The default origin is zero. Size defaults to the child's address capacity or the computed subsystem extent. The leaf window must cover the last register and memory word without exceeding local address capacity. Use a larger enclosing subsystem to add padding. Alignment is a positive power of two, raised to satisfy leaf strides and nested alignment. KB and KiB both mean 1024 bytes. Use unique identifiers starting with a letter and avoid trailing or repeated underscores. Set a leaf parameter with `param INITIAL = 5` inside its instance.

```text
// Two variants share the same peripheral specification.
rf.soc("sensors", 0)
rf.instance("ADC0", "adc/adc.rfg", -1, 1024, 1024)
rf.instance_param("ADC0", "INITIAL", 2)
rf.reserve("GAP", 1024, 1024)
rf.instance("ADC1", "adc/adc.rfg", -1, 1024, 1024)
rf.instance_param("ADC1", "INITIAL", 5)
```

The script arguments are instance name, relative file, byte offset, byte size and alignment. Use -1 for auto placement or inferred size. Scripts execute through the hermetic VM. Parameters apply to leaves. The planner shares equivalent leaf compilations within one build, with a default worker limit of four or the available processor count if smaller. Each sibling set minimizes its high byte address including reserved ranges. Fixed offsets take priority. Equivalent shapes use name order. The 30-second search deadline rejects unresolved placements. Hierarchies are limited to 64 active levels and 65536 expanded entries.

## Review the system map

Run from the checkout root with the [Release CLI](index.md). Choose a fresh review filename. Both commands with --audit and generation perform the same applicable checks. Only generation publishes files.

```powershell
foreach ($dir in @('examples/hierarchy', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$source = 'examples/hierarchy/system.soc.rfg'
$review = Join-Path $out 'review.json'
dotnet $cli soc $source --jobs 3 --audit
if ($LASTEXITCODE) { throw 'System audit failed' }
dotnet $cli soc $source -o $out --freeze-layout $review
if ($LASTEXITCODE) { throw 'Freeze failed' }
dotnet $cli soc $source -o $out --locked-layout $review
if ($LASTEXITCODE) { throw 'Review address or schema drift' }
```

The v1 layout contains paths, placements, reservations, sizes, effective alignments, parameters and leaf schema hashes. Locked builds recompute placement and compare the canonical review record. A lock is a change detector, not a signature. Every run audits the models. Byte-identical files keep their timestamps. The audit sidecar contains new timings. When the same named system is rebuilt, RegForge retires obsolete module maps, RTL and stamps whose bytes match its previous audit. Edited and unrelated files remain. Distribute only files listed by the current audit. A normal flat JSON command retains its original four exporters. Use --hierarchy to opt a JSON project into the new workflow.

## Connect the generated direct bus

Native composition emits soc/board_fabric.sv and the reviewed layout. Leaf indices follow ascending absolute byte address, ignoring reservations. For the example the order is WEST.ADC0, WEST.ADC1, EAST.ADC0, EAST.ADC1 and IO. Each slot provides a 64-bit slice of leaf_addr and accepts a 64-bit slice of leaf_rdata. Connect the low local address and data bits, zero-extend read data and take the low byte strobes for narrow leaves. Write data, write enable and strobes are broadcast. Only the selected leaf sees leaf_valid. Peripherals retain their own reset, CDC and register logic. Connect all direct bus ports to the same bus clock or insert a suitable bridge.

The master holds valid, byte address and payload stable until req_ready. The fabric latches one selection on acceptance. No other request is accepted until the registered response pulse completes. There is no response-ready signal or timeout. A permanently stalled leaf stalls the bus. Same-cycle-only replies require an adapter. The best case with a one-cycle responding leaf is one accepted request every two clocks. Reset cancels the outstanding selection. A reserved, unmapped or misaligned request receives an error without selecting a leaf. Address holes inside a leaf are decoded locally. Aligned power-of-two windows use masked equality. Other windows use inclusive range tests. No area or target frequency improvement is claimed.

## Use the hierarchical field bindings

The generated files share uppercase path components. The example below reads bits 7 through 4 from byte address 0x40002800. The callback receives the physical address and register size in bytes and returns the host-order word. The user supplies the bus transport.

```csharp
var gain = BOARD.EAST.ADC1.CONTROL.GAIN;
ulong level = gain.Read((address, bytes) => bus.Read(address, bytes));
gain.Write((field, bits) => bus.WriteMasked(field.Address, field.Mask, bits), 7);
```

The C++20 equivalent is BOARD::EAST::ADC1::CONTROL::GAIN.read(bus, result). Rust uses BOARD::EAST::ADC1::CONTROL::GAIN.read(bus) and returns an Option. In Python import BOARD from board_fields and use BOARD.EAST.ADC1.CONTROL.GAIN.read(bus). Writes reject out-of-range and read-only requests before calling the driver. The write callback receives the descriptor and bits already shifted into place. For gain 7, the mask is 0xF0 and the data is 0x70. The policy string identifies access, write mask mode, hardening and lock name. Ordinary writes accept only plain writable words. A direct command writes the shifted bits with every other bit zero and performs no read. Mixed effects, locks, upper-half masks and shadow sequences require the dedicated module interface. Memory windows and special commands still use the module-specific interface.

Browse soc/board_soc_manual.html to follow instance links to register addresses and field ranges. Use `soc/rtl.json` to select the HDL for one library. Its sources are relative to the soc directory and include the fabric and one copy of each distinct variant, with any required hardening and CDC primitives. Its slots are in ascending address order. Each slot identifies the logical instance and the specialized HDL module. The first slot using a variant owns its files under `modules/<owner>/rtl`. For example WEST.ADC1 and EAST.ADC1 use separate instances of `rfv_WEST__ADC1_regblock`, while ADC0 uses `rfv_WEST__ADC0_regblock`. Both variants can be compiled together. Regenerate the index after a layout change, since the first slot may move. The original block name, schema hash and instance-specific software maps are retained. The fabric exposes direct ports for wiring into the system. External protocol bridges and clock crossings belong at the bus boundary.

## Field effects and interchange

Build examples/hierarchy/effects.soc.rfg with the same soc command and a separate output directory. In C# use `DEMO.IP.EVENTS.REQUEST.Command(writeWord, 1)` to write 0x10 to 0x80000000. The callback receives the byte address, word size and positioned value. The corresponding method in Rust, Python and C++ is command. It never reads EVENTS or writes one to DONE. The generic write method rejects this register. Reading STATUS clears ACK, so generic MODE updates are rejected too. A shadow LEVEL update requires its block-specific sequence.

The system SVD uses the widest leaf data port for the device width. Each register retains its own size, and fields retain physical positions, access and applicable read or write effects. In the flat C++ base header, a hierarchical path or a name beginning with RFZ becomes RFZ followed by hexadecimal UTF-8 bytes of the uppercase path. This preserves path boundaries without reserved double underscores. The nested field API still uses namespaces. The audit reads back each generated field declaration in all four languages, including its instance path and access metadata.

## Incremental generation and verification

The CLI reuses leaf RTL when the elaborated model, generator build ID and previous RTL content match a .stamp. It checks each distinct variant again with the deep audit, including the HDL tools. An edited or absent RTL file triggers regeneration. The stamp is a local build cache, with no authenticity guarantee. Aggregate files are recomputed and the publisher leaves unchanged bytes alone. Do not edit generated files to change the design. A read-only --audit runs a fresh generation.

For a reproducible end-to-end check install Icarus, Yosys, .NET 11, Rust, Python 3 and a C++20 compiler. Windows uses g++ under Ubuntu-24.04 in WSL and the installed Windows Rust toolchain. The scratch directory must be empty and writable. Run the following from the root.

```powershell
foreach ($dir in @('scripts', 'examples/hierarchy', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet run --file scripts/CheckSoc.cs -- $cli $out
```

This exercise builds BOARD, replays the reviewed address map, checks timestamps, probes field reads and rejected writes in all four languages, and drives all five fabric ports through both ADC variants and GPIO, checking reset values, independent writes and per-instance inputs.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session. Choose a fresh output directory for this run.

```powershell
dotnet $cli soc examples/12_flight_soc.soc.json -o $out
```

## What to check

For IO_HUB, translate WAVE_RAM index 15 by adding 0x7C to 0x40020000. Expect 0x4002007C. Compare the resulting system address with a peripheral-local direct bus transaction at 0x7C. Apply the base once at the system boundary.

## Inside the example

[examples/12_flight_soc.soc.json, line 5](https://github.com/jeffadickson/RegForge/blob/main/examples/12_flight_soc.soc.json#L5)

```text
  "peripherals": [
    {
      "instance": "STARTRACKER_ADCS",
      "spec": "09_startracker_flight_computer.rfg",
      "base_address": "0x40000000",
      "size_bytes": 4096
    },
    {
      "instance": "PHASED_ARRAY_DSP",
      "spec": "11_cameo_script_phased_array.cameo",
      "base_address": "0x40010000",
      "size_bytes": 4096
    },
    {
      "instance": "IO_HUB",
      "spec": "08_bus_adapters_fifo_mem.rfg",
      "base_address": "0x40020000",
      "size_bytes": 4096
    }
  ]
```

Continue with [08 · Bus adapters and a memory window](design-08.md).
