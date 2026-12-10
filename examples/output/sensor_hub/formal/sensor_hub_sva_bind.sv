// =============================================================================
// RegForge IEEE 1800 SVA Bind Checker for sensor_hub_regblock
// Compatible with JasperGold, VC Formal, Questa Formal, and SymbiYosys (sby)
// =============================================================================
module sensor_hub_sva_checker (
    input wire                  clk,
    input wire                  rst_n,
    input wire                  req_valid,
    input wire                  req_ready,
    input wire                  req_write,
    input wire [11:0]           req_addr,
    input wire [31:0]           req_wdata,
    input wire [3:0]           req_wstrb,
    input wire                  resp_valid,
    input wire [31:0]           resp_rdata,
    input wire                  resp_err,
    input wire                  irq_fault_o
);
    // Unused inputs acknowledged cleanly
    wire _unused = &{1'b0, req_wdata, req_wstrb, resp_rdata, irq_fault_o};

    // Direct bus is always ready
    a_ready_const: assert property (@(posedge clk) disable iff (!rst_n) req_ready == 1'b1);

    // 1-cycle deterministic response latency
    a_resp_next:   assert property (@(posedge clk) disable iff (!rst_n) req_valid |=> resp_valid);
    a_no_spurious: assert property (@(posedge clk) disable iff (!rst_n) !req_valid |=> !resp_valid);


    c_read:  cover property (@(posedge clk) disable iff (!rst_n) req_valid && !req_write);
    c_write: cover property (@(posedge clk) disable iff (!rst_n) req_valid &&  req_write);
endmodule

bind sensor_hub_regblock sensor_hub_sva_checker u_sva_chk (.*);
