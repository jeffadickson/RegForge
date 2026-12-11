// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (uart_periph_ral_pkg)
// Schema Hash: 0xACA6297F | Data Width: 32 | Endian: Little
// =============================================================================
package uart_periph_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class uart_periph_reg_ctrl extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_ctrl)
        rand uvm_reg_field tx_en;
        rand uvm_reg_field rx_en;
        rand uvm_reg_field parity_mode;
        function new(string name = "CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            tx_en = uvm_reg_field::type_id::create("tx_en");
            tx_en.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
            rx_en = uvm_reg_field::type_id::create("rx_en");
            rx_en.configure(this, 1, 1, "RW", 0, 32'h1, 1, 1, 0);
            parity_mode = uvm_reg_field::type_id::create("parity_mode");
            parity_mode.configure(this, 2, 2, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_baud_div extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_baud_div)
        rand uvm_reg_field div;
        function new(string name = "BAUD_DIV");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            div = uvm_reg_field::type_id::create("div");
            div.configure(this, 16, 0, "RW", 0, 32'h1B2, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_status extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_status)
        rand uvm_reg_field tx_full;
        rand uvm_reg_field rx_valid;
        rand uvm_reg_field frame_err;
        function new(string name = "STATUS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            tx_full = uvm_reg_field::type_id::create("tx_full");
            tx_full.configure(this, 1, 0, "RO", 1, 32'h0, 1, 1, 0);
            rx_valid = uvm_reg_field::type_id::create("rx_valid");
            rx_valid.configure(this, 1, 1, "RO", 1, 32'h0, 1, 1, 0);
            frame_err = uvm_reg_field::type_id::create("frame_err");
            frame_err.configure(this, 1, 2, "W1C", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'hACA6297F, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_health_flags)
        rand uvm_reg_field parity_err;
        rand uvm_reg_field secded_sbe;
        rand uvm_reg_field secded_dbe;
        rand uvm_reg_field tmr_mismatch;
        rand uvm_reg_field lock_violation;
        rand uvm_reg_field shadow_upd_err;
        rand uvm_reg_field shadow_stg_err;
        rand uvm_reg_field bus_decode_err;
        function new(string name = "RF_HEALTH_FLAGS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            parity_err = uvm_reg_field::type_id::create("parity_err");
            parity_err.configure(this, 1, 0, "W1C", 1, 32'h0, 1, 1, 0);
            secded_sbe = uvm_reg_field::type_id::create("secded_sbe");
            secded_sbe.configure(this, 1, 1, "W1C", 1, 32'h0, 1, 1, 0);
            secded_dbe = uvm_reg_field::type_id::create("secded_dbe");
            secded_dbe.configure(this, 1, 2, "W1C", 1, 32'h0, 1, 1, 0);
            tmr_mismatch = uvm_reg_field::type_id::create("tmr_mismatch");
            tmr_mismatch.configure(this, 1, 3, "W1C", 1, 32'h0, 1, 1, 0);
            lock_violation = uvm_reg_field::type_id::create("lock_violation");
            lock_violation.configure(this, 1, 4, "W1C", 1, 32'h0, 1, 1, 0);
            shadow_upd_err = uvm_reg_field::type_id::create("shadow_upd_err");
            shadow_upd_err.configure(this, 1, 5, "W1C", 1, 32'h0, 1, 1, 0);
            shadow_stg_err = uvm_reg_field::type_id::create("shadow_stg_err");
            shadow_stg_err.configure(this, 1, 6, "W1C", 1, 32'h0, 1, 1, 0);
            bus_decode_err = uvm_reg_field::type_id::create("bus_decode_err");
            bus_decode_err.configure(this, 1, 7, "W1C", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 8, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_err_counters)
        rand uvm_reg_field parity_cnt;
        rand uvm_reg_field secded_sbe_cnt;
        rand uvm_reg_field secded_dbe_cnt;
        rand uvm_reg_field tmr_cnt;
        function new(string name = "RF_ERR_COUNTERS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            parity_cnt = uvm_reg_field::type_id::create("parity_cnt");
            parity_cnt.configure(this, 8, 0, "RO", 1, 32'h0, 1, 1, 0);
            secded_sbe_cnt = uvm_reg_field::type_id::create("secded_sbe_cnt");
            secded_sbe_cnt.configure(this, 8, 8, "RO", 1, 32'h0, 1, 1, 0);
            secded_dbe_cnt = uvm_reg_field::type_id::create("secded_dbe_cnt");
            secded_dbe_cnt.configure(this, 8, 16, "RO", 1, 32'h0, 1, 1, 0);
            tmr_cnt = uvm_reg_field::type_id::create("tmr_cnt");
            tmr_cnt.configure(this, 8, 24, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_sec_counters)
        rand uvm_reg_field lock_err_cnt;
        rand uvm_reg_field shadow_err_cnt;
        rand uvm_reg_field bus_err_cnt;
        function new(string name = "RF_SEC_COUNTERS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            lock_err_cnt = uvm_reg_field::type_id::create("lock_err_cnt");
            lock_err_cnt.configure(this, 8, 0, "RO", 1, 32'h0, 1, 1, 0);
            shadow_err_cnt = uvm_reg_field::type_id::create("shadow_err_cnt");
            shadow_err_cnt.configure(this, 8, 8, "RO", 1, 32'h0, 1, 1, 0);
            bus_err_cnt = uvm_reg_field::type_id::create("bus_err_cnt");
            bus_err_cnt.configure(this, 8, 16, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(uart_periph_reg_rf_scrub_ctrl)
        rand uvm_reg_field scrub_en;
        rand uvm_reg_field scrub_force;
        rand uvm_reg_field scrub_cnt_clr;
        rand uvm_reg_field scrub_cnt;
        function new(string name = "RF_SCRUB_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            scrub_en = uvm_reg_field::type_id::create("scrub_en");
            scrub_en.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
            scrub_force = uvm_reg_field::type_id::create("scrub_force");
            scrub_force.configure(this, 1, 1, "WO", 0, 32'h0, 1, 1, 0);
            scrub_cnt_clr = uvm_reg_field::type_id::create("scrub_cnt_clr");
            scrub_cnt_clr.configure(this, 1, 2, "WO", 0, 32'h0, 1, 1, 0);
            scrub_cnt = uvm_reg_field::type_id::create("scrub_cnt");
            scrub_cnt.configure(this, 8, 8, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class uart_periph_reg_block extends uvm_reg_block;
        `uvm_object_utils(uart_periph_reg_block)
        rand uart_periph_reg_ctrl ctrl;
        rand uart_periph_reg_baud_div baud_div;
        rand uart_periph_reg_status status;
        rand uart_periph_reg_rf_magic_id rf_magic_id;
        rand uart_periph_reg_rf_schema_hash rf_schema_hash;
        rand uart_periph_reg_rf_health_flags rf_health_flags;
        rand uart_periph_reg_rf_fault_addr rf_fault_addr;
        rand uart_periph_reg_rf_err_counters rf_err_counters;
        rand uart_periph_reg_rf_sec_counters rf_sec_counters;
        rand uart_periph_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "uart_periph_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            ctrl = uart_periph_reg_ctrl::type_id::create("ctrl");
            ctrl.configure(this);
            ctrl.build();
            default_map.add_reg(ctrl, 'h0, "RW");
            baud_div = uart_periph_reg_baud_div::type_id::create("baud_div");
            baud_div.configure(this);
            baud_div.build();
            default_map.add_reg(baud_div, 'h4, "RW");
            status = uart_periph_reg_status::type_id::create("status");
            status.configure(this);
            status.build();
            default_map.add_reg(status, 'h8, "RW");
            rf_magic_id = uart_periph_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'hC, "RO");
            rf_schema_hash = uart_periph_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h10, "RO");
            rf_health_flags = uart_periph_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h14, "RW");
            rf_fault_addr = uart_periph_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h18, "RO");
            rf_err_counters = uart_periph_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h1C, "RO");
            rf_sec_counters = uart_periph_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h20, "RO");
            rf_scrub_ctrl = uart_periph_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h24, "RW");
            lock_model();
        endfunction
    endclass
endpackage : uart_periph_ral_pkg
