# Compiler contracts

The canonical files are `docs/compiler.sdoc` and `docs/review.sdoc`. New contracts are inferred drafts. A passing example does not close an entire requirement. The xUnit inventory test checks that every single-bit EmitTargets value has a unique requirement ID.

## Verification chain

The frontends produce the shared register model. Design rule checks elaborate the calibration and the schema identity before any file is emitted. The pipeline selects generators. Their outputs feed downstream tools, drivers and manifests. The selector test compares combined and isolated outputs against the reviewed examples, with the documented difference for Markdown links to SVGs.

RF-BUS-ORDER and RF-BUS-STEP trace to the SpaceWire model. RF-BUS-W1C uses both that model and the masked event truth table. MaskedEventSlicesRespectTheDataBoundary checks legal and malformed 16-, 32- and 64-bit layouts. The executable bus tests cover 32-bit designs.

RF-ADAPTER-AR, RF-ADAPTER-TRANSFER and RF-ADAPTER-APB connect the shared address buffer and wrapper generators to the executable adapter checks. See [adapter traffic](rtl.md) for timing, addressing and stall conventions. AdapterContractTests covers reset variants and generated port and parameter lists separately from bus behavior.

## Output inventory

- RF-EMIT-VERILOG covers SystemVerilog block and applicable hardening and clock crossing primitives in `Rtl/VerilogGenerator.cs`.
- RF-EMIT-VHDL covers VHDL-2008 register block in `Rtl/VhdlGenerator.cs`.
- RF-EMIT-CHISEL covers Chisel black-box wrapper in `Software/EcosystemGenerators.cs`.
- RF-EMIT-SPINALHDL covers SpinalHDL black-box wrapper in `Software/EcosystemGenerators.cs`.
- RF-EMIT-AMARANTH covers Amaranth wrapper in `Software/EcosystemGenerators.cs`.
- RF-EMIT-CLASH covers Clash wrapper in `Software/EcosystemGenerators.cs`.
- RF-EMIT-CAMEOEMBED covers Cameo bring-up script in `Software/CameoEmbedGenerator.cs`.
- RF-EMIT-AXI4LITE covers AXI4-Lite adapter for an enabled bus in `Rtl/VerilogGenerator.cs`.
- RF-EMIT-AXI4FULL covers AXI4 burst adapter for an enabled bus in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-TILELINKUL covers TileLink-UL adapter for an enabled bus in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-APB4 covers APB4 adapter for an enabled bus in `Rtl/VerilogGenerator.cs`.
- RF-EMIT-UART covers UART bridge and dual-master top for enabled debug in `Rtl/UartDebugGenerator.cs`.
- RF-EMIT-CONSTRAINTS covers XDC and SDC timing constraints in `Rtl/ConstraintsGenerator.cs`.
- RF-EMIT-TESTBENCH covers self-checking SystemVerilog bench in `Rtl/TestbenchGenerator.cs`.
- RF-EMIT-COCOTB covers cocotb test in `Rtl/TestbenchGenerator.cs`.
- RF-EMIT-SHARPTESTBENCH covers SharpTestBench source and applicable physical tests in `Rtl/TestbenchGenerator.cs`.
- RF-EMIT-CDCBRIDGE covers clock crossing bus wrapper for a bridge configuration in `Rtl/VerilogGenerator.cs`.
- RF-EMIT-RISC covers AXI-to-RISC bridge for an enabled bus in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-WISHBONE covers Wishbone adapter for an enabled bus in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-SPISLAVE covers SPI slave for an enabled peripheral in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-EXTCHIP covers external chip adapter when enabled in `Rtl/BusAdaptersGenerator.cs`.
- RF-EMIT-CMSISSVD covers CMSIS-SVD description in `Software/EcosystemGenerators.cs`.
- RF-EMIT-UVMRAL covers UVM register model in `Software/EcosystemGenerators.cs`.
- RF-EMIT-RUST covers Rust register module in `Software/EcosystemGenerators.cs`.
- RF-EMIT-FORMAL covers formal contracts and applicable harnesses in `Rtl/FormalContractGenerator.cs`.
- RF-EMIT-CPP covers C++20 header and applicable unit tests in `Software/CppHeaderGenerator.cs`.
- RF-EMIT-CHEADER covers C99 register header in `Software/CHeaderGenerator.cs`.
- RF-EMIT-REGMAPJSON covers versioned machine-readable manifest in `Software/RegMapJsonGenerator.cs`.
- RF-EMIT-HTML covers HTML datasheet in `Docs/HtmlDocGenerator.cs`.
- RF-EMIT-MARKDOWN covers Markdown datasheet with SVG links only when SVGs are requested in `Docs/MarkdownDocGenerator.cs`.
- RF-EMIT-ASCIIDOC covers AsciiDoc datasheet in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-RST covers reStructuredText datasheet in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-LATEX covers LaTeX datasheet in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-CSV covers CSV register inventory in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-WAVEDROM covers WaveDrom description in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-IPXACT covers IP-XACT description in `Docs/MultiFormatDocGenerators.cs`.
- RF-EMIT-SVG covers SVG architecture, memory map and register diagrams in `Docs/SvgBitfieldRenderer.cs`.
