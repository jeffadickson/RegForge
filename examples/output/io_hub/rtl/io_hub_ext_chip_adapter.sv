// =============================================================================
// RegForge External Off-Chip SPI Master Adapter: io_hub_ext_chip_adapter
// Converts Direct Register Bus R/W into SPI Mode 0 transactions (40 bits):
//   MOSI: [bit7=READ(1)/WRITE(0), bits6:0=addr[6:0], bits 31:0=wdata]
//   MISO: captured during the last 32 SCLK cycles into resp_rdata
// =============================================================================
`timescale 1ns/1ps

module io_hub_ext_chip_adapter #(
    parameter integer CLK_DIV = 2
) (
    input  wire                  clk,
    input  wire                  rst_n,
    // Direct Register Bus Slave
    input  wire                  req_valid,
    output wire                  req_ready,
    input  wire                  req_write,
    input  wire [9:0]           req_addr,
    input  wire [31:0]           req_wdata,
    input  wire [3:0]           req_wstrb,
    output reg                   resp_valid,
    output reg  [31:0]           resp_rdata,
    output wire                  resp_err,
    // Off-Chip SPI Master Pins
    output reg                   ext_cs_n,
    output reg                   ext_sclk,
    output reg                   ext_mosi,
    input  wire                  ext_miso
);
    wire _unused = &{1'b0, req_wstrb, req_addr[9:7]};
    assign resp_err = 1'b0;

    localparam [1:0] S_IDLE = 2'd0, S_SHIFT = 2'd1, S_DONE = 2'd2;
    reg [1:0]              state;
    reg [31:0]             div_cnt;
    reg [7:0]              bit_rem;
    reg [39:0]         tx_sh;
    reg [31:0]              rx_sh;

    assign req_ready = (state == S_IDLE);

    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            state <= S_IDLE; div_cnt <= 32'd0; bit_rem <= 8'd0;
            tx_sh <= 40'd0; rx_sh <= 32'd0;
            ext_cs_n <= 1'b1; ext_sclk <= 1'b0; ext_mosi <= 1'b0;
            resp_valid <= 1'b0; resp_rdata <= 32'd0;
        end else begin
            resp_valid <= 1'b0;
            case (state)
                S_IDLE: begin
                    ext_cs_n <= 1'b1; ext_sclk <= 1'b0;
                    if (req_valid) begin
                        ext_cs_n <= 1'b0;
                        ext_mosi <= ~req_write;
                        tx_sh    <= {~req_write, req_addr[6:0], req_wdata} << 1;
                        rx_sh    <= 32'd0;
                        bit_rem  <= 8'd40;
                        div_cnt  <= 32'd0;
                        state    <= S_SHIFT;
                    end
                end
                S_SHIFT: begin
                    if (div_cnt == CLK_DIV - 1) begin
                        div_cnt <= 32'd0;
                        if (!ext_sclk) begin
                            // Rising edge: sample MISO
                            ext_sclk <= 1'b1;
                            rx_sh    <= {rx_sh[30:0], ext_miso};
                        end else begin
                            // Falling edge: advance MOSI or finish
                            ext_sclk <= 1'b0;
                            if (bit_rem == 8'd1) begin
                                state <= S_DONE;
                            end else begin
                                bit_rem  <= bit_rem - 8'd1;
                                ext_mosi <= tx_sh[39];
                                tx_sh    <= {tx_sh[38:0], 1'b0};
                            end
                        end
                    end else begin
                        div_cnt <= div_cnt + 32'd1;
                    end
                end
                S_DONE: begin
                    ext_cs_n   <= 1'b1;
                    resp_valid <= 1'b1;
                    resp_rdata <= rx_sh;
                    state      <= S_IDLE;
                end
                default: state <= S_IDLE;
            endcase
        end
    end
endmodule
