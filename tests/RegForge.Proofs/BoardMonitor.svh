// G85. The review oracle for examples/hierarchy/system.soc.rfg in byte addresses.
// Explicit half-open bounds differ from the optimized mask comparisons in the DUT.
wire [4:0] reference;
assign reference[0] = req_addr >= 'h40000000 && req_addr < 'h40000400 && req_addr[1:0]==0;
assign reference[1] = req_addr >= 'h40000800 && req_addr < 'h40000c00 && req_addr[1:0]==0;
assign reference[2] = req_addr >= 'h40002000 && req_addr < 'h40002400 && req_addr[1:0]==0;
assign reference[3] = req_addr >= 'h40002800 && req_addr < 'h40002c00 && req_addr[1:0]==0;
assign reference[4] = req_addr >= 'h40003000 && req_addr < 'h40003100 && req_addr[1:0]==0;
wire [4:0] dispatch = rst_n && !busy && req_valid ? reference : 5'b0;
wire available = rst_n && !busy && ((reference==0) || |(reference & leaf_ready));
wire finished = rst_n && busy && ((selected==0) || |(selected & leaf_resp_valid));
wire invalid = finished && ((selected==0) || |(selected & leaf_resp_err));
wire offsets =
    (!dispatch[0] || leaf_addr[0 +: 64] + 64'h40000000 == req_addr) &&
    (!dispatch[1] || leaf_addr[64 +: 64] + 64'h40000800 == req_addr) &&
    (!dispatch[2] || leaf_addr[128 +: 64] + 64'h40002000 == req_addr) &&
    (!dispatch[3] || leaf_addr[192 +: 64] + 64'h40002800 == req_addr) &&
    (!dispatch[4] || leaf_addr[256 +: 64] + 64'h40003000 == req_addr);
reg e_busy;
reg [4:0] e_selected;
always @(posedge clk or negedge rst_n) begin
    if (!rst_n) begin e_busy <= 0; e_selected <= 0; end
    else begin
        e_busy <= (busy && !finished) || (req_valid && available);
        e_selected <= finished ? 0 : (req_valid && available ? reference : selected);
    end
end
// The selected-state recurrence preserves one-hot-or-empty starting at reset.
// A miss enters busy with selected zero and must respond with an error on the next sample.
assign proof_ok = (e_busy == busy) && (e_selected == selected) && (hit == reference) &&
    ((hit & (hit - 5'd1)) == 0) && offsets && (leaf_valid == dispatch) &&
    (req_ready == available) && (resp_valid == finished) && (resp_err == invalid);
