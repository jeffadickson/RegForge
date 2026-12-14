// G89. Observational transition monitor inserted before the generated endmodule.
// Each reference register predicts only the next state from the current observable state.
// No initial-state equality or legal-sequence assumptions are needed.
wire [127:0] visible = {target_w3_word3_o,target_w2_word2_o,target_w1_word1_o,target_w0_word0_o};
wire [95:0] pending = {reg_target_w2_stage,reg_target_w1_stage,reg_target_w0_stage};
wire [63:0] frozen = {reg_timebase_w2_sample,reg_timebase_w1_sample};
wire [63:0] limits = {upper_value_o,lower_value_o};
reg [127:0] e_visible;
reg [95:0] e_pending;
reg [63:0] e_frozen,e_limits;
reg [31:0] e_rate,e_lower,e_data;
reg [1:0] e_target,e_clock;
reg e_limits_step,e_sample,e_valid,e_error,e_read;
wire full = req_wstrb == 4'hf;

always @(posedge clk or negedge rst_n) begin
    if (!rst_n) begin
        e_visible <= 128'hfedcba98765432100123456789abcdef;
        e_limits <= {32'd9,32'd1};
        e_target <= 0; e_clock <= 0; e_limits_step <= 0; e_sample <= 0;
        e_pending <= 0; e_frozen <= 0; e_rate <= 0; e_lower <= 0;
        e_valid <= 0; e_error <= 0; e_read <= 0; e_data <= 0;
    end else begin
        e_visible <= visible; e_pending <= pending; e_limits <= limits;
        e_target <= seq_setpoint_step; e_clock <= seq_clock_step;
        e_sample <= seq_sample_step; e_limits_step <= seq_limits_step;
        e_lower <= reg_lower_stage; e_rate <= reg_rate_sample; e_frozen <= frozen;
        e_valid <= req_valid; e_error <= 0; e_read <= req_valid && !req_write; e_data <= 0;
        if (req_valid && req_write) case (req_addr)
            0,4,8,12: begin
                // Starting over at word zero cancels any partial update.
                e_target <= 0;
                if (!full || (req_addr != 0 && req_addr[3:2] != seq_setpoint_step)) e_error <= 1;
                else if (req_addr == 12) e_visible <= {req_wdata,pending};
                else begin
                    e_target <= req_addr[3:2] + 1;
                    case (req_addr)
                        0: e_pending[31:0] <= req_wdata;
                        4: e_pending[63:32] <= req_wdata;
                        8: e_pending[95:64] <= req_wdata;
                    endcase
                end
            end
            32,40: begin
                e_limits_step <= 0;
                if (!full || (req_addr == 40 && !seq_limits_step)) e_error <= 1;
                else if (req_addr == 32) begin e_limits_step <= 1; e_lower <= req_wdata; end
                else e_limits <= {req_wdata,reg_lower_stage};
            end
            default: e_error <= 1;
        endcase
        if (req_valid && !req_write) case (req_addr)
            0: e_data <= visible[31:0];
            4: e_data <= visible[63:32];
            8: e_data <= visible[95:64];
            12: e_data <= visible[127:96];
            16: begin
                e_data <= timebase_w0_word0_i;
                e_frozen <= {timebase_w2_word2_i,timebase_w1_word1_i};
                e_clock <= 1;
            end
            20,24: begin
                e_clock <= 0;
                if (req_addr[3:2] != seq_clock_step) e_error <= 1;
                else if (req_addr == 20) begin e_clock <= 2; e_data <= frozen[31:0]; end
                else e_data <= frozen[63:32];
            end
            32: e_data <= lower_value_o;
            40: e_data <= upper_value_o;
            48: begin e_sample <= 1; e_data <= count_total_i; e_rate <= rate_hz_i; end
            56: begin
                e_sample <= 0;
                if (seq_sample_step) e_data <= reg_rate_sample; else e_error <= 1;
            end
            default: e_error <= 1;
        endcase
    end
end
assign proof_ok = req_ready && (resp_valid == e_valid) && (resp_err == e_error) &&
    (!e_read || resp_rdata == e_data) && (e_visible == visible) && (e_pending == pending) &&
    (e_limits == limits) && (e_lower == reg_lower_stage) &&
    (e_clock == seq_clock_step) && (e_target == seq_setpoint_step) &&
    (e_limits_step == seq_limits_step) && (e_sample == seq_sample_step) &&
    (e_rate == reg_rate_sample) && (e_frozen == frozen);
