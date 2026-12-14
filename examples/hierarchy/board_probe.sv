`timescale 1ns/1ps
// Exercise all five slots in one library. Each ADC variant is instantiated twice,
// so the same module must support distinct hardware inputs and independent storage.
module board_probe;
    reg clk=0, rst_n=0, req_valid=0, req_write=0;
    reg [63:0] req_addr=0, req_wdata=0;
    reg [7:0] req_wstrb=1;
    wire req_ready, resp_valid, resp_err;
    wire [63:0] resp_rdata;
    wire [4:0] leaf_irq_o, leaf_irq_fault_o;
    wire group_WEST_irq_o, group_EAST_irq_o, group_WEST_irq_fault_o, group_EAST_irq_fault_o;
    reg [9:0] irq_routes_i=0, irq_fault_routes_i=0;
    wire [1:0] irq_o, irq_fault_o;
    rf_board_top #(.IRQ_TARGETS(2)) dut(
        .clk(clk), .rst_n(rst_n), .req_valid(req_valid), .req_ready(req_ready),
        .req_addr(req_addr), .req_write(req_write), .req_wdata(req_wdata), .req_wstrb(req_wstrb),
        .resp_valid(resp_valid), .resp_rdata(resp_rdata), .resp_err(resp_err),
        .irq_routes_i(irq_routes_i), .irq_fault_routes_i(irq_fault_routes_i),
        .leaf_irq_o(leaf_irq_o), .leaf_irq_fault_o(leaf_irq_fault_o),
        .group_WEST_irq_o(group_WEST_irq_o), .group_EAST_irq_o(group_EAST_irq_o),
        .group_WEST_irq_fault_o(group_WEST_irq_fault_o), .group_EAST_irq_fault_o(group_EAST_irq_fault_o),
        .irq_o(irq_o), .irq_fault_o(irq_fault_o),
        .p_WEST__ADC0__result_value_i(16'hCAFB), .p_WEST__ADC1__result_value_i(16'hCAFC),
        .p_EAST__ADC0__result_value_i(16'hCAFD), .p_EAST__ADC1__result_value_i(16'hCAFE),
        .p_IO__gpio_in_pins_i(16'hA55A));
    always #5 clk = !clk;
    integer cycles=0;
    always @(posedge clk) begin
        cycles<=cycles+1;
        if(cycles>50) $fatal(1,"no completion");
    end
    task automatic transfer(input [63:0] address, input wr, input [63:0] value, input fault);
        begin
            @(negedge clk);
            req_addr=address; req_write=wr; req_wdata=wr ? value : 0; req_valid=1;
            #1;
            if(req_ready!==1) $fatal(1,"request blocked");
            @(negedge clk);
            req_valid=0;
            if(resp_valid!==1 || resp_err!==fault) $fatal(1,"bad status at %h",address);
            if(!wr && !fault && resp_rdata!==value) $fatal(1,"read mismatch at %h, got %h",address,resp_rdata);
        end
    endtask
    initial begin
        repeat(2) @(negedge clk); rst_n=1;
        transfer(64'h40000000,0,64'h20,0);
        transfer(64'h40000800,0,64'h50,0);
        transfer(64'h40002000,0,64'h20,0);
        transfer(64'h40002800,0,64'h50,0);
        transfer(64'h40002800,1,64'h71,0);
        transfer(64'h40002800,0,64'h71,0);
        transfer(64'h40000800,0,64'h50,0);
        transfer(64'h40000004,0,64'hCAFB,0);
        transfer(64'h40000804,0,64'hCAFC,0);
        transfer(64'h40002004,0,64'hCAFD,0);
        transfer(64'h40002804,0,64'hCAFE,0);
        transfer(64'h40003008,0,64'hA55A,0);
        transfer(64'h40002400,0,0,1);
        transfer(64'h40002801,0,0,1);
        // The board has no IRQ-generating registers. Inject lines at the routing boundary.
        force dut.leaf_irq_o = 5'b01001;
        force dut.leaf_irq_fault_o = 5'b10000;
        #1;
        if (group_WEST_irq_o!==1 || group_EAST_irq_o!==1 ||
            group_WEST_irq_fault_o!==0 || group_EAST_irq_fault_o!==0) $fatal(1,"subsystem aggregation");
        if (irq_o!==0 || irq_fault_o!==0) $fatal(1,"masked interrupt");
        irq_routes_i={5'b00010,5'b01000};
        irq_fault_routes_i={5'b10000,5'b00001};
        #1;
        if (irq_o!==2'b01 || irq_fault_o!==2'b10) $fatal(1,"interrupt route");
        irq_routes_i={5'b01000,5'b00001};
        irq_fault_routes_i=0;
        #1;
        if (irq_o!==2'b11 || irq_fault_o!==0) $fatal(1,"interrupt fanout");
        // Clearing WEST must leave EAST asserted on its original destination.
        force dut.leaf_irq_o = 5'b01000;
        #1;
        if (irq_o!==2'b10 || group_WEST_irq_o!==0 || group_EAST_irq_o!==1)
            $fatal(1,"clearing WEST lost EAST");
        force dut.leaf_irq_o = 5'b00010;
        force dut.leaf_irq_fault_o = 5'b00100;
        #1;
        if (group_WEST_irq_o!==1 || group_EAST_irq_o!==0 ||
            group_WEST_irq_fault_o!==0 || group_EAST_irq_fault_o!==1) $fatal(1,"subsystem isolation");
        release dut.leaf_irq_o;
        release dut.leaf_irq_fault_o;
        $display("BOARD_ADC_PASS"); $finish;
    end
endmodule
