// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: uvm/v2_telemetry_hub_uvm_ral.sv | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (v2_telemetry_hub_ral_pkg)
// Schema Hash: 0xF450C57F | Data Width: 32 | Endian: Little
// =============================================================================
package v2_telemetry_hub_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class v2_telemetry_hub_reg_arm_lock extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_arm_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "ARM_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_master_ctrl extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_master_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field safe_mode;
        rand uvm_reg_field rate_hz;
        function new(string name = "MASTER_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            safe_mode = uvm_reg_field::type_id::create("safe_mode");
            safe_mode.configure(this, 1, 1, "RW", 0, 32'h1, 1, 1, 0);
            rate_hz = uvm_reg_field::type_id::create("rate_hz");
            rate_hz.configure(this, 8, 8, "RW", 0, 32'h64, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_cal_scale extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_cal_scale)
        rand uvm_reg_field coeff;
        function new(string name = "CAL_SCALE");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            coeff = uvm_reg_field::type_id::create("coeff");
            coeff.configure(this, 32, 0, "RW", 0, 32'h10000, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_ch0_ctrl extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_ch0_ctrl)
        rand uvm_reg_field state;
        rand uvm_reg_field gain;
        function new(string name = "CH0_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            state = uvm_reg_field::type_id::create("state");
            state.configure(this, 2, 0, "RW", 0, 32'h0, 1, 1, 0);
            gain = uvm_reg_field::type_id::create("gain");
            gain.configure(this, 8, 8, "RW", 0, 32'hA, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_ch0_data extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_ch0_data)
        rand uvm_reg_field sample;
        function new(string name = "CH0_DATA");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            sample = uvm_reg_field::type_id::create("sample");
            sample.configure(this, 32, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_ch1_ctrl extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_ch1_ctrl)
        rand uvm_reg_field state;
        rand uvm_reg_field gain;
        function new(string name = "CH1_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            state = uvm_reg_field::type_id::create("state");
            state.configure(this, 2, 0, "RW", 0, 32'h0, 1, 1, 0);
            gain = uvm_reg_field::type_id::create("gain");
            gain.configure(this, 8, 8, "RW", 0, 32'hA, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_ch1_data extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_ch1_data)
        rand uvm_reg_field sample;
        function new(string name = "CH1_DATA");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            sample = uvm_reg_field::type_id::create("sample");
            sample.configure(this, 32, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'hF450C57F, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_health_flags)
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

    class v2_telemetry_hub_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class v2_telemetry_hub_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_err_counters)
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

    class v2_telemetry_hub_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_sec_counters)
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

    class v2_telemetry_hub_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(v2_telemetry_hub_reg_rf_scrub_ctrl)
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

    class v2_telemetry_hub_reg_block extends uvm_reg_block;
        `uvm_object_utils(v2_telemetry_hub_reg_block)
        rand v2_telemetry_hub_reg_arm_lock arm_lock;
        rand v2_telemetry_hub_reg_master_ctrl master_ctrl;
        rand v2_telemetry_hub_reg_cal_scale cal_scale;
        rand v2_telemetry_hub_reg_ch0_ctrl ch0_ctrl;
        rand v2_telemetry_hub_reg_ch0_data ch0_data;
        rand v2_telemetry_hub_reg_ch1_ctrl ch1_ctrl;
        rand v2_telemetry_hub_reg_ch1_data ch1_data;
        rand v2_telemetry_hub_reg_rf_magic_id rf_magic_id;
        rand v2_telemetry_hub_reg_rf_schema_hash rf_schema_hash;
        rand v2_telemetry_hub_reg_rf_health_flags rf_health_flags;
        rand v2_telemetry_hub_reg_rf_fault_addr rf_fault_addr;
        rand v2_telemetry_hub_reg_rf_err_counters rf_err_counters;
        rand v2_telemetry_hub_reg_rf_sec_counters rf_sec_counters;
        rand v2_telemetry_hub_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "v2_telemetry_hub_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            arm_lock = v2_telemetry_hub_reg_arm_lock::type_id::create("arm_lock");
            arm_lock.configure(this);
            arm_lock.build();
            default_map.add_reg(arm_lock, 'h0, "RW");
            master_ctrl = v2_telemetry_hub_reg_master_ctrl::type_id::create("master_ctrl");
            master_ctrl.configure(this);
            master_ctrl.build();
            default_map.add_reg(master_ctrl, 'h4, "RW");
            cal_scale = v2_telemetry_hub_reg_cal_scale::type_id::create("cal_scale");
            cal_scale.configure(this);
            cal_scale.build();
            default_map.add_reg(cal_scale, 'h8, "RW");
            ch0_ctrl = v2_telemetry_hub_reg_ch0_ctrl::type_id::create("ch0_ctrl");
            ch0_ctrl.configure(this);
            ch0_ctrl.build();
            default_map.add_reg(ch0_ctrl, 'h40, "RW");
            ch0_data = v2_telemetry_hub_reg_ch0_data::type_id::create("ch0_data");
            ch0_data.configure(this);
            ch0_data.build();
            default_map.add_reg(ch0_data, 'h44, "RO");
            ch1_ctrl = v2_telemetry_hub_reg_ch1_ctrl::type_id::create("ch1_ctrl");
            ch1_ctrl.configure(this);
            ch1_ctrl.build();
            default_map.add_reg(ch1_ctrl, 'h50, "RW");
            ch1_data = v2_telemetry_hub_reg_ch1_data::type_id::create("ch1_data");
            ch1_data.configure(this);
            ch1_data.build();
            default_map.add_reg(ch1_data, 'h54, "RO");
            rf_magic_id = v2_telemetry_hub_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = v2_telemetry_hub_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = v2_telemetry_hub_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = v2_telemetry_hub_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = v2_telemetry_hub_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = v2_telemetry_hub_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = v2_telemetry_hub_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : v2_telemetry_hub_ral_pkg
