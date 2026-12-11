using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates synthesizable bus &amp; off-chip hardware adapters:
/// 1. AXI4-Lite to RISC CPU Bus Adapter ({name}_axi_to_risc) + RISC Slave Wrapper ({name}_risc_slave)
/// 2. 4-Wire SPI Mode 0 Slave Register Bridge ({name}_spi_slave) with 2-FF SCLK/CS/MOSI synchronizers
/// 3. External Off-Chip SPI Master Adapter ({name}_ext_chip_adapter) for driving off-chip SPI ASICs/ADCs/PLLs
/// </summary>
public static class BusAdaptersGenerator
{
    /// <summary>
    /// Generates {name}_axi_to_risc.sv containing:
    /// - {name}_axi_to_risc : AMBA AXI4-Lite Slave -> Simple RISC/OBI Native Bus Master
    /// - {name}_risc_slave  : Simple RISC/OBI Native Bus Slave -> {name}_regblock wrapper
    /// </summary>
    public static string GenerateAxiToRisc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string axiSens = block.Reset is ResetStyle.SyncLow or ResetStyle.SyncHigh
            ? "posedge clk"
            : "posedge clk or negedge rst_n";
        string regRstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? "~rst_n" : "rst_n";
        var lockParams = VerilogGenerator.BuildLockParamList(block);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge AXI4-Lite <-> RISC / OBI Native Bus Adapter: {pfx}_axi_to_risc");
        sb.AppendLine("// Bridges AMBA AXI4-Lite transactions cleanly to a simple RISC CPU data bus:");
        sb.AppendLine("//   risc_req_o / risc_gnt_i / risc_we_o / risc_be_o / risc_addr_o /");
        sb.AppendLine("//   risc_wdata_o / risc_rvalid_i / risc_rdata_i / risc_err_i");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();

