// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// RTL Standard: IEEE 1800-2012 Synthesizable | Target: Microchip RTG4
// File: rtl/adc24_ctrl_uart_bridge.sv | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Synthesizable Debug UART Bridge (RFGP v1): adc24_ctrl_uart_bridge
// Clock: 50000000 Hz | Baud: 115200 (CLKS_PER_BIT=434)
// Schema Hash: 0x905DE9C1 | CRC-16/CCITT-FALSE (poly=0x1021, init=0xFFFF)
// Frame: [0xA5][0x5A][VER_FLAGS][SEQ][CMD][LEN_LO][LEN_HI][PAYLOAD...][CRC_HI][CRC_LO]
// =============================================================================
`timescale 1ns/1ps

module adc24_ctrl_uart_bridge #(
    parameter integer CLKS_PER_BIT   = 434,
    parameter integer TIMEOUT_CYCLES = 1250000
) (
    input  wire                  clk,
    input  wire                  rst_n,
    input  wire                  uart_rx,
    output reg                   uart_tx,
    // Direct Register Bus Master
    output reg                   req_valid,
    input  wire                  req_ready,
    output reg                   req_write,
    output reg  [9:0]           req_addr,
    output reg  [23:0]           req_wdata,
    output reg  [2:0]           req_wstrb,
    input  wire                  resp_valid,
    input  wire [23:0]           resp_rdata,
    input  wire                  resp_err,
    // Live Health Telemetry Snapshot
    input  wire [63:0]           health_summary_i
);

    localparam [7:0]  SOF0         = 8'hA5;
    localparam [7:0]  SOF1         = 8'h5A;
    localparam [7:0]  PROTO_VER    = 8'h01;
    localparam [7:0]  DATA_BYTES   = 8'd3;
    localparam [7:0]  CFG_FLAGS    = 8'h00;
    localparam [31:0] SCHEMA_HASH  = 32'h905DE9C1;
    localparam [7:0]  CMD_PING     = 8'h01;
    localparam [7:0]  CMD_READ     = 8'h02;
    localparam [7:0]  CMD_WRITE    = 8'h03;
    localparam [7:0]  CMD_BREAD    = 8'h04;
    localparam [7:0]  CMD_BWRITE   = 8'h05;
    localparam [7:0]  CMD_RMW      = 8'h06;
    localparam [7:0]  CMD_HEALTH   = 8'h07;
    localparam [7:0]  ST_OK        = 8'h00;
    localparam [7:0]  ST_ERR_CRC   = 8'h01;
    localparam [7:0]  ST_ERR_CMD   = 8'h02;
    localparam [7:0]  ST_ERR_LEN   = 8'h03;
    localparam [7:0]  ST_ERR_BUS   = 8'h04;
    localparam integer MAX_PAYLOAD = 72;

    function automatic [15:0] crc16_step(input [15:0] crc_in, input [7:0] data_byte);
        reg [15:0] c;
        integer k;
        begin
            c = crc_in ^ {data_byte, 8'h00};
            for (k = 0; k < 8; k = k + 1) begin
                if (c[15]) c = {c[14:0], 1'b0} ^ 16'h1021;
                else       c = {c[14:0], 1'b0};
            end
            crc16_step = c;
        end
    endfunction

    // 2-FF RX input synchronizer
    (* ASYNC_REG = "TRUE" *) reg [1:0] rx_sync;
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) rx_sync <= 2'b11;
        else           rx_sync <= {rx_sync[0], uart_rx};
    end
    wire rx_bit = rx_sync[1];

    localparam [1:0] RX_IDLE = 2'd0, RX_START = 2'd1, RX_DATA = 2'd2, RX_STOP = 2'd3;
    reg [1:0]  rx_state;
    reg [31:0] rx_clk_cnt;
    reg [2:0]  rx_bit_idx;
    reg [7:0]  rx_shift;
    reg        rx_valid;
    reg [7:0]  rx_byte;

    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            rx_state   <= RX_IDLE;
            rx_clk_cnt <= 32'd0;
            rx_bit_idx <= 3'd0;
            rx_shift   <= 8'd0;
            rx_valid   <= 1'b0;
            rx_byte    <= 8'd0;
        end else begin
            rx_valid <= 1'b0;
            case (rx_state)
                RX_IDLE: begin
                    rx_clk_cnt <= 32'd0;
                    rx_bit_idx <= 3'd0;
                    if (!rx_bit) rx_state <= RX_START;
                end
                RX_START: begin
                    if (rx_clk_cnt == (CLKS_PER_BIT / 2) - 1) begin
                        if (!rx_bit) begin
                            rx_clk_cnt <= 32'd0;
                            rx_state   <= RX_DATA;
                        end else begin
                            rx_state   <= RX_IDLE;
                        end
                    end else begin
                        rx_clk_cnt <= rx_clk_cnt + 32'd1;
                    end
                end
                RX_DATA: begin
                    if (rx_clk_cnt == CLKS_PER_BIT - 1) begin
                        rx_clk_cnt           <= 32'd0;
                        rx_shift[rx_bit_idx] <= rx_bit;
                        if (rx_bit_idx == 3'd7) rx_state <= RX_STOP;
                        else rx_bit_idx <= rx_bit_idx + 3'd1;
                    end else begin
                        rx_clk_cnt <= rx_clk_cnt + 32'd1;
                    end
                end
                RX_STOP: begin
                    if (rx_clk_cnt == CLKS_PER_BIT - 1) begin
                        rx_clk_cnt <= 32'd0;
                        rx_state   <= RX_IDLE;
                        if (rx_bit) begin
                            rx_valid <= 1'b1;
                            rx_byte  <= rx_shift;
                        end
                    end else begin
                        rx_clk_cnt <= rx_clk_cnt + 32'd1;
                    end
                end
            endcase
        end
    end

    localparam [1:0] TX_IDLE = 2'd0, TX_START = 2'd1, TX_DATA = 2'd2, TX_STOP = 2'd3;
    reg [1:0]  tx_state;
    reg [31:0] tx_clk_cnt;
    reg [2:0]  tx_bit_idx;
    reg [7:0]  tx_shift;
    reg        tx_start;
    reg [7:0]  tx_byte;
    wire       tx_busy = (tx_state != TX_IDLE) || tx_start;

    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            tx_state   <= TX_IDLE;
            tx_clk_cnt <= 32'd0;
            tx_bit_idx <= 3'd0;
            tx_shift   <= 8'd0;
            uart_tx    <= 1'b1;
        end else begin
            case (tx_state)
                TX_IDLE: begin
                    uart_tx    <= 1'b1;
                    tx_clk_cnt <= 32'd0;
                    tx_bit_idx <= 3'd0;
                    if (tx_start) begin
                        tx_shift <= tx_byte;
                        tx_state <= TX_START;
                    end
                end
                TX_START: begin
                    uart_tx <= 1'b0;
                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin
                        tx_clk_cnt <= 32'd0;
                        tx_state   <= TX_DATA;
                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;
                end
                TX_DATA: begin
                    uart_tx <= tx_shift[tx_bit_idx];
                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin
                        tx_clk_cnt <= 32'd0;
                        if (tx_bit_idx == 3'd7) tx_state <= TX_STOP;
                        else tx_bit_idx <= tx_bit_idx + 3'd1;
                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;
                end
                TX_STOP: begin
                    uart_tx <= 1'b1;
                    if (tx_clk_cnt == CLKS_PER_BIT - 1) begin
                        tx_clk_cnt <= 32'd0;
                        tx_state   <= TX_IDLE;
                    end else tx_clk_cnt <= tx_clk_cnt + 32'd1;
                end
            endcase
        end
    end

    localparam [3:0]
        P_SOF0      = 4'd0,
        P_SOF1      = 4'd1,
        P_VER       = 4'd2,
        P_SEQ       = 4'd3,
        P_CMD       = 4'd4,
        P_LEN_LO    = 4'd5,
        P_LEN_HI    = 4'd6,
        P_PAYLOAD   = 4'd7,
        P_CRC_HI    = 4'd8,
        P_CRC_LO    = 4'd9,
        P_EXEC      = 4'd10,
        P_BUS_WAIT  = 4'd11,
        P_RMW_WR    = 4'd12,
        P_TX_SEND   = 4'd13;

    reg [3:0]  p_state;
    reg [7:0]  pkt_ver, pkt_seq, pkt_cmd;
    reg [15:0] pkt_len, pkt_idx;
    reg [15:0] rx_crc_calc, rx_crc_got;
    reg [31:0] rx_timeout_cnt;
    reg [7:0]  rx_buf [0:MAX_PAYLOAD-1];
    reg [7:0]  tx_buf [0:MAX_PAYLOAD+15];
    reg [7:0]  tx_total, tx_idx;
    reg [15:0] tx_crc;
    reg [7:0]  burst_rem, burst_idx;
    reg        burst_incr;
    reg [9:0] cur_addr;
    reg        rmw_phase;
    reg [23:0] rmw_mask, rmw_val;
    reg [7:0]  resp_status;
    reg [7:0]  resp_plen;
    reg [7:0]  resp_body [0:MAX_PAYLOAD-1];

    function automatic [23:0] unpack_word(input [7:0] b0, input [7:0] b1, input [7:0] b2, input [7:0] b3, input [7:0] b4, input [7:0] b5, input [7:0] b6, input [7:0] b7);
        reg [63:0] tmp;
        begin
            tmp = {40'd0, b2, b1, b0};
            unpack_word = tmp[23:0];
        end
    endfunction

    function automatic [7:0] word_byte(input [23:0] w, input integer bi);
        reg [63:0] ext;
        integer idx;
        begin
            ext = {40'd0, w};
            idx = bi * 8;
            word_byte = ext[idx +: 8];
        end
    endfunction

    wire [31:0] cmd_addr32 = {rx_buf[3], rx_buf[2], rx_buf[1], rx_buf[0]};
    // Keep the carry beyond bit 31. Fixed bursts repeatedly access the start address.
    localparam [39:0] ADDRESS_STEP = 40'd4;
    wire [39:0] burst_last_addr = {8'd0, cmd_addr32} + (({32'd0, rx_buf[4]} - 40'd1) * ADDRESS_STEP);
    wire [9:0] next_addr = burst_incr ? cur_addr + ADDRESS_STEP[9:0] : cur_addr;
    wire address_overflow = |cmd_addr32[31:10];
    wire burst_overflow = rx_buf[5][0] ? (|burst_last_addr[39:10]) : address_overflow;

    integer ti;
    reg [15:0] c_tmp;
    task build_tx_frame;
        input [7:0] r_cmd;
        input [7:0] r_plen;
        begin
            tx_buf[0] = SOF0;
            tx_buf[1] = SOF1;
            tx_buf[2] = PROTO_VER | 8'h80; // bit7=1 marks response frame
            tx_buf[3] = pkt_seq;
            tx_buf[4] = r_cmd;
            tx_buf[5] = r_plen;
            tx_buf[6] = 8'h00;
            c_tmp = 16'hFFFF;
            c_tmp = crc16_step(c_tmp, tx_buf[2]);
            c_tmp = crc16_step(c_tmp, tx_buf[3]);
            c_tmp = crc16_step(c_tmp, tx_buf[4]);
            c_tmp = crc16_step(c_tmp, tx_buf[5]);
            c_tmp = crc16_step(c_tmp, tx_buf[6]);
            for (ti = 0; ti < MAX_PAYLOAD; ti = ti + 1) begin
                if (ti < r_plen) begin
                    tx_buf[7 + ti] = resp_body[ti];
                    c_tmp = crc16_step(c_tmp, resp_body[ti]);
                end
            end
            tx_buf[7 + r_plen] = c_tmp[15:8];
            tx_buf[8 + r_plen] = c_tmp[7:0];
            tx_total <= r_plen + 8'd9;
            tx_idx   <= 8'd0;
        end
    endtask

    integer bi;
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            p_state        <= P_SOF0;
            pkt_ver        <= 8'd0;
            pkt_seq        <= 8'd0;
            pkt_cmd        <= 8'd0;
            pkt_len        <= 16'd0;
            pkt_idx        <= 16'd0;
            rx_crc_calc    <= 16'hFFFF;
            rx_crc_got     <= 16'd0;
            rx_timeout_cnt <= 32'd0;
            req_valid      <= 1'b0;
            req_write      <= 1'b0;
            req_addr       <= 10'd0;
            req_wdata      <= 24'd0;
            req_wstrb      <= 3'd0;
            tx_start       <= 1'b0;
            tx_byte        <= 8'd0;
            tx_total       <= 8'd0;
            tx_idx         <= 8'd0;
            tx_crc         <= 16'hFFFF;
            burst_rem      <= 8'd0;
            burst_idx      <= 8'd0;
            burst_incr     <= 1'b0;
            cur_addr       <= 10'd0;
            rmw_phase      <= 1'b0;
            rmw_mask       <= 24'd0;
            rmw_val        <= 24'd0;
            resp_status    <= ST_OK;
            resp_plen      <= 8'd0;
        end else begin
            tx_start <= 1'b0;
            if (req_valid && req_ready) req_valid <= 1'b0;

            // RX watchdog timeout prevents wedged parser on truncated frames
            if (p_state >= P_SOF1 && p_state <= P_CRC_LO) begin
                if (rx_valid) rx_timeout_cnt <= 32'd0;
                else if (rx_timeout_cnt >= TIMEOUT_CYCLES) begin
                    p_state        <= P_SOF0;
                    rx_timeout_cnt <= 32'd0;
                end else rx_timeout_cnt <= rx_timeout_cnt + 32'd1;
            end else begin
                rx_timeout_cnt <= 32'd0;
            end

            case (p_state)
                P_SOF0: begin
                    if (rx_valid && (rx_byte == SOF0)) p_state <= P_SOF1;
                end
                P_SOF1: begin
                    if (rx_valid) begin
                        if (rx_byte == SOF1) begin
                            rx_crc_calc <= 16'hFFFF;
                            p_state     <= P_VER;
                        end else if (rx_byte != SOF0) p_state <= P_SOF0;
                    end
                end
                P_VER: if (rx_valid) begin
                    pkt_ver     <= rx_byte;
                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);
                    p_state     <= P_SEQ;
                end
                P_SEQ: if (rx_valid) begin
                    pkt_seq     <= rx_byte;
                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);
                    p_state     <= P_CMD;
                end
                P_CMD: if (rx_valid) begin
                    pkt_cmd     <= rx_byte;
                    rx_crc_calc <= crc16_step(rx_crc_calc, rx_byte);
                    p_state     <= P_LEN_LO;
                end
                P_LEN_LO: if (rx_valid) begin
                    pkt_len[7:0] <= rx_byte;
                    rx_crc_calc  <= crc16_step(rx_crc_calc, rx_byte);
                    p_state      <= P_LEN_HI;
                end
                P_LEN_HI: if (rx_valid) begin
                    pkt_len[15:8] <= rx_byte;
                    rx_crc_calc   <= crc16_step(rx_crc_calc, rx_byte);
                    pkt_idx       <= 16'd0;
                    if ({rx_byte, pkt_len[7:0]} == 16'd0) p_state <= P_CRC_HI;
                    else p_state <= P_PAYLOAD;
                end
                P_PAYLOAD: if (rx_valid) begin
                    if (pkt_len <= MAX_PAYLOAD[15:0]) rx_buf[pkt_idx[6:0]] <= rx_byte;
                    rx_crc_calc     <= crc16_step(rx_crc_calc, rx_byte);
                    if (pkt_idx + 16'd1 >= pkt_len) p_state <= P_CRC_HI;
                    else pkt_idx <= pkt_idx + 16'd1;
                end
                P_CRC_HI: if (rx_valid) begin
                    rx_crc_got[15:8] <= rx_byte;
                    p_state          <= P_CRC_LO;
                end
                P_CRC_LO: if (rx_valid) begin
                    rx_crc_got[7:0] <= rx_byte;
                    if ({rx_crc_got[15:8], rx_byte} != rx_crc_calc) begin
                        resp_body[0] = ST_ERR_CRC;
                        build_tx_frame(pkt_cmd, 8'd1);
                        p_state <= P_TX_SEND;
                    end else if (pkt_ver != PROTO_VER) begin
                        // Only v1 requests may issue bus operations. Reject response frames.
                        resp_body[0] = ST_ERR_CMD;
                        build_tx_frame(pkt_cmd, 8'd1);
                        p_state <= P_TX_SEND;
                    end else if (pkt_len > MAX_PAYLOAD[15:0] ||
                            ((pkt_cmd == CMD_PING || pkt_cmd == CMD_HEALTH) && pkt_len != 16'd0)) begin
                        resp_body[0] = ST_ERR_LEN;
                        build_tx_frame(pkt_cmd, 8'd1);
                        p_state <= P_TX_SEND;
                    end else begin
                        p_state <= P_EXEC;
                    end
                end
                P_EXEC: begin
                    case (pkt_cmd)
                        CMD_PING: begin
                            resp_body[0] = ST_OK;
                            resp_body[1] = PROTO_VER;
                            resp_body[2] = DATA_BYTES;
                            resp_body[3] = CFG_FLAGS;
                            resp_body[4] = SCHEMA_HASH[7:0];
                            resp_body[5] = SCHEMA_HASH[15:8];
                            resp_body[6] = SCHEMA_HASH[23:16];
                            resp_body[7] = SCHEMA_HASH[31:24];
                            build_tx_frame(CMD_PING, 8'd8);
                            p_state <= P_TX_SEND;
                        end
                        CMD_HEALTH: begin
                            resp_body[0] = ST_OK;
                            resp_body[1] = health_summary_i[7:0];
                            resp_body[2] = health_summary_i[15:8];
                            resp_body[3] = health_summary_i[23:16];
                            resp_body[4] = health_summary_i[31:24];
                            resp_body[5] = health_summary_i[39:32];
                            resp_body[6] = health_summary_i[47:40];
                            resp_body[7] = health_summary_i[55:48];
                            resp_body[8] = health_summary_i[63:56];
                            build_tx_frame(CMD_HEALTH, 8'd9);
                            p_state <= P_TX_SEND;
                        end
                        CMD_READ: begin
                            if (pkt_len != 16'd4) begin
                                resp_body[0] = ST_ERR_LEN;
                                build_tx_frame(CMD_READ, 8'd1);
                                p_state <= P_TX_SEND;
                            end else if (address_overflow) begin
                                resp_body[0] = ST_ERR_BUS;
                                build_tx_frame(pkt_cmd, 8'd1);
                                p_state <= P_TX_SEND;
                            end else begin
                                req_valid  <= 1'b1;
                                req_write  <= 1'b0;
                                req_addr   <= cmd_addr32[9:0];
                                req_wstrb  <= {3{1'b1}};
                                burst_rem  <= 8'd1;
                                burst_idx  <= 8'd0;
                                rmw_phase  <= 1'b0;
                                resp_status <= ST_OK;
                                p_state    <= P_BUS_WAIT;
                            end
                        end
                        CMD_WRITE: begin
                            if (pkt_len != 16'd8) begin
                                resp_body[0] = ST_ERR_LEN;
                                build_tx_frame(CMD_WRITE, 8'd1);
                                p_state <= P_TX_SEND;
                            end else if (address_overflow) begin
                                resp_body[0] = ST_ERR_BUS;
                                build_tx_frame(pkt_cmd, 8'd1);
                                p_state <= P_TX_SEND;
                            end else begin
                                req_valid  <= 1'b1;
                                req_write  <= 1'b1;
                                req_addr   <= cmd_addr32[9:0];
                                req_wstrb  <= rx_buf[4][2:0];
                                req_wdata  <= unpack_word(rx_buf[5], rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11], rx_buf[12]);
                                burst_rem  <= 8'd1;
                                burst_idx  <= 8'd0;
                                rmw_phase  <= 1'b0;
                                resp_status <= ST_OK;
                                p_state    <= P_BUS_WAIT;
                            end
                        end
                        CMD_BREAD: begin
                            if (pkt_len != 16'd6 || rx_buf[4] == 8'd0 || (rx_buf[4] * DATA_BYTES) > (MAX_PAYLOAD - 1)) begin
                                resp_body[0] = ST_ERR_LEN;
                                build_tx_frame(CMD_BREAD, 8'd1);
                                p_state <= P_TX_SEND;
                            end else if (burst_overflow) begin
                                resp_body[0] = ST_ERR_BUS;
                                build_tx_frame(pkt_cmd, 8'd1);
                                p_state <= P_TX_SEND;
                            end else begin
                                cur_addr   <= cmd_addr32[9:0];
                                burst_rem  <= rx_buf[4];
                                burst_incr <= rx_buf[5][0];
                                burst_idx  <= 8'd0;
                                req_valid  <= 1'b1;
                                req_write  <= 1'b0;
                                req_addr   <= cmd_addr32[9:0];
                                req_wstrb  <= {3{1'b1}};
                                rmw_phase  <= 1'b0;
                                resp_status <= ST_OK;
                                p_state    <= P_BUS_WAIT;
                            end
                        end
                        CMD_BWRITE: begin
                            if (pkt_len < 16'd6 || rx_buf[4] == 8'd0 || pkt_len != (16'd6 + rx_buf[4] * DATA_BYTES)) begin
                                resp_body[0] = ST_ERR_LEN;
                                build_tx_frame(CMD_BWRITE, 8'd1);
                                p_state <= P_TX_SEND;
                            end else if (burst_overflow) begin
                                resp_body[0] = ST_ERR_BUS;
                                build_tx_frame(pkt_cmd, 8'd1);
                                p_state <= P_TX_SEND;
                            end else begin
                                cur_addr   <= cmd_addr32[9:0];
                                burst_rem  <= rx_buf[4];
                                burst_incr <= rx_buf[5][0];
                                burst_idx  <= 8'd0;
                                req_valid  <= 1'b1;
                                req_write  <= 1'b1;
                                req_addr   <= cmd_addr32[9:0];
                                req_wstrb  <= {3{1'b1}};
                                req_wdata  <= unpack_word(rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11], rx_buf[12], rx_buf[13]);
                                rmw_phase  <= 1'b0;
                                resp_status <= ST_OK;
                                p_state    <= P_BUS_WAIT;
                            end
                        end
                        CMD_RMW: begin
                            if (pkt_len != 16'd10) begin
                                resp_body[0] = ST_ERR_LEN;
                                build_tx_frame(CMD_RMW, 8'd1);
                                p_state <= P_TX_SEND;
                            end else if (address_overflow) begin
                                resp_body[0] = ST_ERR_BUS;
                                build_tx_frame(pkt_cmd, 8'd1);
                                p_state <= P_TX_SEND;
                            end else begin
                                cur_addr  <= cmd_addr32[9:0];
                                rmw_mask  <= unpack_word(rx_buf[4], rx_buf[5], rx_buf[6], rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11]);
                                rmw_val   <= unpack_word(rx_buf[7], rx_buf[8], rx_buf[9], rx_buf[10], rx_buf[11], rx_buf[12], rx_buf[13], rx_buf[14]);
                                req_valid <= 1'b1;
                                req_write <= 1'b0;
                                req_addr  <= cmd_addr32[9:0];
                                req_wstrb <= {3{1'b1}};
                                rmw_phase <= 1'b1;
                                resp_status <= ST_OK;
                                p_state   <= P_BUS_WAIT;
                            end
                        end
                        default: begin
                            resp_body[0] = ST_ERR_CMD;
                            build_tx_frame(pkt_cmd, 8'd1);
                            p_state <= P_TX_SEND;
                        end
                    endcase
                end
                P_BUS_WAIT: if (resp_valid) begin
                    if (rmw_phase) begin
                        if (resp_err) begin
                            resp_body[0] = ST_ERR_BUS;
                            build_tx_frame(CMD_RMW, 8'd1);
                            rmw_phase <= 1'b0;
                            p_state   <= P_TX_SEND;
                        end else begin
                            req_valid <= 1'b1;
                            req_write <= 1'b1;
                            req_addr  <= cur_addr;
                            req_wstrb <= {3{1'b1}};
                            req_wdata <= (resp_rdata & (~rmw_mask)) | (rmw_val & rmw_mask);
                            rmw_phase <= 1'b0;
                            p_state   <= P_RMW_WR;
                        end
                    end else if (pkt_cmd == CMD_READ || pkt_cmd == CMD_BREAD) begin
                        if (resp_err) resp_status <= ST_ERR_BUS;
                        for (bi = 0; bi < 3; bi = bi + 1)
                            resp_body[1 + burst_idx * 3 + bi] = word_byte(resp_rdata, bi);
                        if (burst_idx + 8'd1 >= burst_rem) begin
                            resp_body[0] = resp_err ? ST_ERR_BUS : resp_status;
                            build_tx_frame(pkt_cmd, 8'd1 + burst_rem * 8'd3);
                            p_state <= P_TX_SEND;
                        end else begin
                            burst_idx <= burst_idx + 8'd1;
                            cur_addr  <= next_addr;
                            req_valid <= 1'b1;
                            req_write <= 1'b0;
                            req_addr  <= next_addr;
                        end
                    end else begin // CMD_WRITE or CMD_BWRITE
                        if (resp_err) resp_status <= ST_ERR_BUS;
                        if (burst_idx + 8'd1 >= burst_rem) begin
                            resp_body[0] = resp_err ? ST_ERR_BUS : resp_status;
                            build_tx_frame(pkt_cmd, 8'd1);
                            p_state <= P_TX_SEND;
                        end else begin
                            burst_idx <= burst_idx + 8'd1;
                            cur_addr  <= next_addr;
                            req_valid <= 1'b1;
                            req_write <= 1'b1;
                            req_addr  <= next_addr;
                            req_wstrb <= {3{1'b1}};
                            req_wdata <= unpack_word(rx_buf[6 + (burst_idx + 1)*3], rx_buf[7 + (burst_idx + 1)*3], rx_buf[8 + (burst_idx + 1)*3], rx_buf[9 + (burst_idx + 1)*3], rx_buf[10 + (burst_idx + 1)*3], rx_buf[11 + (burst_idx + 1)*3], rx_buf[12 + (burst_idx + 1)*3], rx_buf[13 + (burst_idx + 1)*3]);
                        end
                    end
                end
                P_RMW_WR: if (resp_valid) begin
                    resp_body[0] = resp_err ? ST_ERR_BUS : ST_OK;
                    for (bi = 0; bi < 3; bi = bi + 1)
                        resp_body[1 + bi] = word_byte(req_wdata, bi);
                    build_tx_frame(CMD_RMW, 8'd4);
                    p_state <= P_TX_SEND;
                end
                P_TX_SEND: begin
                    if (!tx_busy) begin
                        if (tx_idx < tx_total) begin
                            tx_byte  <= tx_buf[tx_idx[6:0]];
                            tx_start <= 1'b1;
                            tx_idx   <= tx_idx + 8'd1;
                        end else begin
                            p_state <= P_SOF0;
                        end
                    end
                end
                default: p_state <= P_SOF0;
            endcase
        end
    end
endmodule
// -----------------------------------------------------------------------------
// End of Synthesizable Verilog RTL
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
