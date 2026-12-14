`timescale 1ns/1ps
// One bus request at a time. Hold the request until accepted, then wait for
// the registered response. The top-level watchdog handles lost responses.
interface rack_link(input bit clk);
    bit rst_n, valid, writing;
    bit [63:0] addr, data;
    wire ready, reply, error;
    wire [63:0] value;
    task automatic transfer(input bit wr,input bit [63:0] a,inout bit [63:0] d,output bit ok);
        @(negedge clk);
        valid=1; writing=wr; addr=a; data=d;
        @(posedge clk); while(ready!==1) @(posedge clk);
        @(negedge clk); valid=0;
        while(reply!==1) @(negedge clk);
        ok=error===0 && (wr || !$isunknown(value[31:0]));
        if(!wr) begin
            d=value;
            if($test$plusargs("RF_INJECT") && a=='h1304) d[0]=!d[0];
        end
    endtask
endinterface

package rack_test_pkg;
    import uvm_pkg::*;
    import rf_rack_ral_pkg::*;
    `include "uvm_macros.svh"

    // The test uses the RAL frontdoor sequence API to exercise a real bus,
    // without introducing a vendor-specific bus agent.
    class rack_frontdoor extends uvm_reg_frontdoor;
        virtual rack_link link;
        uvm_reg_addr_t address;
        function new(string name="rack_frontdoor");
            super.new(name);
        endfunction
        virtual task body();
            bit ok;
            bit [63:0] data;
            // XSim supplies UVM 1.2. The IEEE library uses accessors instead.
`ifdef RF_UVM12
            data=rw_info.value[0];
            link.transfer(rw_info.kind==UVM_WRITE,address,data,ok);
            if(rw_info.kind==UVM_READ) rw_info.value[0]=data;
            rw_info.status=ok ? UVM_IS_OK : UVM_NOT_OK;
`else
            data=rw_info.get_value(0);
            link.transfer(rw_info.get_kind()==UVM_WRITE,address,data,ok);
            if(rw_info.get_kind()==UVM_READ) rw_info.set_value(data,0);
            rw_info.set_status(ok ? UVM_IS_OK : UVM_NOT_OK);
