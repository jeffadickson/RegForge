// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// RTL Standard: IEEE 1800-2012 Synthesizable | Target: Microchip RTG4
// File: uvm/adc24_ctrl_uvm_ral.sv | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (adc24_ctrl_ral_pkg)
// Schema Hash: 0x905DE9C1 | Data Width: 24 | Endian: Little
// =============================================================================
package adc24_ctrl_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class adc24_ctrl_reg_cal_lock extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_cal_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "CAL_LOCK");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 24, 0, "RW", 0, 24'h0, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_adc_ctrl extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_adc_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field cont;
        rand uvm_reg_field osr;
        rand uvm_reg_field gain;
        function new(string name = "ADC_CTRL");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 24'h1, 1, 1, 0);
            cont = uvm_reg_field::type_id::create("cont");
            cont.configure(this, 1, 1, "RW", 0, 24'h0, 1, 1, 0);
            osr = uvm_reg_field::type_id::create("osr");
            osr.configure(this, 4, 2, "RW", 0, 24'h4, 1, 1, 0);
            gain = uvm_reg_field::type_id::create("gain");
            gain.configure(this, 3, 6, "RW", 0, 24'h2, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_cal_offset_24 extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_cal_offset_24)
        rand uvm_reg_field trim;
        function new(string name = "CAL_OFFSET_24");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            trim = uvm_reg_field::type_id::create("trim");
            trim.configure(this, 24, 0, "RW", 0, 24'h123456, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_cal_scale_24 extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_cal_scale_24)
        rand uvm_reg_field scale;
        function new(string name = "CAL_SCALE_24");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            scale = uvm_reg_field::type_id::create("scale");
            scale.configure(this, 24, 0, "RW", 0, 24'h800000, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_sample_data extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_sample_data)
        rand uvm_reg_field code;
        function new(string name = "SAMPLE_DATA");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            code = uvm_reg_field::type_id::create("code");
            code.configure(this, 24, 0, "RO", 1, 24'h0, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 24, 0, "RO", 0, 24'h464731, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 24, 0, "RO", 0, 24'h5DE9C1, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_rf_health_flags)
        rand uvm_reg_field parity_err;
        rand uvm_reg_field secded_sbe;
        rand uvm_reg_field secded_dbe;
        rand uvm_reg_field tmr_mismatch;
        rand uvm_reg_field lock_violation;
        rand uvm_reg_field shadow_upd_err;
        rand uvm_reg_field shadow_stg_err;
        rand uvm_reg_field bus_decode_err;
        function new(string name = "RF_HEALTH_FLAGS");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            parity_err = uvm_reg_field::type_id::create("parity_err");
            parity_err.configure(this, 1, 0, "W1C", 1, 24'h0, 1, 1, 0);
            secded_sbe = uvm_reg_field::type_id::create("secded_sbe");
            secded_sbe.configure(this, 1, 1, "W1C", 1, 24'h0, 1, 1, 0);
            secded_dbe = uvm_reg_field::type_id::create("secded_dbe");
            secded_dbe.configure(this, 1, 2, "W1C", 1, 24'h0, 1, 1, 0);
            tmr_mismatch = uvm_reg_field::type_id::create("tmr_mismatch");
            tmr_mismatch.configure(this, 1, 3, "W1C", 1, 24'h0, 1, 1, 0);
            lock_violation = uvm_reg_field::type_id::create("lock_violation");
            lock_violation.configure(this, 1, 4, "W1C", 1, 24'h0, 1, 1, 0);
            shadow_upd_err = uvm_reg_field::type_id::create("shadow_upd_err");
            shadow_upd_err.configure(this, 1, 5, "W1C", 1, 24'h0, 1, 1, 0);
            shadow_stg_err = uvm_reg_field::type_id::create("shadow_stg_err");
            shadow_stg_err.configure(this, 1, 6, "W1C", 1, 24'h0, 1, 1, 0);
            bus_decode_err = uvm_reg_field::type_id::create("bus_decode_err");
            bus_decode_err.configure(this, 1, 7, "W1C", 1, 24'h0, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 24'h0, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(adc24_ctrl_reg_rf_scrub_ctrl)
        rand uvm_reg_field scrub_en;
        rand uvm_reg_field scrub_force;
        rand uvm_reg_field scrub_cnt_clr;
        rand uvm_reg_field scrub_cnt;
        function new(string name = "RF_SCRUB_CTRL");
            super.new(name, 24, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            scrub_en = uvm_reg_field::type_id::create("scrub_en");
            scrub_en.configure(this, 1, 0, "RW", 0, 24'h1, 1, 1, 0);
            scrub_force = uvm_reg_field::type_id::create("scrub_force");
            scrub_force.configure(this, 1, 1, "WO", 0, 24'h0, 1, 1, 0);
            scrub_cnt_clr = uvm_reg_field::type_id::create("scrub_cnt_clr");
            scrub_cnt_clr.configure(this, 1, 2, "WO", 0, 24'h0, 1, 1, 0);
            scrub_cnt = uvm_reg_field::type_id::create("scrub_cnt");
            scrub_cnt.configure(this, 8, 8, "RO", 1, 24'h0, 1, 1, 0);
        endfunction
    endclass

    class adc24_ctrl_reg_block extends uvm_reg_block;
        `uvm_object_utils(adc24_ctrl_reg_block)
        rand adc24_ctrl_reg_cal_lock cal_lock;
        rand adc24_ctrl_reg_adc_ctrl adc_ctrl;
        rand adc24_ctrl_reg_cal_offset_24 cal_offset_24;
        rand adc24_ctrl_reg_cal_scale_24 cal_scale_24;
        rand adc24_ctrl_reg_sample_data sample_data;
        rand adc24_ctrl_reg_rf_magic_id rf_magic_id;
        rand adc24_ctrl_reg_rf_schema_hash rf_schema_hash;
        rand adc24_ctrl_reg_rf_health_flags rf_health_flags;
        rand adc24_ctrl_reg_rf_fault_addr rf_fault_addr;
        rand adc24_ctrl_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "adc24_ctrl_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            cal_lock = adc24_ctrl_reg_cal_lock::type_id::create("cal_lock");
            cal_lock.configure(this);
            cal_lock.build();
            default_map.add_reg(cal_lock, 'h0, "RW");
            adc_ctrl = adc24_ctrl_reg_adc_ctrl::type_id::create("adc_ctrl");
            adc_ctrl.configure(this);
            adc_ctrl.build();
            default_map.add_reg(adc_ctrl, 'h4, "RW");
            cal_offset_24 = adc24_ctrl_reg_cal_offset_24::type_id::create("cal_offset_24");
            cal_offset_24.configure(this);
            cal_offset_24.build();
            default_map.add_reg(cal_offset_24, 'h8, "RW");
            cal_scale_24 = adc24_ctrl_reg_cal_scale_24::type_id::create("cal_scale_24");
            cal_scale_24.configure(this);
            cal_scale_24.build();
            default_map.add_reg(cal_scale_24, 'hC, "RW");
            sample_data = adc24_ctrl_reg_sample_data::type_id::create("sample_data");
            sample_data.configure(this);
            sample_data.build();
            default_map.add_reg(sample_data, 'h10, "RO");
            rf_magic_id = adc24_ctrl_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = adc24_ctrl_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = adc24_ctrl_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = adc24_ctrl_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_scrub_ctrl = adc24_ctrl_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h110, "RW");
            lock_model();
        endfunction
    endclass
endpackage : adc24_ctrl_ral_pkg
// -----------------------------------------------------------------------------
// End of Synthesizable Verilog RTL
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
