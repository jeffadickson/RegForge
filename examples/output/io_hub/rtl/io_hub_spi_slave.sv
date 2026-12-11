// =============================================================================
// RegForge 4-Wire SPI Mode 0 Slave Register Bridge: io_hub_spi_slave
// Safely synchronizes external spi_sclk / spi_cs_n / spi_mosi into `clk` domain.
// Frame: [CMD: 0x02=WR / 0x03=RD][ADDR_HI][ADDR_LO] + (RD: 1 dummy byte) + [4 data byte(s) MSB-first]
// =============================================================================
`timescale 1ns/1ps

module io_hub_spi_slave (
    input  wire                  clk,
    input  wire                  rst_n,
    // 4-Wire SPI Mode 0 Slave Pins
    input  wire                  spi_sclk,
    input  wire                  spi_cs_n,
    input  wire                  spi_mosi,
    output reg                   spi_miso,
    // Direct Register Bus Master
    output reg                   req_valid,
    input  wire                  req_ready,
    output reg                   req_write,
    output reg  [9:0]           req_addr,
    output reg  [31:0]           req_wdata,
    output wire [3:0]           req_wstrb,
    input  wire                  resp_valid,
    input  wire [31:0]           resp_rdata,
    input  wire                  resp_err
);
    assign req_wstrb = {4{1'b1}};
    wire _unused_err = resp_err;

    // 3-FF synchronizers & edge detectors for async SPI pins
    (* ASYNC_REG = "TRUE" *) reg [2:0] sclk_s, cs_s;
    (* ASYNC_REG = "TRUE" *) reg [1:0] mosi_s;
    wire sclk_rise = (sclk_s[2:1] == 2'b01);
    wire sclk_fall = (sclk_s[2:1] == 2'b10);
    wire cs_active = ~cs_s[1];
    wire mosi_bit  = mosi_s[1];

    reg [2:0]  bit_cnt;
    reg [7:0]  rx_shreg, tx_shreg;
    reg [7:0]  byte_cnt;
    reg [7:0]  cmd_r;
    reg [15:0] addr_r;
    reg [31:0] wdata_acc, rdata_lat;
    wire [15:0] next_addr16 = {addr_r[15:8], rx_shreg[6:0], mosi_bit};
    wire [31:0] next_wdata_full = {wdata_acc[23:0], rx_shreg[6:0], mosi_bit};

    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            sclk_s <= 3'b000; cs_s <= 3'b111; mosi_s <= 2'b00;
            bit_cnt <= 3'd0; rx_shreg <= 8'd0; tx_shreg <= 8'd0; spi_miso <= 1'b0;
            byte_cnt <= 8'd0; cmd_r <= 8'd0; addr_r <= 16'd0;
            wdata_acc <= 32'd0; rdata_lat <= 32'd0;
            req_valid <= 1'b0; req_write <= 1'b0; req_addr <= 10'd0; req_wdata <= 32'd0;
        end else begin
            sclk_s <= {sclk_s[1:0], spi_sclk};
            cs_s   <= {cs_s[1:0],   spi_cs_n};
            mosi_s <= {mosi_s[0],   spi_mosi};
            if (req_valid && req_ready) req_valid <= 1'b0;
            if (resp_valid) rdata_lat <= resp_rdata;

            if (!cs_active) begin
                bit_cnt  <= 3'd0;
                byte_cnt <= 8'd0;
                spi_miso <= 1'b0;
            end else begin
                if (sclk_rise) begin
                    rx_shreg <= {rx_shreg[6:0], mosi_bit};
                    if (bit_cnt == 3'd7) begin
                        bit_cnt  <= 3'd0;
                        byte_cnt <= byte_cnt + 8'd1;
                        if (byte_cnt == 8'd0) begin
                            cmd_r <= {rx_shreg[6:0], mosi_bit};
                        end else if (byte_cnt == 8'd1) begin
                            addr_r[15:8] <= {rx_shreg[6:0], mosi_bit};
                        end else if (byte_cnt == 8'd2) begin
                            addr_r[7:0] <= {rx_shreg[6:0], mosi_bit};
                            if (cmd_r == 8'h03) begin // Trigger bus READ immediately
                                req_valid <= 1'b1;
                                req_write <= 1'b0;
                                req_addr  <= next_addr16[9:0];
                            end
                        end else if (cmd_r == 8'h02) begin // WRITE data bytes (MSB-first)
                            wdata_acc <= next_wdata_full;
                            if (byte_cnt == 8'd6) begin
                                req_valid <= 1'b1;
                                req_write <= 1'b1;
                                req_addr  <= addr_r[9:0];
                                req_wdata <= next_wdata_full[31:0];
                            end
                        end
                    end else begin
                        bit_cnt <= bit_cnt + 3'd1;
                    end
                end

                if (sclk_fall) begin
                    if (cmd_r == 8'h03 && byte_cnt >= 8'd4 && byte_cnt < 8'd8) begin
                        if (bit_cnt == 3'd0) begin
                            spi_miso <= rdata_lat[(3 - (byte_cnt - 8'd4)) * 8 + 7];
                            tx_shreg <= rdata_lat[(3 - (byte_cnt - 8'd4)) * 8 +: 8] << 1;
                        end else begin
                            spi_miso <= tx_shreg[7];
                            tx_shreg <= {tx_shreg[6:0], 1'b0};
                        end
                    end else begin
                        spi_miso <= 1'b0;
                    end
                end
            end
        end
    end
endmodule