        sb.AppendLine($"module {pfx}_axi_to_risc (");
        sb.AppendLine("    input  wire                  clk,");
        sb.AppendLine("    input  wire                  rst_n,");
        sb.AppendLine("    // AMBA AXI4-Lite Slave Interface");
        sb.AppendLine($"    input  wire [{aw - 1}:0]           s_axi_awaddr,");
        sb.AppendLine("    input  wire [2:0]            s_axi_awprot,");
        sb.AppendLine("    input  wire                  s_axi_awvalid,");
        sb.AppendLine("    output wire                  s_axi_awready,");
        sb.AppendLine($"    input  wire [{dw - 1}:0]           s_axi_wdata,");
        sb.AppendLine($"    input  wire [{bw - 1}:0]           s_axi_wstrb,");
        sb.AppendLine("    input  wire                  s_axi_wvalid,");
        sb.AppendLine("    output wire                  s_axi_wready,");
        sb.AppendLine("    output reg  [1:0]            s_axi_bresp,");
        sb.AppendLine("    output reg                   s_axi_bvalid,");
        sb.AppendLine("    input  wire                  s_axi_bready,");
        sb.AppendLine($"    input  wire [{aw - 1}:0]           s_axi_araddr,");
        sb.AppendLine("    input  wire [2:0]            s_axi_arprot,");
        sb.AppendLine("    input  wire                  s_axi_arvalid,");
        sb.AppendLine("    output wire                  s_axi_arready,");
        sb.AppendLine($"    output reg  [{dw - 1}:0]           s_axi_rdata,");
        sb.AppendLine("    output reg  [1:0]            s_axi_rresp,");
        sb.AppendLine("    output reg                   s_axi_rvalid,");
        sb.AppendLine("    input  wire                  s_axi_rready,");
        sb.AppendLine("    // Simple RISC / OBI Native Bus Master Interface");
        sb.AppendLine("    output wire                  risc_req_o,");
        sb.AppendLine("    input  wire                  risc_gnt_i,");
        sb.AppendLine("    output wire                  risc_we_o,");
        sb.AppendLine($"    output wire [{bw - 1}:0]           risc_be_o,");
        sb.AppendLine($"    output wire [{aw - 1}:0]           risc_addr_o,");
        sb.AppendLine($"    output wire [{dw - 1}:0]           risc_wdata_o,");
        sb.AppendLine("    input  wire                  risc_rvalid_i,");
        sb.AppendLine($"    input  wire [{dw - 1}:0]           risc_rdata_i,");
        sb.AppendLine("    input  wire                  risc_err_i");
        sb.AppendLine(");");
        sb.AppendLine("    wire _unused_prot = &{1'b0, s_axi_awprot, s_axi_arprot};");
        sb.AppendLine();
        sb.AppendLine($"    reg               aw_hold; reg [{aw - 1}:0] aw_addr_r;");
        sb.AppendLine($"    reg               w_hold;  reg [{dw - 1}:0] w_data_r; reg [{bw - 1}:0] w_strb_r;");
        sb.AppendLine("    reg               wr_inflight, rd_inflight;");
        sb.AppendLine();
        sb.AppendLine("    wire aw_avail = aw_hold | s_axi_awvalid;");
        sb.AppendLine("    wire w_avail  = w_hold  | s_axi_wvalid;");
        sb.AppendLine("    wire can_wr   = aw_avail & w_avail & (~wr_inflight) & (~rd_inflight) & (~s_axi_bvalid);");
        sb.AppendLine("    wire can_rd   = s_axi_arvalid & (~can_wr) & (~wr_inflight) & (~rd_inflight) & (~s_axi_rvalid);");
        sb.AppendLine();
        sb.AppendLine("    assign s_axi_awready = (~aw_hold) & (~wr_inflight) & (~s_axi_bvalid);");
        sb.AppendLine("    assign s_axi_wready  = (~w_hold)  & (~wr_inflight) & (~s_axi_bvalid);");
        sb.AppendLine("    assign s_axi_arready = can_rd & risc_gnt_i;");
        sb.AppendLine();
        sb.AppendLine("    assign risc_req_o   = can_wr | can_rd;");
        sb.AppendLine("    assign risc_we_o    = can_wr;");
        sb.AppendLine("    assign risc_addr_o  = can_wr ? (aw_hold ? aw_addr_r : s_axi_awaddr) : s_axi_araddr;");
        sb.AppendLine("    assign risc_wdata_o = w_hold ? w_data_r : s_axi_wdata;");
        sb.AppendLine($"    assign risc_be_o    = can_wr ? (w_hold ? w_strb_r : s_axi_wstrb) : {{{bw}{{1'b1}}}};");
        sb.AppendLine();
        sb.AppendLine($"    always @({axiSens}) begin");
        sb.AppendLine("        if (!rst_n) begin");
        sb.AppendLine($"            aw_hold <= 1'b0; aw_addr_r <= {aw}'d0;");
        sb.AppendLine($"            w_hold  <= 1'b0; w_data_r  <= {dw}'d0; w_strb_r <= {bw}'d0;");
        sb.AppendLine("            wr_inflight <= 1'b0; rd_inflight <= 1'b0;");
        sb.AppendLine($"            s_axi_bvalid <= 1'b0; s_axi_bresp <= 2'b00;");
        sb.AppendLine($"            s_axi_rvalid <= 1'b0; s_axi_rdata <= {dw}'d0; s_axi_rresp <= 2'b00;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            if (s_axi_bvalid && s_axi_bready) s_axi_bvalid <= 1'b0;");
        sb.AppendLine("            if (s_axi_rvalid && s_axi_rready) s_axi_rvalid <= 1'b0;");
        sb.AppendLine("            if (can_wr && risc_gnt_i) begin");
        sb.AppendLine("                aw_hold <= 1'b0; w_hold <= 1'b0; wr_inflight <= 1'b1;");
        sb.AppendLine("            end else begin");
        sb.AppendLine("                if (s_axi_awvalid && s_axi_awready) begin aw_hold <= 1'b1; aw_addr_r <= s_axi_awaddr; end");
        sb.AppendLine("                if (s_axi_wvalid  && s_axi_wready)  begin w_hold  <= 1'b1; w_data_r  <= s_axi_wdata; w_strb_r <= s_axi_wstrb; end");
        sb.AppendLine("            end");
        sb.AppendLine("            if (can_rd && risc_gnt_i) rd_inflight <= 1'b1;");
        sb.AppendLine("            if (risc_rvalid_i) begin");
        sb.AppendLine("                if (wr_inflight && !s_axi_bvalid) begin");
        sb.AppendLine("                    wr_inflight <= 1'b0; s_axi_bvalid <= 1'b1; s_axi_bresp <= risc_err_i ? 2'b10 : 2'b00;");
        sb.AppendLine("                end else if (rd_inflight && !s_axi_rvalid) begin");
        sb.AppendLine("                    rd_inflight <= 1'b0; s_axi_rvalid <= 1'b1; s_axi_rdata <= risc_rdata_i; s_axi_rresp <= risc_err_i ? 2'b10 : 2'b00;");
        sb.AppendLine("                end");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        sb.AppendLine();

