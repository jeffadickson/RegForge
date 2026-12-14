# Composing a system address map

[Manual](index.md) · Compiler and host workflows

The SoC manifest assigns three 4096-byte windows. Each instance combines a source path with a base address and size. The first window ends at 0x40000FFF. The gap before the next base is outside that instance.

## Select a network for concurrent masters

Run `regforge soc examples/network/bench.soc.rfg --views examples/network/bench.views.rfg -o build/bench`. Substitute `bench.views.cameo` for the same configuration in Cameo-script. Both master ports see the same 32-bit and 64-bit register banks. CORE can read or write either bank. DMA can read FASTREG and write SLOWREG. A denied write returns an error without selecting a leaf.

```text
network round_robin(4, 1, 32) {
    read DMA FASTREG
    write DMA SLOWREG
}
```

The example assigns four completion slots to each master, registers decode once and sets independent ready and response limits of 32 bus clocks. A timeout after dispatch can leave side effects. The affected leaf remains unavailable until its late response is discarded or the complete subsystem resets. When a response stalls, the network holds its tag, status and data until that master takes it.

Choose `rf_bench_network_top` for the native protocol or a generated AXI4-Lite, APB4, Wishbone Classic, AHB-Lite or Avalon-MM system top. Assign trusted ports by ascending master ID. The original single-master top remains unrestricted. Use only the selected top to reach these leaves. Consult [the network guide](https://github.com/jeffadickson/RegForge/blob/main/docs/SYSTEM_NETWORK.md) for integration files, transfer sizes, error and reset behavior and a measured contention example.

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

The script arguments are instance name, relative file, byte offset, byte size and alignment. Use -1 for auto placement or inferred size. Scripts execute through the hermetic VM. Parameters may be forwarded through a subsystem. The planner shares equivalent leaf compilations within one build, with a default worker limit of four or the available processor count if smaller. Each sibling set minimizes its high byte address including reserved ranges. Fixed offsets take priority. Equivalent shapes use name order. The 30-second search deadline rejects unresolved placements. Hierarchies are limited to 64 active levels and 65536 expanded entries.

## Arrays and subsystem inputs

The example in examples/hierarchy/array.soc.rfg instantiates two copies of tile.soc.cameo and one independent MONITOR. Each tile instantiates channels.soc.json, which repeats the same ADC twice. Inspect the complete map with the Release CLI.

```powershell
if (!(Test-Path -LiteralPath 'examples/hierarchy' -PathType Container)) { throw 'Missing hierarchy examples' }
dotnet $cli soc examples/hierarchy/array.soc.rfg --jobs 3 --audit
if ($LASTEXITCODE) { throw 'Array audit failed' }
```

```text
param CHANNELS : u8 = 2
instance LANES : tile {
    address = auto
    count = CHANNELS
    stride = 4KB
    param GAIN = 7
}
```

Declare an unsigned subsystem input with a literal default. Valid widths are u1 to u64 and an omitted type means u64. Each subsystem accepts only its declared inputs. Within a child declaration, refer to the parent's inputs by name for address, size, alignment, count, stride or a forwarded parameter. A nested declaration has no implicit access to its grandparent. The script below forwards GAIN to START and JSON forwards START to the ADC's INITIAL.

```text
rf.soc_param("GAIN", 4, 3)
rf.instance("SENSORS", "channels.soc.json", 0, -1, 1024)
rf.instance_param_from("SENSORS", "START", "GAIN")
```

Use `rf.instance_array(name, file, address, size, alignment, count, stride)` to declare a script array. Bind a setting to a named input with `rf.instance_setting_from("CONV", "count", "N")`. This replaces the count argument during elaboration. Cameo-script literals use nonnegative signed 64-bit arguments except the existing -1 sentinels. JSON declarations use `"parameters": {"START": {"width": 4, "default": 1}, "N": 2}`. JSON instance settings and overrides reference those inputs as strings beginning with a dollar sign, for example `"count": "$N"`.

Supply both count and byte stride. Size and alignment apply to each element. The enclosing window occupies count times stride bytes including trailing padding. Its elements have fixed offsets of zero, one stride, two strides and so on. The planner moves the entire array as one unit and checks each element for fit, alignment and overflow. Scalar names are unchanged. Array elements add I0, I1 and subsequent zero-based indexes to the path. The lock includes the element dimensions and resolved subsystem inputs.

In the example, LANES.I1.SENSORS.ADC.I0 is at 0x40001000. Its gain resets to 7. MONITOR.SENSORS.ADC.I1 is at 0x40003400 and uses the independent tile default of 3. The two array levels produce six ADC instances with two distinct compiled variants.

The design follows named component parameters and explicit array spacing in [SystemRDL 2.0](https://accellera.org/images/downloads/standards/systemrdl/SystemRDL_2.0_Jan2018.pdf) and the [PeakRDL tutorial](https://peakrdl.readthedocs.io/en/latest/systemrdl-tutorial.html). The existing RegForge byte allocator and hermetic Cameo VM handle elaboration. No additional parser or external runtime is required.


## Give masters independent address maps

A physical system can expose several address spaces. In examples/hierarchy/board.views.rfg, CORE and SERVICE share HOST. Only CORE sees the REMOTE alias. STREAM uses LOCAL. The same logical address 0x1000 reaches WEST.ADC0 for CORE and EAST.ADC1.RESULT for STREAM.

```text
space HOST {
    alias CONTROL "WEST.ADC0" (0x1000)
    alias REMOTE "EAST" (0x2000, 2KB, 1KB)
}
space LOCAL {
    alias RESULT "EAST.ADC1" (0x1000, 4, 4)
}
master CORE (1) : HOST { allow CONTROL allow REMOTE }
master SERVICE (2) : HOST { allow CONTROL }
master STREAM (3) : LOCAL { allow RESULT }
```

The alias tuple gives the logical base, optional byte offset into the target, and optional size in bytes. The default offset is zero and the default size extends to the end of the target. Use the exact path of a leaf or subsystem. Relative offsets are applied once after physical placement. Aliases in one space cannot overlap even when they belong to different masters. Each alias must preserve word boundaries. Masters require distinct names and unsigned 32-bit IDs. Each master sees exactly its listed aliases.

```powershell
foreach ($dir in @('examples/hierarchy', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$source = 'examples/hierarchy/system.soc.rfg'
$views = 'examples/hierarchy/board.views.rfg'
dotnet $cli soc $source --views $views --jobs 3 -o $out --freeze-layout "$out/views.review.json"
if ($LASTEXITCODE) { throw 'View generation failed' }
dotnet $cli soc $source --views $views --audit --locked-layout "$out/views.review.json"
if ($LASTEXITCODE) { throw 'View audit failed' }
```

Equivalent board.views.cameo and board.views.json inputs live beside the native example. Cameo uses rf.view_space, rf.view_alias, rf.view_master and rf.view_allow. Pass -1 for the script alias size to use the remainder. JSON uses integer byte values. The review lock includes visibility declarations. Changing a binding, offset, size, master identity or declaration order requires review.

| Master | Logical byte | Result |
| --- | --- | --- |
| CORE | 0x1000 | 0x40000000 |
| CORE | 0x2000 | 0x40002800 |
| SERVICE | 0x2000 | Miss |
| STREAM | 0x1000 | 0x40002804 |
| STREAM | 0x1004 | Miss |

Connect the trusted initiator identity to master_id and the request address to logical_addr on rf_board_views in soc/board_views.sv. Use physical_addr downstream only when hit is high. Gate downstream valid with hit and complete a miss with a local error. Hold the logical inputs stable during stalls. The translator is combinational. The physical fabric still handles alignment, unmapped subsystem holes and responses. This block neither arbitrates simultaneous initiators nor changes register access permissions. An unrestricted path to a physical port bypasses logical views.

The generated board_views.h constants and board_views.json routes describe visible aliases. The system HTML manual includes a master table in addition to the physical map. The mandatory audit checks the header, JSON, Icarus boundary and denied-route simulations and Yosys structure. It does not verify caller wiring or perform a timing analysis. The design keeps byte units consistent with the existing fabric and uses named host spaces as in [OpenTitan tlgen](https://opentitan.org/book/util/tlgen/index.html).


## Moving one register interface to another clock

Use `examples/hierarchy/cdc/dual.soc.rfg` to generate a four-port system. All four instances share the same register definition. LOCAL runs on clk, SLOW and PEER share bus_slow_clk and FAST runs on bus_fast_clk. The example declares a leaf as follows.

```text
instance SLOW : status { address = 256 bus_domain = slow }
```

In Cameo-script, call `rf.instance_domain("SLOW", "slow")` after declaring SLOW. In the hierarchical JSON input set `"bus_domain": "slow"` on the peripheral. Omit the property to use the fabric clock. The domain name participates in the reviewed layout. Only leaves can select a bus clock.

The generated top instantiates one closed-loop request/response bridge per crossing, including for two instances that share a clock. It holds address, write strobes, data and direction together until the destination acknowledges the response. Each new bus clock has a reset synchronizer driven from the common active-low rst_n. Assert reset for the system as a whole and release it synchronously to the fabric clock. The local reset asserts asynchronously and deasserts through two local edges. The wrapper applies each register block's reset polarity. An in-flight transfer is cancelled on reset.

Interrupt and fault outputs return through level synchronizers. Keep the originating event asserted until software can observe it. A short pulse can escape sampling. All remaining per-instance pins, including health and scrub, belong to the leaf side unless the leaf declares an additional clock. A stopped leaf clock stalls this single-outstanding fabric until the clock resumes or reset cancels the transaction. No timeout is generated by this crossing.

The multi-clock test in dual_probe.sv drives 10 ns, 26 ns and 6 ns clocks. It changes payloads immediately after request acceptance, checks byte enables, fault responses, interrupt routing and reset recovery with a stopped leaf clock. Run scripts/CheckSoc.cs to compile the source and execute the probe with Icarus. Check source and destination clocks, synchronizer placement and bundled-data timing in the target toolchain. Functional simulation cannot qualify metastability or physical timing.


## Offline IP packages

Use `--packages examples/hierarchy/packages/catalog.json` to resolve exact IP package versions from disk. No download, version range selection or process-wide registry is involved. The package version identifies the distribution. A register block's optional version identifies the register interface independently.

```powershell
$dir = 'examples/hierarchy/packages'
if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw $out }
$catalog = Join-Path $dir 'catalog.json'
$system = Join-Path $dir 'rack.soc.rfg'
$review = Join-Path $out 'rack.review.json'
dotnet $cli soc $system --packages $catalog -o $out --freeze-layout $review
if ($LASTEXITCODE) { throw 'Package review failed' }
dotnet $cli soc $system --packages $catalog --audit --locked-layout $review
if ($LASTEXITCODE) { throw 'Package drift' }
```

The catalog uses schema version 1. Each package specifies id, version, source, sha256 and optional requires. Use a unique case-sensitive ID starting with a letter and containing only letters, digits, dots, hyphens or underscores. Use three decimal version components with no leading zeros. Source is a file path relative to the catalog. SHA-256 covers the exact file bytes, including line endings. The example directory pins LF for its packaged sources. Use `Get-FileHash -LiteralPath $file -Algorithm SHA256` to inspect an existing source after editing it.

The rack imports `"pkg:telemetry" as telemetry` and selects the same package twice. Its Cameo-script subsystem uses `rf.instance("CH0", "pkg:channel", 0, 256, 256)`. The catalog pins telemetry 2.1.0 and its dependency channel 1.3.0. External tools can select a package using a JSON peripheral's spec property as shown in single.soc.json. Use `--packages` to opt a JSON project into the hierarchy workflow.

A packaged subsystem must use pkg: references for all children and declare every direct dependency at its exact selected version. Project-owned files can still reference other local sources. The catalog checker rejects duplicate IDs and sources, unknown fields, floating versions, missing or conflicting dependencies, cycles and content mismatches. A layout lock stores resolved ID, version and digest per packaged window, without host paths. Changing a pin requires a new review even if the byte addresses remain stable.

Supply a trusted catalog. Source digests are checked before elaboration and after generation. They provide no signature, atomic filesystem snapshot or guarantee for undeclared external inputs. Use self-contained entry files and explicit package references for subsystem dependencies.


## Keep addresses stable between releases

Run `regforge soc design.soc.rfg -o build --freeze-layout v1.json` with a new lock filename. For the next revision use `regforge soc design.soc.rfg -o build --prefer-layout v1.json --freeze-layout v2.json`. Explicit addresses and reserved holes remain mandatory. At each parent, prefer the largest number of unchanged sibling offsets, then minimize the enclosing span. A move of a parent can still change the absolute addresses of its children. The search is bounded and reports an error if unresolved. This is a local stability objective.

Read `regforge diff v1.json v2.json --system` for changes by path. New paths appear as additions. Removed paths, name, size, address, schema, package, domain, array, view and parameter changes require review and produce exit status 3. Use --locked-layout for exact comparison. Preserve both locks outside the generated output tree.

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

The system SVD uses the widest leaf data port for the device width. Each register retains its own size, and fields retain physical positions, access and applicable read or write effects. In the flat C++ base header, a hierarchical path or a name beginning with RFZ becomes RFZ followed by hexadecimal UTF-8 bytes of the uppercase path. This preserves path boundaries without reserved double underscores. The nested field API still uses namespaces. The audit reads back each generated field declaration in all five languages, including its instance path and access metadata.

## Use the wired system top

Compile the files in the `sources` array of `soc/rtl.json` into one library and select its `top` module. For BOARD this is `rf_board_top` in `board_top.sv`. It instantiates the fabric and all five leaves. The top exposes the same 64-bit master port as the fabric. The low byte lanes connect to each leaf according to its bus width. Unused high read lanes are zero. The common bus clock is `clk` and the top accepts active-low `rst_n`. An active-high leaf receives the inverted reset. For synchronous resets, keep the clock running and assert reset across at least one active edge. Supply reset timing compatible with the implementation.

Hardware signals, health words and scrub pulses use `p_<instance>__<port>`. For example, drive `p_EAST__ADC1__result_value_i` with the EAST ADC1 measurement. FIFO, memory and external-register ports follow the same convention. Shared peripheral clocks and their resets use `domain_<name>`. Equal clock names share a pin when their declared MHz, reset name and reset style agree. A conflict stops generation. Use distinct domain names for independent clocks even when frequencies match. The wrapper distributes these inputs. Provide appropriate clocks and synchronized reset release externally.

The raw outputs `leaf_irq_o` and `leaf_irq_fault_o` use the slot order from `rtl.json`. Nested groups such as WEST expose independent unmasked reductions `group_WEST_irq_o` and `group_WEST_irq_fault_o`. Set the positive integer parameter `IRQ_TARGETS` to the number of interrupt destinations, default one. Drive both `irq_routes_i` and `irq_fault_routes_i` with stable masks. For N slots the bit at t × N + i routes slot i to destination t. The output bit `irq_o[t]` is the OR of all enabled interrupt lines and `irq_fault_o[t]` does the same for faults. A zero mask suppresses an output. Multiple routes may share a source. These outputs are combinational. They do not prioritize or acknowledge events.

The BOARD probe uses two destinations and exercises masking, fanout and group isolation by forcing the raw vectors in simulation. It checks real transfers through every instantiated peripheral. The mandatory hierarchy audit also compiles all sources together with Icarus and checks the wired top with Yosys before publication.

## Incremental generation and verification

The CLI reads `soc/dependencies.json` for earlier project inputs and output hashes. This local build record contains SHA-256 digests and direct edges for each system definition, leaf and transitive Cameo-Reg import. Each slot links to its source and effective model. Source changes trigger fresh evaluation. Identical effective models can still reuse output even when source comments change. The compiler always repeats parsing, elaboration, placement, model audits, RTL elaboration and the hardware checks.

The decoder key takes physical windows and leaf lane geometry into account. Each distinct leaf has its own map key. The aggregate headers, HTML, SVD and field bindings depend on the resolved layout and all effective models. A compatible generator build and the correct output hash are required for reuse. Missing or corrupt metadata forces regeneration of affected products. Use `SocComposeResult.RenderCacheHits` to see the count for decoder, maps and aggregate products. The per-variant RTL hit count is logged separately. Cache records do not authenticate a project.

The CLI reuses leaf RTL when the elaborated model, generator build ID and previous RTL content match a .stamp. It checks each distinct variant again with the deep audit, including the HDL tools. An edited or absent RTL file triggers regeneration. The stamp is a local build cache, with no authenticity guarantee. Aggregate files are recomputed and the publisher leaves unchanged bytes alone. Do not edit generated files to change the design. A read-only --audit runs a fresh generation.

For a reproducible end-to-end check install Icarus, Yosys, .NET 11, Rust, Python 3 and a C++20 compiler. Windows uses g++ under Ubuntu-24.04 in WSL and the installed Windows Rust toolchain. The scratch directory must be empty and writable. Run the following from the root.

```powershell
foreach ($dir in @('scripts', 'examples/hierarchy', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet run --file scripts/CheckSoc.cs -- $cli $out
```

This exercise builds BOARD, replays the reviewed address map, checks timestamps, probes field reads and rejected writes in all five languages, and drives all five fabric ports through both ADC variants and GPIO, checking reset values, independent writes and per-instance inputs.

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

## Inspect a hierarchy in the Windows workbench

The BENCH example combines two ADC subsystems, a calibrated output, an alias, streaming ports and protected registers. Generate it from the repository root using the [checkout setup](index.md). Keep the generated index together with its modules directory.

```powershell
foreach ($dir in @('examples/hierarchy', 'samples/RegForge.GuiDemo', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$bench = Join-Path $out 'bench'
if (Test-Path -LiteralPath $bench) { throw 'Use a fresh output folder' }
dotnet $cli soc examples/hierarchy/explorer.soc.rfg -o $bench --jobs 2
if ($LASTEXITCODE) { throw 'System generation failed' }
$system = Join-Path $bench 'soc'
if (!(Test-Path -LiteralPath $system -PathType Container)) { throw $system }
$index = Join-Path $system 'bench.hse.json'
if (!(Test-Path -LiteralPath $index -PathType Leaf)) { throw $index }
dotnet run --project samples/RegForge.GuiDemo -c Release -- $index
```

Opening a .hse.json file starts a fresh offline simulation. You can also choose **Open system** in the single-device inspector. Use **Connect TCP routes** only with a trusted map and matching bridges. The example `examples/hierarchy/explorer.routes.json` assigns one local host and port to each endpoint. A failed connection leaves the previous session selected. Check the mode indicator before changing a setting.

### Find a packed field

Expand EAST and select ADC1. Find CONTROL at 0x80002800. Typing a complete byte address with the 0x prefix looks through the entire system. Text searches within the selected scope can include a complete dotted field path. The table also shows the local offset, word type and number of allocated bits.

Select CONTROL. Each row of the bit view shows up to 16 physical bits in descending order. ENABLE occupies bit 0, GAIN occupies bits 7 through 4, and unassigned cells show a dash. The reset is 0x50. Select any GAIN cell to see the field name and access, then choose **Watch field**. The adjacent bit 3 is unallocated. Selecting it disables the field watch and editor.

To change GAIN, enter a raw code such as 3 or 0x3 and choose **Preview field edit**. Confirm that only EAST.ADC1.CONTROL changes from 0x50 to 0x30. The comparison reads the current restorable settings and preserves neighboring fields. Choose **Restore reviewed changes** to apply after reviewing the path, old value and mask. A stale preview must be repeated. This is also available via `ExplorerOperation.Compare` with `new("EAST.ADC1.CONTROL.GAIN", Raw: 3)`. Pass the returned Configuration and Receipt to Restore.

Select EAST.GAP or enter 0x80002400 to inspect the 1,024-byte named reservation. The byte at 0x800000FF has no assigned register. The CH.PERIOD words share commit group UPDATE. Views show emitted physical bit positions and protocol groups. The loader rejects overlapping physical words and reservations, and rejects overlapping bits instead of showing an ambiguous first match. Pre-placement packing constraints and candidate alternative layouts are outside this view.

### Sample live values

Watch CH.DRIVE and CH.DRIVE.LEVEL. One sample reads that physical word once and derives the raw field and calibrated voltage from the same response. A cycle can contain multiple device reads at different times. Dedicated snapshot, commit, alias, FIFO, memory and restricted ports cannot be polled through ordinary watches. The entire word is excluded when a read might clear or set a neighboring field.

**Live** waits for the selected interval after the previous operation finishes. RFGP provides polling, with no subscription channel. **Recent** scales the last 24 samples of each path to its own range. A dot denotes missing data. The lower table shows individual timestamps and errors. **Save trace** exports the bounded history as JSON. The default buffer holds the newest 1,024 samples across all paths. Removing a watch stops future samples and retains its previous observations. Connecting again starts a new session.

### Compare and restore a configuration

1. In offline simulation choose **Save live settings**. Keep the original JSON and edit a copy. Change CH.DRIVE to `0x0000000000000003`.
2. Choose **Compare two files** with the edited image as the request and the saved original as the baseline. This operation performs no device transfers and leaves restore disabled.
3. Choose **Compare with live** and review the requested value against the current value. Confirm the endpoint and mode before choosing **Restore reviewed changes**. After verification, sample CH.DRIVE.LEVEL again. Three raw counts correspond to 1.5 V.
4. Compare the saved original with live values and restore it to reverse the exercise.

Only ordinary software-owned RW words with known writable masks participate. Locks, mixed access, automatic registers, CDC and upper-half masks are excluded. The configuration records ordered register paths and a fingerprint of the active routes and register layouts. The loader rejects changed identities, missing or repeated entries, out-of-mask values and malformed numbers. A new comparison is required when live values change after preview.

The client validates all writes before issuing them and checks readback afterwards. Multi-register restores are sequential. Another master can still intervene. A failure can leave earlier writes applied. Inspect **Completed** and the uncertainty warning, then read back and compare again before retrying. Cancellation cannot revoke an exchange that already reached hardware.

### Run the same commands without a window

Use one `RegForge.Hse.SystemExplorer` for the lifetime of a watch list or preview. Its command handlers accept typed arguments, return structured failures and never request interactive input. The following C# example uses offline simulation.

```csharp
await using var session = await SystemExplorer.OpenAsync(indexPath);
var result = await session.ExecuteAsync(ExplorerOperation.Watch, new("CH.DRIVE.LEVEL", true));
if (!result.Success) throw new InvalidOperationException(result.Error!.Message);
var response = await session.ExecuteAsync(ExplorerOperation.Sample);
var trace = await session.ExecuteAsync(ExplorerOperation.History, new("CH.DRIVE.LEVEL"));
var captured = await session.ExecuteAsync(ExplorerOperation.Capture);
```

Send a configuration JSON string with Compare to obtain a session-specific receipt. Restore requires both the same image and that receipt. Comparing against a second image returns no receipt. The tests in `SystemExplorerTests` show cancellation, failed readback, corrupted configurations and interrupted writes.

## Connecting software to a composed system

The host example in `examples/hierarchy/host.soc.rfg` combines two local maps. Run the same
`soc` command as for BOARD with that source, then keep `soc/rack.hse.json` next to the
generated `soc/modules` directory. Generation audits every field in five languages and checks
each route, mode, address, and map digest. The index and the maps must come from a trusted
build. Their hashes detect accidental damage and provide no authentication.

C99 clients include `rack_fields.h`. For BOARD the name `RF_BOARD__EAST__ADC1__CONTROL__GAIN`
corresponds to `BOARD.EAST.ADC1.CONTROL.GAIN`. Call `rf_read(ctx, read_word, field)`,
`rf_write(ctx, masked_write, field, value)` or `rf_command(ctx, write_word, field, value)`.
The two write callbacks receive a descriptor and positioned data. The command path writes
a complete zero-filled word. Success has status RF_OK. RF_MODE and RF_RANGE are local checks.
The five CheckSoc consumers use fixture codes 21 through 24 for timeout, denial, malformed reply and device failure. Drivers choose their own codes. RF_IO retains the driver's nonzero return code in `transport`. The C#, C++, Rust and Python
descriptors also expose checked `TryRead` and `TryWrite` methods (snake case outside C#).
Rust retains the driver's error type. In the other three languages callbacks use zero for
success. The direct flag selects command semantics. Drivers remain responsible for bus access
and their own concurrency. A generic masked update cannot handle a protected sequence.

### C# ground equipment

Reference RegForge.Hse. Open the generated index off the UI thread. The factory chooses
an independently owned transport for each endpoint. This example uses loopback for scalar
operations. For hardware connect the corresponding RFGP port using the endpoint path or slot.
Slots follow ascending byte address. Each transport sees local byte offsets, never a second
addition of BaseAddress. Open validates map digests before opening links and checks each
device with PING. It throws on setup failures and disposes already opened links.

```csharp
using var rack = SocClient.Open("out/soc/rack.hse.json",
    ep => new InMemorySimTransport(ep.Manifest));
var written = await rack.WritePhysicalAsync("CH.DRIVE.LEVEL", 1500, "mV");
if (!written.Success) throw new IOException(written.Error!.Message);
var volts = await rack.ReadPhysicalAsync("CH.DRIVE.LEVEL", "V");
if (!volts.Success) throw new IOException(volts.Error!.Message);
Console.WriteLine(volts.Value); // 1.5
var operations = await rack.BatchAsync([
    new("IP.GUARDED.LEVEL", 3), new("IP.PROTECTED", 7), new("IP.PROTECTED")
]);
if (!operations.Success) Console.WriteLine(operations.Error);
```

Use relative, case-insensitive paths. Fields retain SI conversion, LUT interpolation and
saturation from their local manifest. Hardware aliases use their declared offset. Simple
writes perform required unlock keys or a matching duplicate shadow write while holding the
session gate. Hardware timing windows still apply. Mixed side effects, unsupported shadow
and mask combinations, reset-only locks, conditional or indexed accesses and mailbox
sequences require dedicated drivers. No generic read-modify-write is attempted on these paths.

For an actual device use `WriteMemoryAsync("CH.TABLE", 3, 50)` and
`ReadMemoryAsync("CH.TABLE", 3)` for the last word. Indices start at zero and use the
declared stride. Push and pop use `PushAsync("CH.STREAM", 123)` and `PopAsync("CH.STREAM")`.
Unmodified loopback does not emulate memory windows, FIFO state or coherent captures.
Use `CommitAsync("CH.UPDATE", [7, 8])` to stage two words with hardware commit on the last
word. `SnapshotAsync("CH.FREEZE")` reads the hardware capture word first. Both arrays follow
ascending address order even on a big-endian device. Only declared hardware snapshots provide
a coherent sample. A batch orders transactions on this client and cannot exclude another bus master.

A batch first validates every request. Failures report Code, Path, Completed, Uncertain and
the original exception. Completed counts complete logical operations. Uncertain means a device
operation started and the effects may be partial. Reconcile with hardware before retrying any
such operation. There is no rollback. Cancellation while queued or before dispatch cancels the task.
Cancellation between completed batch entries returns a cancelled error and the completed count.
An in-progress synchronous exchange or protected sequence runs to completion or its own timeout.

### Python ground equipment

With the RegForge Python runtime importable, use the same BENCH index as the Windows workbench.

```python
from regforge_hse import InMemorySimTransport, SocClient

with SocClient.open("out/bench/soc/bench.hse.json",
                    lambda ep: InMemorySimTransport(ep.manifest)) as bench:
    bench.write("EAST.ADC1.CONTROL.GAIN", 3)
    assert bench.read("WEST.ADC1.CONTROL.GAIN") == 5
    assert bench.write_physical("CH.CAL.TRIM", -0.75, "V") == 254
    assert bench.read_physical("CH.CAL.TRIM", "mV") == -1000
```

The TRIM field encodes half-volts in signed eight-bit two’s complement. A tie rounds away from zero. CURVE interpolates a calibration table, saturating to the nearest endpoint outside its range. The executable `examples/hierarchy/explorer.py` checks both conversions against the same examples as the C# client. This synchronous Python adapter uses the existing register driver and propagates its exceptions. The asynchronous batch, memory, FIFO and group operations above use C#. Both adapters require trusted generated indexes and independent transports for each endpoint.

Continue with [08 · Bus adapters and a memory window](design-08.md).
