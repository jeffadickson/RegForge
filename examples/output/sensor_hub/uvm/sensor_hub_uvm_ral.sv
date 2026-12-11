// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (sensor_hub_ral_pkg)
// Schema Hash: 0x3943EEB6 | Data Width: 32 | Endian: Little
// =============================================================================
package sensor_hub_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class sensor_hub_reg_ctrl extends uvm_reg;
        `uvm_object_utils(sensor_hub_reg_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field osr;
        rand uvm_reg_field trig;
        function new(string name = "CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            osr = uvm_reg_field::type_id::create("osr");
            osr.configure(this, 3, 1, "RW", 0, 32'h2, 1, 1, 0);
            trig = uvm_reg_field::type_id::create("trig");
            trig.configure(this, 1, 4, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class sensor_hub_reg_cal_coeff extends uvm_reg;
        `uvm_object_utils(sensor_hub_reg_cal_coeff)
        rand uvm_reg_field gain;
        function new(string name = "CAL_COEFF");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            gain = uvm_reg_field::type_id::create("gain");
            gain.configure(this, 32, 0, "RW", 0, 32'h10000, 1, 1, 0);
        endfunction
    endclass

    class sensor_hub_reg_irq_stat extends uvm_reg;
        `uvm_object_utils(sensor_hub_reg_irq_stat)
        rand uvm_reg_field data_rdy;
        rand uvm_reg_field overflow;
        function new(string name = "IRQ_STAT");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            data_rdy = uvm_reg_field::type_id::create("data_rdy");
            data_rdy.configure(this, 1, 0, "W1C", 0, 32'h0, 1, 1, 0);
            overflow = uvm_reg_field::type_id::create("overflow");
            overflow.configure(this, 1, 1, "W1C", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class sensor_hub_reg_block extends uvm_reg_block;
        `uvm_object_utils(sensor_hub_reg_block)
        rand sensor_hub_reg_ctrl ctrl;
        rand sensor_hub_reg_cal_coeff cal_coeff;
        rand sensor_hub_reg_irq_stat irq_stat;
        uvm_reg_map default_map;

        function new(string name = "sensor_hub_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            ctrl = sensor_hub_reg_ctrl::type_id::create("ctrl");
            ctrl.configure(this);
            ctrl.build();
            default_map.add_reg(ctrl, 'h0, "RW");
            cal_coeff = sensor_hub_reg_cal_coeff::type_id::create("cal_coeff");
            cal_coeff.configure(this);
            cal_coeff.build();
            default_map.add_reg(cal_coeff, 'h4, "RW");
            irq_stat = sensor_hub_reg_irq_stat::type_id::create("irq_stat");
            irq_stat.configure(this);
            irq_stat.build();
            default_map.add_reg(irq_stat, 'h8, "RW");
            lock_model();
        endfunction
    endclass
endpackage : sensor_hub_ral_pkg
