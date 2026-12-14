`timescale 1ns/1ps
// A fixed out-of-system checkpoint with unconstrained IO placement. Retain every
// register output. Fold telemetry to one parity pin to fit the CT256 package.
module gpio_checkpoint(
    input wire clk,rst_n,req_valid,req_write,
    input wire [7:0] req_addr,
    input wire [31:0] req_wdata,
    input wire [3:0] req_wstrb,
    input wire [15:0] gpio_in_pins_i,
    output wire req_ready,resp_valid,resp_err,
    output wire [31:0] resp_rdata,
    output wire [15:0] gpio_out_pins_o,gpio_dir_dir_o,pwm_cfg_period_o,
    output wire pwm_cfg_enable_o,
    output wire [7:0] pwm_cfg_duty_o,
    output wire summary
);
    wire [63:0] health_summary_o;
    wire irq_o,irq_fault_o,ecc_scrub_pulse_o;
    minimal_gpio_regblock device(.*);
    wire status=(^health_summary_o) ^ irq_o ^ irq_fault_o ^ ecc_scrub_pulse_o;
`ifdef REGRESSION
    // Deliberately add a long registered carry chain to test both thresholds.
    reg [127:0] accumulator;
    always @(posedge clk)
        if (!rst_n) accumulator<=0;
        else accumulator<=accumulator+{96'd0,req_wdata};
    assign summary=status ^ accumulator[127];
`else
    assign summary=status;
`endif
endmodule
