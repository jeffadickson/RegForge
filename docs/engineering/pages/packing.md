# Optimal packing and explicit field positions

[Manual](index.md) · Register design

Use `pack` in Cameo-Reg or `rf.pack` in Cameo-script when the compiler can choose positions. Give stable published registers explicit offsets. Keep JSON inventories for external tools. Both native languages build the same register model and run design checks before emitting hardware, headers or manifests.

## Mandatory deep audit

Run `regforge audit examples/packing/native.rfg` for a read-only review. This command builds the requested representations in memory and prints the evidence as JSON. Use the same arguments for a .cameo file. A normal generation runs the same checks automatically. There is no bypass switch. An audit checks a fresh generation. It does not scan a directory of previously edited files.

Place Icarus Verilog (iverilog) and Yosys on PATH for SystemVerilog generation, including the default all-target build. These tools are distinct from optional Z3 packing verification. Both must run successfully within the tool deadline. Treat unavailable tools, an inconclusive proof and a nonzero exit as failed checks. Generation without RTL still runs the model and applicable artifact checks. The commands below assume the [checkout setup](index.md) has defined the Release CLI and an output directory.

```powershell
foreach ($d in @('examples/packing', $out)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
dotnet $cli audit examples/packing/native.rfg --emit verilog,json,c,cpp,md
if ($LASTEXITCODE) { throw 'Review the failing rule' }
dotnet $cli generate examples/packing/native.cameo -o $out --emit verilog,json,c,cpp,md
if ($LASTEXITCODE) { throw 'Generation rejected' }
$reports = Join-Path $out 'audit'
if (!(Test-Path -LiteralPath $reports -PathType Container)) { throw $reports }
Get-Content -LiteralPath (Join-Path $reports 'sensor.audit.json')
```