        // RISC Bus Slave wrapper around {pfx}_regblock
        var ports = new List<string>
        {
            "input  wire                  clk",
            "input  wire                  rst_n",
            "// RISC / OBI Native Bus Slave Interface",
            "input  wire                  risc_req_i",
            "output wire                  risc_gnt_o",
            "input  wire                  risc_we_i",
            $"input  wire [{bw - 1}:0]           risc_be_i",
            $"input  wire [{aw - 1}:0]           risc_addr_i",
            $"input  wire [{dw - 1}:0]           risc_wdata_i",
            "output wire                  risc_rvalid_o",
            $"output wire [{dw - 1}:0]           risc_rdata_o",
            "output wire                  risc_err_o"
        };
        var conns = new List<string>();
        foreach (var cd in block.ClockDomains)
        {
            ports.Add($"input  wire                  {cd.Name}");
            ports.Add($"input  wire                  {cd.ResetName}");
            conns.Add($".{cd.Name}({cd.Name})");
            conns.Add($".{cd.ResetName}({cd.ResetName})");
        }
        ports.Add("output wire                  irq_fault_o");
        ports.Add("output wire                  irq_o");
        ports.Add("output wire                  ecc_scrub_pulse_o");
        ports.Add("output wire [63:0]           health_summary_o");
        conns.Add(".irq_fault_o(irq_fault_o)");
        conns.Add(".irq_o(irq_o)");
        conns.Add(".ecc_scrub_pulse_o(ecc_scrub_pulse_o)");
        conns.Add(".health_summary_o(health_summary_o)");
        VerilogGenerator.AddHwPassthroughPorts(block, ports, conns);

