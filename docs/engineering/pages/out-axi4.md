# AXI4 burst slave

[Manual](index.md) · RTL and integration targets

Start with a single beat, then exercise a short burst inside WAVE_RAM. Track the starting address, transfer size, beat index and final-beat marker. Read the emitted state machine before relying on a burst type.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination. The pipeline also checks `block.Buses.Contains(BusProtocol.Axi4Full)`. Check the block configuration if this file is absent.

```powershell
dotnet $cli generate examples/08_bus_adapters_fifo_mem.rfg -o $out --emit axi4
```

Open [`rtl/io_hub_axi4_full.sv`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/io_hub/rtl/io_hub_axi4_full.sv) in the complete [example 08](design-08.md) bundle. The isolated selection produces just the wrapper. Include the core and its primitive dependencies for integration.

## Byte addressing and framing

The wrapper accepts one burst at a time. An address and the accepted length, size, burst type and ID belong to the same transaction. Hold valid and payload stable until ready. Allow writes to complete before starting a dependent read. If both addresses arrive together the write takes priority. Responses retain their ID, data, status and final marker during stalls.

Each beat requests `2^AxSIZE` bytes on an 8-, 16-, 32- or 64-bit bus. DRC003 rejects an AXI4-Full bus with other data widths. Address arithmetic uses bytes even when register spacing exceeds a bus word. A transfer landing in a register-map hole gets the leaf's error response.

| AxBURST | Transfer count | Address behavior |
| --- | --- | --- |
| 00 FIXED | 1–16 | Reuse the starting address and byte lanes. |
| 01 INCR | 1–256 | Complete the first transfer and advance by the transfer size from its aligned base. |
| 10 WRAP | 2, 4, 8 or 16 | Start aligned to the transfer size. Wrap at the end of the naturally aligned region spanning the burst. |

The rules follow the burst-address equations in [Arm IHI 0022H, section A3.4](https://developer.arm.com/-/media/Arm%20Developer%20Community/PDF/IHI0022H_amba_axi_protocol_spec.pdf#page=48). Length on the bus is the number of transfers minus one. An unaligned INCR start uses only the remaining bytes of the first transfer. A FIXED transfer repeats that selection. Inactive read lanes return zero. Registers with read side effects still see a word read. Use full-width transfers for commands and FIFO data with whole-word semantics.

## Worked example using WAVE_RAM

On the 32-bit interface in example 08, write two halfwords with AWADDR 0x42, AWSIZE 1, AWLEN 1 and AWBURST 01. Present the following beats on successive W handshakes, allowing stalls.

| Beat | Byte addresses | WDATA | WSTRB | WLAST |
| --- | --- | --- | --- | --- |
| 0 | 0x42–0x43 | 0xABCD0000 | 1100 | 0 |
| 1 | 0x44–0x45 | 0x00001234 | 0011 | 1 |

The first word retains its low half. The external memory must apply mem_wave_ram_wstrb_o to each byte. A four-beat WRAP starting at 0x4C with size 2 visits 0x4C, 0x40, 0x44 and 0x48.

## Errors and recovery

An illegal type, size, length, WRAP alignment or crossing of a 4 KiB boundary or local address aperture suppresses all accesses for that burst. Each rejected read returns the requested number of beats with zero data and SLVERR. A rejected write drains through WLAST and returns one SLVERR. Out-of-lane strobes and early or missing WLAST suppress the offending write and subsequent beats. Already accepted writes remain in effect. A zero strobe generates no direct request. If WLAST never arrives the write channel waits until reset. The wrapper provides no timeout or rollback.

The directed test in tests/rtl_verify/tb_directed_axi4_full_and_tlul.sv checks actual RAM indices, response stalls, framing recovery, invalid requests, the 256-beat count and byte-lane behavior. Its 54 generated read sequences use xorshift seed 49004. Each byte is checked against its expected RAM byte index. These finite tests exercise a single 32-bit design. They do not establish full protocol conformance.

## Compiler reference

- CLI spellings include `axi4`, `axi4_full`, `axi4-full`. In C# select `EmitTargets.Axi4Full`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Rtl/BusAdaptersGenerator.cs) and [draft contract RF-EMIT-AXI4FULL](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
