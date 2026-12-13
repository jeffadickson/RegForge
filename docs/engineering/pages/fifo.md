# FIFO direction and backpressure

[Manual](index.md) · Register design

The direction is from software’s point of view. A write pushes CMD_FIFO, and a read pops RESP_FIFO. STREAM_FIFO combines transmit and receive behavior at one address.

## In the specification

[examples/08_bus_adapters_fifo_mem.rfg, line 38](https://github.com/jeffadickson/RegForge/blob/main/examples/08_bus_adapters_fifo_mem.rfg#L38)

```text
    @reg(reg_num = 1, kind = "fifo_tx")
    reg CMD_FIFO {
        /// 32-bit command word pushed into TX FIFO
        field DATA [31:0] : wo = 0
    }

    /// RX-Only Hardware FIFO Register (SW reads pop; empty returns bus SLVERR!)
    @reg(reg_num = 2, kind = "fifo_rx")
    reg RESP_FIFO {
        /// 32-bit response word popped from RX FIFO
        field DATA [31:0] : ro = 0, hw = w
    }

    /// Bidirectional Hardware FIFO Data Port (writes push TX FIFO, reads pop RX FIFO)
    @reg(reg_num = 3, kind = "fifo_bi")
    reg STREAM_FIFO {
        /// Bidirectional FIFO data word
```

## Work through the case

Present an empty receive port and check the error result. Supply one word and verify that one accepted read consumes it exactly once. Hold the transmit side full for a separate negative test. Avoid speculative reads and automatic retries of uncertain writes.

Inspect the [complete register map](design-08.md) for the reset values and offsets used here.

## Follow the design

- [Memory window boundaries](windows.md)
- [Register map manifest](out-json.md)
