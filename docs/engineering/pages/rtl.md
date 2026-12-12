# Independent bus replay

The executable F# model in `tests/conformance/Oracle.fsx` has no dependency on the compiler or either RTL generator. The source of its register semantics is the minimal GPIO specification. The supplied SystemVerilog and VHDL benches consume the same trace on successive clock edges.

## Transaction format

Each line of `transactions.txt` holds write flag, byte address, 32-bit data, four byte strobes, 16 input pins, expected error flag and expected pre-write data. Addresses, words, strobes and pins use hexadecimal. The model issues five initial reads and 4,096 write/read pairs with seed 31831. The first row is numbered 1.

- GPIO_OUT and GPIO_DIR require both the enable and data byte lanes to participate. A zero enable bit preserves the old state.
- GPIO_IN reads the current external pins. An attempted write must report an error.
- PWM_CFG ignores reserved bits 7 through 1. The duty and period fields honor byte strobes.
- Address 16 is unmapped. An access must report an error.

Each bench checks readiness, response validity and error status. Data is checked on successful reads only. The initial reset and consecutive accesses are exercised at the direct interface. These finite checks make no claim about asynchronous clocks, arbitration or every bus adapter. The repository's directed benches provide separate coverage for those features.

## Diagnosing a failure

Row 3 was the first observed mismatch on the original VHDL backend. The live input was 0x4137 and the response was zero. Replaying the same seed also exercises partial writes. Preserve the failing trace before regenerating it with a different SDK or seed.
