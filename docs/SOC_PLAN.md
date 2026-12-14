# Hierarchical register integration plan

Decision baseline 76dd400, .NET 11. The block owner defines local offsets, packing, clock domains and hardware semantics. A parent owns byte address windows, reservations and instance parameters. Apply each parent base once. Each child retains its independent build and verification flow.

## Reuse decision

Keep the RegForge lexer, hermetic Cameo VM, parameter loader, register pipeline, flat SoC exporters and audited publisher. The existing three-instance JSON example is the compatibility probe. [PeakRDL 1.5.0](https://pypi.org/project/peakrdl/1.5.0/) (LGPLv3, Python) supplies register tooling and [FuseSoC 2.4.7](https://pypi.org/project/fusesoc/2.4.7/) (BSD-2-Clause, Python) supports HDL package and build integration. Neither package directly consumes both native inputs and the audited .NET model. Adopting either as the internal planner would add a runtime and require translation of packing and ABI semantics. Source review only, no qualification or third-party code import. Keep external build integration possible through files and the CLI.

## Milestone 1 • Composition

1. Parse native system declarations and run isolated Cameo scripts. Retain the flat JSON adapter. Resolve imports relative to their owners and detect cycles.
2. Elaborate each distinct leaf and parameter tuple once, using bounded independent workers. Place fixed windows and reservations first. Minimize the enclosing span of aligned automatic windows at each level.
3. Verify containment, disjointness, alignment, local offsets and final addresses. Freeze the reviewed hierarchy and reject drift before publication. Preserve byte-identical output timestamps.
4. Exercise two levels of reuse, parameter variation, shuffled declarations, invalid layouts, audit faults, lock drift and stable output. Run the eight repository gates before committing.

## Milestone 2 • Integration

1. Generate a direct single-master register interconnect with one-hot routing, local byte addresses, backpressure and unmapped errors. Preserve leaf clock crossings. Check representative routes and stalls in simulation.
2. Generate C#, C++, Rust and Python hierarchical accessors and a navigable manual from the same model. Verify addresses and field behavior against independent expectations in each language.
3. Run independent consumer and documentation jobs concurrently with isolated artifacts. Serialize competing Release builds and gate runs. Record coverage, mutation outcomes, limits and reproducible commands. Run all eight gates before committing.

Requirements RF-SOC-HIER and RF-SOC-INTEGRATION. Keep generated outputs local. Mandatory audits are repeated even when output bytes can be reused.