`endif
        endtask
    endclass

    class rack_sequence extends uvm_sequence;
        virtual rack_link link;
        rf_rack_root model;
        function new(string name="rack_sequence");
            super.new(name);
        endfunction
        virtual task body();
            uvm_reg words[$];
            uvm_mem memories[$];
            uvm_reg_data_t value;
            uvm_status_e status;
            bit seen0=0, seen1=0;
            model.get_registers(words,UVM_HIER);
            model.get_memories(memories,UVM_HIER);
            if(words.size()!=2 || memories.size()!=2) `uvm_fatal("TOPOLOGY","expected two distinct instances")
            foreach(memories[i]) begin
                if(memories[i].get_size()!=8 || memories[i].get_n_bits()!=32)
                    `uvm_fatal("MEMORY","expected eight 32-bit locations")
                case(memories[i].get_address(0))
                    'h1240: seen0=1;
                    'h1340: seen1=1;
                    default: `uvm_fatal("MEMORY","unexpected memory base")
                endcase
            end
            if(!seen0 || !seen1) `uvm_fatal("MEMORY","duplicated RAM aperture")
            foreach(words[i]) begin
                rack_frontdoor fd=new();
                fd.link=link;
                fd.address=words[i].get_address();
                if(!(fd.address inside {'h1204,'h1304}) || words[i].get_reset()!='h5A)
                    `uvm_fatal("TOPOLOGY","register layout or reset mismatch")
                words[i].set_frontdoor(fd);
                words[i].read(status,value,UVM_FRONTDOOR);
                if(status!=UVM_IS_OK || value!=='h5A) `uvm_fatal("RF_READBACK","reset register mismatch")
                for(int n=0;n<2;n++) begin
                    uvm_reg_data_t expected=(n==0)?0:(fd.address=='h1204 ? 'hA5 : 'h3C);
                    words[i].write(status,expected,UVM_FRONTDOOR);
                    if(status!=UVM_IS_OK) `uvm_fatal("RF_WRITE","write failed")
                    words[i].read(status,value,UVM_FRONTDOOR);
                    if(status!=UVM_IS_OK || value!==expected) `uvm_fatal("RF_READBACK","register mismatch")
                end
            end
            foreach(words[i]) begin
                words[i].read(status,value,UVM_FRONTDOOR);
                if(status!=UVM_IS_OK || value!==(words[i].get_address()=='h1204 ? 'hA5 : 'h3C))
                    `uvm_fatal("RF_READBACK","isolation mismatch")
            end
            $display("RF_RAL_LANE 0 reads=%0d writes=%0d coverage=%0.2f",
                model.child_TILE.child_LANE.child_I0.r_control.rf_reads,
                model.child_TILE.child_LANE.child_I0.r_control.rf_writes,
                model.child_TILE.child_LANE.child_I0.r_control.rf_coverage.get_inst_coverage());
            $display("RF_RAL_LANE 1 reads=%0d writes=%0d coverage=%0.2f",
                model.child_TILE.child_LANE.child_I1.r_control.rf_reads,
                model.child_TILE.child_LANE.child_I1.r_control.rf_writes,
                model.child_TILE.child_LANE.child_I1.r_control.rf_coverage.get_inst_coverage());
            if(model.child_TILE.child_LANE.child_I0.r_control.rf_coverage.get_inst_coverage() < 100.0 ||
               model.child_TILE.child_LANE.child_I1.r_control.rf_coverage.get_inst_coverage() < 100.0)
                `uvm_fatal("RF_COVERAGE","expected read and write of zero and nonzero gain in each instance")
            $display("RF_RAL_PASS fields=2 access_crosses=2 coverage=100");
        endtask
    endclass

    class rack_test extends uvm_test;
        `uvm_component_utils(rack_test)
        function new(string name,uvm_component parent);
            super.new(name,parent);
        endfunction
        virtual task run_phase(uvm_phase phase);
            rack_sequence seq=new();
            phase.raise_objection(this);
            if(!uvm_config_db#(virtual rack_link)::get(this,"","link",seq.link))
                `uvm_fatal("SETUP","missing rack link")
            seq.model=new();
            seq.model.build();
            seq.model.reset();
            // This sequence owns the bus. Without a predictor, RAL must update
            // its own mirror and call sample() after each successful access.
            seq.model.default_map.set_auto_predict(1);
            wait(seq.link.rst_n);
            seq.start(null);
            phase.drop_objection(this);
        endtask
    endclass
endpackage

module ral_sequence;
    import uvm_pkg::*;
    import rack_test_pkg::*;
    bit clk=0;
    always #5 clk=~clk;
    rack_link link(clk);
    rf_rack_top dut(
        .clk(clk),.rst_n(link.rst_n),.req_valid(link.valid),.req_write(link.writing),
        .req_ready(link.ready),.req_addr(link.addr),.req_wdata(link.data),.req_wstrb(8'h0F),
        .resp_valid(link.reply),.resp_err(link.error),.resp_rdata(link.value),
        .irq_routes_i(2'b00),.irq_fault_routes_i(2'b00),.leaf_irq_o(),.leaf_irq_fault_o(),
        .irq_o(),.irq_fault_o(),.group_TILE_irq_o(),.group_TILE_irq_fault_o(),
        .group_TILE__LANE_irq_o(),.group_TILE__LANE_irq_fault_o(),
        .p_TILE__LANE__I0__ecc_scrub_pulse_o(),.p_TILE__LANE__I0__health_summary_o(),.p_TILE__LANE__I0__control_gain_o(),
        .p_TILE__LANE__I0__mem_ram_en_o(),.p_TILE__LANE__I0__mem_ram_we_o(),.p_TILE__LANE__I0__mem_ram_addr_o(),
        .p_TILE__LANE__I0__mem_ram_wdata_o(),.p_TILE__LANE__I0__mem_ram_wstrb_o(),
        .p_TILE__LANE__I1__ecc_scrub_pulse_o(),.p_TILE__LANE__I1__health_summary_o(),.p_TILE__LANE__I1__control_gain_o(),
        .p_TILE__LANE__I1__mem_ram_en_o(),.p_TILE__LANE__I1__mem_ram_we_o(),.p_TILE__LANE__I1__mem_ram_addr_o(),
        .p_TILE__LANE__I1__mem_ram_wdata_o(),.p_TILE__LANE__I1__mem_ram_wstrb_o(),
        .p_TILE__LANE__I0__mem_ram_rdata_i(32'd0),.p_TILE__LANE__I0__mem_ram_err_i(1'b0),
        .p_TILE__LANE__I1__mem_ram_rdata_i(32'd0),.p_TILE__LANE__I1__mem_ram_err_i(1'b0));
    initial begin repeat(4) @(negedge clk); link.rst_n=1; end
    initial begin
        uvm_config_db#(virtual rack_link)::set(null,"uvm_test_top","link",link);
        run_test("rack_test");
    end
    initial begin #100000; $fatal(1,"RTL watchdog"); end
endmodule
