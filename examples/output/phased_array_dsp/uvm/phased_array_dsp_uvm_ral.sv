// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: uvm/phased_array_dsp_uvm_ral.sv | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (phased_array_dsp_ral_pkg)
// Schema Hash: 0xF0BA1CA9 | Data Width: 32 | Endian: Little
// =============================================================================
package phased_array_dsp_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class phased_array_dsp_reg_rf_tx_lock extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_tx_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "RF_TX_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_array_ctrl extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_array_ctrl)
        rand uvm_reg_field tx_en;
        rand uvm_reg_field mode;
        rand uvm_reg_field sync_trig;
        function new(string name = "ARRAY_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            tx_en = uvm_reg_field::type_id::create("tx_en");
            tx_en.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            mode = uvm_reg_field::type_id::create("mode");
            mode.configure(this, 3, 1, "RW", 0, 32'h0, 1, 1, 0);
            sync_trig = uvm_reg_field::type_id::create("sync_trig");
            sync_trig.configure(this, 1, 4, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_tr_power extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_tr_power)
        rand uvm_reg_field lna_en;
        rand uvm_reg_field pa_en;
        function new(string name = "TR_POWER");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            lna_en = uvm_reg_field::type_id::create("lna_en");
            lna_en.configure(this, 4, 0, "RW", 0, 32'hF, 1, 1, 0);
            pa_en = uvm_reg_field::type_id::create("pa_en");
            pa_en.configure(this, 4, 4, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_dac_ctrl extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_dac_ctrl)
        rand uvm_reg_field vbias;
        rand uvm_reg_field vsteer;
        function new(string name = "DAC_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            vbias = uvm_reg_field::type_id::create("vbias");
            vbias.configure(this, 12, 0, "RW", 0, 32'h0, 1, 1, 0);
            vsteer = uvm_reg_field::type_id::create("vsteer");
            vsteer.configure(this, 16, 16, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_temp_sns extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_temp_sns)
        rand uvm_reg_field pa_temp;
        function new(string name = "TEMP_SNS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            pa_temp = uvm_reg_field::type_id::create("pa_temp");
            pa_temp.configure(this, 12, 0, "RW", 0, 32'h800, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch0_phase_gain extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch0_phase_gain)
        rand uvm_reg_field phase_deg;
        rand uvm_reg_field atten_db;
        rand uvm_reg_field active;
        function new(string name = "CH0_PHASE_GAIN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            phase_deg = uvm_reg_field::type_id::create("phase_deg");
            phase_deg.configure(this, 12, 0, "RW", 0, 32'h0, 1, 1, 0);
            atten_db = uvm_reg_field::type_id::create("atten_db");
            atten_db.configure(this, 8, 12, "RW", 0, 32'h0, 1, 1, 0);
            active = uvm_reg_field::type_id::create("active");
            active.configure(this, 1, 20, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch0_rssi extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch0_rssi)
        rand uvm_reg_field rssi_raw;
        function new(string name = "CH0_RSSI");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            rssi_raw = uvm_reg_field::type_id::create("rssi_raw");
            rssi_raw.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch1_phase_gain extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch1_phase_gain)
        rand uvm_reg_field phase_deg;
        rand uvm_reg_field atten_db;
        rand uvm_reg_field active;
        function new(string name = "CH1_PHASE_GAIN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            phase_deg = uvm_reg_field::type_id::create("phase_deg");
            phase_deg.configure(this, 12, 0, "RW", 0, 32'h0, 1, 1, 0);
            atten_db = uvm_reg_field::type_id::create("atten_db");
            atten_db.configure(this, 8, 12, "RW", 0, 32'h0, 1, 1, 0);
            active = uvm_reg_field::type_id::create("active");
            active.configure(this, 1, 20, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch1_rssi extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch1_rssi)
        rand uvm_reg_field rssi_raw;
        function new(string name = "CH1_RSSI");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            rssi_raw = uvm_reg_field::type_id::create("rssi_raw");
            rssi_raw.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch2_phase_gain extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch2_phase_gain)
        rand uvm_reg_field phase_deg;
        rand uvm_reg_field atten_db;
        rand uvm_reg_field active;
        function new(string name = "CH2_PHASE_GAIN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            phase_deg = uvm_reg_field::type_id::create("phase_deg");
            phase_deg.configure(this, 12, 0, "RW", 0, 32'h0, 1, 1, 0);
            atten_db = uvm_reg_field::type_id::create("atten_db");
            atten_db.configure(this, 8, 12, "RW", 0, 32'h0, 1, 1, 0);
            active = uvm_reg_field::type_id::create("active");
            active.configure(this, 1, 20, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch2_rssi extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch2_rssi)
        rand uvm_reg_field rssi_raw;
        function new(string name = "CH2_RSSI");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            rssi_raw = uvm_reg_field::type_id::create("rssi_raw");
            rssi_raw.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch3_phase_gain extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch3_phase_gain)
        rand uvm_reg_field phase_deg;
        rand uvm_reg_field atten_db;
        rand uvm_reg_field active;
        function new(string name = "CH3_PHASE_GAIN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            phase_deg = uvm_reg_field::type_id::create("phase_deg");
            phase_deg.configure(this, 12, 0, "RW", 0, 32'h0, 1, 1, 0);
            atten_db = uvm_reg_field::type_id::create("atten_db");
            atten_db.configure(this, 8, 12, "RW", 0, 32'h0, 1, 1, 0);
            active = uvm_reg_field::type_id::create("active");
            active.configure(this, 1, 20, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_ch3_rssi extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_ch3_rssi)
        rand uvm_reg_field rssi_raw;
        function new(string name = "CH3_RSSI");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            rssi_raw = uvm_reg_field::type_id::create("rssi_raw");
            rssi_raw.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'hF0BA1CA9, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_health_flags)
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

    class phased_array_dsp_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class phased_array_dsp_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_err_counters)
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

    class phased_array_dsp_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_sec_counters)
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

    class phased_array_dsp_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(phased_array_dsp_reg_rf_scrub_ctrl)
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

    class phased_array_dsp_reg_block extends uvm_reg_block;
        `uvm_object_utils(phased_array_dsp_reg_block)
        rand phased_array_dsp_reg_rf_tx_lock rf_tx_lock;
        rand phased_array_dsp_reg_array_ctrl array_ctrl;
        rand phased_array_dsp_reg_tr_power tr_power;
        rand phased_array_dsp_reg_dac_ctrl dac_ctrl;
        rand phased_array_dsp_reg_temp_sns temp_sns;
        rand phased_array_dsp_reg_ch0_phase_gain ch0_phase_gain;
        rand phased_array_dsp_reg_ch0_rssi ch0_rssi;
        rand phased_array_dsp_reg_ch1_phase_gain ch1_phase_gain;
        rand phased_array_dsp_reg_ch1_rssi ch1_rssi;
        rand phased_array_dsp_reg_ch2_phase_gain ch2_phase_gain;
        rand phased_array_dsp_reg_ch2_rssi ch2_rssi;
        rand phased_array_dsp_reg_ch3_phase_gain ch3_phase_gain;
        rand phased_array_dsp_reg_ch3_rssi ch3_rssi;
        rand uvm_mem beam_weight_lut;
        rand phased_array_dsp_reg_rf_magic_id rf_magic_id;
        rand phased_array_dsp_reg_rf_schema_hash rf_schema_hash;
        rand phased_array_dsp_reg_rf_health_flags rf_health_flags;
        rand phased_array_dsp_reg_rf_fault_addr rf_fault_addr;
        rand phased_array_dsp_reg_rf_err_counters rf_err_counters;
        rand phased_array_dsp_reg_rf_sec_counters rf_sec_counters;
        rand phased_array_dsp_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "phased_array_dsp_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            rf_tx_lock = phased_array_dsp_reg_rf_tx_lock::type_id::create("rf_tx_lock");
            rf_tx_lock.configure(this);
            rf_tx_lock.build();
            default_map.add_reg(rf_tx_lock, 'h0, "RW");
            array_ctrl = phased_array_dsp_reg_array_ctrl::type_id::create("array_ctrl");
            array_ctrl.configure(this);
            array_ctrl.build();
            default_map.add_reg(array_ctrl, 'h4, "RW");
            tr_power = phased_array_dsp_reg_tr_power::type_id::create("tr_power");
            tr_power.configure(this);
            tr_power.build();
            default_map.add_reg(tr_power, 'h8, "RW");
            dac_ctrl = phased_array_dsp_reg_dac_ctrl::type_id::create("dac_ctrl");
            dac_ctrl.configure(this);
            dac_ctrl.build();
            default_map.add_reg(dac_ctrl, 'hC, "RW");
            temp_sns = phased_array_dsp_reg_temp_sns::type_id::create("temp_sns");
            temp_sns.configure(this);
            temp_sns.build();
            default_map.add_reg(temp_sns, 'h10, "RW");
            ch0_phase_gain = phased_array_dsp_reg_ch0_phase_gain::type_id::create("ch0_phase_gain");
            ch0_phase_gain.configure(this);
            ch0_phase_gain.build();
            default_map.add_reg(ch0_phase_gain, 'h20, "RW");
            ch0_rssi = phased_array_dsp_reg_ch0_rssi::type_id::create("ch0_rssi");
            ch0_rssi.configure(this);
            ch0_rssi.build();
            default_map.add_reg(ch0_rssi, 'h24, "RO");
            ch1_phase_gain = phased_array_dsp_reg_ch1_phase_gain::type_id::create("ch1_phase_gain");
            ch1_phase_gain.configure(this);
            ch1_phase_gain.build();
            default_map.add_reg(ch1_phase_gain, 'h30, "RW");
            ch1_rssi = phased_array_dsp_reg_ch1_rssi::type_id::create("ch1_rssi");
            ch1_rssi.configure(this);
            ch1_rssi.build();
            default_map.add_reg(ch1_rssi, 'h34, "RO");
            ch2_phase_gain = phased_array_dsp_reg_ch2_phase_gain::type_id::create("ch2_phase_gain");
            ch2_phase_gain.configure(this);
            ch2_phase_gain.build();
            default_map.add_reg(ch2_phase_gain, 'h40, "RW");
            ch2_rssi = phased_array_dsp_reg_ch2_rssi::type_id::create("ch2_rssi");
            ch2_rssi.configure(this);
            ch2_rssi.build();
            default_map.add_reg(ch2_rssi, 'h44, "RO");
            ch3_phase_gain = phased_array_dsp_reg_ch3_phase_gain::type_id::create("ch3_phase_gain");
            ch3_phase_gain.configure(this);
            ch3_phase_gain.build();
            default_map.add_reg(ch3_phase_gain, 'h50, "RW");
            ch3_rssi = phased_array_dsp_reg_ch3_rssi::type_id::create("ch3_rssi");
            ch3_rssi.configure(this);
            ch3_rssi.build();
            default_map.add_reg(ch3_rssi, 'h54, "RO");
            beam_weight_lut = new("BEAM_WEIGHT_LUT", 16, 32, "RW");
            beam_weight_lut.configure(this);
            default_map.add_mem(beam_weight_lut, 'h80, "RW");
            rf_magic_id = phased_array_dsp_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = phased_array_dsp_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = phased_array_dsp_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = phased_array_dsp_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = phased_array_dsp_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = phased_array_dsp_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = phased_array_dsp_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : phased_array_dsp_ral_pkg
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
