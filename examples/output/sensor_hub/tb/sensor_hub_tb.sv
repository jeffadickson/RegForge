// =============================================================================
// RegForge Auto-Generated Self-Checking Testbench: sensor_hub_tb
// Run with: iverilog -g2012 -o sim.vvp ... && vvp sim.vvp
// =============================================================================
`timescale 1ns/1ps

module sensor_hub_tb;
    integer fail_cnt = 0;
    integer pass_cnt = 0;

    reg clk = 1'b0;
    reg rst_n = 1'b0;
    always #5 clk = ~clk; // 100 MHz bus clock

    reg               req_valid = 1'b0;
    wire              req_ready;
    reg               req_write = 1'b0;
    reg  [11:0] req_addr  = 12'd0;
    reg  [31:0] req_wdata = 32'd0;
    reg  [3:0] req_wstrb = {4{1'b1}};
    wire              resp_valid;
    wire [31:0] resp_rdata;
    wire              resp_err;
    wire              irq_fault;
    wire              ecc_scrub_pulse;
    wire [63:0]       health_summary;
    wire tb_ctrl_enable_o;
    wire [2:0] tb_ctrl_osr_o;
    wire tb_ctrl_trig_pulse;
    wire [31:0] tb_cal_coeff_gain_o;
    wire tb_irq_stat_data_rdy_o;
    wire tb_irq_stat_overflow_o;

    sensor_hub_regblock u_dut (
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
        .ctrl_enable_o(tb_ctrl_enable_o),
        .ctrl_osr_o(tb_ctrl_osr_o),
        .ctrl_trig_pulse_o(tb_ctrl_trig_pulse),
        .cal_coeff_gain_o(tb_cal_coeff_gain_o),
        .irq_stat_data_rdy_o(tb_irq_stat_data_rdy_o),
        .irq_stat_overflow_o(tb_irq_stat_overflow_o)
    );

    // Secondary AXI4-Lite DUT instance for AMBA protocol verification
    reg  [11:0] axil_awaddr = 12'd0;
    reg               axil_awvalid = 1'b0;
    wire              axil_awready;
    reg  [31:0] axil_wdata = 32'd0;
    reg  [3:0] axil_wstrb = {4{1'b1}};
    reg               axil_wvalid = 1'b0;
    wire              axil_wready;
    wire [1:0]        axil_bresp;
    wire              axil_bvalid;
    reg               axil_bready = 1'b0;
    reg  [11:0] axil_araddr = 12'd0;
    reg               axil_arvalid = 1'b0;
    wire              axil_arready;
    wire [31:0] axil_rdata;
    wire [1:0]        axil_rresp;
    wire              axil_rvalid;
    reg               axil_rready = 1'b0;
    wire              axil_aresetn = rst_n;

    sensor_hub_axi4_lite u_axil (
        .s_axi_aclk(clk), .s_axi_aresetn(axil_aresetn),
        .s_axi_awaddr(axil_awaddr), .s_axi_awprot(3'b000), .s_axi_awvalid(axil_awvalid), .s_axi_awready(axil_awready),
        .s_axi_wdata(axil_wdata), .s_axi_wstrb(axil_wstrb), .s_axi_wvalid(axil_wvalid), .s_axi_wready(axil_wready),
        .s_axi_bresp(axil_bresp), .s_axi_bvalid(axil_bvalid), .s_axi_bready(axil_bready),
        .s_axi_araddr(axil_araddr), .s_axi_arprot(3'b000), .s_axi_arvalid(axil_arvalid), .s_axi_arready(axil_arready),
        .s_axi_rdata(axil_rdata), .s_axi_rresp(axil_rresp), .s_axi_rvalid(axil_rvalid), .s_axi_rready(axil_rready),
        .irq_fault_o(), .ecc_scrub_pulse_o(), .health_summary_o()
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
        input  [11:0] addr;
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
        input  [11:0] addr;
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

    task axil_write_w_first;
        input  [11:0] addr;
        input  [31:0] data;
        output [1:0]        bresp;
        begin
            // Deliberately send W before AW to verify zero-deadlock decoupling!
            @(negedge clk); axil_wdata = maybe_bswap(data); axil_wstrb = {4{1'b1}}; axil_wvalid = 1'b1;
            @(posedge clk); while (!axil_wready) @(posedge clk);
            @(negedge clk); axil_wvalid = 1'b0; axil_awaddr = addr; axil_awvalid = 1'b1; axil_bready = 1'b1;
            @(posedge clk); while (!axil_awready) @(posedge clk);
            @(negedge clk); axil_awvalid = 1'b0;
            while (!axil_bvalid) @(posedge clk);
            #1; bresp = axil_bresp;
            @(negedge clk); axil_bready = 1'b0;
        end
    endtask

    task axil_read;
        input  [11:0] addr;
        output [31:0] data;
        output [1:0]        rresp;
        begin
            @(negedge clk); axil_araddr = addr; axil_arvalid = 1'b1; axil_rready = 1'b1;
            @(posedge clk); while (!axil_arready) @(posedge clk);
            @(negedge clk); axil_arvalid = 1'b0;
            while (!axil_rvalid) @(posedge clk);
            #1; data = maybe_bswap(axil_rdata); rresp = axil_rresp;
            @(negedge clk); axil_rready = 1'b0;
        end
    endtask

    reg [31:0] rd_val;
    reg        err_flag;
    reg [1:0]  axi_resp;

    initial begin
        $display("=== RegForge Self-Checking TB: sensor_hub (Schema 0x3943EEB6) ===");
        repeat (6) @(posedge clk);
        rst_n = 1'b1;
        repeat (6) @(posedge clk);

        // 2. Verify unmapped address returns bus error
        bus_read(12'hFFC, rd_val, err_flag);
        check_eq("UNMAPPED_ERR", {31'd0, err_flag}, 32'd1);
        // Live Parity SEU fault injection on CTRL
        bus_write(12'h0, 32'h5, {4{1'b1}}, err_flag);
        bus_read(12'h0, rd_val, err_flag);
        check_eq("PARITY_CLEAN_RD_CTRL", {31'd0, err_flag}, 32'd0);
        // Inject single-bit upset directly into storage flop q_r
        u_dut.u_parity_ctrl.q_r = u_dut.u_parity_ctrl.q_r ^ 32'h1;
        @(posedge clk); #1;
        check_eq("PARITY_FAULT_IRQ_CTRL", {31'd0, irq_fault}, 32'd1);
        bus_read(12'h0, rd_val, err_flag);
        check_eq("PARITY_RD_ERR_CTRL", {31'd0, err_flag}, 32'd1);
        bus_write(12'h0, 32'h5, {4{1'b1}}, err_flag);
        // Live Hsiao SECDED SBE (correct + scrub) & DBE fault injection on CAL_COEFF
        bus_write(12'h4, 32'h13572468, {4{1'b1}}, err_flag);
        bus_read(12'h4, rd_val, err_flag);
        check_eq("SECDED_WR_CAL_COEFF", rd_val, 32'h13572468);
        // Inject 1-bit SEU into data_q[3] -> MUST read back corrected & auto-scrub!
        u_dut.u_secded_cal_coeff.data_q = u_dut.u_secded_cal_coeff.data_q ^ 32'h8;
        bus_read(12'h4, rd_val, err_flag);
        check_eq("SECDED_SBE_CORR_CAL_COEFF", rd_val, 32'h13572468);
        check_eq("SECDED_SBE_NO_BUS_ERR", {31'd0, err_flag}, 32'd0);
        u_dut.u_secded_cal_coeff.data_q = u_dut.u_secded_cal_coeff.data_q ^ 32'h8;
        // Inject 2-bit MBU into data_q[1:0] -> MUST detect DBE and return bus error!
        u_dut.u_secded_cal_coeff.data_q = u_dut.u_secded_cal_coeff.data_q ^ 32'h3;
        @(posedge clk); #1;
        bus_read(12'h4, rd_val, err_flag);
        check_eq("SECDED_DBE_ERR_CAL_COEFF", {31'd0, err_flag}, 32'd1);
        bus_write(12'h4, 32'h13572468, {4{1'b1}}, err_flag);

        $display("=== RegForge TB Complete: %0d PASSED, %0d FAILED ===", pass_cnt, fail_cnt);
        if (fail_cnt != 0) $fatal(1, "RegForge self-checking testbench FAILED");
        $finish;
    end
endmodule
