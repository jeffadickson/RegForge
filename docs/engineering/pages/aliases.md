# Two addresses for shared storage

[Manual](index.md) · Register design

An alias refers to an existing register. HUB_CTRL_ALIAS exposes ENABLE and LOOPBACK through a second address. Compare the field lists because the primary register also declares a pulse.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 69](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L69)

```text
    @reg(offset = 0x084, alias_of = "HUB_CTRL")
    reg HUB_CTRL_ALIAS {
        field ENABLE   : rw = 1
        field LOOPBACK : rw = 0
    }
```

## Work through the case

Write LOOPBACK through the alias, then read HUB_CTRL. Repeat in the opposite direction. The pulse retains its primary behavior at either address. A duplicate declaration without alias_of describes different storage.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Alternate register addresses

An alias is a second address for the entire same word. Its declared fields must agree with the canonical fields. Omitted fields inherit their complete target definitions, including pulse behavior. Omission does not hide a field. Locks, auto-relock, shadow staging, upper-half masks, and hardening apply to the underlying register regardless of which address the bus uses. Aliases cannot chain and support local standard registers only. Use an ordinary local word for an alias target. A port with FIFO, external, memory-window or cross-domain semantics requires its own decoder.

In examples/relationships/aliases.rfg write 0xA5 to PERMIT, then write 0x1201 to MIRROR at 8. Reading CONTROL at 4 returns 0x1201. Another write to either view requires a fresh unlock. CONFIG at 12 and ALTERNATE at 16 share a shadow stage. The first write can go to 12 and the matching second write to 16. Reading either address between the writes cancels the pending value.

The register map exposes alias_of for alternate addresses. Retargeting an alias changes the schema hash even if every field position stays fixed. A Yosys SAT check compares emitted SystemVerilog read and write selectors and lock accounting against the modeled byte offsets with symbolic operation and lock state. This proof concerns address selection. RegForge also exercises concrete transfers in generated testbenches, and both HSE simulators use one storage slot per backing register.

## Conditional register access

In examples/relationships/gated.rfg, CONFIG and MIRROR share the same storage. The read_when attribute accepts a read if CONTROL.MODE is nonzero. The write_when attribute accepts a write if the low two bits of MODE equal 2. To check this behavior, write 0x20 to CONTROL, write 0x1234 to CONFIG, then change CONTROL to 0x10. The previous value remains readable through both addresses. A subsequent write fails. Clearing MODE denies reads as well.

Supply a quoted field comparison, for example `"CONTROL.MODE & 3 == 2"`. Equality and inequality accept unsigned decimal or hexadecimal values. An optional nonzero field-local mask selects comparison bits. Values must fit the selected bits. For Cameo-script call `rf.guard("CONTROL.MODE != 0", "CONTROL.MODE & 3 == 2")` after opening the register. Use an empty argument to leave one direction unconditional.

The source must be a different, unguarded local standard register with a stored RW field. Aliases inherit the complete predicate from their backing register. The destination must be a local standard word. Clocks, external ports, wide groups, FIFOs, memories, self references and cyclic expressions are excluded. Each comparison uses the committed field value at the accepting clock edge. Denial returns an error and zero read data, blocks software strobes and leaves auto-relock state unchanged. Independent hardware updates still run. Both the mask and expected value in the generated register map are already shifted to physical bit positions.

# Indexed bank access

Use an additional data address when a host expects a selector followed by data. In `examples/relationships/indexed.rfg`, write `0x20` to offset 0 to select channel 2 through bits 5 and 4. The next transfer at offset 4 reads or writes the same hardware as direct address `0x30`. A one-byte strobe there updates the low byte alone. Index 3 has no channel. Either operation on the data port then returns a decode error. A failed read returns zero and a failed write leaves every channel unchanged. Direct member addresses remain active regardless of the selector.

Declare a dedicated plain RW selector, then use `@reg(offset = 4, indexed_bank = "CH", index_by = "SELECTOR.CHANNEL")` on the matching data word. Declare the backing array with `@bank(name = "CH", count = 3, offset = 0x20, stride = 8)`. In Cameo-script call `rf.indexed("CH", "SELECTOR.CHANNEL")` while defining the data register. Use the prefix of a repeated one-register `rf.instantiate` group for the bank name.

C# `device.WriteIndexed("DATA_PORT", 2, 123)` and Python `device.write_indexed("DATA_PORT", 2, 123)` both issue two transfers. Read using `ReadIndexed` or `read_indexed`. Helpers reject an out-of-range index before changing the selector. The selector remains at the selected value. Hold a shared bus lock across both transfers if another client might change the selector. There is no implicit increment, atomic hardware pairing or protection against interleaving. The manifest exposes `indirect` with mask and shift in physical bits, selector offset, bank start and stride in bytes, and member count.

DRC086 requires a single plain RW selector field, a valid reset index, at least two evenly spaced bank words and exactly one member per consecutive index. Use matching plain RW data fields. The bus-domain selector, port and members cannot have access predicates, locks, hardware updates, mailbox semantics or hardening. Bank members cannot be aliased. This feature adds an alternate path to an addressable bank. It does not compress the direct address space.

The directed RTL tests exercise successful and reserved selections, byte strobes, gated aliases, one-shot locks and shared shadow state. They require Icarus and vvp. The C# and Python packet tests exercise selector shifts independently.

## Follow the design

- [DRC035 · Aliases and special registers](kinds.md)
- [Register map manifest](out-json.md)
