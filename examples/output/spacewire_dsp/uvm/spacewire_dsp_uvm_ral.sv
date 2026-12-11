// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (spacewire_dsp_ral_pkg)
// Schema Hash: 0x3FD47C99 | Data Width: 32 | Endian: Big
// =============================================================================
package spacewire_dsp_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class spacewire_dsp_reg_link_lock extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_link_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "LINK_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_link_ctrl extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_link_ctrl)
        rand uvm_reg_field pkt_tag;
        rand uvm_reg_field tx_div;
        rand uvm_reg_field link_dis;
        rand uvm_reg_field auto_start;
        rand uvm_reg_field link_start;
        function new(string name = "LINK_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            pkt_tag = uvm_reg_field::type_id::create("pkt_tag");
            pkt_tag.configure(this, 16, 0, "RW", 0, 32'h1234, 1, 1, 0);
            tx_div = uvm_reg_field::type_id::create("tx_div");
            tx_div.configure(this, 8, 16, "RW", 0, 32'hA, 1, 1, 0);
            link_dis = uvm_reg_field::type_id::create("link_dis");
            link_dis.configure(this, 1, 29, "RW", 0, 32'h0, 1, 1, 0);
            auto_start = uvm_reg_field::type_id::create("auto_start");
            auto_start.configure(this, 1, 30, "RW", 0, 32'h1, 1, 1, 0);
            link_start = uvm_reg_field::type_id::create("link_start");
            link_start.configure(this, 1, 31, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_route_key extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_route_key)
        rand uvm_reg_field key_word;
        function new(string name = "ROUTE_KEY");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_word = uvm_reg_field::type_id::create("key_word");
            key_word.configure(this, 32, 0, "RW", 0, 32'hABCD0102, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_link_status extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_link_status)
        rand uvm_reg_field tx_cred;
        rand uvm_reg_field rx_err;
        rand uvm_reg_field state;
        function new(string name = "LINK_STATUS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            tx_cred = uvm_reg_field::type_id::create("tx_cred");
            tx_cred.configure(this, 8, 0, "RO", 1, 32'h0, 1, 1, 0);
            rx_err = uvm_reg_field::type_id::create("rx_err");
            rx_err.configure(this, 1, 27, "W1C", 1, 32'h0, 1, 1, 0);
            state = uvm_reg_field::type_id::create("state");
            state.configure(this, 4, 28, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'h3FD47C99, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_health_flags)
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

    class spacewire_dsp_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacewire_dsp_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_err_counters)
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

    class spacewire_dsp_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_sec_counters)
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

    class spacewire_dsp_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(spacewire_dsp_reg_rf_scrub_ctrl)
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

    class spacewire_dsp_reg_block extends uvm_reg_block;
        `uvm_object_utils(spacewire_dsp_reg_block)
        rand spacewire_dsp_reg_link_lock link_lock;
        rand spacewire_dsp_reg_link_ctrl link_ctrl;
        rand spacewire_dsp_reg_route_key route_key;
        rand spacewire_dsp_reg_link_status link_status;
        rand spacewire_dsp_reg_rf_magic_id rf_magic_id;
        rand spacewire_dsp_reg_rf_schema_hash rf_schema_hash;
        rand spacewire_dsp_reg_rf_health_flags rf_health_flags;
        rand spacewire_dsp_reg_rf_fault_addr rf_fault_addr;
        rand spacewire_dsp_reg_rf_err_counters rf_err_counters;
        rand spacewire_dsp_reg_rf_sec_counters rf_sec_counters;
        rand spacewire_dsp_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "spacewire_dsp_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_BIG_ENDIAN);
            link_lock = spacewire_dsp_reg_link_lock::type_id::create("link_lock");
            link_lock.configure(this);
            link_lock.build();
            default_map.add_reg(link_lock, 'h0, "RW");
            link_ctrl = spacewire_dsp_reg_link_ctrl::type_id::create("link_ctrl");
            link_ctrl.configure(this);
            link_ctrl.build();
            default_map.add_reg(link_ctrl, 'h4, "RW");
            route_key = spacewire_dsp_reg_route_key::type_id::create("route_key");
            route_key.configure(this);
            route_key.build();
            default_map.add_reg(route_key, 'h8, "RW");
            link_status = spacewire_dsp_reg_link_status::type_id::create("link_status");
            link_status.configure(this);
            link_status.build();
            default_map.add_reg(link_status, 'hC, "RW");
            rf_magic_id = spacewire_dsp_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = spacewire_dsp_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = spacewire_dsp_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = spacewire_dsp_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = spacewire_dsp_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = spacewire_dsp_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = spacewire_dsp_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : spacewire_dsp_ral_pkg
