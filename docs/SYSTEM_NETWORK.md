# Configurable system interconnect

Run `regforge soc examples/network/bench.soc.rfg --views examples/network/bench.views.rfg -o build/bench`. Use `bench.views.cameo` for the equivalent script. The optional declaration lives alongside the address spaces.

```text
network round_robin(4, 1, 32) {
    read DMA FASTREG
    write DMA SLOWREG
}
```

The four settings select arbitration, outstanding operations per master, registered decode stages and timeout in bus clocks. The example grants DMA read access to FASTREG and write access to SLOWREG. Other aliases already in its allowlist permit both operations unless restricted. A restriction cannot add visibility. A missing mapping, a disallowed operation or a transfer outside the selected window completes with an error and zero data, without a leaf request. Per-register policies still apply after routing. Each physical port has a fixed identity, ordered by ascending master ID. For this example port 0 is CORE (7) and port 1 is DMA (21). No request contains an editable master ID.

Use `rf_bench_network_top` to instantiate the actual leaf modules through this network. Compile the existing sources listed in `soc/rtl.json` and add `soc/bench_network.sv` and `soc/bench_network_top.sv`. The original unfiltered `rf_bench_top` and its single-request fabric remain available to trusted integration logic. They provide no master enforcement. Designate the intended module as synthesis top. Omit the network declaration entirely for the original generation path. Layout serialization includes the network settings, so changing a restriction or arbitration policy requires review of the lock.

## Ports and transfer sizes

Each packed array starts at master 0 in its low bits. The direct protocol transfers when `m_valid` and `m_ready` are high on the rising bus clock. Hold every request field stable until then. Each port has one `m_write` bit, a 64-bit byte address, 64 bits of right-justified data, eight right-justified byte strobes, a two-bit size and an eight-bit opaque tag. Size is log2(bytes). Codes 0 through 3 mean one, two, four or eight bytes. The fabric shifts strobes and write data into the native word lanes, dispatches one aligned leaf operation and right-justifies the corresponding read result. Lane 0 is the low bus byte. Register endianness conversion occurs inside the existing register block.

For example a halfword write at 0x1002 with data 0xABCD and strobes 0b10 updates only bits 31 to 24 of the 32-bit bus word at 0x1000. A wider master accesses a narrower target by choosing a transfer that fits the target. Misalignment, a strobe outside the selected lanes, a transfer wider than the native word, or a transfer into stride padding is an error. The converter never splits an operation across multiple registers. This avoids repeating side effects. A narrow read still performs the native register read, including its usual read side effects. A zero-strobe write is forwarded to the ordinary leaf strobe and side-effect rules.

The system accepts 1 to 32 masters and aligned 8, 16, 32 or 64-bit leaf words. The maximum dispatch rate is one leaf request per bus clock. A master has 1 to 16 ordered completion slots plus 0 to 8 elastic input stages. The first enabled stage captures the decoded destination. Distinct leaves execute concurrently. A leaf accepts one command at a time because its reply has no tag. A later reply can arrive before an older one, but each master retires in request order. Once `m_reply` is high, the data, tag and error remain valid until `m_take` is high at an edge. An indefinitely stalled master eventually fills its buffers. Other masters can continue.

## Arbitration and recovery

`fixed` prefers the lowest eligible port number and can starve other ports. `round_robin` advances after a dispatch. When a request remains eligible, at most one grant per competing port precedes its turn. This is a bound in grants, not elapsed time. A busy destination, earlier buffered request or full completion queue removes a port from eligibility. An unaccepted downstream command holds arbitration until acceptance or timeout.

A timeout of zero disables the watchdog. The maximum is 65535 clocks. The ready wait and response wait each get a separate budget. Acceptance or response on the deadline wins. A command that times out before acceptance is withdrawn from the internal direct port. A command that times out after acceptance may already have had side effects. The fabric returns one error and quarantines that leaf until it discards the orphan reply. During quarantine, attempts to use that leaf fail without dispatch. If the reply never arrives, reset all endpoints together. Reset flushes in-flight work, so upstream logic must discard pending transactions too. The leaf contract requires a registered reply pulse, no earlier than the cycle following acceptance.

