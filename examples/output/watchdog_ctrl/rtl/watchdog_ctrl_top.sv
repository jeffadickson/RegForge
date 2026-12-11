// =============================================================================
// RegForge Dual-Master Top (watchdog_ctrl_top): Primary Host Bus + Debug UART Bridge
// =============================================================================
`timescale 1ns/1ps

module watchdog_ctrl_top #(
    parameter integer UART_CLKS_PER_BIT   = 434,
    parameter integer UART_TIMEOUT_CYCLES = 1250000,
    parameter [63:0] LK_WDT_LOCK_SEQ_TIMEOUT = 64'd24,
    parameter [63:0] LK_WDT_LOCK_UNLOCK_TIMEOUT = 64'd40,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT = 64'd500000,
    parameter [63:0] LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT = 64'd3000000000
) (
    input  wire                  clk,
    input  wire                  rst_n,
    // Primary Host Direct Bus,
    input  wire                  host_req_valid,
    output wire                  host_req_ready,
    input  wire                  host_req_write,
    input  wire [9:0]           host_req_addr,
    input  wire [31:0]           host_req_wdata,
    input  wire [3:0]           host_req_wstrb,
    output wire                  host_resp_valid,
    output wire [31:0]           host_resp_rdata,
    output wire                  host_resp_err,
    // Debug UART (RFGP v1 HSE/GSE Port),
    input  wire                  dbg_uart_rx,
    output wire                  dbg_uart_tx,
    output wire                  irq_fault_o,
    output wire                  irq_o,
    output wire                  ecc_scrub_pulse_o,
    output wire [63:0]           health_summary_o,
    output wire               wdt_ctrl_enable_o,
    output wire               wdt_ctrl_reset_en_o,
    output wire               wdt_ctrl_window_en_o,
    output wire               wdt_ctrl_freeze_dis_o,
    output wire               wdt_kick_kick_pulse_o,
    output wire [31:0]        wdt_period_ticks_o,
    input  wire               wdt_status_warn_irq_set_i,
    input  wire               wdt_status_reset_flag_set_i,
    input  wire               wdt_status_active_i
);

    wire              uart_req_valid;
    wire              uart_req_ready;
    wire              uart_req_write;
    wire [9:0] uart_req_addr;
    wire [31:0] uart_req_wdata;
    wire [3:0] uart_req_wstrb;
    wire              uart_resp_valid;
    wire [31:0] uart_resp_rdata;
    wire              uart_resp_err;

    // Fair 2-to-1 Round-Robin Arbiter (prevents Debug UART starvation under 100% host load!)
    reg               rr_prefer_uart;
    wire              arb_req_ready;
    wire              grant_uart = uart_req_valid & ((~host_req_valid) | rr_prefer_uart);
    wire              grant_host = host_req_valid & (~grant_uart);
    assign host_req_ready = grant_host & arb_req_ready;
    assign uart_req_ready = grant_uart & arb_req_ready;

    wire              arb_req_valid = grant_host | grant_uart;
    wire              arb_req_write = grant_host ? host_req_write : uart_req_write;
    wire [9:0] arb_req_addr  = grant_host ? host_req_addr  : uart_req_addr;
    wire [31:0] arb_req_wdata = grant_host ? host_req_wdata : uart_req_wdata;
    wire [3:0] arb_req_wstrb = grant_host ? host_req_wstrb : uart_req_wstrb;
    wire              arb_resp_valid;
    wire [31:0] arb_resp_rdata;
    wire              arb_resp_err;

    reg last_owner_uart;
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            last_owner_uart <= 1'b0;
            rr_prefer_uart  <= 1'b0;
        end else if (arb_req_valid && arb_req_ready) begin
            last_owner_uart <= grant_uart;
            rr_prefer_uart  <= grant_host;
        end
    end

    assign host_resp_valid = arb_resp_valid & (~last_owner_uart);
    assign host_resp_rdata = arb_resp_rdata;
    assign host_resp_err   = arb_resp_err;
    assign uart_resp_valid = arb_resp_valid & last_owner_uart;
    assign uart_resp_rdata = arb_resp_rdata;
    assign uart_resp_err   = arb_resp_err;

    watchdog_ctrl_uart_bridge #(
        .CLKS_PER_BIT(UART_CLKS_PER_BIT),
        .TIMEOUT_CYCLES(UART_TIMEOUT_CYCLES)
    ) u_uart_bridge (
        .clk(clk),
        .rst_n(rst_n),
        .uart_rx(dbg_uart_rx),
        .uart_tx(dbg_uart_tx),
        .req_valid(uart_req_valid),
        .req_ready(uart_req_ready),
        .req_write(uart_req_write),
        .req_addr(uart_req_addr),
        .req_wdata(uart_req_wdata),
        .req_wstrb(uart_req_wstrb),
        .resp_valid(uart_resp_valid),
        .resp_rdata(uart_resp_rdata),
        .resp_err(uart_resp_err),
        .health_summary_i(health_summary_o)
    );

    watchdog_ctrl_regblock #(
        .LK_WDT_LOCK_SEQ_TIMEOUT(LK_WDT_LOCK_SEQ_TIMEOUT),
        .LK_WDT_LOCK_UNLOCK_TIMEOUT(LK_WDT_LOCK_UNLOCK_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT(LK_WDT_PRESCALE_LOCK_SEQ_TIMEOUT),
        .LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT(LK_WDT_PRESCALE_LOCK_UNLOCK_TIMEOUT)
    ) u_regblock (
        .clk(clk),
        .rst_n(rst_n),
        .req_valid(arb_req_valid),
        .req_ready(arb_req_ready),
        .req_write(arb_req_write),
        .req_addr(arb_req_addr),
        .req_wdata(arb_req_wdata),
        .req_wstrb(arb_req_wstrb),
        .resp_valid(arb_resp_valid),
        .resp_rdata(arb_resp_rdata),
        .resp_err(arb_resp_err),
        .irq_fault_o(irq_fault_o),
        .irq_o(irq_o),
        .ecc_scrub_pulse_o(ecc_scrub_pulse_o),
        .health_summary_o(health_summary_o),
        .wdt_ctrl_enable_o(wdt_ctrl_enable_o),
        .wdt_ctrl_reset_en_o(wdt_ctrl_reset_en_o),
        .wdt_ctrl_window_en_o(wdt_ctrl_window_en_o),
        .wdt_ctrl_freeze_dis_o(wdt_ctrl_freeze_dis_o),
        .wdt_kick_kick_pulse_o(wdt_kick_kick_pulse_o),
        .wdt_period_ticks_o(wdt_period_ticks_o),
        .wdt_status_warn_irq_set_i(wdt_status_warn_irq_set_i),
        .wdt_status_reset_flag_set_i(wdt_status_reset_flag_set_i),
        .wdt_status_active_i(wdt_status_active_i)
    );
endmodule