| Rule | Evidence |
| --- | --- |
| AUD001 | Repeated attribute arguments or field modifiers are input errors. Keep a single assignment. |
| AUD100 | Unique output paths, nonempty content and SHA-256 digests of UTF-8 output bytes. |
| AUD101 | Independent address intervals, bit owners, mask and reset reconstruction, clock and shadow checks. |
| AUD102 | Original constraints against final packed fields. Capacity and pinned words bound the minimum. A separate search checks word count and preferred group splits when needed. Unused bits include reservations. |
| AUD103 | Independent model comparisons for every selected output family. See [independent artifact checks](#independent-artifact-checks) for scope. |
| AUD104 | Icarus elaboration of the requested SystemVerilog bundle, Yosys driver, loop and latch checks on the core, plus SAT checks. |
| AUD105 | SoC window and base-address consistency in C, C++, SVD and HTML. |

The SAT harness extracts byte-mask assignments from the generated register core and compares them with the expected lane for every bit. For shadowed blocks it also instantiates the emitted shadow primitive and compares committed data and mismatch flags with a separate reference for four steps from reset. This is bounded evidence. CDC checks inspect the digital connections and stages. Physical timing, metastability, complete peripheral behavior and unbounded equivalence are outside these checks. Additional output formats have inventory and hash checks. A digest alone cannot establish semantic correctness.

On success the CLI writes `audit/<block>.audit.json` under the main output directory. The external pack command writes a sibling .audit.json beside the new proposal. These reports record checks, milliseconds, evidence, diagnostics and hashes. Keep a separate packing lock for ABI stability. The publication transaction stages files next to their destinations, rejects collisions and restores earlier files after a failed replacement. If recovery itself fails, retain the reported backup paths. This is rollback for handled failures, without a guarantee of atomic visibility to readers or crash recovery across directories. The compiler API exposes PipelineResult.Audit and requires the unchanged result.Files collection for publication.

## Choose a search mode

Both `generate` and `pack` accept `--packing-mode`. The choice applies to all new regions in the operation.

| Mode | Guarantee on success | Needs Z3 |
| --- | --- | --- |
| optimal (default) | Fewest occupied words under the declared constraints | No |
| fast | First-fit placement with no minimum claim | No |
| verified | Native minimum with a second minimum computed by Z3 | Yes |

For example, `regforge generate examples/packing/native.rfg -o out --packing-mode verified` cross-checks the occupied word count and preferred group splits. The placements may differ. RegForge keeps the native placement and checks its physical constraints. Supply Z3 on PATH only for this mode. An inconclusive result, missing executable or count disagreement aborts verified generation. An infeasible native search stops without publishing a layout.

Fast mode processes pinned groups first and then works by decreasing group width. It backtracks within an atomic group and never revisits an earlier group. If placement fails, try optimal mode. Widths 12, 11, 3, 2, 2 and 2 in a 16-bit region illustrate the tradeoff. First fit puts 3 beside 12 and needs three words. The exact solution fits 12 + 2 + 2 and 11 + 3 + 2 in two words. Certified reports require optimal or verified. Use locked replay without a mode override.

For .NET callers use `RegisterPacker.Pack(request, PackingMode.Optimal)` or supply a `PackingSession` to the native frontend. Check Success, IsOptimal and RegisterCount separately. Probes counts attempted placements across bounds, including backtracked choices. For native regions the pack log records the mode, count and probes.

## Keep related fields together

Use a group inside a pack region to describe one set of fields. A plain group or an existing @atomic_group keeps its members in one word. No other options are required. This is independent of reusable declaration groups outside pack regions.

| Option | Placement rule |
| --- | --- |
| together | Members share a register. Other fields can use the remaining bits. This is the default. |
| contiguous | All members occupy a single run of physical bits. Reserved bits, gaps and intervening fields break the run. The compiler can permute members. |
| ordered | Physical starting bits increase in declaration order. Gaps are allowed. Combine with contiguous for a fixed sequence without gaps. |
| exclusive | Only members of this group can occupy the word. Unused bits stay free of other fields. |
| prefer_together | The compiler may split the group. Exact modes minimize words first, then the number of split preferred groups within each compatible access, clock and shadow policy. |

Contiguous, ordered and exclusive each require together. In Cameo-Reg, prefer_together alone turns off the default together. Explicitly requesting both is an error. Use together=false alone to leave fields independent. A group name is case-sensitive, scoped to the region and must have at least one member. Declare each group once. Multiple @group attributes may specify different options. A repeated setting is an error.

### Cameo-Reg example

```text
@regblock(name = "settings", addr_width = 10, data_width = 32, auto_health = false)
block settings {
    pack CONTROL {
        @group(together = true, contiguous = true, ordered = true)
        group TIMING {
            field DIVIDER (4) : rw = 0
            field PERIOD (12) : rw = 0
        }
        @group(exclusive = true)
        group CALIBRATION {
            field TRIM (8) : rw = 0
            field SCALE (8) : rw = 0
        }
        @group(prefer_together = true)
        group DISPLAY {
            field LEVEL (8) : rw = 0
            field COLOR (8) : rw = 0
        }
    }
}
```

The two timing fields occupy 16 consecutive bits with DIVIDER at the lower end. Even on an msb0 block the ordering rule follows physical LSB numbers. The two display fields fill the remaining 16 bits. The calibration fields own the second word and leave 16 bits unused. Sharing a register allows a single bus update when the software writes all required lanes. Grouping alone adds no hardware commit mechanism.

### Equivalent Cameo-script example

```text
// Same inventory and grouping constraints as groups.rfg.
rf.block("settings", "1.0.0", 10, 32, 100MHz, "direct, axi4_lite", "little", "lsb0",
    "packed_views", "generic", "async_low", false, "")
rf.pack("CONTROL", -1)
// After name: together, contiguous, exclusive, preferTogether, ordered.
rf.pack_group("TIMING", true, true, false, false, true)
rf.pack_group("CALIBRATION", true, false, true, false, false)
rf.pack_group("DISPLAY", false, false, false, true, false)
rf.pack_field("DIVIDER", 4, "rw", 0, 1, -1, -1, "TIMING", "", false)
rf.pack_field("PERIOD", 12, "rw", 0, 1, -1, -1, "TIMING", "", false)
rf.pack_field("TRIM", 8, "rw", 0, 1, -1, -1, "CALIBRATION", "", false)
rf.pack_field("SCALE", 8, "rw", 0, 1, -1, -1, "CALIBRATION", "", false)
rf.pack_field("LEVEL", 8, "rw", 0, 1, -1, -1, "DISPLAY", "", false)
rf.pack_field("COLOR", 8, "rw", 0, 1, -1, -1, "DISPLAY", "", false)
rf.end_pack()
```

Call rf.pack_group inside rf.pack, before the first member. Pass the name followed by five Booleans in order — together, contiguous, exclusive, preferTogether, ordered. Use exactly the same name in rf.pack_field. Existing scripts that only specify the group string retain their same-word rule.

### When a preference splits

In an 8-bit word, two independent 5-bit fields each leave 3 bits. A preferred pair of 3-bit fields splits across the two words. Mark the same pair together and it needs a third word. At equal minimum word counts, keeping one extra preferred group intact wins. Splitting one group across three words costs one preference, just like splitting it across two. Incompatible policies are placed separately and each compatible subset is scored independently. Fast mode tries an earlier member's word first and makes no optimality claim.

### Check both inputs

From the checkout root after the Release build, follow the [checkout setup](index.md) for $cli.

```powershell
if (!(Test-Path -LiteralPath 'examples/packing' -PathType Container)) { throw 'Run from the repository root' }
foreach ($ext in 'rfg', 'cameo') {
    dotnet $cli audit "examples/packing/groups.$ext" --emit json
    if ($LASTEXITCODE) { throw "Grouping failed for $ext" }
}
```

AUD102 checks each final placement, including locked replay. For exact modes it checks for a smaller feasible layout and, if a preferred group split, a layout using the same word count with fewer splits. Verified mode also compares both objectives with Z3. Changing a rule invalidates a reviewed lock even when the new layout could use the same offsets. Regenerate and review the lock before adopting the change.

## Mix manual and optimized registers

This is `examples/packing/native.rfg`. The manual VERSION register takes byte offset 0. CONTROL starts at the next free word. ENABLE stays at bit zero in CONTROL_0. The two timing fields must share one word. LIMIT requires shadow writes, so the planner assigns it its own word. ENDPOINT follows at byte offset 12.

```text
@regblock(name = "sensor", addr_width = 10, data_width = 32, auto_health = false)
block sensor {
    @reg(offset = 0)
    reg VERSION { field ID [7:0] : rw = 1 }

    @pack(name = "CONTROL", optimize = "register_count")
    pack CONTROL {
        field ENABLE [0] : rw = 0, word = 0
        field MODE (3) : rw = 0
        field GAIN (8) : rw = 0, alignment = 4
        @atomic_group(name = "timing")
        group TIMING {
            field PERIOD (8) : rw = 0
            field DIVIDER (4) : rw = 0
        }
        reserved [15:12]
        field LIMIT (8) : rw = 0, shadow = true
    }

    reg ENDPOINT { field ACTIVE [0] : ro = 0 }
}
```

A plain `pack CONTROL { ... }` already minimizes register count. Use `@pack(offset = 32)` for a fixed byte base. Word numbers start at zero relative to that base and use the block address stride. A word pin of 7 leaves room for gaps. Only occupied words count toward the minimum, and the next automatic register follows the highest word. The compiler checks collisions with manual registers. It never moves them to make space.

A field without a width uses one bit. Parentheses give a width. Brackets pin the range in the block's declared bit order. The alternative `bit = 8` pins the physical least significant bit, including in msb0 blocks. Use one notation per field. Alignment, bit and reserved ranges use physical LSB-zero numbering. Use `clock = "adc_clk"` for a previously declared domain. Groups inside a pack are atomic. They do not create reusable register templates.

## Generate fields in Cameo-script

In `examples/packing/native.cameo`, set GAIN_WIDTH with `-P GAIN_WIDTH=6` to try another inventory. Use these calls between ordinary register declarations in a script after rf.block.

```text
let gainWidth: integer = rf.param("GAIN_WIDTH", 8)
rf.pack("CONTROL", -1)
rf.pack_field("ENABLE", 1, "rw", 0, 1, 0, 0, "", "", false)
rf.pack_field("MODE", 3, "rw", 0, 1, -1, -1, "", "", false)
rf.pack_field("GAIN", gainWidth, "rw", 0, 4, -1, -1, "", "", false)
rf.pack_field("PERIOD", 8, "rw", 0, 1, -1, -1, "TIMING", "", false)
rf.pack_field("DIVIDER", 4, "rw", 0, 1, -1, -1, "TIMING", "", false)
rf.reserved(15, 12)
rf.pack_field("LIMIT", 8, "rw", 0, 1, -1, -1, "", "", true)
rf.end_pack()
```

The arguments of rf.pack_field are name, width, access, reset, alignment, bit, word, group, clock and shadow. Use -1 to let the compiler choose a bit, word or region base. Empty group and clock strings mean independent placement and the bus clock. Close the region with rf.end_pack before declaring another register.

## Review and freeze the ABI

Use the [checkout setup](index.md) to locate the Release CLI and an output directory. These commands also work with the script example. Keep the report in a separate file under version control.

```powershell
foreach ($d in @('examples/packing', $out)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$spec = 'examples/packing/native.rfg'
$lock = Join-Path $out 'sensor.lock.json'
dotnet $cli generate $spec -o $out --emit json,verilog,cpp --freeze-layout $lock
if ($LASTEXITCODE) { throw 'Packing failed' }
Get-Content -LiteralPath $lock
dotnet $cli generate $spec -o $out --emit json,verilog,cpp --locked-layout $lock
if ($LASTEXITCODE) { throw 'Layout changed' }
```

The --packing-report option is an alias for --freeze-layout. Both require a new file in an existing directory. Read layout.regions for offsets, register counts and field positions. Utilization is payload bits divided by total occupied word bits, including reserved bits in the denominator. CONTROL uses 32 of 64 bits, or 50%. For each policy, lowerBound starts the search and minimum is the first satisfiable count. Every intermediate count was unsatisfiable. The report summarizes the search and contains no independently checkable proof certificate.

Locked generation checks the request, revalidates the placements and verifies the final ABI including manual fields. It bypasses Z3 and reuses the recorded evidence. The checksum detects accidental edits. Review the file's provenance before trusting it. If constraints or offsets change, generate a fresh report under another name and compare the maps before adopting it. Without --locked-layout, equal minima may yield different layouts. Before switching from the earlier Z3 default, freeze the published layout with the earlier compiler or keep its explicit .rfg. Existing version 1 locks are replayable.

## External JSON workflow

Use `regforge pack` to turn an external field inventory into an explicit Cameo-Reg proposal. Review and version that file. Generating hardware from the explicit proposal requires no solver.

```powershell
foreach ($d in @('examples/packing', $out)) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
$proposal = Join-Path $out 'sensor.rfg'
dotnet $cli pack examples/packing/sensor.json -o $proposal --log-file (Join-Path $out 'pack.ndjson')
if ($LASTEXITCODE) { throw 'No layout published' }
Get-Content -LiteralPath $proposal
dotnet $cli generate $proposal -o $out --emit rtl,json,c
if ($LASTEXITCODE) { throw 'Generation failed' }
```

The [sample inventory](https://github.com/jeffadickson/RegForge/blob/main/examples/packing/sensor.json) has eight fields. Reserving the high nibble of every 16-bit word leaves twelve usable bits. Taking widths 5, 5, 7, 7 in order with first fit uses three words. An optimal arrangement puts one 5-bit and one 7-bit field in each of two words.

| Byte offset | Contents in a minimum solution | Reason |
| --- | --- | --- |
| 0 and 2 | One MODE and one LIMIT per word | Together the four ordinary settings need 24 usable bits |
| 4 | PERIOD and DIVIDER | Same atomic group and ADC clock |
| 6 | READY | Read-only live input |
| 8 | CONFIG | Shadowed software configuration |

The five-word result saves one 16-bit slot over that first-fit baseline. The optimizer can exchange which LIMIT shares a word with MODE_A. Read the generated masks before writing firmware.

## Describe the field inventory

The request uses case-sensitive JSON properties. Unknown and duplicate keys fail validation. The block requires a name and a nonempty fields array. Use ASCII identifiers starting with a letter or underscore. Field names must be unique even when case is ignored.

```json
{
  "name": "controls",
  "dataWidth": 16,
  "reserved": [{ "lsb": 12, "width": 4 }],
  "fields": [
    { "name": "MODE", "width": 3, "access": "rw", "group": "update", "reset": 2 },
    { "name": "GAIN", "width": 8, "access": "rw", "alignment": 4, "group": "update" }
  ]
}
```

| Property | Meaning |
| --- | --- |
| dataWidth | 8, 16, 32 or 64 bits. Default 32. The output uses a direct bus, natural byte stride, 32 address bits and no automatic health words. |
| reserved | Optional array of physical lsb and width pairs repeated in every word. Overlapping exclusions form a union. |
| width | Positive number of adjacent bits. The planner never splits a field. |
| bit and word | Optional nonnegative physical LSB and relative word pins, independently selectable. |
| alignment | Positive LSB multiple in bits, up to the word width. Defaults to one. For byte alignment use 8. |
| access | One of rw, ro, wo, w1c or w1p. Different access modes occupy separate words. A ro field has a hardware input and w1c has hardware set. |
| reset | Unsigned integer raw code that fits the field. Default zero. |
| group | Same case-sensitive identifier requires the same register. Members can have gaps. Ungrouped fields can occupy remaining space by default. |
| rules | Optional object repeated identically on each member. Use together, contiguous, exclusive, preferTogether and ordered. For a preference specify `{"together":false,"preferTogether":true}`. |
| clock | Omit for the bus clock. Otherwise match a declared clock by name. Only rw and ro use the multi-cycle handshake in this planner. |
| shadow | Default false. True requires bus-clock rw. The entire word follows the [shadow commit protocol](shadow.md). |

Declare additional clocks with a top-level array such as `"clocks": [{"name":"adc_clk","reset":"adc_rst_n","mhz":50}]`. Provide distinct pin names and a positive integer frequency. Members of an atomic group must agree on access, clock and shadow policy. Co-location permits one bus transaction. Software must still select all required byte lanes. Use a [mailbox](mailboxes.md) for a coherent update across several registers.

## How the minimum is established

When all words share one reservation mask and no baseline is supplied, the planner partitions fields by access, clock and shadow policy. These classes cannot share words, so the global minimum is the sum of the class minima. For each class the initial lower bound is the total field width divided by usable bits per word, rounded up, or the number of distinct pinned words if larger. The C# search tries successively larger word counts. It precomputes allowed positions and tests collisions with 64-bit masks. After pinned groups are placed, words with identical occupancy admit the same suffix placements when no soft preferences apply. When preferences matter the search distinguishes nonempty words by membership and disables occupancy-only caching. The search can skip equivalent choices and cache exhausted states. A bounded cache limits storage, and explicit search frames avoid deep recursion. Aligned intervals must stay within the word, avoid reserved ranges and be disjoint from other fields in that word. The first satisfiable count is minimal because all smaller candidates are either below the capacity bound or unsatisfiable.

Free word numbering follows first use to remove equivalent permutations. Physical bit masks independently check the returned placements before RegForge parses the proposal and checks the elaborated fields. The objective counts registers. It does not minimize gates, routing, toggle activity or timing delay. Supply a previous map or per-word reservations to select the joint placement search described below. Use `measure-pack` to compare implementation costs across legal candidates.

## Physical reservations and changes to a published map

A reservation such as `reserved [31:24] word = 0` applies only to the first word of the region. Omitting the word keeps the old behavior of repeating the mask in every word. The equivalent script call is `rf.reserved_word(0, 31, 24)`. An external JSON reservation may include the integer `word` alongside `lsb` and `width`. Overlapping exclusions form a union. An unused, completely excluded physical word contributes zero occupied registers.

The original map in `examples/packing/previous.rfg` stores RED at byte 0, bit 0 and BLUE at byte 4, bit 0. The revised inventory adds GREEN and reserves the first word's high byte. From the checkout root, use the Release compiler with an existing output directory.

```powershell
foreach ($dir in @('examples/packing', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
$old = 'examples/packing/previous.rfg'
dotnet $cli generate examples/packing/revision.rfg -o $out --preserve-layout $old --emit json,verilog
if ($LASTEXITCODE) { throw 'ABI preservation failed' }
dotnet $cli audit examples/packing/revision.cameo --prefer-layout $old --emit json,verilog
if ($LASTEXITCODE) { throw 'Incremental placement failed' }
```

Supply a reviewed baseline specification with explicit positions. An old optimizing script re-evaluates under today's compiler. A baseline register such as COLOR_1 supplies the previous positions for fields in pack COLOR. Each baseline field is identified by its region and unique field name. To reuse manually assigned layouts, keep existing ordinary registers outside the pack and associate a candidate region with numbered registers using this convention. Width and stride must match. Plan each pack inside a free address interval. Final DRC rejects any overlap with other regions or manual registers.

Preserve mode checks the old contract and refuses incompatible placement. Prefer mode counts a surviving field once if its absolute byte offset, physical LSB or width changed. It minimizes that count before occupied words and split preferences. Removed fields do not participate in this score. Adding a field is free. An ordinary optimization may put all three channels in one word, but preserving both positions requires two. This is a positional compatibility objective. Review the ABI diff for removals and behavioral changes before publishing. Use `--locked-layout` separately for exact replay. A fresh `--freeze-layout` report records the prior points for independent auditing.

Word-specific masks or prior positions require a joint search across all access, clock and shadow policies. The solver keeps distinguished physical labels and at most one ordinary label per field. The independent interval audit reconstructs the occupied words and prior-position cost. In verified mode Z3 first checks the assignment, then checks whether a strictly better tuple exists. A timeout or disagreement prevents publication.

## Compare measured FPGA implementations

`measure-pack` compares 2 to 16 user-supplied candidates on the iCE40 HX8K CT256 target. Use distinct filenames and an existing empty directory outside the source tree. The command requires the native Icarus, Yosys and nextpnr-ice40 executables on PATH. It accepts a common block name and matching geometry with 1 to 64 uniquely named, plain hardware-readable RW fields in active-low, little-endian 8, 16 or 32-bit direct blocks. Omit automatic health, external registers, locks and hardening for this experiment.

```powershell
foreach ($dir in @('examples/packing', $measure)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
dotnet $cli measure-pack routing $measure examples/packing/cost_a.rfg examples/packing/cost_b.rfg
if ($LASTEXITCODE) { throw 'Candidate measurement failed' }
```

Each layout runs the same seed 54235 logical trace with eight writes and eight readbacks per field, remapped to the actual bus positions. The workflow checks readbacks, captures address and write-data transitions in a VCD and performs synthesis and placement and routing with a 25 MHz clock constraint and identical seed. The route tool chooses pin locations, so use these figures for this bounded experiment only. Preserve the VCD, trace, report, netlist, source and logs to reproduce a result.

The `area` objective minimizes routed logic-cell usage. `routing` minimizes the largest sum of routing delays on a reported critical path in ns. `switching` minimizes address and write-data bit changes on the sampled trace. `frequency` maximizes estimated achieved MHz. `selection.json` reports the selected layout, nondominated candidates, measured data and source and trace hashes. Results compare these implementations only. They provide no board timing, power or universal optimality guarantee.

## Failure and recovery

An impossible group, inconsistent input, search timeout or compiler error yields no proposal. Each region has a 30-second search budget shared with any requested cross-check. A large or tightly constrained search can still take exponential time. Keep the last accepted file. Revisit mandatory groups and alignment before reducing constraints. For example two one-bit fields aligned to bit multiples of eight cannot share an eight-bit word. No amount of extra words resolves that group.

The CLI requires an existing parent directory and refuses to replace a destination. On success, inspect the file before adopting it. Compare candidate revisions with [diff](diff.md). Programmatic callers use `RegForge.Core.Packing.RegisterPacker.Pack` with a typed PackingRequest or a JSON string. Check PackingResult.Success before using Source or RegisterCount. The API itself writes no files. The [MCP server](hse.md) exposes `regforge.pack` with `input`, `output` and optional switches.

## Ordinary source placement

The existing .rfg parser keeps a cursor per register. In an lsb0 register, an explicit bit 7 followed by an automatic three-bit field puts that field at bits 10 through 8. Low gaps remain open. A field without brackets consumes one bit. Parentheses request a width, and brackets specify positions. The bit_packing setting controls software representation.

```text
field ENABLE   : rw = 1
field CONT     : rw = 0
field OSR (4)  : rw = 4
field GAIN (3) : rw = 2
```

In the [24-bit ADC](design-07.md), OSR begins at bit 2 and has mask 0x3C. GAIN begins at bit 6. Pin externally committed positions explicitly. Use [groups](groups.md) for repeated declarations and [field diagnostics](fields.md) for overlaps.

## Independent artifact checks

AUD103 interprets the emitted representations in memory against the elaborated block.
AUD100 records paths and hashes. An extra file without a recognized semantic check now
fails AUD103 even if the caller asks the auditor to calculate a new digest. Selected
principal artifacts must exist. Optional adapters are required when selected and present
in the hardware model. A SoC variant can submit its local register manifest alone for
inspection. When software companions are also emitted, each sequence helper must use the
correct transfer direction and ordered offsets.

| Representation | Independent comparison |
| --- | --- |
| Register manifest, C and C++ | Model geometry and reset data, register identity, field masks and positions. JSON includes field policy and clock metadata. C++ conversion tests include the expected header. |
| Wide and grouped registers | Manifest word positions and trigger identity. Ordered read and write callbacks in C, C# and Python. |
| CMSIS-SVD and IP-XACT | Nested XML register and field inventories, offset, width, reset, read/write class and slices. SVD memory depth and stride. |
| WaveDrom | Reconstruct positions by accumulating segment lengths, including gaps. Check bit orientation, access and reset labels. |
| Markdown, HTML, CSV, AsciiDoc, reStructuredText and LaTeX | Register offsets and register-local field rows. HTML includes navigation anchors. |
| SVG | Address and reset labels, register headings, architecture geometry and packet-frame description. |
| Rust, UVM and Cameo bring-up | Rust typed offsets, resets and field masks. UVM map entries, memory depth, field policy, volatility and reset. Bring-up identity constants. |
| SystemVerilog and VHDL | Module or entity interface geometry. SystemVerilog adapter-specific address and data ports, primitive identities and the separate AUD104 checks. VHDL register offsets. |
| Chisel, SpinalHDL, Amaranth and Clash | Bound module and principal request and response types or argument mappings. |
| Formal and simulation outputs | Target module, clock, reset and selected response obligations. SymbiYosys top and proof depth. Direct testbench widths, cocotb strobes, SharpTestBench types and HSE loopback setup. |
| XDC and SDC | Count executable commands. Check expected crossing delays, replica preservation and UART exceptions when applicable. |

AUD105 additionally inspects each system SVD peripheral with its own registers, field
effects and byte window. For a hierarchical system it follows the HTML leaf sections
to local maps, absolute addresses and field rows. Existing system binding and RTL checks
run independently.

Use `--emit sequences` to request C# and Python sequence callbacks for a grouped or wide
block. The C sequence header accompanies `--emit c`. Requesting the JSON manifest
alone selects neither companion. The auditor requires each selected companion with
the correct register ordering whenever the block supports a transferable sequence.

Run `ArtifactFamilyTests` with the normal regression gate to exercise malformed exports
before publication. For example, changing only the WaveDrom gap length can shift every
later field while leaving the field names intact. The reconstructed bit cursor detects
that change. Missing outputs and unsupported additions are also tested.

This gate covers selected observable properties of each generator family. It does not
validate every expression, syntax rule, timing endpoint, style, or visual detail. A
passing comparison alone does not establish standards conformance, functional equivalence
or downstream tool compatibility. Translation-only outputs and external tooling have
their own verification paths.
