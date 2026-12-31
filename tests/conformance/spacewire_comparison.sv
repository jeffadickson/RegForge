// RF-SPACEWIRE-PINS. Track only the externally driven control fields.
// Byte lanes are numbered on the little-endian bus, before the RTL swap.
module spacewire_comparison(
    input clk, rst_n, req_valid, req_write,
    input [9:0] req_addr,
    input [31:0] req_wdata,
    input [3:0] req_wstrb,
    input [12:0] status,
    output mismatch
);
    // The initial SAT state precedes the first synchronous reset edge.
    reg sampled = 0;
    reg unlocked;
    reg [26:0] pins;
    wire [26:0] sv_pins, vh_pins;
    wire [1:0] sv_step;
    wire [3:0] vh_step;
    always @(posedge clk) begin
        sampled <= 1;
        if (!rst_n) begin
            unlocked <= 0;
            pins <= {3'b010, 8'h0a, 16'h1234};
        end else if (req_valid && req_write) begin
            // This sticky lock compares the entire bus word regardless of strobes.
            if (req_addr == 0)
                unlocked <= !unlocked && req_wdata == 32'h52575053;
            if (req_addr == 4 && unlocked) begin
                if (req_wstrb[0]) pins[26:24] <= req_wdata[7:5];
                if (req_wstrb[1]) pins[23:16] <= req_wdata[15:8];
                if (req_wstrb[2]) pins[15:8] <= req_wdata[23:16];
                if (req_wstrb[3]) pins[7:0] <= req_wdata[31:24];
            end
        end
    end

`define LINK_PORTS(p,s) .clk(clk), .rst_n(rst_n), .req_valid(req_valid), \
    .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), \
    .req_wstrb(req_wstrb), .link_status_tx_cred_i(status[7:0]), \
    .link_status_state_i(status[11:8]), .link_status_rx_err_set_i(status[12]), \
    .link_ctrl_link_start_o(p[26]), .link_ctrl_auto_start_o(p[25]), \
    .link_ctrl_link_dis_o(p[24]), .link_ctrl_tx_div_o(p[23:16]), \
    .link_ctrl_pkt_tag_o(p[15:0]), .lk_link_lock_step(s)
    spacewire_dsp_regblock sv (`LINK_PORTS(sv_pins, sv_step));
    translated_spacewire vh (`LINK_PORTS(vh_pins, vh_step));
`undef LINK_PORTS

    // Include hidden progress so a later protected write cannot diverge.
    assign mismatch = sampled && (sv_pins != pins || vh_pins != pins ||
                      sv_step != {1'b0, unlocked} || vh_step != {3'b0, unlocked});
endmodule
