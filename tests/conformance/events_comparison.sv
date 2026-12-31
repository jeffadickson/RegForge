// RF-EVENTS-INDUCTION. Check each implementation against a clocked model.
// Yosys exposes the flag state for induction without changing the RTL files.
module events_comparison(
    input clk, rst_n, req_valid, req_write,
    input [7:0] req_addr,
    input [31:0] req_wdata,
    input [3:0] req_wstrb,
    input [15:0] status_flags_set_i,
    output mismatch
);
    wire [31:0] sv_state, vh_state, sv_data, vh_data;
    wire [2:0] sv_bus, vh_bus;
    reg [15:0] flags, prior;
    reg valid, bad, reading;

    // Lane zero uses data byte zero and enable byte two. Lane one
    // uses bytes one and three. A concurrent event always wins.
    always @(posedge clk or negedge rst_n) begin
        if (!rst_n) begin
            flags <= 16'h1234;
            prior <= 0;
            valid <= 0;
            bad <= 0;
            reading <= 0;
        end else begin
            valid <= req_valid;
            bad <= req_valid && req_addr != 0;
            reading <= req_valid && !req_write && req_addr == 0;
            prior <= flags;
            for (integer i = 0; i < 16; i = i + 1) begin
                if (status_flags_set_i[i])
                    flags[i] <= 1;
                else if (req_valid && req_write && req_addr == 0 &&
                         req_wstrb[i/8] && req_wstrb[2+i/8] &&
                         req_wdata[i] && req_wdata[16+i])
                    flags[i] <= 0;
            end
        end
    end

`define EVENT_PORTS(state,data,bus) .clk(clk), .rst_n(rst_n), .req_valid(req_valid), \
    .req_write(req_write), .req_addr(req_addr), .req_wdata(req_wdata), \
    .req_wstrb(req_wstrb), .status_flags_set_i(status_flags_set_i), \
    .req_ready(bus[2]), .resp_valid(bus[1]), .resp_err(bus[0]), \
    .reg_status_q(state), .resp_rdata(data)
    masked_events_regblock sv (`EVENT_PORTS(sv_state,sv_data,sv_bus));
    translated_events vh (`EVENT_PORTS(vh_state,vh_data,vh_bus));
`undef EVENT_PORTS

    // No assertion on idle, errored or write response payloads.
    assign mismatch = sv_state != {16'b0, flags} || vh_state != {16'b0, flags} ||
                      sv_bus != {1'b1, valid, bad} || vh_bus != {1'b1, valid, bad} ||
                      (reading && (sv_data != {16'b0, prior} || vh_data != {16'b0, prior}));
endmodule