        if (lockParams.Count > 0)
        {
            sb.AppendLine($"module {pfx}_risc_slave #(");
            for (int i = 0; i < lockParams.Count; i++)
                sb.AppendLine($"    {lockParams[i].Decl}{(i + 1 < lockParams.Count ? "," : "")}");
            sb.AppendLine(") (");
        }
        else sb.AppendLine($"module {pfx}_risc_slave (");
        for (int i = 0; i < ports.Count; i++)
            sb.AppendLine($"    {ports[i]}{(i + 1 < ports.Count ? "," : "")}");
        sb.AppendLine(");");
        if (lockParams.Count > 0)
        {
            sb.AppendLine($"    {pfx}_regblock #(");
            for (int i = 0; i < lockParams.Count; i++)
                sb.AppendLine($"        .{lockParams[i].Name}({lockParams[i].Name}){(i + 1 < lockParams.Count ? "," : "")}");
            sb.AppendLine("    ) u_regblock (");
        }
        else sb.AppendLine($"    {pfx}_regblock u_regblock (");
        sb.AppendLine($"        .clk(clk), .{rstPort}({regRstExpr}),");
        sb.AppendLine("        .req_valid(risc_req_i), .req_ready(risc_gnt_o), .req_write(risc_we_i),");
        sb.AppendLine("        .req_addr(risc_addr_i), .req_wdata(risc_wdata_i), .req_wstrb(risc_be_i),");
        sb.AppendLine("        .resp_valid(risc_rvalid_o), .resp_rdata(risc_rdata_o), .resp_err(risc_err_o),");
        for (int i = 0; i < conns.Count; i++)
            sb.AppendLine($"        {conns[i]}{(i + 1 < conns.Count ? "," : "")}");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a synthesizable 4-wire SPI Mode 0 Slave -> Direct Register Bus Bridge ({name}_spi_slave.sv).
    /// Synchronizes SCLK, CS_N, and MOSI into `clk` domain (clean single-clock FPGA timing!).
    /// Frame protocol (MSB-first):
    ///   WRITE: [0x02][ADDR_HI][ADDR_LO][DATA_MSB..DATA_LSB] -> executes bus write at end of data phase
    ///   READ : [0x03][ADDR_HI][ADDR_LO][DUMMY_BYTE][DATA_MSB..DATA_LSB shifted out on MISO]
    /// </summary>
    public static string GenerateSpiSlave(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string sens = HardeningPrimitives.ResetSensitivity(block.Reset, "clk", rstPort);
        string rstCond = HardeningPrimitives.ResetCondition(block.Reset, rstPort);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge 4-Wire SPI Mode 0 Slave Register Bridge: {pfx}_spi_slave");
        sb.AppendLine("// Safely synchronizes external spi_sclk / spi_cs_n / spi_mosi into `clk` domain.");
        sb.AppendLine($"// Frame: [CMD: 0x02=WR / 0x03=RD][ADDR_HI][ADDR_LO] + (RD: 1 dummy byte) + [{bw} data byte(s) MSB-first]");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();
        sb.AppendLine($"module {pfx}_spi_slave (");
        sb.AppendLine("    input  wire                  clk,");
        sb.AppendLine($"    input  wire                  {rstPort},");
        sb.AppendLine("    // 4-Wire SPI Mode 0 Slave Pins");
        sb.AppendLine("    input  wire                  spi_sclk,");
        sb.AppendLine("    input  wire                  spi_cs_n,");
        sb.AppendLine("    input  wire                  spi_mosi,");
        sb.AppendLine("    output reg                   spi_miso,");
        sb.AppendLine("    // Direct Register Bus Master");
        sb.AppendLine("    output reg                   req_valid,");
        sb.AppendLine("    input  wire                  req_ready,");
        sb.AppendLine("    output reg                   req_write,");
        sb.AppendLine($"    output reg  [{aw - 1}:0]           req_addr,");
        sb.AppendLine($"    output reg  [{dw - 1}:0]           req_wdata,");
        sb.AppendLine($"    output wire [{bw - 1}:0]           req_wstrb,");
        sb.AppendLine("    input  wire                  resp_valid,");
        sb.AppendLine($"    input  wire [{dw - 1}:0]           resp_rdata,");
        sb.AppendLine("    input  wire                  resp_err");
        sb.AppendLine(");");
        sb.AppendLine($"    assign req_wstrb = {{{bw}{{1'b1}}}};");
        sb.AppendLine("    wire _unused_err = resp_err;");
        sb.AppendLine();
        sb.AppendLine("    // 3-FF synchronizers & edge detectors for async SPI pins");
        sb.AppendLine("    (* ASYNC_REG = \"TRUE\" *) reg [2:0] sclk_s, cs_s;");
        sb.AppendLine("    (* ASYNC_REG = \"TRUE\" *) reg [1:0] mosi_s;");
        sb.AppendLine("    wire sclk_rise = (sclk_s[2:1] == 2'b01);");
        sb.AppendLine("    wire sclk_fall = (sclk_s[2:1] == 2'b10);");
        sb.AppendLine("    wire cs_active = ~cs_s[1];");
        sb.AppendLine("    wire mosi_bit  = mosi_s[1];");
        sb.AppendLine();
        sb.AppendLine("    reg [2:0]  bit_cnt;");
        sb.AppendLine("    reg [7:0]  rx_shreg, tx_shreg;");
        sb.AppendLine("    reg [7:0]  byte_cnt;");
        sb.AppendLine("    reg [7:0]  cmd_r;");
        sb.AppendLine("    reg [15:0] addr_r;");
        sb.AppendLine($"    reg [{bw * 8 - 1}:0] wdata_acc, rdata_lat;");
        sb.AppendLine("    wire [15:0] next_addr16 = {addr_r[15:8], rx_shreg[6:0], mosi_bit};");
        sb.AppendLine(bw > 1
            ? $"    wire [{bw * 8 - 1}:0] next_wdata_full = {{wdata_acc[{(bw - 1) * 8 - 1}:0], rx_shreg[6:0], mosi_bit}};"
            : "    wire [7:0] next_wdata_full = {rx_shreg[6:0], mosi_bit};");
        sb.AppendLine();
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            sclk_s <= 3'b000; cs_s <= 3'b111; mosi_s <= 2'b00;");
        sb.AppendLine("            bit_cnt <= 3'd0; rx_shreg <= 8'd0; tx_shreg <= 8'd0; spi_miso <= 1'b0;");
        sb.AppendLine("            byte_cnt <= 8'd0; cmd_r <= 8'd0; addr_r <= 16'd0;");
        sb.AppendLine($"            wdata_acc <= {bw * 8}'d0; rdata_lat <= {bw * 8}'d0;");
        sb.AppendLine($"            req_valid <= 1'b0; req_write <= 1'b0; req_addr <= {aw}'d0; req_wdata <= {dw}'d0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            sclk_s <= {sclk_s[1:0], spi_sclk};");
        sb.AppendLine("            cs_s   <= {cs_s[1:0],   spi_cs_n};");
        sb.AppendLine("            mosi_s <= {mosi_s[0],   spi_mosi};");
        sb.AppendLine("            if (req_valid && req_ready) req_valid <= 1'b0;");
        sb.AppendLine($"            if (resp_valid) rdata_lat <= {(bw * 8 > dw ? $"{{{bw * 8 - dw}'d0, resp_rdata}}" : "resp_rdata")};");
        sb.AppendLine();
        sb.AppendLine("            if (!cs_active) begin");
        sb.AppendLine("                bit_cnt  <= 3'd0;");
        sb.AppendLine("                byte_cnt <= 8'd0;");
        sb.AppendLine("                spi_miso <= 1'b0;");
        sb.AppendLine("            end else begin");
        sb.AppendLine("                if (sclk_rise) begin");
        sb.AppendLine("                    rx_shreg <= {rx_shreg[6:0], mosi_bit};");
        sb.AppendLine("                    if (bit_cnt == 3'd7) begin");
        sb.AppendLine("                        bit_cnt  <= 3'd0;");
        sb.AppendLine("                        byte_cnt <= byte_cnt + 8'd1;");
        sb.AppendLine("                        if (byte_cnt == 8'd0) begin");
        sb.AppendLine("                            cmd_r <= {rx_shreg[6:0], mosi_bit};");
        sb.AppendLine("                        end else if (byte_cnt == 8'd1) begin");
        sb.AppendLine("                            addr_r[15:8] <= {rx_shreg[6:0], mosi_bit};");
        sb.AppendLine("                        end else if (byte_cnt == 8'd2) begin");
        sb.AppendLine("                            addr_r[7:0] <= {rx_shreg[6:0], mosi_bit};");
        sb.AppendLine("                            if (cmd_r == 8'h03) begin // Trigger bus READ immediately");
        sb.AppendLine("                                req_valid <= 1'b1;");
        sb.AppendLine("                                req_write <= 1'b0;");
        sb.AppendLine($"                                req_addr  <= next_addr16[{aw - 1}:0];");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end else if (cmd_r == 8'h02) begin // WRITE data bytes (MSB-first)");
        sb.AppendLine("                            wdata_acc <= next_wdata_full;");
        sb.AppendLine($"                            if (byte_cnt == 8'd{2 + bw}) begin");
        sb.AppendLine("                                req_valid <= 1'b1;");
        sb.AppendLine("                                req_write <= 1'b1;");
        sb.AppendLine($"                                req_addr  <= addr_r[{aw - 1}:0];");
        sb.AppendLine($"                                req_wdata <= next_wdata_full[{dw - 1}:0];");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        bit_cnt <= bit_cnt + 3'd1;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine();
        sb.AppendLine("                if (sclk_fall) begin");
        sb.AppendLine($"                    if (cmd_r == 8'h03 && byte_cnt >= 8'd4 && byte_cnt < 8'd{4 + bw}) begin");
        sb.AppendLine("                        if (bit_cnt == 3'd0) begin");
        sb.AppendLine($"                            spi_miso <= rdata_lat[({bw - 1} - (byte_cnt - 8'd4)) * 8 + 7];");
        sb.AppendLine($"                            tx_shreg <= rdata_lat[({bw - 1} - (byte_cnt - 8'd4)) * 8 +: 8] << 1;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            spi_miso <= tx_shreg[7];");
        sb.AppendLine("                            tx_shreg <= {tx_shreg[6:0], 1'b0};");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        spi_miso <= 1'b0;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a synthesizable External Chip / Off-Chip SPI Master Adapter ({name}_ext_chip_adapter.sv).
    /// Bridges Direct Register Bus requests out to an off-chip SPI device (ADC, DAC, PLL, Flash, companion ASIC):
    /// shifts {~req_write, addr[6:0], wdata[DATA_WIDTH-1:0]} out on ext_mosi and captures ext_miso into resp_rdata!
    /// </summary>
    public static string GenerateExtChipAdapter(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        int totalBits = 8 + dw; // 1-bit R/W + 7-bit chip reg addr + DATA_WIDTH bits
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string sens = HardeningPrimitives.ResetSensitivity(block.Reset, "clk", rstPort);
        string rstCond = HardeningPrimitives.ResetCondition(block.Reset, rstPort);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge External Off-Chip SPI Master Adapter: {pfx}_ext_chip_adapter");
        sb.AppendLine($"// Converts Direct Register Bus R/W into SPI Mode 0 transactions ({totalBits} bits):");
        sb.AppendLine($"//   MOSI: [bit7=READ(1)/WRITE(0), bits6:0=addr[6:0], bits {dw - 1}:0=wdata]");
        sb.AppendLine($"//   MISO: captured during the last {dw} SCLK cycles into resp_rdata");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();
        sb.AppendLine($"module {pfx}_ext_chip_adapter #(");
        sb.AppendLine($"    parameter integer CLK_DIV = {Math.Max(2, block.ExtChipClkDiv)}");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire                  clk,");
        sb.AppendLine($"    input  wire                  {rstPort},");
        sb.AppendLine("    // Direct Register Bus Slave");
        sb.AppendLine("    input  wire                  req_valid,");
        sb.AppendLine("    output wire                  req_ready,");
        sb.AppendLine("    input  wire                  req_write,");
        sb.AppendLine($"    input  wire [{aw - 1}:0]           req_addr,");
        sb.AppendLine($"    input  wire [{dw - 1}:0]           req_wdata,");
        sb.AppendLine($"    input  wire [{bw - 1}:0]           req_wstrb,");
        sb.AppendLine("    output reg                   resp_valid,");
        sb.AppendLine($"    output reg  [{dw - 1}:0]           resp_rdata,");
        sb.AppendLine("    output wire                  resp_err,");
        sb.AppendLine("    // Off-Chip SPI Master Pins");
        sb.AppendLine("    output reg                   ext_cs_n,");
        sb.AppendLine("    output reg                   ext_sclk,");
        sb.AppendLine("    output reg                   ext_mosi,");
        sb.AppendLine("    input  wire                  ext_miso");
        sb.AppendLine(");");
        sb.AppendLine($"    wire _unused = &{{1'b0, req_wstrb{(aw > 7 ? $", req_addr[{aw - 1}:7]" : "")}}};");
        sb.AppendLine("    assign resp_err = 1'b0;");
        sb.AppendLine();
        sb.AppendLine("    localparam [1:0] S_IDLE = 2'd0, S_SHIFT = 2'd1, S_DONE = 2'd2;");
        sb.AppendLine("    reg [1:0]              state;");
        sb.AppendLine("    reg [31:0]             div_cnt;");
        sb.AppendLine("    reg [7:0]              bit_rem;");
        sb.AppendLine($"    reg [{totalBits - 1}:0]         tx_sh;");
        sb.AppendLine($"    reg [{dw - 1}:0]              rx_sh;");
        sb.AppendLine();
        sb.AppendLine("    assign req_ready = (state == S_IDLE);");
        sb.AppendLine();
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            state <= S_IDLE; div_cnt <= 32'd0; bit_rem <= 8'd0;");
        sb.AppendLine($"            tx_sh <= {totalBits}'d0; rx_sh <= {dw}'d0;");
        sb.AppendLine($"            ext_cs_n <= 1'b1; ext_sclk <= 1'b0; ext_mosi <= 1'b0;");
        sb.AppendLine($"            resp_valid <= 1'b0; resp_rdata <= {dw}'d0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            resp_valid <= 1'b0;");
        sb.AppendLine("            case (state)");
        sb.AppendLine("                S_IDLE: begin");
        sb.AppendLine("                    ext_cs_n <= 1'b1; ext_sclk <= 1'b0;");
        sb.AppendLine("                    if (req_valid) begin");
        sb.AppendLine("                        ext_cs_n <= 1'b0;");
        sb.AppendLine("                        ext_mosi <= ~req_write;");
        string addr7 = aw >= 7 ? "req_addr[6:0]" : $"{{{7 - aw}'d0, req_addr}}";
        sb.AppendLine($"                        tx_sh    <= {{~req_write, {addr7}, req_wdata}} << 1;");
        sb.AppendLine($"                        rx_sh    <= {dw}'d0;");
        sb.AppendLine("                        bit_rem  <= 8'd" + totalBits + ";");
        sb.AppendLine("                        div_cnt  <= 32'd0;");
        sb.AppendLine("                        state    <= S_SHIFT;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                S_SHIFT: begin");
        sb.AppendLine("                    if (div_cnt == CLK_DIV - 1) begin");
        sb.AppendLine("                        div_cnt <= 32'd0;");
        sb.AppendLine("                        if (!ext_sclk) begin");
        sb.AppendLine("                            // Rising edge: sample MISO");
        sb.AppendLine("                            ext_sclk <= 1'b1;");
        sb.AppendLine($"                            rx_sh    <= {{rx_sh[{dw - 2}:0], ext_miso}};");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            // Falling edge: advance MOSI or finish");
        sb.AppendLine("                            ext_sclk <= 1'b0;");
        sb.AppendLine("                            if (bit_rem == 8'd1) begin");
        sb.AppendLine("                                state <= S_DONE;");
        sb.AppendLine("                            end else begin");
        sb.AppendLine("                                bit_rem  <= bit_rem - 8'd1;");
        sb.AppendLine($"                                ext_mosi <= tx_sh[{totalBits - 1}];");
        sb.AppendLine($"                                tx_sh    <= {{tx_sh[{totalBits - 2}:0], 1'b0}};");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        div_cnt <= div_cnt + 32'd1;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                S_DONE: begin");
        sb.AppendLine("                    ext_cs_n   <= 1'b1;");
        sb.AppendLine("                    resp_valid <= 1'b1;");
        sb.AppendLine("                    resp_rdata <= rx_sh;");
        sb.AppendLine("                    state      <= S_IDLE;");
        sb.AppendLine("                end");
        sb.AppendLine("                default: state <= S_IDLE;");
        sb.AppendLine("            endcase");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a synthesizable Wishbone B4 Classic/Pipelined Slave Wrapper ({name}_wishbone.sv)
    /// compatible with LiteX, SERV, OpenRISC, and CERN Cheby/wbgen ecosystems!
    /// </summary>
    public static string GenerateWishbone(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string regRstExpr = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? "wb_rst_i" : "~wb_rst_i";
        var lockParams = VerilogGenerator.BuildLockParamList(block);

        var ports = new List<string>
        {
            "input  wire                  wb_clk_i",
            "input  wire                  wb_rst_i",
            "input  wire                  wb_cyc_i",
            "input  wire                  wb_stb_i",
            "input  wire                  wb_we_i",
            $"input  wire [{aw - 1}:0]           wb_adr_i",
            $"input  wire [{dw - 1}:0]           wb_dat_i",
            $"input  wire [{bw - 1}:0]           wb_sel_i",
            $"output wire [{dw - 1}:0]           wb_dat_o",
            "output wire                  wb_ack_o",
            "output wire                  wb_err_o"
        };
        var conns = new List<string>();
        foreach (var cd in block.ClockDomains)
        {
            ports.Add($"input  wire                  {cd.Name}");
            ports.Add($"input  wire                  {cd.ResetName}");
            conns.Add($".{cd.Name}({cd.Name})");
            conns.Add($".{cd.ResetName}({cd.ResetName})");
        }
        ports.Add("output wire                  irq_fault_o");
        ports.Add("output wire                  irq_o");
        ports.Add("output wire                  ecc_scrub_pulse_o");
        ports.Add("output wire [63:0]           health_summary_o");
        conns.Add(".irq_fault_o(irq_fault_o)");
        conns.Add(".irq_o(irq_o)");
        conns.Add(".ecc_scrub_pulse_o(ecc_scrub_pulse_o)");
        conns.Add(".health_summary_o(health_summary_o)");
        VerilogGenerator.AddHwPassthroughPorts(block, ports, conns);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Wishbone B4 Slave Wrapper: {pfx}_wishbone");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();
        if (lockParams.Count > 0)
        {
            sb.AppendLine($"module {pfx}_wishbone #(");
            for (int i = 0; i < lockParams.Count; i++)
                sb.AppendLine($"    {lockParams[i].Decl}{(i + 1 < lockParams.Count ? "," : "")}");
            sb.AppendLine(") (");
        }
        else sb.AppendLine($"module {pfx}_wishbone (");
        for (int i = 0; i < ports.Count; i++)
            sb.AppendLine($"    {ports[i]}{(i + 1 < ports.Count ? "," : "")}");
        sb.AppendLine(");");
        sb.AppendLine("    wire req_ready, resp_valid, resp_err;");
        sb.AppendLine("    reg  inflight;");
        sb.AppendLine("    wire req_valid = wb_cyc_i & wb_stb_i & (~inflight);");
        sb.AppendLine("    always @(posedge wb_clk_i or posedge wb_rst_i) begin");
        sb.AppendLine("        if (wb_rst_i) inflight <= 1'b0;");
        sb.AppendLine("        else if (req_valid && req_ready) inflight <= 1'b1;");
        sb.AppendLine("        else if (resp_valid) inflight <= 1'b0;");
        sb.AppendLine("    end");
        sb.AppendLine("    assign wb_ack_o = resp_valid & (~resp_err);");
        sb.AppendLine("    assign wb_err_o = resp_valid & resp_err;");
        sb.AppendLine();
        if (lockParams.Count > 0)
        {
            sb.AppendLine($"    {pfx}_regblock #(");
            for (int i = 0; i < lockParams.Count; i++)
                sb.AppendLine($"        .{lockParams[i].Name}({lockParams[i].Name}){(i + 1 < lockParams.Count ? "," : "")}");
            sb.AppendLine("    ) u_regblock (");
        }
        else sb.AppendLine($"    {pfx}_regblock u_regblock (");
        sb.AppendLine($"        .clk(wb_clk_i), .{rstPort}({regRstExpr}),");
        sb.AppendLine("        .req_valid(req_valid), .req_ready(req_ready), .req_write(wb_we_i),");
        sb.AppendLine("        .req_addr(wb_adr_i), .req_wdata(wb_dat_i), .req_wstrb(wb_sel_i),");
        sb.AppendLine("        .resp_valid(resp_valid), .resp_rdata(wb_dat_o), .resp_err(resp_err),");
        for (int i = 0; i < conns.Count; i++)
            sb.AppendLine($"        {conns[i]}{(i + 1 < conns.Count ? "," : "")}");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }
}
