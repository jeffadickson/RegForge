# Logical values and physical byte lanes

[Manual](index.md) · Register design

Start with the value software should see. For DATA = 0x4536271A, the low nibble is always A. Three independent settings determine how you name that nibble and transfer its byte.

| Cameo-Reg setting | Choice | What changes |
| --- | --- | --- |
| bit_order | lsb0 (default) or msb0 | Index zero labels the least or most significant bit. The value stays the same. |
| endian | little (default) or big | The lowest byte address holds the least or most significant byte of the logical word. |
| bus_endian | little or big, defaults to endian | The lowest byte address maps to lane zero or the highest active lane. Lane zero is bus bits 7 through 0. |

## Predict a read before connecting the driver

Read the address column from left to right. Read the numeric bus word as a hex number with its most significant digit on the left. Each strobe bit enables its own bus lane.

| endian | bus_endian | Bytes at increasing addresses | Numeric bus word | Enable logical low byte |
| --- | --- | --- | --- | --- |
| little | little | 1A 27 36 45 | 0x4536271A | 0001 |
| little | big | 1A 27 36 45 | 0x1A273645 | 1000 |
| big | little | 45 36 27 1A | 0x1A273645 | 1000 |
| big | big | 45 36 27 1A | 0x4536271A | 0001 |

Matching orders leave the word unchanged. Different orders reverse the active bytes and their enables together. A single byte always stays put. Mixed-order transfers wider than one byte require complete bytes (DRC291).

## Write one byte, then one field

In [mixed32.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/endian/mixed32.rfg), big logical order meets a little bus. The msb0 declaration LOW [28:31] names physical bits 3 through 0. HIGH [0:27] starts at physical bit 31 and ends at bit 4.

1. Reset DATA and check the raw bus read is 0x1A273645. A logical reader returns 0x4536271A.
2. Write bus data 0xC5000000 with enable 1000. The logical result is 0x453627C5. LOW becomes 5 and HIGH becomes 0x453627C. A byte enable touched both fields.
3. Reset again. To change only LOW to 5 in this ordinary RW register, read the logical word, preserve the upper 28 bits and merge 5. Write 0x45362715 through a logical accessor. Avoid this read-modify-write sequence for registers with read or write side effects.

In [mixed24.rfg](https://github.com/jeffadickson/RegForge/blob/main/examples/endian/mixed24.rfg) the orders are reversed and bit labels use lsb0. Logical 0x36271A reads as bus word 0x1A2736. Enable 100 selects the logical low byte. Count three active lanes even when a software variable has four bytes. Confirm the target permits a 32-bit MMIO access at that address before using a 32-bit carrier.

## Decide who converts

- C MMIO helpers, C++ MmioBus and typed Rust register accessors convert between bus words and logical values. Supply logical words to a custom C++ Bus. Rust raw Device access uses bus words. Check how the processor maps a volatile load to bus lanes before assuming the host CPU order matches the peripheral.
- RFGP addresses use little-endian 32-bit encoding. Payload words follow logical endian and strobe bit zero selects the logical low byte. The UART bridge maps payload and strobes to the core bus. Do not swap a word again in the client.
- Manifest masks and shifts use physical bit positions. Keep declared endpoints for display. YAML and exchange preserve the numbering choice. Exchange v1 defaults missing bus_big to the logical order. Native SystemRDL uses rf_bus_big for a separate bus order. Its power-of-two register widths exclude 24 bits. Use the native specification or exchange for that width.

## Reproduce the check

From the repository root with the Release CLI built, generate each example into its own directory. The Endian tests also inspect raw words so a matching read and write mistake cannot hide in a round trip.

```powershell
foreach ($dir in 'examples/endian','src/RegForge.Cli/bin/Release/net11.0','tests/RegForge.Tests') {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
foreach ($width in 24,32) {
    $out = Join-Path (Get-Location) "mixed$width"
    if (!(Test-Path -LiteralPath $out -PathType Container)) { New-Item -ItemType Directory -Path $out }
    dotnet src/RegForge.Cli/bin/Release/net11.0/regforge.dll generate "examples/endian/mixed$width.rfg" -o $out --emit all
    if ($LASTEXITCODE) { throw "Generation failed for $width" }
}
dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~Endian
```

See the [SpaceWire specification](https://github.com/jeffadickson/RegForge/blob/main/examples/02_big_endian_spacewire.rfg#L11), [complete register map](design-02.md), [independent bus replay](rtl.md) and [register map manifest](out-json.md).
