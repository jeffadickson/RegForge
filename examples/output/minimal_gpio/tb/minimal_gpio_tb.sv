// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: minimal_gpio_tb
// Run with: iverilog -g2012 -Wall -o sim.vvp rtl/*.sv tb/*_tb.sv && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module minimal_gpio_tb;
`ifdef WAVEFORGE_TAGS
`define RF_WF_CHANNEL \
    reg [63:0] wf_tag = 0, wf_fields = 0; \
    reg [63:0] wf_text3 = 0, wf_text2 = 0, wf_text1 = 0, wf_text0 = 0; \
    time rf_last_tick; \
    task automatic rf_publish(input [15:0] src, input integer ln, input [7:0] code, \
                              input [31:0] payload, input [255:0] caption); \
        reg [15:0] seqno; \
        begin \
            if (ln < 1 || ln > 65535) $fatal(1, "WaveForge source line overflow"); \
            if (wf_tag != 0 && rf_last_tick == $time) $fatal(1, "WaveForge same-tick collision %m"); \
            rf_last_tick = $time; \
            seqno = wf_tag[15:0] + 16'd1; \
            {wf_text3, wf_text2, wf_text1, wf_text0} = caption; \
            wf_fields = {code, 8'h00, seqno, payload}; \
            wf_tag = {code == 0 ? 16'h5746 : 16'h5747, src, ln[15:0], seqno}; \
        end \
    endtask
`define WF_NOTE(S,T) rf_publish(S,`__LINE__,0,0,T)
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`define WF_BEGIN(S,K,T) rf_publish(S,`__LINE__,2,K,T)
`define WF_END(S,K,T) rf_publish(S,`__LINE__,3,K,T)
`define WF_COVER(S,K,T) rf_publish(S,`__LINE__,4,K,T)
`define WF_STATE(S,A,B,T) rf_publish(S,`__LINE__,5,{16'(A),16'(B)},T)
`define WF_CHECKPOINT(S,K,T) rf_publish(S,`__LINE__,6,K,T)
    `RF_WF_CHANNEL
    string rf_wave_path;
    initial begin
        if (!$value$plusargs("rf_wave=%s", rf_wave_path)) rf_wave_path = "minimal_gpio_tb.vcd";
        $dumpfile(rf_wave_path);
        $dumpvars(0, minimal_gpio_tb);
    end
`endif
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk;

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
    wire              irq_out;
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
        .req_valid(req_valid), .req_ready(req_ready), .req_write(req_write),
        .req_addr(req_addr), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_fault_o(irq_fault), .irq_o(irq_out), .ecc_scrub_pulse_o(ecc_scrub_pulse),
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

