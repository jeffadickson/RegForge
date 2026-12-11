// =============================================================================
// RegForge AMBA APB4 Slave Wrapper: io_hub_apb4
// =============================================================================
`timescale 1ns/1ps

module io_hub_apb4 (
    input  wire                  pclk,
    input  wire                  presetn,
    input  wire                  psel,
    input  wire                  penable,
    input  wire                  pwrite,
    input  wire [9:0]           paddr,
    input  wire [31:0]           pwdata,
    input  wire [3:0]           pstrb,
    output wire [31:0]           prdata,
    output wire                  pready,
    output wire                  pslverr,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               hub_ctrl_enable_o,
    output wire               hub_ctrl_loopback_o,
    output wire               hub_ctrl_go_pulse_o,
    output wire                  fifo_cmd_fifo_push_o,
    output wire [31:0]           fifo_cmd_fifo_wdata_o,
    input  wire                  fifo_cmd_fifo_full_i,
    output wire                  fifo_resp_fifo_pop_o,
    input  wire [31:0]           fifo_resp_fifo_rdata_i,
    input  wire                  fifo_resp_fifo_empty_i,
    output wire                  fifo_stream_fifo_push_o,
    output wire [31:0]           fifo_stream_fifo_wdata_o,
    input  wire                  fifo_stream_fifo_full_i,
    output wire                  fifo_stream_fifo_pop_o,
    input  wire [31:0]           fifo_stream_fifo_rdata_i,
    input  wire                  fifo_stream_fifo_empty_i,
    output wire                  mem_wave_ram_en_o,
    output wire                  mem_wave_ram_we_o,
    output wire [3:0]           mem_wave_ram_addr_o,
    output wire [31:0]           mem_wave_ram_wdata_o,
    output wire [3:0]           mem_wave_ram_wstrb_o,
    input  wire [31:0]           mem_wave_ram_rdata_i,
    input  wire                  mem_wave_ram_err_i
);
    wire req_valid = psel & (~penable);
    wire req_ready;
    wire resp_valid;
    assign pready = resp_valid;

    io_hub_regblock u_regblock (
        .clk(pclk),
        .rst_n(presetn),
        .req_valid(req_valid),
        .req_ready(req_ready),
        .req_write(pwrite),
        .req_addr(paddr),
        .req_wdata(pwdata),
        .req_wstrb(pstrb),
        .resp_valid(resp_valid),
        .resp_rdata(prdata),
        .resp_err(pslverr),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .hub_ctrl_enable_o(hub_ctrl_enable_o),
        .hub_ctrl_loopback_o(hub_ctrl_loopback_o),
        .hub_ctrl_go_pulse_o(hub_ctrl_go_pulse_o),
        .fifo_cmd_fifo_push_o(fifo_cmd_fifo_push_o),
        .fifo_cmd_fifo_wdata_o(fifo_cmd_fifo_wdata_o),
        .fifo_cmd_fifo_full_i(fifo_cmd_fifo_full_i),
        .fifo_resp_fifo_pop_o(fifo_resp_fifo_pop_o),
        .fifo_resp_fifo_rdata_i(fifo_resp_fifo_rdata_i),
        .fifo_resp_fifo_empty_i(fifo_resp_fifo_empty_i),
        .fifo_stream_fifo_push_o(fifo_stream_fifo_push_o),
        .fifo_stream_fifo_wdata_o(fifo_stream_fifo_wdata_o),
        .fifo_stream_fifo_full_i(fifo_stream_fifo_full_i),
        .fifo_stream_fifo_pop_o(fifo_stream_fifo_pop_o),
        .fifo_stream_fifo_rdata_i(fifo_stream_fifo_rdata_i),
        .fifo_stream_fifo_empty_i(fifo_stream_fifo_empty_i),
        .mem_wave_ram_en_o(mem_wave_ram_en_o),
        .mem_wave_ram_we_o(mem_wave_ram_we_o),
        .mem_wave_ram_addr_o(mem_wave_ram_addr_o),
        .mem_wave_ram_wdata_o(mem_wave_ram_wdata_o),
        .mem_wave_ram_wstrb_o(mem_wave_ram_wstrb_o),
        .mem_wave_ram_rdata_i(mem_wave_ram_rdata_i),
        .mem_wave_ram_err_i(mem_wave_ram_err_i)
    );
endmodule
