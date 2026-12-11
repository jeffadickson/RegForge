// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (watchdog_ctrl_ral_pkg)
// Schema Hash: 0x8C864F37 | Data Width: 32 | Endian: Little
// =============================================================================
package watchdog_ctrl_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class watchdog_ctrl_reg_wdt_lock extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "WDT_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_wdt_prescale_lock extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_prescale_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "WDT_PRESCALE_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_wdt_ctrl extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field reset_en;
        rand uvm_reg_field window_en;
        rand uvm_reg_field freeze_dis;
        function new(string name = "WDT_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
            reset_en = uvm_reg_field::type_id::create("reset_en");
            reset_en.configure(this, 1, 1, "RW", 0, 32'h1, 1, 1, 0);
            window_en = uvm_reg_field::type_id::create("window_en");
            window_en.configure(this, 1, 2, "RW", 0, 32'h0, 1, 1, 0);
            freeze_dis = uvm_reg_field::type_id::create("freeze_dis");
            freeze_dis.configure(this, 1, 3, "RW", 0, 32'h1, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_wdt_kick extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_kick)
        rand uvm_reg_field kick;
        function new(string name = "WDT_KICK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            kick = uvm_reg_field::type_id::create("kick");
            kick.configure(this, 1, 0, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_wdt_period extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_period)
        rand uvm_reg_field ticks;
        function new(string name = "WDT_PERIOD");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            ticks = uvm_reg_field::type_id::create("ticks");
            ticks.configure(this, 32, 0, "RW", 0, 32'h2FAF080, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_wdt_status extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_wdt_status)
        rand uvm_reg_field warn_irq;
        rand uvm_reg_field reset_flag;
        rand uvm_reg_field active;
        function new(string name = "WDT_STATUS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            warn_irq = uvm_reg_field::type_id::create("warn_irq");
            warn_irq.configure(this, 1, 0, "W1C", 1, 32'h0, 1, 1, 0);
            reset_flag = uvm_reg_field::type_id::create("reset_flag");
            reset_flag.configure(this, 1, 1, "W1C", 1, 32'h0, 1, 1, 0);
            active = uvm_reg_field::type_id::create("active");
            active.configure(this, 1, 2, "RO", 1, 32'h1, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'h8C864F37, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_health_flags)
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

    class watchdog_ctrl_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class watchdog_ctrl_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_err_counters)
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

    class watchdog_ctrl_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_sec_counters)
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

    class watchdog_ctrl_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(watchdog_ctrl_reg_rf_scrub_ctrl)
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

    class watchdog_ctrl_reg_block extends uvm_reg_block;
        `uvm_object_utils(watchdog_ctrl_reg_block)
        rand watchdog_ctrl_reg_wdt_lock wdt_lock;
        rand watchdog_ctrl_reg_wdt_prescale_lock wdt_prescale_lock;
        rand watchdog_ctrl_reg_wdt_ctrl wdt_ctrl;
        rand watchdog_ctrl_reg_wdt_kick wdt_kick;
        rand watchdog_ctrl_reg_wdt_period wdt_period;
        rand watchdog_ctrl_reg_wdt_status wdt_status;
        rand watchdog_ctrl_reg_rf_magic_id rf_magic_id;
        rand watchdog_ctrl_reg_rf_schema_hash rf_schema_hash;
        rand watchdog_ctrl_reg_rf_health_flags rf_health_flags;
        rand watchdog_ctrl_reg_rf_fault_addr rf_fault_addr;
        rand watchdog_ctrl_reg_rf_err_counters rf_err_counters;
        rand watchdog_ctrl_reg_rf_sec_counters rf_sec_counters;
        rand watchdog_ctrl_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "watchdog_ctrl_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            wdt_lock = watchdog_ctrl_reg_wdt_lock::type_id::create("wdt_lock");
            wdt_lock.configure(this);
            wdt_lock.build();
            default_map.add_reg(wdt_lock, 'h0, "RW");
            wdt_prescale_lock = watchdog_ctrl_reg_wdt_prescale_lock::type_id::create("wdt_prescale_lock");
            wdt_prescale_lock.configure(this);
            wdt_prescale_lock.build();
            default_map.add_reg(wdt_prescale_lock, 'h4, "RW");
            wdt_ctrl = watchdog_ctrl_reg_wdt_ctrl::type_id::create("wdt_ctrl");
            wdt_ctrl.configure(this);
            wdt_ctrl.build();
            default_map.add_reg(wdt_ctrl, 'h10, "RW");
            wdt_kick = watchdog_ctrl_reg_wdt_kick::type_id::create("wdt_kick");
            wdt_kick.configure(this);
            wdt_kick.build();
            default_map.add_reg(wdt_kick, 'h14, "WO");
            wdt_period = watchdog_ctrl_reg_wdt_period::type_id::create("wdt_period");
            wdt_period.configure(this);
            wdt_period.build();
            default_map.add_reg(wdt_period, 'h18, "RW");
            wdt_status = watchdog_ctrl_reg_wdt_status::type_id::create("wdt_status");
            wdt_status.configure(this);
            wdt_status.build();
            default_map.add_reg(wdt_status, 'h1C, "RW");
            rf_magic_id = watchdog_ctrl_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = watchdog_ctrl_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = watchdog_ctrl_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = watchdog_ctrl_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = watchdog_ctrl_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = watchdog_ctrl_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = watchdog_ctrl_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : watchdog_ctrl_ral_pkg
