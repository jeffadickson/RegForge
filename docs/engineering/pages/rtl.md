# Independent bus replay

The executable F# model in `tests/conformance/Oracle.fsx` has no dependency on the compiler or either RTL generator. The source of its register semantics is the minimal GPIO specification. The supplied SystemVerilog and VHDL benches consume the same trace on successive clock edges.

## Transaction format

Each line of `transactions.txt` holds write flag, byte address, 32-bit data, four byte strobes, 16 input pins, expected error flag and expected pre-write data. Addresses, words, strobes and pins use hexadecimal. The model issues five initial reads and 4,096 write/read pairs with seed 31831. The first row is numbered 1.

- GPIO_OUT and GPIO_DIR require both the enable and data byte lanes to participate. A zero enable bit preserves the old state.
- GPIO_IN reads the current external pins. An attempted write must report an error.
- PWM_CFG ignores reserved bits 7 through 1. The duty and period fields honor byte strobes.
- Address 16 is unmapped. An access must report an error.

Each bench checks readiness, response validity and error status. Data is checked on successful reads only. The initial reset and consecutive accesses are exercised at the direct interface. These finite checks make no claim about asynchronous clocks, arbitration or every bus adapter. The repository's directed benches provide separate coverage for those features.

## SpaceWire control and status

The second reference in `tests/conformance/SpaceWire.fsx` models `examples/02_big_endian_spacewire.rfg` in bus-byte order. The logical MSB0 byte containing LINK_START and AUTO_START is bus lane zero. The initial LINK_CTRL word is 0x34120A40 on the bus. Writing 0x53505752 instead of the bus-ordered 0x52575053 must fail. After the correct key, a read of the lock exposes both the completed step and the unlocked bit as 0x03000000.

In `spacewire.txt` pins 7–0 carry TX_CRED, 11–8 carry STATE and 12 sets RX_ERR. RX_ERR occupies bus bit 3 and clears on an enabled one. An event arriving during a clear remains pending. The 23 directed requests include invalid addressing and protected writes. Seed 74129 adds 4,096 write/read pairs for 8,215 requests. This model checks the register interface. It does not simulate a SpaceWire link or inject ECC faults.

## Masked event truth table

The third reference in `tests/conformance/Events.fsx` uses a dedicated 32-bit fixture. The low 16 bits are write-one-to-clear events, with one enable per bit in the upper half. A clear requires both byte strobes, its enable and a one in the matching data bit. Hardware events on the 16 pins take precedence. Each of the 16 event positions sees all 16 combinations of prior state, clear request, enable and hardware set for all 16 strobe values. The initial reset read and 256 groups of four operations give 1,025 requests.

The harness generates all three designs with the Release CLI before compiling them. Each simulator receives identical traces. A new GHDL work library prevents a previous analysis from providing obsolete entities.

## Adapter traffic and backpressure

The direct interfaces and AMBA interfaces share a single register bank model in the compiler. The independent F# adapter reference uses two arrays of four bytes. It never calls a generator. Address 0 resets to 0x12345678, address 4 resets to 0xABCDEF01 and address 8 must return an error. Each row of `adapters.txt` contains write flag, byte address, data, byte strobes, expected error, expected read data, signed AW/W skew and response stall length.

Run `scripts/check_conformance.ps1` as described in the [setup](index.md). RegForge generates the register block and adapters using `tests/conformance/adapters.rfg`. The CLI records each generation in a separate LogForge NDJSON file under the results directory. Icarus runs the same 2,053 requests in each of four modes. Each mode starts from a fresh reset.

| Mode | Adapter | Extra stimulus |
| --- | --- | --- |
| 0 | AXI4-Lite | Independent address and data arrivals |
| 1 | AXI4-Lite CDC | 10 ns bus clock and 14 ns register clock |
| 2 | AXI4-Lite to native RISC | Grant every fourth cycle and a late competing write |
| 3 | APB4 | Consecutive setup and access phases with continuous select |

### Read acceptance

The AXI read address channel advertises capacity using registered state. The read can issue immediately. When a write wins arbitration or the downstream bus stalls, the slave saves the accepted address. It refuses further read addresses until the previous response has been consumed. During a delayed native grant a selected read keeps its address and direction. A later write waits. Reset flushes partial transactions.

The AXI tests vary address and data skew from −3 to +3 cycles and stall the response channels for zero to seven cycles. They also reset after an address without data and issue a simultaneous read and write to different registers. Independent handshake counters catch extra or missing responses. A separate burst keeps reads and writes active together for 64 transactions in each direction with alternating valid and invalid addresses and independently stalled responses.

The structural check implements the input-to-output isolation rule in [Arm IHI 0022H, section A3.2](https://developer.arm.com/-/media/Arm%20Developer%20Community/PDF/IHI0022H_amba_axi_protocol_spec.pdf#page=41). Yosys lowers the processes, flattens the implementation and checks the combinational fan-in of all eight AXI output ports for paths from top-level inputs. The assertion fails if the expected port count changes. This check covers the generated probe. It does not establish complete AXI compliance, asynchronous metastability performance or timing closure.

## Diagnosing a failure

Row 3 was the first observed mismatch on the original VHDL backend. The live input was 0x4137 and the response was zero. Replaying the same seed also exercises partial writes. Preserve the failing trace before regenerating it with a different SDK or seed.
