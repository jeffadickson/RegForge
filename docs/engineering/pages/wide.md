# Splitting a wide declaration

[Manual](index.md) · Register design

A 128-bit register on a 32-bit bus spans four addresses. Set its width to choose the representation. Select a commit or snapshot group when the words have to change together.

## Choose word order and reset

In [the adapter example](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L76), `AES_KEY_128` occupies byte offsets 0x90, 0x94, 0x98 and 0x9C. The generated suffixes `_W0` through `_W3` always follow ascending addresses. With little-endian word order the first word holds bits 31 through 0. With big-endian word order it holds bits 127 through 96. The separate `bus_endian` setting controls byte swapping within a bus word.

The two [coherent transfer examples](https://github.com/jeffadickson/RegForge/tree/main/examples/coherent) describe the same hardware. In Cameo-Reg, use quoted hexadecimal for an unsigned reset wider than 64 bits.

```text
@reg(offset = 0, width = 128, commit_group = "SETPOINT")
reg TARGET {
    field VALUE [127:0] : rw = "0xFEDCBA98_76543210_01234567_89ABCDEF"
}
@reg(offset = 16, width = 96, snapshot_group = "CLOCK")
reg TIMEBASE {
    field TICK [95:0] : ro = 0, hw = w
}
```

In Cameo-script, set the group while the register is active. Call `rf.wide_reset` immediately after the field.

```text
rf.reg("TARGET", 0, 128)
rf.commit_group("SETPOINT")
rf.field("VALUE", 127, 0, "rw")
rf.wide_reset("0xFEDCBA98_76543210_01234567_89ABCDEF")
rf.end_reg()
rf.reg("TIMEBASE", 16, 96)
rf.snapshot_group("CLOCK")
rf.field("TICK", 95, 0, "ro")
rf.end_reg()
```

The logical width can reach 65,536 bits, subject to available address space and tool limits. The data bus stays at its declared width. A partial most-significant word places its valid bits at the low end. Each physical word needs a declared field. The splitter preserves each crossing field's bit slices, access and reset. A reset must fit the original field. Use explicit scalar words for per-field conversions, enums, signed interpretation, pulses that require software strobes or range constraints.

## Choose when data becomes visible

| Operation | First word | Intermediate words | Last word |
| --- | --- | --- | --- |
| Ordinary wide register | Immediate | Immediate | Immediate |
| Write `commit_group` | Stage | Stage | Publish all words on this edge |
| Read `snapshot_group` | Read and capture all inputs | Read captured data | Read captured data and retire |

For an ordinary split register, a reader can see a mixture of old and new values. Select a commit group for an indivisible hardware update. While writing `TARGET`, a read still returns the active value until the final write succeeds. For a live counter, a snapshot read of `TIMEBASE_W0` captures both upper words even if the counter advances before the next read.

Separate registers can share a group. The example pairs `LOWER` at byte offset 32 with `UPPER` at 40 and captures `COUNT` at 48 together with `RATE` at 56. The gaps require no transactions. Groups are local to the block, case-insensitive and independent.

- Use ascending byte offsets, with all byte strobes asserted for each write. Repeating the first address starts fresh. An out-of-order member or partial write signals a bus error and aborts the sequence. Reset also aborts. Other groups may interleave.
- Use at least two members in one clock domain. Commit members require ordinary software RW storage. Snapshot members require live RO hardware inputs. The checker rejects aliases, locks, hardening, banks and CDC on sequence members.
- Serialize initiators, including debug and interrupt handlers. Hardware keeps one cursor per group without a master ID or timeout. After an error, restart at the first address. For a clock crossing, use a [mailbox](mailboxes.md).

## Use the software interface

The [register map](out-json.md) includes `logical_words` with logical bit positions and `sequences` with ordered physical names and trigger registers. The JSON target emits only the manifest. Use `--emit sequences` for C# and Python callbacks under `sw/csharp` and `sw/python`. The C header target emits `sw/c/coherent_sequences.h`.

```csharp
// read and write accept byte offsets and host-normalized full words.
// Both callbacks must report bus errors by throwing.
coherent_Sequences.Write_Wide_TARGET(write, System.Numerics.BigInteger.One << 100);
var ticks = coherent_Sequences.Read_Wide_TIMEBASE(read);
coherent_Sequences.Write_Group_LIMITS(write, new ulong[] { 5, 13 });
var sample = coherent_Sequences.Read_Group_SAMPLE(read);
```

Python uses `write_wide_target(write, value)` and `read_wide_timebase(read)`. C uses arrays of `uint64_t` words in address order, an opaque context pointer and a Boolean callback result. Check the returned status before using data. Logical convenience functions are limited to compatible access modes. A wider group takes priority over any one of its members. The individual physical word accessors remain available.

## Check the protocol

After generating the coherent example, run its generated SystemVerilog testbench and the separate `wide_probe.sv` and `wide_probe.vhd` fixtures against the corresponding generated register block. The probes deliberately vary live inputs, read during staging, skip addresses, restart and reset. They target the direct bus and VHDL-2008 or SystemVerilog simulation.

See also the [complete adapter map](design-08.md) and [PeakRDL write buffering](https://peakrdl-regblock.readthedocs.io/en/latest/udps/write_buffering.html) and [read buffering](https://peakrdl-regblock.readthedocs.io/en/latest/udps/read_buffering.html) for related design concepts. RegForge uses the ordered protocol defined here.
