# Optimal packing and explicit field positions

[Manual](index.md) · Register design

Use `regforge pack` to design a new register layout from a field inventory. The planner minimizes the number of registers under the requested constraints. It produces an ordinary Cameo-Reg file for review. Keep the accepted file under version control because equally small solutions can put fields at different addresses.

## Run the sensor example

Use the [checkout setup](index.md) for the Release CLI and a new output directory. Put the [Z3 executable](https://github.com/Z3Prover/z3) on PATH. Only planning and the associated tests require Z3. Generating hardware from an accepted proposal does not invoke the solver.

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
| alignment | Positive LSB multiple in bits, up to the word width. Defaults to one. For byte alignment use 8. |
| access | One of rw, ro, wo, w1c or w1p. Different access modes occupy separate words. A ro field has a hardware input and w1c has hardware set. |
| reset | Unsigned integer raw code that fits the field. Default zero. |
| group | Same case-sensitive identifier requires the same register. Members can have gaps. Ungrouped fields can occupy remaining space. |
| clock | Omit for the bus clock. Otherwise match a declared clock by name. Only rw and ro use the multi-cycle handshake in this planner. |
| shadow | Default false. True requires bus-clock rw. The entire word follows the [shadow commit protocol](shadow.md). |

Declare additional clocks with a top-level array such as `"clocks": [{"name":"adc_clk","reset":"adc_rst_n","mhz":50}]`. Provide distinct pin names and a positive integer frequency. Members of an atomic group must agree on access, clock and shadow policy. Co-location permits one bus transaction. Software must still select all required byte lanes. Use a [mailbox](mailboxes.md) for a coherent update across several registers.

## How the minimum is established

The planner partitions fields by access, clock and shadow policy. These classes cannot share words, so the global minimum is the sum of the class minima. For each class the initial lower bound is the total field width divided by usable bits per word, rounded up. Z3 checks successively larger counts. Aligned intervals must stay within the word, avoid reserved ranges and be disjoint from other fields in that word. The first satisfiable count is minimal because all smaller candidates are either below the capacity bound or unsatisfiable.

Word numbering follows first use to remove equivalent permutations. Physical bit masks independently check the returned placements before RegForge parses the proposal and checks the elaborated fields. The objective counts registers. It does not minimize gates, routing, toggle activity or timing delay. There is no existing-address preservation objective, per-word hole list or optimization of an existing .rfg.

## Failure and recovery

An impossible group, inconsistent input, missing solver, unresolved answer, solver timeout or compiler error yields no proposal. The search has a 30-second budget. Keep the last accepted file. Revisit mandatory groups and alignment before reducing constraints. For example two one-bit fields aligned to bit multiples of eight cannot share an eight-bit word. No amount of extra words resolves that group.

The CLI requires an existing parent directory and refuses to replace a destination. On success, inspect the file before adopting it. Compare candidate revisions with [diff](diff.md). Programmatic callers use `RegForge.Core.Packing.RegisterPacker.Pack` with a typed PackingRequest or a JSON string. Check PackingResult.Success before using Source or RegisterCount. The API itself writes no files. There is no MCP adapter for this operation yet.

## Ordinary source placement

The existing .rfg parser keeps a cursor per register. In an lsb0 register, an explicit bit 7 followed by an automatic three-bit field puts that field at bits 10 through 8. Low gaps remain open. A field without brackets consumes one bit. Parentheses request a width, and brackets specify positions. The bit_packing setting controls software representation.

```text
field ENABLE   : rw = 1
field CONT     : rw = 0
field OSR (4)  : rw = 4
field GAIN (3) : rw = 2
```

In the [24-bit ADC](design-07.md), OSR begins at bit 2 and has mask 0x3C. GAIN begins at bit 6. Pin externally committed positions explicitly. Use [groups](groups.md) for repeated declarations and [field diagnostics](fields.md) for overlaps.
