// Check only architecturally observable data. Write payloads, bad reads
// and idle cycles do not have a defined read result.
module comparison(input clk, rst_n, req_valid, req_write,
                  input [7:0] req_addr, input [31:0] req_wdata,
                  input [3:0] req_wstrb, input [15:0] gpio_in_pins_i,
                  output mismatch);
    wire [31:0] sv_data, vh_data;
    wire [56:0] sv_pins, vh_pins;
    wire [4:0] sv_status, vh_status;
    reg read;
    always @(posedge clk)
        read <= rst_n && req_valid && !req_write;

`define PORTS(d,p,s) .clk(clk), .rst_n(rst_n), .req_valid(req_valid), \
        .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), \
        .req_wstrb(req_wstrb), .gpio_in_pins_i(gpio_in_pins_i), \
        .resp_rdata(d), .req_ready(s[0]), .resp_valid(s[1]), \
        .resp_err(s[2]), .irq_o(s[3]), .irq_fault_o(s[4]), \
        .gpio_out_pins_o(p[15:0]), .gpio_dir_dir_o(p[31:16]), \
        .pwm_cfg_period_o(p[47:32]), .pwm_cfg_duty_o(p[55:48]), .pwm_cfg_enable_o(p[56])
    minimal_gpio_regblock sv (`PORTS(sv_data,sv_pins,sv_status));
    translated_gpio vh (`PORTS(vh_data,vh_pins,vh_status));
    assign mismatch = sv_status != vh_status || sv_pins != vh_pins ||
                      (read && !sv_status[2] && sv_data != vh_data);
endmodule