## Protocol front ends

For a protocol-specific system compile `bench_bridges.sv` and `bench_<protocol>_top.sv` alongside the network and original sources. Select `rf_bench_<protocol>_top`. Each physical port is prefixed `bus0_`, `bus1_` and so on. Standalone `rf_bench_<protocol>_bridge` modules can also drive one native port each in a mixed-protocol design. These are synchronous 32-bit control-bus front ends with 64-bit byte addresses and one active transfer per bridge. Clock-domain adaptation stays at the leaf boundary.

| Protocol | Supported transfer |
|---|---|
| `axi_lite` | Separate AW and W capture in either order, independent AR buffering, held R and B responses and SLVERR. |
| `apb4` | Setup capture, extended access, byte strobes and PSLVERR on completion. |
| `wishbone` | Classic byte-addressed cycle, SEL, ACK or ERR. After an aborted cycle drain any pending reply. |
| `ahb_lite` | NONSEQ and SEQ address phases, 8/16/32-bit data phases, wait states and two-cycle ERROR. Supply HREADY from the active bus mux. |
| `avalon_mm` | Single-transfer interface with waitrequest, byteenable, readdatavalid, writeresponsevalid and response. Issue read and write separately. |

The protocol test runs one trace per interface against a backpressured reference model and again against the complete generated system. On the real leaves, writing byte 1 of DOORBELL at 0x1004 produces no pulse, while writing bit 0 in byte 0 produces exactly one pulse. Both runs interrupt a transfer with a coordinated reset.

These front ends target individual CSR transactions. They do not generate external master-side buses at the leaves or implement protocol-specific burst engines. Use the separate AXI4 Full leaf wrapper for the supported AXI burst interface. Bridge wires preserve only address, data, size, byte enables and response status. No privilege sidebands are used for access control.

## Reproducing the measurements

Run `dotnet test tests/RegForge.Tests --filter FullyQualifiedName~SocNetworkTests --logger "console;verbosity=detailed"`. The stress test uses a simulated 100 MHz clock, two continuously requesting readers of a single leaf, 96 reads per port, one registered reply per dispatch and randomized response acceptance from xorshift32 seed `0x534F4334`. Queue depth is four and timeout is 32. Latency counts clock edges from native acceptance to response consumption inclusive of backpressure, using the difference of edge numbers. Request stalls count valid without ready, and response stalls count reply without take, summed across physical ports. The measured trace begins after the reset and directed tests. A nearest-rank calculation gives the distribution. System clock timing closure and performance on physical silicon remain unmeasured.

## Simulated network measurements

The two-leaf fixture places a 32-bit word at logical 0x1000 and a 64-bit word at 0x1100. Before collecting samples, the directed test exercises concurrent owners on different leaves, high 64-bit byte lanes, queue saturation, stale responses, and reset. In a separate 64-grant trial with both requesters continually eligible, round robin alternates exactly. Fixed priority serves port 0 on every grant. This trial gives no finite service guarantee for the lower-priority port.

The following Icarus simulations used the network RTL generated by the integration build for the example configuration and synthetic leaf models. These counts characterize that traffic pattern. They exclude generation time, external protocol cycles and actual leaf CDC latency.

| Policy | Stages | Transfers | Cycles | Transfers / cycle | Stalled request port-cycles | Held response port-cycles | p50 | p95 | p99 | Max |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Round robin | 0 | 192 | 385 | 0.499 | 572 | 65 | 2 | 4 | 5 | 5 |
| Round robin | 1 | 192 | 386 | 0.497 | 566 | 60 | 6 | 8 | 9 | 10 |
| Round robin | 3 | 192 | 388 | 0.495 | 554 | 56 | 14 | 16 | 17 | 17 |
| Fixed | 1 | 192 | 386 | 0.497 | 380 | 59 | 4 | 6 | 7 | 195 |

Lower input stall counts can reflect buffering and earlier completion by a preferred master. In this trace the single shared leaf can accept another request only after the previous registered response has been captured. Added stages mainly move waiting time behind acceptance. Compare maximum latency as well as percentiles when service to both ports matters.
