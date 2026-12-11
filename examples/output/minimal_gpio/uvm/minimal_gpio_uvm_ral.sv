// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (minimal_gpio_ral_pkg)
// Schema Hash: 0xC2D95A5F | Data Width: 32 | Endian: Little
// =============================================================================
package minimal_gpio_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class minimal_gpio_reg_gpio_out extends uvm_reg;
        `uvm_object_utils(minimal_gpio_reg_gpio_out)
        rand uvm_reg_field pins;
        function new(string name = "GPIO_OUT");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            pins = uvm_reg_field::type_id::create("pins");
            pins.configure(this, 16, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class minimal_gpio_reg_gpio_dir extends uvm_reg;
        `uvm_object_utils(minimal_gpio_reg_gpio_dir)
        rand uvm_reg_field dir;
        function new(string name = "GPIO_DIR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            dir = uvm_reg_field::type_id::create("dir");
            dir.configure(this, 16, 0, "RW", 0, 32'hFF, 1, 1, 0);
        endfunction
    endclass

    class minimal_gpio_reg_gpio_in extends uvm_reg;
        `uvm_object_utils(minimal_gpio_reg_gpio_in)
        rand uvm_reg_field pins;
        function new(string name = "GPIO_IN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            pins = uvm_reg_field::type_id::create("pins");
            pins.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class minimal_gpio_reg_pwm_cfg extends uvm_reg;
        `uvm_object_utils(minimal_gpio_reg_pwm_cfg)
        rand uvm_reg_field enable;
        rand uvm_reg_field duty;
        rand uvm_reg_field period;
        function new(string name = "PWM_CFG");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            duty = uvm_reg_field::type_id::create("duty");
            duty.configure(this, 8, 8, "RW", 0, 32'h80, 1, 1, 0);
            period = uvm_reg_field::type_id::create("period");
            period.configure(this, 16, 16, "RW", 0, 32'h3FF, 1, 1, 0);
        endfunction
    endclass

    class minimal_gpio_reg_block extends uvm_reg_block;
        `uvm_object_utils(minimal_gpio_reg_block)
        rand minimal_gpio_reg_gpio_out gpio_out;
        rand minimal_gpio_reg_gpio_dir gpio_dir;
        rand minimal_gpio_reg_gpio_in gpio_in;
        rand minimal_gpio_reg_pwm_cfg pwm_cfg;
        uvm_reg_map default_map;

        function new(string name = "minimal_gpio_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            gpio_out = minimal_gpio_reg_gpio_out::type_id::create("gpio_out");
            gpio_out.configure(this);
            gpio_out.build();
            default_map.add_reg(gpio_out, 'h0, "RW");
            gpio_dir = minimal_gpio_reg_gpio_dir::type_id::create("gpio_dir");
            gpio_dir.configure(this);
            gpio_dir.build();
            default_map.add_reg(gpio_dir, 'h4, "RW");
            gpio_in = minimal_gpio_reg_gpio_in::type_id::create("gpio_in");
            gpio_in.configure(this);
            gpio_in.build();
            default_map.add_reg(gpio_in, 'h8, "RO");
            pwm_cfg = minimal_gpio_reg_pwm_cfg::type_id::create("pwm_cfg");
            pwm_cfg.configure(this);
            pwm_cfg.build();
            default_map.add_reg(pwm_cfg, 'hC, "RW");
            lock_model();
        endfunction
    endclass
endpackage : minimal_gpio_ral_pkg
