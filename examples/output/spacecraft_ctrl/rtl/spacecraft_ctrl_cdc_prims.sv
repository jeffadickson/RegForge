// =============================================================================
// RegForge Auto-Generated CDC Primitives (spacecraft_ctrl)
// Vendor Target: Xilinx | Reset Style: AsyncLow
// Reference: Cummings SNUG 2008 / CDCForge
// =============================================================================
`timescale 1ns/1ps

module spacecraft_ctrl_sync_ff #(
    parameter integer WIDTH = 1,
    parameter integer STAGES = 2,
    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}
) (
    input  wire             dst_clk,
    input  wire             dst_rst_n,
    input  wire [WIDTH-1:0] d_in,
    output wire [WIDTH-1:0] q_out
);
    (* ASYNC_REG = "TRUE", SHREG_EXTRACT = "NO", dont_touch = "true" *) reg [WIDTH-1:0] sync_pipe [0:STAGES-1];
    integer i;

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n) begin
            for (i = 0; i < STAGES; i = i + 1)
                sync_pipe[i] <= RESET_VAL;
        end else begin
            sync_pipe[0] <= d_in;
            for (i = 1; i < STAGES; i = i + 1)
                sync_pipe[i] <= sync_pipe[i-1];
        end
    end
    assign q_out = sync_pipe[STAGES-1];
endmodule

module spacecraft_ctrl_pulse_sync #(
    parameter integer STAGES = 2
) (
    input  wire src_clk,
    input  wire src_rst_n,
    input  wire src_pulse,
    output wire src_busy,
    input  wire dst_clk,
    input  wire dst_rst_n,
    output reg  dst_pulse
);
    reg  src_tog;
    wire dst_tog_sync;
    reg  dst_tog_d;
    wire src_ack_sync;

    assign src_busy = src_tog ^ src_ack_sync;

    always @(posedge src_clk or negedge src_rst_n) begin
        if (!src_rst_n)
            src_tog <= 1'b0;
        else if (src_pulse && !src_busy)
            src_tog <= ~src_tog;
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_fwd (
        .dst_clk(dst_clk), .dst_rst_n(dst_rst_n), .d_in(src_tog), .q_out(dst_tog_sync)
    );

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n) begin
            dst_tog_d <= 1'b0;
            dst_pulse <= 1'b0;
        end else begin
            dst_tog_d <= dst_tog_sync;
            dst_pulse <= dst_tog_sync ^ dst_tog_d;
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack (
        .dst_clk(src_clk), .dst_rst_n(src_rst_n), .d_in(dst_tog_d), .q_out(src_ack_sync)
    );
endmodule

module spacecraft_ctrl_gray_sync #(
    parameter integer WIDTH = 16,
    parameter integer STAGES = 2
) (
    input  wire             src_clk,
    input  wire             src_rst_n,
    input  wire [WIDTH-1:0] src_bin,
    input  wire             dst_clk,
    input  wire             dst_rst_n,
    output reg  [WIDTH-1:0] dst_bin
);
    reg  [WIDTH-1:0] src_gray_r;
    wire [WIDTH-1:0] dst_gray_sync;

    always @(posedge src_clk or negedge src_rst_n) begin
        if (!src_rst_n)
            src_gray_r <= {WIDTH{1'b0}};
        else
            src_gray_r <= src_bin ^ (src_bin >> 1);
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(WIDTH), .STAGES(STAGES)) u_gray_ff (
        .dst_clk(dst_clk), .dst_rst_n(dst_rst_n), .d_in(src_gray_r), .q_out(dst_gray_sync)
    );

    reg [WIDTH-1:0] bin_comb;
    integer g;
    always @(*) begin
        bin_comb[WIDTH-1] = dst_gray_sync[WIDTH-1];
        for (g = WIDTH - 2; g >= 0; g = g - 1)
            bin_comb[g] = bin_comb[g+1] ^ dst_gray_sync[g];
    end

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n)
            dst_bin <= {WIDTH{1'b0}};
        else
            dst_bin <= bin_comb;
    end
endmodule

module spacecraft_ctrl_mcp_reg #(
    parameter integer WIDTH = 32,
    parameter integer STAGES = 2,
    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}
) (
    input  wire             src_clk,
    input  wire             src_rst_n,
    input  wire             src_send,
    input  wire [WIDTH-1:0] src_data,
    output wire             src_busy,
    input  wire             dst_clk,
    input  wire             dst_rst_n,
    output reg  [WIDTH-1:0] dst_data,
    output reg              dst_valid
);
    reg [WIDTH-1:0] src_hold;
    reg             src_pending;
    reg [WIDTH-1:0] src_pend_data;
    reg             src_req_tog;
    wire            src_ack_sync;
    wire            dst_req_sync;
    reg             dst_ack_tog;

    assign src_busy = (src_req_tog ^ src_ack_sync) | src_pending;
    wire   inflight = src_req_tog ^ src_ack_sync;

    always @(posedge src_clk or negedge src_rst_n) begin
        if (!src_rst_n) begin
            src_hold      <= RESET_VAL;
            src_pend_data <= RESET_VAL;
            src_pending   <= 1'b0;
            src_req_tog   <= 1'b0;
        end else begin
            if (src_send) begin
                if (!inflight && !src_pending) begin
                    src_hold    <= src_data;
                    src_req_tog <= ~src_req_tog;
                end else begin
                    src_pend_data <= src_data;
                    src_pending   <= 1'b1;
                end
            end else if (!inflight && src_pending) begin
                src_hold    <= src_pend_data;
                src_pending <= 1'b0;
                src_req_tog <= ~src_req_tog;
            end
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_req_sync (
        .dst_clk(dst_clk), .dst_rst_n(dst_rst_n), .d_in(src_req_tog), .q_out(dst_req_sync)
    );

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n) begin
            dst_data    <= RESET_VAL;
            dst_ack_tog <= 1'b0;
            dst_valid   <= 1'b0;
        end else begin
            dst_valid <= 1'b0;
            if (dst_req_sync != dst_ack_tog) begin
                dst_data    <= src_hold;
                dst_ack_tog <= dst_req_sync;
                dst_valid   <= 1'b1;
            end
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack_sync (
        .dst_clk(src_clk), .dst_rst_n(src_rst_n), .d_in(dst_ack_tog), .q_out(src_ack_sync)
    );
endmodule

// Backpressured Ready/Valid CDC Bus Mailbox (spacecraft_ctrl_bus_mailbox)
// Holds dst_valid and dst_data strictly stable while !dst_ready;
// src_ready stays LOW until downstream handoff (dst_valid && dst_ready) acknowledges.
module spacecraft_ctrl_bus_mailbox #(
    parameter integer WIDTH = 32,
    parameter integer STAGES = 2,
    parameter [WIDTH-1:0] RESET_VAL = {WIDTH{1'b0}}
) (
    input  wire             src_clk,
    input  wire             src_rst_n,
    input  wire             src_valid,
    output wire             src_ready,
    input  wire [WIDTH-1:0] src_data,
    input  wire             dst_clk,
    input  wire             dst_rst_n,
    output reg              dst_valid,
    input  wire             dst_ready,
    output reg  [WIDTH-1:0] dst_data
);
    reg  [WIDTH-1:0] msg_reg;
    reg              src_req_tog;
    wire             src_ack_sync;
    wire             dst_req_sync;
    reg              dst_ack_tog;
    wire             dst_pending = dst_req_sync ^ dst_ack_tog;

    assign src_ready = (!(!src_rst_n)) & (~(src_req_tog ^ src_ack_sync));

    always @(posedge src_clk or negedge src_rst_n) begin
        if (!src_rst_n) begin
            src_req_tog <= 1'b0;
            msg_reg     <= RESET_VAL;
        end else if (src_valid && src_ready) begin
            src_req_tog <= ~src_req_tog;
            msg_reg     <= src_data;
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_req_sync (
        .dst_clk(dst_clk), .dst_rst_n(dst_rst_n), .d_in(src_req_tog), .q_out(dst_req_sync)
    );

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n) begin
            dst_valid   <= 1'b0;
            dst_data    <= RESET_VAL;
            dst_ack_tog <= 1'b0;
        end else begin
            if (!dst_valid && dst_pending) begin
                dst_valid <= 1'b1;
                dst_data  <= msg_reg;
            end else if (dst_valid && dst_ready) begin
                dst_valid   <= 1'b0;
                dst_ack_tog <= ~dst_ack_tog;
            end
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack_sync (
        .dst_clk(src_clk), .dst_rst_n(src_rst_n), .d_in(dst_ack_tog), .q_out(src_ack_sync)
    );
endmodule

// RDC-Safe Async-Assert, Sync-Deassert Reset Bridge (spacecraft_ctrl_rst_sync)
module spacecraft_ctrl_rst_sync #(
    parameter integer STAGES = 2
) (
    input  wire clk,
    input  wire arst_n,
    output wire srst_n
);
    (* ASYNC_REG = "TRUE", SHREG_EXTRACT = "NO", dont_touch = "true" *) reg [STAGES-1:0] rst_pipe;
    always @(posedge clk or negedge arst_n) begin
        if (!arst_n) rst_pipe <= {STAGES{1'b0}};
        else         rst_pipe <= {rst_pipe[STAGES-2:0], 1'b1};
    end
    assign srst_n = rst_pipe[STAGES-1];
endmodule

// Universal Bidirectional Request/Response CDC Bus Bridge (spacecraft_ctrl_req_resp_cdc)
// Wraps an entire register block so ALL register types work natively in dst_clk!
module spacecraft_ctrl_req_resp_cdc #(
    parameter integer REQ_W     = 64,
    parameter integer RESP_W    = 33,
    parameter integer STAGES    = 2,
    parameter integer TIMEOUT_W = 10
) (
    input  wire              src_clk,
    input  wire              src_rst_n,
    input  wire              src_req_valid,
    output wire              src_req_ready,
    input  wire [REQ_W-1:0]  src_req_data,
    output reg               src_resp_valid,
    input  wire              src_resp_ready,
    output reg  [RESP_W-1:0] src_resp_data,
    output reg               src_timeout,
    input  wire              dst_clk,
    input  wire              dst_rst_n,
    output reg               dst_req_valid,
    input  wire              dst_req_ready,
    output reg  [REQ_W-1:0]  dst_req_data,
    input  wire              dst_resp_valid,
    output wire              dst_resp_ready,
    input  wire [RESP_W-1:0] dst_resp_data
);
    localparam integer EFF_TO_W = (TIMEOUT_W > 0) ? TIMEOUT_W : 1;
    localparam [EFF_TO_W-1:0] TO_MAX = {EFF_TO_W{1'b1}};

    reg  [REQ_W-1:0]    req_hold;
    reg  [RESP_W-1:0]   resp_hold;
    reg                 src_req_tog;
    wire                src_ack_sync;
    reg                 src_wait_ack;
    reg                 src_drain_to;
    reg  [EFF_TO_W-1:0] to_cnt;
    wire                dst_req_sync;
    reg                 dst_ack_tog;
    wire                dst_req_pending = dst_req_sync ^ dst_ack_tog;

    localparam [1:0] DST_IDLE = 2'd0, DST_WAIT_REQ = 2'd1, DST_WAIT_RESP = 2'd2;
    reg [1:0] dst_state;

    assign src_req_ready  = (!(!src_rst_n)) & (~src_wait_ack) & (~src_drain_to) & (~src_resp_valid) & (~(src_req_tog ^ src_ack_sync));
    assign dst_resp_ready = (dst_state == DST_WAIT_RESP);

    always @(posedge src_clk or negedge src_rst_n) begin
        if (!src_rst_n) begin
            src_req_tog    <= 1'b0;
            src_wait_ack   <= 1'b0;
            src_drain_to   <= 1'b0;
            src_resp_valid <= 1'b0;
            src_resp_data  <= {RESP_W{1'b0}};
            src_timeout    <= 1'b0;
            to_cnt         <= {EFF_TO_W{1'b0}};
            req_hold       <= {REQ_W{1'b0}};
        end else begin
            src_timeout <= 1'b0;
            if (src_resp_valid && src_resp_ready)
                src_resp_valid <= 1'b0;

            if (src_drain_to) begin
                // Wait silently for late ack when a stopped dst_clk resumes
                if (src_ack_sync == src_req_tog)
                    src_drain_to <= 1'b0;
            end else if (src_req_valid && src_req_ready) begin
                req_hold     <= src_req_data;
                src_req_tog  <= ~src_req_tog;
                src_wait_ack <= 1'b1;
                to_cnt       <= {EFF_TO_W{1'b0}};
            end else if (src_wait_ack) begin
                if (src_ack_sync == src_req_tog) begin
                    src_wait_ack   <= 1'b0;
                    src_resp_valid <= 1'b1;
                    src_resp_data  <= resp_hold;
                end else if ((TIMEOUT_W > 0) && (to_cnt == TO_MAX)) begin
                    // Stopped/dead dst_clk watchdog: return error cleanly without bus hang!
                    src_wait_ack   <= 1'b0;
                    src_drain_to   <= 1'b1;
                    src_timeout    <= 1'b1;
                    src_resp_valid <= 1'b1;
                    src_resp_data  <= {1'b1, {(RESP_W-1){1'b0}}}; // MSB=1 marks resp_err!
                end else if (TIMEOUT_W > 0) begin
                    to_cnt <= to_cnt + {{(EFF_TO_W-1){1'b0}}, 1'b1};
                end
            end
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_req_sync (
        .dst_clk(dst_clk), .dst_rst_n(dst_rst_n), .d_in(src_req_tog), .q_out(dst_req_sync)
    );

    always @(posedge dst_clk or negedge dst_rst_n) begin
        if (!dst_rst_n) begin
            dst_state     <= DST_IDLE;
            dst_req_valid <= 1'b0;
            dst_req_data  <= {REQ_W{1'b0}};
            dst_ack_tog   <= 1'b0;
            resp_hold     <= {RESP_W{1'b0}};
        end else begin
            case (dst_state)
                DST_IDLE: begin
                    dst_req_valid <= 1'b0;
                    if (dst_req_pending) begin
                        dst_req_valid <= 1'b1;
                        dst_req_data  <= req_hold;
                        dst_state     <= DST_WAIT_REQ;
                    end
                end
                DST_WAIT_REQ: begin
                    if (dst_req_valid && dst_req_ready) begin
                        dst_req_valid <= 1'b0;
                        dst_state     <= DST_WAIT_RESP;
                    end
                end
                DST_WAIT_RESP: begin
                    if (dst_resp_valid) begin
                        resp_hold   <= dst_resp_data;
                        dst_ack_tog <= ~dst_ack_tog;
                        dst_state   <= DST_IDLE;
                    end
                end
                default: dst_state <= DST_IDLE;
            endcase
        end
    end

    spacecraft_ctrl_sync_ff #(.WIDTH(1), .STAGES(STAGES)) u_ack_sync (
        .dst_clk(src_clk), .dst_rst_n(src_rst_n), .d_in(dst_ack_tog), .q_out(src_ack_sync)
    );
endmodule

