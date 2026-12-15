using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates the synthesizable Debug UART Verilog Bridge ({name}_uart_bridge.sv) implementing the
/// checked RFGP v1 packet protocol (CRC-16/CCITT-FALSE, SOF 0xA5 0x5A, RX watchdog timeout,
/// PING with Schema Hash, READ, WRITE, BURST_READ, BURST_WRITE, RMW, HEALTH) plus
/// the dual-master top wrapper ({name}_top.sv) arbitrating Primary Host Bus + Debug UART!
/// </summary>
public static class UartDebugGenerator
{
    public static string GenerateUartBridge(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        int clksPerBit = block.UartDebug.ClksPerBit;
        int timeoutCycles = block.UartDebug.TimeoutCycles;
        byte flagsByte = (byte)((block.Endian == Endianness.Big ? 0x01 : 0x00)
                              | (block.BusEndian == Endianness.Big ? 0x02 : 0x00)
                              | (block.BitOrder == BitOrder.Msb0 ? 0x04 : 0x00));

        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string sens = HardeningPrimitives.ResetSensitivity(block.Reset, "clk", rstPort);
        string rstCond = HardeningPrimitives.ResetCondition(block.Reset, rstPort);

        sb.AppendLine("// =============================================================================");
        sb.AppendLine($"// RegForge Synthesizable Debug UART Bridge (RFGP v1): {pfx}_uart_bridge");
        sb.AppendLine($"// Clock: {block.UartDebug.ClockHz} Hz | Baud: {block.UartDebug.BaudRate} (CLKS_PER_BIT={clksPerBit})");
        sb.AppendLine($"// Schema Hash: 0x{block.SchemaHash:X8} | CRC-16/CCITT-FALSE (poly=0x1021, init=0xFFFF)");
        sb.AppendLine("// Frame: [0xA5][0x5A][VER_FLAGS][SEQ][CMD][LEN_LO][LEN_HI][PAYLOAD...][CRC_HI][CRC_LO]");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();

        sb.AppendLine($"module {pfx}_uart_bridge #(");
        sb.AppendLine($"    parameter integer CLKS_PER_BIT   = {clksPerBit},");
        sb.AppendLine($"    parameter integer TIMEOUT_CYCLES = {timeoutCycles}");
        sb.AppendLine(") (");
        sb.AppendLine("    input  wire                  clk,");
        sb.AppendLine($"    input  wire                  {rstPort},");
        sb.AppendLine("    input  wire                  uart_rx,");
        sb.AppendLine("    output reg                   uart_tx,");
        sb.AppendLine("    // Direct Register Bus Master");
        sb.AppendLine("    output reg                   req_valid,");
        sb.AppendLine("    input  wire                  req_ready,");
        sb.AppendLine("    output reg                   req_write,");
        sb.AppendLine($"    output reg  [{aw - 1}:0]           req_addr,");
        sb.AppendLine($"    output reg  [{dw - 1}:0]           req_wdata,");
        sb.AppendLine($"    output reg  [{bw - 1}:0]           req_wstrb,");
        sb.AppendLine("    input  wire                  resp_valid,");
        sb.AppendLine($"    input  wire [{dw - 1}:0]           resp_rdata,");
        sb.AppendLine("    input  wire                  resp_err,");
        sb.AppendLine("    // Live Health Telemetry Snapshot");
        sb.AppendLine("    input  wire [63:0]           health_summary_i");
        sb.AppendLine(");");
        sb.AppendLine();
        sb.AppendLine("    localparam [7:0]  SOF0         = 8'hA5;");
        sb.AppendLine("    localparam [7:0]  SOF1         = 8'h5A;");
        sb.AppendLine("    localparam [7:0]  PROTO_VER    = 8'h01;");
        sb.AppendLine($"    localparam [7:0]  DATA_BYTES   = 8'd{bw};");
        sb.AppendLine($"    localparam [7:0]  CFG_FLAGS    = 8'h{flagsByte:X2};");
        sb.AppendLine($"    localparam [31:0] SCHEMA_HASH  = 32'h{block.SchemaHash:X8};");
        sb.AppendLine("    localparam [7:0]  CMD_PING     = 8'h01;");
        sb.AppendLine("    localparam [7:0]  CMD_READ     = 8'h02;");
        sb.AppendLine("    localparam [7:0]  CMD_WRITE    = 8'h03;");
        sb.AppendLine("    localparam [7:0]  CMD_BREAD    = 8'h04;");
        sb.AppendLine("    localparam [7:0]  CMD_BWRITE   = 8'h05;");
        sb.AppendLine("    localparam [7:0]  CMD_RMW      = 8'h06;");
        sb.AppendLine("    localparam [7:0]  CMD_HEALTH   = 8'h07;");
        sb.AppendLine("    localparam [7:0]  ST_OK        = 8'h00;");
        sb.AppendLine("    localparam [7:0]  ST_ERR_CRC   = 8'h01;");
        sb.AppendLine("    localparam [7:0]  ST_ERR_CMD   = 8'h02;");
        sb.AppendLine("    localparam [7:0]  ST_ERR_LEN   = 8'h03;");
        sb.AppendLine("    localparam [7:0]  ST_ERR_BUS   = 8'h04;");
        sb.AppendLine("    localparam integer MAX_PAYLOAD = 72;");
        sb.AppendLine();

        // CRC-16/CCITT-FALSE byte step function (poly 0x1021, MSB-first)
        sb.AppendLine("    function automatic [15:0] crc16_step(input [15:0] crc_in, input [7:0] data_byte);");
        sb.AppendLine("        reg [15:0] c;");
        sb.AppendLine("        integer k;");
        sb.AppendLine("        begin");
        sb.AppendLine("            c = crc_in ^ {data_byte, 8'h00};");
        sb.AppendLine("            for (k = 0; k < 8; k = k + 1) begin");
        sb.AppendLine("                if (c[15]) c = {c[14:0], 1'b0} ^ 16'h1021;");
        sb.AppendLine("                else       c = {c[14:0], 1'b0};");
        sb.AppendLine("            end");
        sb.AppendLine("            crc16_step = c;");
        sb.AppendLine("        end");
        sb.AppendLine("    endfunction");
        sb.AppendLine();

        // ---------------------------------------------------------------------
        // UART RX (2-FF synchronized, mid-bit sampling, 8N1)
        // ---------------------------------------------------------------------
        sb.AppendLine("    // 2-FF RX input synchronizer");
        sb.AppendLine("    (* ASYNC_REG = \"TRUE\" *) reg [1:0] rx_sync;");
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) rx_sync <= 2'b11;");
        sb.AppendLine("        else           rx_sync <= {rx_sync[0], uart_rx};");
        sb.AppendLine("    end");
        sb.AppendLine("    wire rx_bit = rx_sync[1];");
        sb.AppendLine();
        sb.AppendLine("    localparam [1:0] RX_IDLE = 2'd0, RX_START = 2'd1, RX_DATA = 2'd2, RX_STOP = 2'd3;");
        sb.AppendLine("    reg [1:0]  rx_state;");
        sb.AppendLine("    reg [31:0] rx_clk_cnt;");
        sb.AppendLine("    reg [2:0]  rx_bit_idx;");
        sb.AppendLine("    reg [7:0]  rx_shift;");
        sb.AppendLine("    reg        rx_valid;");
        sb.AppendLine("    reg [7:0]  rx_byte;");
        sb.AppendLine();
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            rx_state   <= RX_IDLE;");
        sb.AppendLine("            rx_clk_cnt <= 32'd0;");
        sb.AppendLine("            rx_bit_idx <= 3'd0;");
        sb.AppendLine("            rx_shift   <= 8'd0;");
        sb.AppendLine("            rx_valid   <= 1'b0;");
        sb.AppendLine("            rx_byte    <= 8'd0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            rx_valid <= 1'b0;");
        sb.AppendLine("            case (rx_state)");
        sb.AppendLine("                RX_IDLE: begin");
        sb.AppendLine("                    rx_clk_cnt <= 32'd0;");
        sb.AppendLine("                    rx_bit_idx <= 3'd0;");
        sb.AppendLine("                    if (!rx_bit) rx_state <= RX_START;");
        sb.AppendLine("                end");
        sb.AppendLine("                RX_START: begin");
        sb.AppendLine("                    if (rx_clk_cnt == (CLKS_PER_BIT / 2) - 1) begin");
        sb.AppendLine("                        if (!rx_bit) begin");
        sb.AppendLine("                            rx_clk_cnt <= 32'd0;");
        sb.AppendLine("                            rx_state   <= RX_DATA;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            rx_state   <= RX_IDLE;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        rx_clk_cnt <= rx_clk_cnt + 32'd1;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                RX_DATA: begin");
        sb.AppendLine("                    if (rx_clk_cnt == CLKS_PER_BIT - 1) begin");
        sb.AppendLine("                        rx_clk_cnt           <= 32'd0;");
        sb.AppendLine("                        rx_shift[rx_bit_idx] <= rx_bit;");
        sb.AppendLine("                        if (rx_bit_idx == 3'd7) rx_state <= RX_STOP;");
        sb.AppendLine("                        else rx_bit_idx <= rx_bit_idx + 3'd1;");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        rx_clk_cnt <= rx_clk_cnt + 32'd1;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                RX_STOP: begin");
        sb.AppendLine("                    if (rx_clk_cnt == CLKS_PER_BIT - 1) begin");
        sb.AppendLine("                        rx_clk_cnt <= 32'd0;");
        sb.AppendLine("                        rx_state   <= RX_IDLE;");
        sb.AppendLine("                        if (rx_bit) begin");
        sb.AppendLine("                            rx_valid <= 1'b1;");
        sb.AppendLine("                            rx_byte  <= rx_shift;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        rx_clk_cnt <= rx_clk_cnt + 32'd1;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("            endcase");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();

        // ---------------------------------------------------------------------
        // UART TX (8N1)
        // ---------------------------------------------------------------------
        sb.AppendLine("    localparam [1:0] TX_IDLE = 2'd0, TX_START = 2'd1, TX_DATA = 2'd2, TX_STOP = 2'd3;");
        sb.AppendLine("    reg [1:0]  tx_state;");
        sb.AppendLine("    reg [31:0] tx_clk_cnt;");
        sb.AppendLine("    reg [2:0]  tx_bit_idx;");
        sb.AppendLine("    reg [7:0]  tx_shift;");
        sb.AppendLine("    reg        tx_start;");
        sb.AppendLine("    reg [7:0]  tx_byte;");
        sb.AppendLine("    wire       tx_busy = (tx_state != TX_IDLE) || tx_start;");
        sb.AppendLine();
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            tx_state   <= TX_IDLE;");
        sb.AppendLine("            tx_clk_cnt <= 32'd0;");
        sb.AppendLine("            tx_bit_idx <= 3'd0;");
        sb.AppendLine("            tx_shift   <= 8'd0;");
        sb.AppendLine("            uart_tx    <= 1'b1;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            case (tx_state)");
        sb.AppendLine("                TX_IDLE: begin");
        sb.AppendLine("                    uart_tx    <= 1'b1;");
        sb.AppendLine("                    tx_clk_cnt <= 32'd0;");
        sb.AppendLine("                    tx_bit_idx <= 3'd0;");
        sb.AppendLine("                    if (tx_start) begin");
        sb.AppendLine("                        tx_shift <= tx_byte;");
        sb.AppendLine("                        tx_state <= TX_START;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                TX_START: begin");
        sb.AppendLine("                    uart_tx <= 1'b0;");
        sb.AppendLine("                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin");
        sb.AppendLine("                        tx_clk_cnt <= 32'd0;");
        sb.AppendLine("                        tx_state   <= TX_DATA;");
        sb.AppendLine("                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;");
        sb.AppendLine("                end");
        sb.AppendLine("                TX_DATA: begin");
        sb.AppendLine("                    uart_tx <= tx_shift[tx_bit_idx];");
        sb.AppendLine("                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin");
        sb.AppendLine("                        tx_clk_cnt <= 32'd0;");
        sb.AppendLine("                        if (tx_bit_idx == 3'd7) tx_state <= TX_STOP;");
        sb.AppendLine("                        else tx_bit_idx <= tx_bit_idx + 3'd1;");
        sb.AppendLine("                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;");
        sb.AppendLine("                end");
        sb.AppendLine("                TX_STOP: begin");
        sb.AppendLine("                    uart_tx <= 1'b1;");
        sb.AppendLine("                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin");
        sb.AppendLine("                        tx_clk_cnt <= 32'd0;");
        sb.AppendLine("                        tx_state   <= TX_IDLE;");
        sb.AppendLine("                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;");
        sb.AppendLine("                end");
        sb.AppendLine("            endcase");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();

        // ---------------------------------------------------------------------
        // RFGP v1 Packet Framer, Executor & Responder FSM
        // ---------------------------------------------------------------------
        sb.AppendLine("    localparam [3:0]");
        sb.AppendLine("        P_SOF0      = 4'd0,");
        sb.AppendLine("        P_SOF1      = 4'd1,");
        sb.AppendLine("        P_VER       = 4'd2,");
        sb.AppendLine("        P_SEQ       = 4'd3,");
        sb.AppendLine("        P_CMD       = 4'd4,");
        sb.AppendLine("        P_LEN_LO    = 4'd5,");
        sb.AppendLine("        P_LEN_HI    = 4'd6,");
        sb.AppendLine("        P_PAYLOAD   = 4'd7,");
        sb.AppendLine("        P_CRC_HI    = 4'd8,");
        sb.AppendLine("        P_CRC_LO    = 4'd9,");
        sb.AppendLine("        P_EXEC      = 4'd10,");
        sb.AppendLine("        P_BUS_WAIT  = 4'd11,");
        sb.AppendLine("        P_RMW_WR    = 4'd12,");
        sb.AppendLine("        P_TX_SEND   = 4'd13;");
        sb.AppendLine();
        sb.AppendLine("    reg [3:0]  p_state;");
        sb.AppendLine("    reg [7:0]  pkt_ver, pkt_seq, pkt_cmd;");
        sb.AppendLine("    reg [15:0] pkt_len, pkt_idx;");
        sb.AppendLine("    reg [15:0] rx_crc_calc, rx_crc_got;");
        sb.AppendLine("    reg [31:0] rx_timeout_cnt;");
        sb.AppendLine("    reg [7:0]  rx_buf [0:MAX_PAYLOAD-1];");
        sb.AppendLine("    reg [7:0]  tx_buf [0:MAX_PAYLOAD+15];");
        sb.AppendLine("    reg [7:0]  tx_total, tx_idx;");
        sb.AppendLine("    reg [15:0] tx_crc;");
        sb.AppendLine("    reg [7:0]  burst_rem, burst_idx;");
        sb.AppendLine("    reg        burst_incr;");
        sb.AppendLine($"    reg [{aw - 1}:0] cur_addr;");
        sb.AppendLine("    reg        rmw_phase;");
        sb.AppendLine($"    reg [{dw - 1}:0] rmw_mask, rmw_val;");
        sb.AppendLine("    reg [7:0]  resp_status;");
        sb.AppendLine("    reg [7:0]  resp_plen;");
        sb.AppendLine("    reg [7:0]  resp_body [0:MAX_PAYLOAD-1];");
        sb.AppendLine();

        // RFGP serializes logical words in block.Endian. The register core swaps
        // physical lanes when the orders differ. Compose that permutation with
        // the wire order here, so unpack_word, word_byte and RMW all operate on
        // physical bus words. Address fields remain little-endian.
        bool highestLaneFirst = block.BusEndian == Endianness.Big;
        sb.AppendLine($"    function automatic [{dw - 1}:0] unpack_word(input [7:0] b0, input [7:0] b1, input [7:0] b2, input [7:0] b3, input [7:0] b4, input [7:0] b5, input [7:0] b6, input [7:0] b7);");
        sb.AppendLine("        reg [63:0] tmp;");
        sb.AppendLine("        begin");
        if (highestLaneFirst)
        {
            var bytes = Enumerable.Range(0, bw).Select(i => $"b{i}").ToList();
            int padBytes = 8 - bw;
            string concat = padBytes > 0
                ? $"{{{padBytes * 8}'d0, {string.Join(", ", bytes)}}}"
                : $"{{{string.Join(", ", bytes)}}}";
            sb.AppendLine($"            tmp = {concat};");
        }
        else
        {
            var bytes = Enumerable.Range(0, bw).Reverse().Select(i => $"b{i}").ToList();
            int padBytes = 8 - bw;
            string concat = padBytes > 0
                ? $"{{{padBytes * 8}'d0, {string.Join(", ", bytes)}}}"
                : $"{{{string.Join(", ", bytes)}}}";
            sb.AppendLine($"            tmp = {concat};");
        }
        sb.AppendLine($"            unpack_word = tmp[{dw - 1}:0];");
        sb.AppendLine("        end");
        sb.AppendLine("    endfunction");
        sb.AppendLine();

        sb.AppendLine($"    function automatic [7:0] word_byte(input [{dw - 1}:0] w, input integer bi);");
        sb.AppendLine("        reg [63:0] ext;");
        sb.AppendLine("        integer idx;");
        sb.AppendLine("        begin");
        sb.AppendLine(dw < 64 ? $"            ext = {{{64 - dw}'d0, w}};" : "            ext = w;");
        if (highestLaneFirst)
            sb.AppendLine($"            idx = ({bw - 1} - bi) * 8;");
        else
            sb.AppendLine("            idx = bi * 8;");
        sb.AppendLine("            word_byte = ext[idx +: 8];");
        sb.AppendLine("        end");
        sb.AppendLine("    endfunction");
        sb.AppendLine();

        // Address is always 32-bit little-endian in RFGP header payload (bytes 0..3)
        sb.AppendLine("    wire [31:0] cmd_addr32 = {rx_buf[3], rx_buf[2], rx_buf[1], rx_buf[0]};");
        // A legal stride can equal the entire address space. With an 8-bit
        // nonzero count, start + (count - 1) * stride fits in 40 bits even
        // for a full 32-bit port. Check before the first transfer, not per beat.
        sb.AppendLine("    // Keep the carry beyond bit 31. Fixed bursts repeatedly access the start address.");
        sb.AppendLine($"    localparam [39:0] ADDRESS_STEP = 40'd{block.AddrStride};");
        sb.AppendLine("    wire [39:0] burst_last_addr = {8'd0, cmd_addr32} + (({32'd0, rx_buf[4]} - 40'd1) * ADDRESS_STEP);");
        sb.AppendLine($"    wire [{aw - 1}:0] next_addr = burst_incr ? cur_addr + ADDRESS_STEP[{aw - 1}:0] : cur_addr;");
        sb.AppendLine(aw == 32 ? "    wire address_overflow = 1'b0;"
            : $"    wire address_overflow = |cmd_addr32[31:{aw}];");
        sb.AppendLine($"    wire burst_overflow = rx_buf[5][0] ? (|burst_last_addr[39:{aw}]) : address_overflow;");
        sb.AppendLine();

        // Emit after the command-specific length check: data left in rx_buf
        // from an older frame must never change a malformed packet's status.
        void RejectAddress(bool burst = false)
        {
            sb.AppendLine($"                            end else if ({(burst ? "burst_overflow" : "address_overflow")}) begin");
            sb.AppendLine("                                resp_body[0] = ST_ERR_BUS;");
            sb.AppendLine("                                build_tx_frame(pkt_cmd, 8'd1);");
            sb.AppendLine("                                p_state <= P_TX_SEND;");
        }

        // Task to assemble a complete framed RFGP response packet into tx_buf with CRC-16
        sb.AppendLine("    integer ti;");
        sb.AppendLine("    reg [15:0] c_tmp;");
        sb.AppendLine("    task build_tx_frame;");
        sb.AppendLine("        input [7:0] r_cmd;");
        sb.AppendLine("        input [7:0] r_plen;");
        sb.AppendLine("        begin");
        sb.AppendLine("            tx_buf[0] = SOF0;");
        sb.AppendLine("            tx_buf[1] = SOF1;");
        sb.AppendLine("            tx_buf[2] = PROTO_VER | 8'h80; // bit7=1 marks response frame");
        sb.AppendLine("            tx_buf[3] = pkt_seq;");
        sb.AppendLine("            tx_buf[4] = r_cmd;");
        sb.AppendLine("            tx_buf[5] = r_plen;");
        sb.AppendLine("            tx_buf[6] = 8'h00;");
        sb.AppendLine("            c_tmp = 16'hFFFF;");
        sb.AppendLine("            c_tmp = crc16_step(c_tmp, tx_buf[2]);");
        sb.AppendLine("            c_tmp = crc16_step(c_tmp, tx_buf[3]);");
        sb.AppendLine("            c_tmp = crc16_step(c_tmp, tx_buf[4]);");
        sb.AppendLine("            c_tmp = crc16_step(c_tmp, tx_buf[5]);");
        sb.AppendLine("            c_tmp = crc16_step(c_tmp, tx_buf[6]);");
        sb.AppendLine("            for (ti = 0; ti < MAX_PAYLOAD; ti = ti + 1) begin");
        sb.AppendLine("                if (ti < r_plen) begin");
        sb.AppendLine("                    tx_buf[7 + ti] = resp_body[ti];");
        sb.AppendLine("                    c_tmp = crc16_step(c_tmp, resp_body[ti]);");
        sb.AppendLine("                end");
        sb.AppendLine("            end");
        sb.AppendLine("            tx_buf[7 + r_plen] = c_tmp[15:8];");
        sb.AppendLine("            tx_buf[8 + r_plen] = c_tmp[7:0];");
        // The send state consumes these counters on the next clock. Match the
        // nonblocking reset and increment assignments on the same registers.
        sb.AppendLine("            tx_total <= r_plen + 8'd9;");
        sb.AppendLine("            tx_idx   <= 8'd0;");
        sb.AppendLine("        end");
        sb.AppendLine("    endtask");
        sb.AppendLine();

        sb.AppendLine("    integer bi;");
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            p_state        <= P_SOF0;");
        sb.AppendLine("            pkt_ver        <= 8'd0;");
        sb.AppendLine("            pkt_seq        <= 8'd0;");
        sb.AppendLine("            pkt_cmd        <= 8'd0;");
        sb.AppendLine("            pkt_len        <= 16'd0;");
        sb.AppendLine("            pkt_idx        <= 16'd0;");
        sb.AppendLine("            rx_crc_calc    <= 16'hFFFF;");
        sb.AppendLine("            rx_crc_got     <= 16'd0;");
        sb.AppendLine("            rx_timeout_cnt <= 32'd0;");
        sb.AppendLine("            req_valid      <= 1'b0;");
        sb.AppendLine("            req_write      <= 1'b0;");
        sb.AppendLine($"            req_addr       <= {aw}'d0;");
        sb.AppendLine($"            req_wdata      <= {dw}'d0;");
        sb.AppendLine($"            req_wstrb      <= {bw}'d0;");
        sb.AppendLine("            tx_start       <= 1'b0;");
        sb.AppendLine("            tx_byte        <= 8'd0;");
        sb.AppendLine("            tx_total       <= 8'd0;");
        sb.AppendLine("            tx_idx         <= 8'd0;");
        sb.AppendLine("            tx_crc         <= 16'hFFFF;");
        sb.AppendLine("            burst_rem      <= 8'd0;");
        sb.AppendLine("            burst_idx      <= 8'd0;");
        sb.AppendLine("            burst_incr     <= 1'b0;");
        sb.AppendLine($"            cur_addr       <= {aw}'d0;");
        sb.AppendLine("            rmw_phase      <= 1'b0;");
        sb.AppendLine($"            rmw_mask       <= {dw}'d0;");
        sb.AppendLine($"            rmw_val        <= {dw}'d0;");
        sb.AppendLine("            resp_status    <= ST_OK;");
        sb.AppendLine("            resp_plen      <= 8'd0;");
        sb.AppendLine("        end else begin");
        sb.AppendLine("            tx_start <= 1'b0;");
        sb.AppendLine("            if (req_valid && req_ready) req_valid <= 1'b0;");
        sb.AppendLine();
        sb.AppendLine("            // RX watchdog timeout prevents wedged parser on truncated frames");
        sb.AppendLine("            if (p_state >= P_SOF1 && p_state <= P_CRC_LO) begin");
        sb.AppendLine("                if (rx_valid) rx_timeout_cnt <= 32'd0;");
        sb.AppendLine("                else if (rx_timeout_cnt >= TIMEOUT_CYCLES) begin");
        sb.AppendLine("                    p_state        <= P_SOF0;");
        sb.AppendLine("                    rx_timeout_cnt <= 32'd0;");
        sb.AppendLine("                end else rx_timeout_cnt <= rx_timeout_cnt + 32'd1;");
        sb.AppendLine("            end else begin");
        sb.AppendLine("                rx_timeout_cnt <= 32'd0;");
        sb.AppendLine("            end");
        sb.AppendLine();
        sb.AppendLine("            case (p_state)");
        sb.AppendLine("                P_SOF0: begin");
        sb.AppendLine("                    if (rx_valid && (rx_byte == SOF0)) p_state <= P_SOF1;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_SOF1: begin");
        sb.AppendLine("                    if (rx_valid) begin");
        sb.AppendLine("                        if (rx_byte == SOF1) begin");
        sb.AppendLine("                            rx_crc_calc <= 16'hFFFF;");
        sb.AppendLine("                            p_state     <= P_VER;");
        sb.AppendLine("                        end else if (rx_byte != SOF0) p_state <= P_SOF0;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                P_VER: if (rx_valid) begin");
        sb.AppendLine("                    pkt_ver     <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    p_state     <= P_SEQ;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_SEQ: if (rx_valid) begin");
        sb.AppendLine("                    pkt_seq     <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    p_state     <= P_CMD;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_CMD: if (rx_valid) begin");
        sb.AppendLine("                    pkt_cmd     <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    p_state     <= P_LEN_LO;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_LEN_LO: if (rx_valid) begin");
        sb.AppendLine("                    pkt_len[7:0] <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc  <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    p_state      <= P_LEN_HI;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_LEN_HI: if (rx_valid) begin");
        sb.AppendLine("                    pkt_len[15:8] <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc   <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    pkt_idx       <= 16'd0;");
        sb.AppendLine("                    if ({rx_byte, pkt_len[7:0]} == 16'd0) p_state <= P_CRC_HI;");
        sb.AppendLine("                    else p_state <= P_PAYLOAD;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_PAYLOAD: if (rx_valid) begin");
        // Drain an oversized frame through its CRC. Early resynchronization
        // could dispatch an embedded SOF and execute bytes of the rejected
        // payload. The inter-byte watchdog still handles truncated input.
        sb.AppendLine("                    if (pkt_len <= MAX_PAYLOAD[15:0]) rx_buf[pkt_idx[6:0]] <= rx_byte;");
        sb.AppendLine("                    rx_crc_calc     <= crc16_step(rx_crc_calc, rx_byte);");
        sb.AppendLine("                    if (pkt_idx + 16'd1 >= pkt_len) p_state <= P_CRC_HI;");
        sb.AppendLine("                    else pkt_idx <= pkt_idx + 16'd1;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_CRC_HI: if (rx_valid) begin");
        sb.AppendLine("                    rx_crc_got[15:8] <= rx_byte;");
        sb.AppendLine("                    p_state          <= P_CRC_LO;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_CRC_LO: if (rx_valid) begin");
        sb.AppendLine("                    rx_crc_got[7:0] <= rx_byte;");
        sb.AppendLine("                    if ({rx_crc_got[15:8], rx_byte} != rx_crc_calc) begin");
        sb.AppendLine("                        resp_body[0] = ST_ERR_CRC;");
        sb.AppendLine("                        build_tx_frame(pkt_cmd, 8'd1);");
        sb.AppendLine("                        p_state <= P_TX_SEND;");
        sb.AppendLine("                    end else if (pkt_ver != PROTO_VER) begin");
        sb.AppendLine("                        // Only v1 requests may issue bus operations. Reject response frames.");
        sb.AppendLine("                        resp_body[0] = ST_ERR_CMD;");
        sb.AppendLine("                        build_tx_frame(pkt_cmd, 8'd1);");
        sb.AppendLine("                        p_state <= P_TX_SEND;");
        sb.AppendLine("                    end else if (pkt_len > MAX_PAYLOAD[15:0] ||");
        sb.AppendLine("                            ((pkt_cmd == CMD_PING || pkt_cmd == CMD_HEALTH) && pkt_len != 16'd0)) begin");
        sb.AppendLine("                        resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                        build_tx_frame(pkt_cmd, 8'd1);");
        sb.AppendLine("                        p_state <= P_TX_SEND;");
        sb.AppendLine("                    end else begin");
        sb.AppendLine("                        p_state <= P_EXEC;");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                P_EXEC: begin");
        sb.AppendLine("                    case (pkt_cmd)");
        sb.AppendLine("                        CMD_PING: begin");
        sb.AppendLine("                            resp_body[0] = ST_OK;");
        sb.AppendLine("                            resp_body[1] = PROTO_VER;");
        sb.AppendLine("                            resp_body[2] = DATA_BYTES;");
        sb.AppendLine("                            resp_body[3] = CFG_FLAGS;");
        sb.AppendLine("                            resp_body[4] = SCHEMA_HASH[7:0];");
        sb.AppendLine("                            resp_body[5] = SCHEMA_HASH[15:8];");
        sb.AppendLine("                            resp_body[6] = SCHEMA_HASH[23:16];");
        sb.AppendLine("                            resp_body[7] = SCHEMA_HASH[31:24];");
        sb.AppendLine("                            build_tx_frame(CMD_PING, 8'd8);");
        sb.AppendLine("                            p_state <= P_TX_SEND;");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_HEALTH: begin");
        sb.AppendLine("                            resp_body[0] = ST_OK;");
        sb.AppendLine("                            resp_body[1] = health_summary_i[7:0];");
        sb.AppendLine("                            resp_body[2] = health_summary_i[15:8];");
        sb.AppendLine("                            resp_body[3] = health_summary_i[23:16];");
        sb.AppendLine("                            resp_body[4] = health_summary_i[31:24];");
        sb.AppendLine("                            resp_body[5] = health_summary_i[39:32];");
        sb.AppendLine("                            resp_body[6] = health_summary_i[47:40];");
        sb.AppendLine("                            resp_body[7] = health_summary_i[55:48];");
        sb.AppendLine("                            resp_body[8] = health_summary_i[63:56];");
        sb.AppendLine("                            build_tx_frame(CMD_HEALTH, 8'd9);");
        sb.AppendLine("                            p_state <= P_TX_SEND;");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_READ: begin");
        sb.AppendLine("                            if (pkt_len != 16'd4) begin");
        sb.AppendLine("                                resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                                build_tx_frame(CMD_READ, 8'd1);");
        sb.AppendLine("                                p_state <= P_TX_SEND;");
        RejectAddress();
        sb.AppendLine("                            end else begin");
        sb.AppendLine($"                                req_valid  <= 1'b1;");
        sb.AppendLine("                                req_write  <= 1'b0;");
        sb.AppendLine($"                                req_addr   <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine($"                                req_wstrb  <= {{{bw}{{1'b1}}}};");
        sb.AppendLine("                                burst_rem  <= 8'd1;");
        sb.AppendLine("                                burst_idx  <= 8'd0;");
        sb.AppendLine("                                rmw_phase  <= 1'b0;");
        sb.AppendLine("                                resp_status <= ST_OK;");
        sb.AppendLine("                                p_state    <= P_BUS_WAIT;");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_WRITE: begin");
        sb.AppendLine($"                            if (pkt_len != 16'd{5 + bw}) begin");
        sb.AppendLine("                                resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                                build_tx_frame(CMD_WRITE, 8'd1);");
        sb.AppendLine("                                p_state <= P_TX_SEND;");
        RejectAddress();
        sb.AppendLine("                            end else begin");
        sb.AppendLine("                                req_valid  <= 1'b1;");
        sb.AppendLine("                                req_write  <= 1'b1;");
        sb.AppendLine($"                                req_addr   <= cmd_addr32[{aw - 1}:0];");
        // RFGP strobe bit zero selects the least significant logical byte,
        // independently of which data byte is sent first. Reverse active lanes
        // only (three bits on a 24-bit bus), never the whole 8-bit payload.
        string strobes = block.NeedsByteSwap
            ? "{" + string.Join(", ", Enumerable.Range(0, bw).Select(i => $"rx_buf[4][{i}]")) + "}"
            : $"rx_buf[4][{bw - 1}:0]";
        sb.AppendLine($"                                req_wstrb  <= {strobes};");
        sb.AppendLine("                                req_wdata  <= unpack_word(rx_buf[5], rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11], rx_buf[12]);");
        sb.AppendLine("                                burst_rem  <= 8'd1;");
        sb.AppendLine("                                burst_idx  <= 8'd0;");
        sb.AppendLine("                                rmw_phase  <= 1'b0;");
        sb.AppendLine("                                resp_status <= ST_OK;");
        sb.AppendLine("                                p_state    <= P_BUS_WAIT;");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_BREAD: begin");
        sb.AppendLine("                            if (pkt_len != 16'd6 || rx_buf[4] == 8'd0 || (rx_buf[4] * DATA_BYTES) > (MAX_PAYLOAD - 1)) begin");
        sb.AppendLine("                                resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                                build_tx_frame(CMD_BREAD, 8'd1);");
        sb.AppendLine("                                p_state <= P_TX_SEND;");
        RejectAddress(burst: true);
        sb.AppendLine("                            end else begin");
        sb.AppendLine($"                                cur_addr   <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine("                                burst_rem  <= rx_buf[4];");
        sb.AppendLine("                                burst_incr <= rx_buf[5][0];");
        sb.AppendLine("                                burst_idx  <= 8'd0;");
        sb.AppendLine("                                req_valid  <= 1'b1;");
        sb.AppendLine("                                req_write  <= 1'b0;");
        sb.AppendLine($"                                req_addr   <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine($"                                req_wstrb  <= {{{bw}{{1'b1}}}};");
        sb.AppendLine("                                rmw_phase  <= 1'b0;");
        sb.AppendLine("                                resp_status <= ST_OK;");
        sb.AppendLine("                                p_state    <= P_BUS_WAIT;");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_BWRITE: begin");
        sb.AppendLine("                            if (pkt_len < 16'd6 || rx_buf[4] == 8'd0 || pkt_len != (16'd6 + rx_buf[4] * DATA_BYTES)) begin");
        sb.AppendLine("                                resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                                build_tx_frame(CMD_BWRITE, 8'd1);");
        sb.AppendLine("                                p_state <= P_TX_SEND;");
        RejectAddress(burst: true);
        sb.AppendLine("                            end else begin");
        sb.AppendLine($"                                cur_addr   <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine("                                burst_rem  <= rx_buf[4];");
        sb.AppendLine("                                burst_incr <= rx_buf[5][0];");
        sb.AppendLine("                                burst_idx  <= 8'd0;");
        sb.AppendLine("                                req_valid  <= 1'b1;");
        sb.AppendLine("                                req_write  <= 1'b1;");
        sb.AppendLine($"                                req_addr   <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine($"                                req_wstrb  <= {{{bw}{{1'b1}}}};");
        sb.AppendLine("                                req_wdata  <= unpack_word(rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11], rx_buf[12], rx_buf[13]);");
        sb.AppendLine("                                rmw_phase  <= 1'b0;");
        sb.AppendLine("                                resp_status <= ST_OK;");
        sb.AppendLine("                                p_state    <= P_BUS_WAIT;");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                        CMD_RMW: begin");
        sb.AppendLine($"                            if (pkt_len != 16'd{4 + 2 * bw}) begin");
        sb.AppendLine("                                resp_body[0] = ST_ERR_LEN;");
        sb.AppendLine("                                build_tx_frame(CMD_RMW, 8'd1);");
        sb.AppendLine("                                p_state <= P_TX_SEND;");
        RejectAddress();
        sb.AppendLine("                            end else begin");
        sb.AppendLine($"                                cur_addr  <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine("                                rmw_mask  <= unpack_word(rx_buf[4], rx_buf[5], rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11]);");
        sb.AppendLine($"                                rmw_val   <= unpack_word(rx_buf[{4 + bw}], rx_buf[{5 + bw}], rx_buf[{6 + bw}], rx_buf[{7 + bw}], rx_buf[{8 + bw}], rx_buf[{9 + bw}], rx_buf[{10 + bw}], rx_buf[{11 + bw}]);");
        sb.AppendLine("                                req_valid <= 1'b1;");
        sb.AppendLine("                                req_write <= 1'b0;");
        sb.AppendLine($"                                req_addr  <= cmd_addr32[{aw - 1}:0];");
        sb.AppendLine($"                                req_wstrb <= {{{bw}{{1'b1}}}};");
        sb.AppendLine("                                rmw_phase <= 1'b1;");
        sb.AppendLine("                                resp_status <= ST_OK;");
        sb.AppendLine("                                p_state   <= P_BUS_WAIT;");
        sb.AppendLine("                            end");
        sb.AppendLine("                        end");
        sb.AppendLine("                        default: begin");
        sb.AppendLine("                            resp_body[0] = ST_ERR_CMD;");
        sb.AppendLine("                            build_tx_frame(pkt_cmd, 8'd1);");
        sb.AppendLine("                            p_state <= P_TX_SEND;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    endcase");
        sb.AppendLine("                end");
        sb.AppendLine("                P_BUS_WAIT: if (resp_valid) begin");
        sb.AppendLine("                    if (rmw_phase) begin");
        sb.AppendLine("                        if (resp_err) begin");
        sb.AppendLine("                            resp_body[0] = ST_ERR_BUS;");
        sb.AppendLine("                            build_tx_frame(CMD_RMW, 8'd1);");
        sb.AppendLine("                            rmw_phase <= 1'b0;");
        sb.AppendLine("                            p_state   <= P_TX_SEND;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            req_valid <= 1'b1;");
        sb.AppendLine("                            req_write <= 1'b1;");
        sb.AppendLine("                            req_addr  <= cur_addr;");
        sb.AppendLine($"                            req_wstrb <= {{{bw}{{1'b1}}}};");
        sb.AppendLine("                            req_wdata <= (resp_rdata & (~rmw_mask)) | (rmw_val & rmw_mask);");
        sb.AppendLine("                            rmw_phase <= 1'b0;");
        sb.AppendLine("                            p_state   <= P_RMW_WR;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else if (pkt_cmd == CMD_READ || pkt_cmd == CMD_BREAD) begin");
        sb.AppendLine("                        if (resp_err) resp_status <= ST_ERR_BUS;");
        sb.AppendLine($"                        for (bi = 0; bi < {bw}; bi = bi + 1)");
        sb.AppendLine($"                            resp_body[1 + burst_idx * {bw} + bi] = word_byte(resp_rdata, bi);");
        sb.AppendLine("                        if (burst_idx + 8'd1 >= burst_rem) begin");
        sb.AppendLine("                            resp_body[0] = resp_err ? ST_ERR_BUS : resp_status;");
        sb.AppendLine($"                            build_tx_frame(pkt_cmd, 8'd1 + burst_rem * 8'd{bw});");
        sb.AppendLine("                            p_state <= P_TX_SEND;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            burst_idx <= burst_idx + 8'd1;");
        sb.AppendLine("                            cur_addr  <= next_addr;");
        sb.AppendLine("                            req_valid <= 1'b1;");
        sb.AppendLine("                            req_write <= 1'b0;");
        sb.AppendLine("                            req_addr  <= next_addr;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end else begin // CMD_WRITE or CMD_BWRITE");
        sb.AppendLine("                        if (resp_err) resp_status <= ST_ERR_BUS;");
        sb.AppendLine("                        if (burst_idx + 8'd1 >= burst_rem) begin");
        sb.AppendLine("                            resp_body[0] = resp_err ? ST_ERR_BUS : resp_status;");
        sb.AppendLine("                            build_tx_frame(pkt_cmd, 8'd1);");
        sb.AppendLine("                            p_state <= P_TX_SEND;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            burst_idx <= burst_idx + 8'd1;");
        sb.AppendLine("                            cur_addr  <= next_addr;");
        sb.AppendLine("                            req_valid <= 1'b1;");
        sb.AppendLine("                            req_write <= 1'b1;");
        sb.AppendLine("                            req_addr  <= next_addr;");
        sb.AppendLine($"                            req_wstrb <= {{{bw}{{1'b1}}}};");
        sb.AppendLine($"                            req_wdata <= unpack_word(rx_buf[6 + (burst_idx + 1)*{bw}], rx_buf[7 + (burst_idx + 1)*{bw}], rx_buf[8 + (burst_idx + 1)*{bw}], rx_buf[9 + (burst_idx + 1)*{bw}], rx_buf[10 + (burst_idx + 1)*{bw}], rx_buf[11 + (burst_idx + 1)*{bw}], rx_buf[12 + (burst_idx + 1)*{bw}], rx_buf[13 + (burst_idx + 1)*{bw}]);");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                P_RMW_WR: if (resp_valid) begin");
        sb.AppendLine("                    resp_body[0] = resp_err ? ST_ERR_BUS : ST_OK;");
        sb.AppendLine($"                    for (bi = 0; bi < {bw}; bi = bi + 1)");
        sb.AppendLine("                        resp_body[1 + bi] = word_byte(req_wdata, bi);");
        sb.AppendLine($"                    build_tx_frame(CMD_RMW, 8'd{1 + bw});");
        sb.AppendLine("                    p_state <= P_TX_SEND;");
        sb.AppendLine("                end");
        sb.AppendLine("                P_TX_SEND: begin");
        sb.AppendLine("                    if (!tx_busy) begin");
        sb.AppendLine("                        if (tx_idx < tx_total) begin");
        sb.AppendLine("                            tx_byte  <= tx_buf[tx_idx[6:0]];");
        sb.AppendLine("                            tx_start <= 1'b1;");
        sb.AppendLine("                            tx_idx   <= tx_idx + 8'd1;");
        sb.AppendLine("                        end else begin");
        sb.AppendLine("                            p_state <= P_SOF0;");
        sb.AppendLine("                        end");
        sb.AppendLine("                    end");
        sb.AppendLine("                end");
        sb.AppendLine("                default: p_state <= P_SOF0;");
        sb.AppendLine("            endcase");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    /// <summary>
    /// Generates {name}_top.sv combining Primary Host Bus (Direct) + Debug UART Master
    /// via a deterministic 2-to-1 bus arbiter into {name}_regblock.
    /// </summary>
    public static string GenerateDualMasterTop(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        int aw = block.AddrWidth;
        int dw = block.DataWidth;
        int bw = block.ByteWidth;
        string rstPort = HardeningPrimitives.ResetPortName(block.Reset);
        string sens = HardeningPrimitives.ResetSensitivity(block.Reset, "clk", rstPort);
        string rstCond = HardeningPrimitives.ResetCondition(block.Reset, rstPort);

        var ports = new List<string>
        {
            "input  wire                  clk",
            $"input  wire                  {rstPort}",
            "// Primary Host Direct Bus",
            "input  wire                  host_req_valid",
            "output wire                  host_req_ready",
            "input  wire                  host_req_write",
            $"input  wire [{aw - 1}:0]           host_req_addr",
            $"input  wire [{dw - 1}:0]           host_req_wdata",
            $"input  wire [{bw - 1}:0]           host_req_wstrb",
            "output wire                  host_resp_valid",
            $"output wire [{dw - 1}:0]           host_resp_rdata",
            "output wire                  host_resp_err",
            "// Debug UART (RFGP v1 HSE/GSE Port)",
            "input  wire                  dbg_uart_rx",
            "output wire                  dbg_uart_tx"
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
        sb.AppendLine($"// RegForge Dual-Master Top ({pfx}_top): Primary Host Bus + Debug UART Bridge");
        sb.AppendLine("// =============================================================================");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine();
        var topLockParams = VerilogGenerator.BuildLockParamList(block);
        sb.AppendLine($"module {pfx}_top #(");
        sb.AppendLine($"    parameter integer UART_CLKS_PER_BIT   = {block.UartDebug.ClksPerBit},");
        sb.AppendLine($"    parameter integer UART_TIMEOUT_CYCLES = {block.UartDebug.TimeoutCycles}{(topLockParams.Count > 0 ? "," : "")}");
        for (int i = 0; i < topLockParams.Count; i++)
            sb.AppendLine($"    {topLockParams[i].Decl}{(i + 1 < topLockParams.Count ? "," : "")}");
        sb.AppendLine(") (");
        for (int i = 0; i < ports.Count; i++)
            sb.AppendLine($"    {ports[i]}{(i + 1 < ports.Count ? "," : "")}");
        sb.AppendLine(");");
        sb.AppendLine();
        sb.AppendLine("    wire              uart_req_valid;");
        sb.AppendLine("    wire              uart_req_ready;");
        sb.AppendLine("    wire              uart_req_write;");
        sb.AppendLine($"    wire [{aw - 1}:0] uart_req_addr;");
        sb.AppendLine($"    wire [{dw - 1}:0] uart_req_wdata;");
        sb.AppendLine($"    wire [{bw - 1}:0] uart_req_wstrb;");
        sb.AppendLine("    wire              uart_resp_valid;");
        sb.AppendLine($"    wire [{dw - 1}:0] uart_resp_rdata;");
        sb.AppendLine("    wire              uart_resp_err;");
        sb.AppendLine();
        sb.AppendLine("    // Fair 2-to-1 Round-Robin Arbiter (prevents Debug UART starvation under 100% host load!)");
        sb.AppendLine("    reg               rr_prefer_uart;");
        sb.AppendLine("    wire              arb_req_ready;");
        sb.AppendLine("    wire              grant_uart = uart_req_valid & ((~host_req_valid) | rr_prefer_uart);");
        sb.AppendLine("    wire              grant_host = host_req_valid & (~grant_uart);");
        sb.AppendLine("    assign host_req_ready = grant_host & arb_req_ready;");
        sb.AppendLine("    assign uart_req_ready = grant_uart & arb_req_ready;");
        sb.AppendLine();
        sb.AppendLine("    wire              arb_req_valid = grant_host | grant_uart;");
        sb.AppendLine("    wire              arb_req_write = grant_host ? host_req_write : uart_req_write;");
        sb.AppendLine($"    wire [{aw - 1}:0] arb_req_addr  = grant_host ? host_req_addr  : uart_req_addr;");
        sb.AppendLine($"    wire [{dw - 1}:0] arb_req_wdata = grant_host ? host_req_wdata : uart_req_wdata;");
        sb.AppendLine($"    wire [{bw - 1}:0] arb_req_wstrb = grant_host ? host_req_wstrb : uart_req_wstrb;");
        sb.AppendLine("    wire              arb_resp_valid;");
        sb.AppendLine($"    wire [{dw - 1}:0] arb_resp_rdata;");
        sb.AppendLine("    wire              arb_resp_err;");
        sb.AppendLine();
        sb.AppendLine("    reg last_owner_uart;");
        sb.AppendLine($"    always @({sens}) begin");
        sb.AppendLine($"        if ({rstCond}) begin");
        sb.AppendLine("            last_owner_uart <= 1'b0;");
        sb.AppendLine("            rr_prefer_uart  <= 1'b0;");
        sb.AppendLine("        end else if (arb_req_valid && arb_req_ready) begin");
        sb.AppendLine("            last_owner_uart <= grant_uart;");
        sb.AppendLine("            rr_prefer_uart  <= grant_host;");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine();
        sb.AppendLine("    assign host_resp_valid = arb_resp_valid & (~last_owner_uart);");
        sb.AppendLine("    assign host_resp_rdata = arb_resp_rdata;");
        sb.AppendLine("    assign host_resp_err   = arb_resp_err;");
        sb.AppendLine("    assign uart_resp_valid = arb_resp_valid & last_owner_uart;");
        sb.AppendLine("    assign uart_resp_rdata = arb_resp_rdata;");
        sb.AppendLine("    assign uart_resp_err   = arb_resp_err;");
        sb.AppendLine();
        sb.AppendLine($"    {pfx}_uart_bridge #(");
        sb.AppendLine("        .CLKS_PER_BIT(UART_CLKS_PER_BIT),");
        sb.AppendLine("        .TIMEOUT_CYCLES(UART_TIMEOUT_CYCLES)");
        sb.AppendLine("    ) u_uart_bridge (");
        sb.AppendLine("        .clk(clk),");
        sb.AppendLine($"        .{rstPort}({rstPort}),");
        sb.AppendLine("        .uart_rx(dbg_uart_rx),");
        sb.AppendLine("        .uart_tx(dbg_uart_tx),");
        sb.AppendLine("        .req_valid(uart_req_valid),");
        sb.AppendLine("        .req_ready(uart_req_ready),");
        sb.AppendLine("        .req_write(uart_req_write),");
        sb.AppendLine("        .req_addr(uart_req_addr),");
        sb.AppendLine("        .req_wdata(uart_req_wdata),");
        sb.AppendLine("        .req_wstrb(uart_req_wstrb),");
        sb.AppendLine("        .resp_valid(uart_resp_valid),");
        sb.AppendLine("        .resp_rdata(uart_resp_rdata),");
        sb.AppendLine("        .resp_err(uart_resp_err),");
        sb.AppendLine("        .health_summary_i(health_summary_o)");
        sb.AppendLine("    );");
        sb.AppendLine();
        if (topLockParams.Count > 0)
        {
            sb.AppendLine($"    {pfx}_regblock #(");
            for (int i = 0; i < topLockParams.Count; i++)
                sb.AppendLine($"        .{topLockParams[i].Name}({topLockParams[i].Name}){(i + 1 < topLockParams.Count ? "," : "")}");
            sb.AppendLine("    ) u_regblock (");
        }
        else
        {
            sb.AppendLine($"    {pfx}_regblock u_regblock (");
        }
        sb.AppendLine("        .clk(clk),");
        sb.AppendLine($"        .{rstPort}({rstPort}),");
        sb.AppendLine("        .req_valid(arb_req_valid),");
        sb.AppendLine("        .req_ready(arb_req_ready),");
        sb.AppendLine("        .req_write(arb_req_write),");
        sb.AppendLine("        .req_addr(arb_req_addr),");
        sb.AppendLine("        .req_wdata(arb_req_wdata),");
        sb.AppendLine("        .req_wstrb(arb_req_wstrb),");
        sb.AppendLine("        .resp_valid(arb_resp_valid),");
        sb.AppendLine("        .resp_rdata(arb_resp_rdata),");
        sb.AppendLine("        .resp_err(arb_resp_err),");
        for (int i = 0; i < conns.Count; i++)
            sb.AppendLine($"        {conns[i]}{(i + 1 < conns.Count ? "," : "")}");
        sb.AppendLine("    );");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }
}
