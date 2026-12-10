// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: minimal_gpio_tb
// Run with: iverilog -g2012 -o sim.vvp ... && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module minimal_gpio_tb;
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk; // 100 MHz bus clock

    reg               req_valid = 1'b0;
    wire              req_ready;
    reg               req_write = 1'b0;
    reg  [7:0] req_addr  = 8'd0;
    reg  [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = {4{1'b1}};
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;
    wire              irq_fault;
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    wire [15:0] tb_gpio_out_pins_o;
    wire [15:0] tb_gpio_dir_dir_o;
    reg  [15:0] tb_gpio_in_pins_i = 16'd0;
    wire tb_pwm_cfg_enable_o;
    wire [7:0] tb_pwm_cfg_duty_o;
    wire [15:0] tb_pwm_cfg_period_o;

    minimal_gpio_regblock u_dut (
        .clk(clk),
        .rst_n(rst_n),
        .req_valid(req_valid),
        .req_ready(req_ready),
        .req_write(req_write),
        .req_addr(req_addr),
        .req_wdata(req_wdata),
        .req_wstrb(req_wstrb),
        .resp_valid(resp_valid),
        .resp_rdata(resp_rdata),
        .resp_err(resp_err),
        .irq_fault_o(irq_fault),
        .ecc_scrub_pulse_o(ecc_scrub_pulse),
        .health_summary_o(health_summary),
        .gpio_out_pins_o(tb_gpio_out_pins_o),
        .gpio_dir_dir_o(tb_gpio_dir_dir_o),
        .gpio_in_pins_i(tb_gpio_in_pins_i),
        .pwm_cfg_enable_o(tb_pwm_cfg_enable_o),
        .pwm_cfg_duty_o(tb_pwm_cfg_duty_o),
        .pwm_cfg_period_o(tb_pwm_cfg_period_o)
    );

    function automatic [31:0] maybe_bswap(input [31:0] val);
        begin
            maybe_bswap = val;
        end
    endfunction

    task check_eq;
        input [255:0] label;
        input [31:0] got;
        input [31:0] exp;
        begin
            if (got !== exp) begin
                $display("FAIL [%0s]: got=0x%0h exp=0x%0h", label, got, exp);
                fail_cnt = fail_cnt + 1;
            end else begin
                pass_cnt = pass_cnt + 1;
            end
        end
    endtask

    task bus_write;
        input  [7:0] addr;
        input  [31:0] data;
        input  [3:0] strb;
        output              err;
        begin
            @(negedge clk);
            req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk);
            while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input  [7:0] addr;
        output [31:0] data;
        output              err;
        begin
            @(negedge clk);
            req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk);
            while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; data = maybe_bswap(resp_rdata); err = resp_err;
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;

    initial begin
        $display("=== RegForge Self-Checking TB: minimal_gpio (Schema 0xC2D95A5F) ===");
        repeat (6) @(posedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);

        // 2. Verify unmapped address returns bus error
        bus_read(8'hFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
        // Atomic Upper-Half Write-Mask test on GPIO_OUT
        bus_write(8'h0, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_OUT", rd_val & 32'h1, 32'h1);
        bus_write(8'h0, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_OUT", rd_val & 32'h1, 32'd0);
        // Atomic Upper-Half Write-Mask test on GPIO_DIR
        bus_write(8'h4, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(8'h4, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_DIR", rd_val & 32'h1, 32'h1);
        bus_write(8'h4, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(8'h4, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_DIR", rd_val & 32'h1, 32'd0);

        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
        $finish;
    end
endmodule