`ifdef WAVEFORGE_TAGS
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_check(S,`__LINE__,(V),T)
`endif
    task check_eq;
        input [255:0] label;
        input [31:0] got, exp;
        begin
            if (got !== exp) begin
                $display("FAIL [%0s]: got=0x%0h exp=0x%0h", label, got, exp);
                fail_cnt = fail_cnt + 1;
            end else pass_cnt = pass_cnt + 1;
        end
    endtask

    task bus_write;
        input [7:0] addr; input [31:0] data; input [3:0] strb; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b1; req_addr = addr; req_wdata = maybe_bswap(data); req_wstrb = strb;
            @(posedge clk); while (!req_ready) @(posedge clk);
            @(negedge clk); req_valid = 1'b0;
            while (!resp_valid) @(posedge clk);
            #1; err = resp_err;
        end
    endtask

    task bus_read;
        input [7:0] addr; output [31:0] data; output err;
        begin
            @(negedge clk); req_valid = 1'b1; req_write = 1'b0; req_addr = addr; req_wstrb = {4{1'b1}};
            @(posedge clk); while (!req_ready) @(posedge clk);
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
`ifdef WAVEFORGE_TAGS
        `WF_NOTE(1, "Reset released");
`endif
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(8'hFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_ERR");
`endif
        bus_write(8'h0, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_OUT", rd_val & 32'h1, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_SET_GPIO_OUT");
`endif
        bus_write(8'h0, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_OUT", rd_val & 32'h1, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_CLR_GPIO_OUT");
`endif
        bus_write(8'h4, 32'h10001, {4{1'b1}}, err_flag);
        bus_read(8'h4, rd_val, err_flag);
        check_eq("WMASK_SET_GPIO_DIR", rd_val & 32'h1, 32'h1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_SET_GPIO_DIR");
`endif
        bus_write(8'h4, 32'h10000, {4{1'b1}}, err_flag);
        bus_read(8'h4, rd_val, err_flag);
        check_eq("WMASK_CLR_GPIO_DIR", rd_val & 32'h1, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WMASK_CLR_GPIO_DIR");
`endif
        // Primary-port access checks
        repeat (2) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b0;
        repeat (6) @(posedge clk);
        @(negedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);
        bus_read(8'h0, rd_val, err_flag);
        check_eq("ACCESS_GPIO_OUT", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_GPIO_OUT");
`endif
        bus_read(8'h4, rd_val, err_flag);
        check_eq("ACCESS_GPIO_DIR", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_GPIO_DIR");
`endif
        bus_read(8'h8, rd_val, err_flag);
        check_eq("ACCESS_GPIO_IN", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_GPIO_IN");
`endif
        bus_read(8'hC, rd_val, err_flag);
        check_eq("ACCESS_PWM_CFG", err_flag, 32'd0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "ACCESS_PWM_CFG");
`endif
        bus_write(8'hFC, 32'h0, {4{1'b1}}, err_flag);
        check_eq("UNMAPPED_WRITE_ERR", err_flag, 32'd1);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "UNMAPPED_WRITE_ERR");
`endif
        bus_write(8'hC, 32'h96965A01, {4{1'b1}}, err_flag);
        check_eq("WR_OK_PWM_CFG", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_PWM_CFG");
`endif
        bus_read(8'hC, rd_val, err_flag);
        check_eq("RD_OK_PWM_CFG", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "RD_OK_PWM_CFG");
`endif
        check_eq("WR_DATA_PWM_CFG", rd_val & 32'hFFFFFF01, 32'h96965A01);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_DATA_PWM_CFG");
`endif
        bus_write(8'hC, 32'h3FF8000, {4{1'b1}}, err_flag);
        check_eq("WR_OK_PWM_CFG", err_flag, 32'h0);
`ifdef WAVEFORGE_TAGS
        `WF_ASSERT(1, check_eq.got == check_eq.exp, "WR_OK_PWM_CFG");
`endif
        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
`ifdef WAVEFORGE_TAGS
        if (rf_wf_direct_0.active || rf_wf_direct_1.active) begin @(posedge clk); #1; end
        `WF_CHECKPOINT(1, 1, "Self-check complete");
`endif
        $finish;
    end
`ifdef WAVEFORGE_TAGS
    // Simultaneous results must remain distinct in a value change dump.
    if (1) begin : rf_check0
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check1
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check2
        `RF_WF_CHANNEL
    end
    if (1) begin : rf_check3
        `RF_WF_CHANNEL
    end
    time rf_checked_at;
    integer rf_slot = 0;
    task automatic rf_check(input [15:0] src, input integer ln, input verdict, input [255:0] caption);
        integer result;
        begin
            result = verdict === 1'b1 ? 1 : verdict === 1'b0 ? 0 : 2;
            if (rf_checked_at != $time) rf_slot = 0;
            rf_checked_at = $time;
            case (rf_slot)
                0: rf_check0.rf_publish(src, ln, 1, result, caption);
                1: rf_check1.rf_publish(src, ln, 1, result, caption);
                2: rf_check2.rf_publish(src, ln, 1, result, caption);
                3: rf_check3.rf_publish(src, ln, 1, result, caption);
                default: $fatal(1, "Too many simultaneous RegForge comparisons");
            endcase
            rf_slot = rf_slot + 1;
        end
    endtask
`undef WF_ASSERT
`define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
`endif
`ifdef WAVEFORGE_TAGS
    // WaveForge intervals start on accepted requests and end on consumed responses.
    reg rf_wf_direct_next = 1'b0;
    always @(posedge clk) begin
        if (!rst_n) rf_wf_direct_next <= 1'b0;
        else if (req_valid && req_ready) rf_wf_direct_next <= ~rf_wf_direct_next;
    end
    generate if (1) begin : rf_wf_direct_0
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [7:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b0)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
    generate if (1) begin : rf_wf_direct_1
        `RF_WF_CHANNEL
        reg active = 0;
        reg [31:0] key = 0;
        reg [7:0] accepted_address;
        always @(posedge clk) begin
            if (!rst_n) begin
                if (active) `WF_END(1, key, "Direct reset");
                active <= 0;
            end else if (!active && ((req_valid && req_ready) && rf_wf_direct_next == 1'b1)) begin
                active <= 1;
                key <= key + 32'd1;
                accepted_address <= req_addr;
                if (req_write) `WF_BEGIN(1, key + 32'd1, "Direct write");
                else `WF_BEGIN(1, key + 32'd1, "Direct read");
            end else if (active && (resp_valid)) begin
                active <= 0;
                if (resp_err) `WF_END(1, key, "Direct error");
                else `WF_END(1, key, "Direct complete");
            end
        end
    end endgenerate
`endif
`ifdef WAVEFORGE_TAGS
    // Capture the accepted request before the requester can change it.
    // The core registers its response on that edge. Sample it after NBA
    // updates at the falling edge, including on consecutive transfers.
    generate if (1) begin : rf_word_cov
        `RF_WF_CHANNEL
        reg pending = 1'b0;
        reg writing;
        reg [7:0] address;
        reg [3:0] strobes;
        wire active = (rst_n === 1'b1);
        wire completed = active && pending && (u_dut.resp_valid === 1'b1);
        always @(posedge clk) begin
            pending <= active && (u_dut.req_valid === 1'b1) && (u_dut.req_ready === 1'b1);
            writing <= u_dut.req_write;
            address <= u_dut.req_addr;
            strobes <= u_dut.req_wstrb;
        end
        always @(negedge clk) begin
            if (completed) begin
                case ({writing, u_dut.resp_err})
                    2'b01: `WF_COVER(1, 1, "READ_ERR");
                    2'b11: `WF_COVER(1, 2, "WRITE_ERR");
                    2'b00: case (1'b1)
                        (address == 8'h0): `WF_COVER(1, 100, "READ_OK GPIO_OUT");
                        (address == 8'h4): `WF_COVER(1, 102, "READ_OK GPIO_DIR");
                        (address == 8'h8): `WF_COVER(1, 104, "READ_OK GPIO_IN");
                        (address == 8'hC): `WF_COVER(1, 106, "READ_OK PWM_CFG");
                        default: begin end
                    endcase
                    2'b10: case (1'b1)
                        (address == 8'h0): `WF_COVER(1, 101, "WRITE_OK GPIO_OUT");
                        (address == 8'h4): `WF_COVER(1, 103, "WRITE_OK GPIO_DIR");
                        (address == 8'hC): `WF_COVER(1, 107, "WRITE_OK PWM_CFG");
                        default: begin end
                    endcase
                    default: begin end
                endcase
            end
        end
    if (1) begin : lane_0
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[0] === 1'b1))
                `WF_COVER(1, 3, "WSTRB 0");
        end
    end
    if (1) begin : lane_1
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[1] === 1'b1))
                `WF_COVER(1, 4, "WSTRB 1");
        end
    end
    if (1) begin : lane_2
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[2] === 1'b1))
                `WF_COVER(1, 5, "WSTRB 2");
        end
    end
    if (1) begin : lane_3
        `RF_WF_CHANNEL
        always @(negedge clk) begin
            if (completed && (writing === 1'b1) && (u_dut.resp_err === 1'b0) && (strobes[3] === 1'b1))
                `WF_COVER(1, 6, "WSTRB 3");
        end
    end
    end endgenerate
`endif
// RF_WF_BIN 1 READ_ERR
// RF_WF_BIN 2 WRITE_ERR
// RF_WF_BIN 3 WSTRB 0
// RF_WF_BIN 4 WSTRB 1
// RF_WF_BIN 5 WSTRB 2
// RF_WF_BIN 6 WSTRB 3
// RF_WF_BIN 100 READ_OK GPIO_OUT
// RF_WF_SOURCE 100 03_minimal_direct.rfg:15
// RF_WF_BIN 101 WRITE_OK GPIO_OUT
// RF_WF_SOURCE 101 03_minimal_direct.rfg:15
// RF_WF_BIN 102 READ_OK GPIO_DIR
// RF_WF_SOURCE 102 03_minimal_direct.rfg:21
// RF_WF_BIN 103 WRITE_OK GPIO_DIR
// RF_WF_SOURCE 103 03_minimal_direct.rfg:21
// RF_WF_BIN 104 READ_OK GPIO_IN
// RF_WF_SOURCE 104 03_minimal_direct.rfg:27
// RF_WF_BIN 106 READ_OK PWM_CFG
// RF_WF_SOURCE 106 03_minimal_direct.rfg:33
// RF_WF_BIN 107 WRITE_OK PWM_CFG
// RF_WF_SOURCE 107 03_minimal_direct.rfg:33
`ifdef WAVEFORGE_TAGS
    // Sample on acceptance, before nonblocking updates can scrub a transient fault.
    // Shared monitors stay active. Select another 24 detail channels at compile time.
    `ifdef RF_WF_STATE_PAGE
        localparam integer RF_WF_SELECTED_PAGE = `RF_WF_STATE_PAGE;
    `else
        localparam integer RF_WF_SELECTED_PAGE = 0;
    `endif
    generate
        if (1) begin : rf_wf_bus
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_dut.resp_valid, (u_dut.req_valid & u_dut.req_ready)});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "bus reply and accept");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
        if (1) begin : rf_wf_response
            `RF_WF_CHANNEL
            reg pending = 1'b0;
            always @(posedge clk) begin
                if (rst_n !== 1'b1) pending <= 1'b0;
                else if (!pending && (u_dut.resp_valid && u_dut.resp_err)) begin
                    `WF_COVER(1, 32'd11, "bus error");
                    pending <= 1'b1;
                end else if (pending && (u_dut.resp_valid && !u_dut.resp_err)) begin
                    `WF_CHECKPOINT(1, 32'd11, "bus success after error");
                    pending <= 1'b0;
                end
            end
        end
        // Fault bits 6:0 = lock, parity, SBE, DBE, TMR, shadow update, shadow storage.
        if (1) begin : rf_wf_faults
            `RF_WF_CHANNEL
            wire [15:0] observed = 16'({u_dut.any_lock_err, u_dut.any_parity_err, u_dut.any_sbe_err, u_dut.any_dbe_err, u_dut.any_tmr_err, u_dut.any_shd_upd_err, u_dut.any_shd_stg_err});
            reg [15:0] previous;
            reg sampled = 1'b0;
            always @(posedge clk) begin
                if ((rst_n !== 1'b1) || (^observed === 1'bx)) sampled <= 1'b0;
                else begin
                    if (sampled && previous != observed) begin
                        `WF_STATE(1, previous, observed, "fault flags");
                    end
                    previous <= observed;
                    sampled <= 1'b1;
                end
            end
        end
    endgenerate
`endif
endmodule
`ifdef WAVEFORGE_TAGS
`endif
`ifdef WAVEFORGE_TAGS
`undef WF_NOTE
`undef WF_ASSERT
`undef WF_BEGIN
`undef WF_END
`undef WF_COVER
`undef WF_STATE
`undef WF_CHECKPOINT
`undef RF_WF_CHANNEL
`endif
