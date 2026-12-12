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

## Diagnosing a failure

Row 3 was the first observed mismatch on the original VHDL backend. The live input was 0x4137 and the response was zero. Replaying the same seed also exercises partial writes. Preserve the failing trace before regenerating it with a different SDK or seed.
