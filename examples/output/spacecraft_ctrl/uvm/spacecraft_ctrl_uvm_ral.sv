// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (spacecraft_ctrl_ral_pkg)
// Schema Hash: 0x70267F44 | Data Width: 32 | Endian: Little
// =============================================================================
package spacecraft_ctrl_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class spacecraft_ctrl_reg_flight_lock extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_flight_lock)
        rand uvm_reg_field key_or_status;
        function new(string name = "FLIGHT_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            key_or_status = uvm_reg_field::type_id::create("key_or_status");
            key_or_status.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_boot_cfg_lock extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_boot_cfg_lock)
        rand uvm_reg_field unlocked;
        function new(string name = "BOOT_CFG_LOCK");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            unlocked = uvm_reg_field::type_id::create("unlocked");
            unlocked.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_flight_ctrl extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_flight_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field mode;
        rand uvm_reg_field wdt_kick;
        rand uvm_reg_field safe_req;
        rand uvm_reg_field pwm_lim;
        function new(string name = "FLIGHT_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            mode = uvm_reg_field::type_id::create("mode");
            mode.configure(this, 3, 1, "RW", 0, 32'h0, 1, 1, 0);
            wdt_kick = uvm_reg_field::type_id::create("wdt_kick");
            wdt_kick.configure(this, 1, 4, "WO", 0, 32'h0, 1, 1, 0);
            safe_req = uvm_reg_field::type_id::create("safe_req");
            safe_req.configure(this, 1, 5, "W1S", 0, 32'h0, 1, 1, 0);
            pwm_lim = uvm_reg_field::type_id::create("pwm_lim");
            pwm_lim.configure(this, 8, 8, "RW", 0, 32'h80, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_nav_gain extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_nav_gain)
        rand uvm_reg_field kp;
        function new(string name = "NAV_GAIN");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            kp = uvm_reg_field::type_id::create("kp");
            kp.configure(this, 32, 0, "RW", 0, 32'h10000, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_attitude_ref extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_attitude_ref)
        rand uvm_reg_field q0;
        function new(string name = "ATTITUDE_REF");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            q0 = uvm_reg_field::type_id::create("q0");
            q0.configure(this, 32, 0, "RW", 0, 32'h40000000, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_sensor_cfg extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_sensor_cfg)
        rand uvm_reg_field sample_div;
        rand uvm_reg_field filter_en;
        rand uvm_reg_field gain_sel;
        function new(string name = "SENSOR_CFG");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            sample_div = uvm_reg_field::type_id::create("sample_div");
            sample_div.configure(this, 16, 0, "RW", 0, 32'h64, 1, 1, 0);
            filter_en = uvm_reg_field::type_id::create("filter_en");
            filter_en.configure(this, 1, 16, "RW", 0, 32'h1, 1, 1, 0);
            gain_sel = uvm_reg_field::type_id::create("gain_sel");
            gain_sel.configure(this, 3, 17, "RW", 0, 32'h2, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_pyro_arm extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_pyro_arm)
        rand uvm_reg_field arm_code;
        rand uvm_reg_field arm_en;
        function new(string name = "PYRO_ARM");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            arm_code = uvm_reg_field::type_id::create("arm_code");
            arm_code.configure(this, 16, 0, "RW", 0, 32'h0, 1, 1, 0);
            arm_en = uvm_reg_field::type_id::create("arm_en");
            arm_en.configure(this, 1, 16, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_gpio_atomic extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_gpio_atomic)
        rand uvm_reg_field heaters;
        rand uvm_reg_field pwr_rails;
        rand uvm_reg_field leds;
        function new(string name = "GPIO_ATOMIC");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            heaters = uvm_reg_field::type_id::create("heaters");
            heaters.configure(this, 4, 0, "RW", 0, 32'h0, 1, 1, 0);
            pwr_rails = uvm_reg_field::type_id::create("pwr_rails");
            pwr_rails.configure(this, 4, 4, "RW", 0, 32'h3, 1, 1, 0);
            leds = uvm_reg_field::type_id::create("leds");
            leds.configure(this, 4, 8, "RW", 0, 32'h5, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_adc_ctrl extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_adc_ctrl)
        rand uvm_reg_field start;
        rand uvm_reg_field ch_mask;
        rand uvm_reg_field avg_log2;
        function new(string name = "ADC_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            start = uvm_reg_field::type_id::create("start");
            start.configure(this, 1, 0, "RW", 0, 32'h0, 1, 1, 0);
            ch_mask = uvm_reg_field::type_id::create("ch_mask");
            ch_mask.configure(this, 4, 4, "RW", 0, 32'hF, 1, 1, 0);
            avg_log2 = uvm_reg_field::type_id::create("avg_log2");
            avg_log2.configure(this, 4, 8, "RW", 0, 32'h2, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_adc_sample_cnt extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_adc_sample_cnt)
        rand uvm_reg_field count;
        function new(string name = "ADC_SAMPLE_CNT");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            count = uvm_reg_field::type_id::create("count");
            count.configure(this, 16, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_trigger extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_trigger)
        rand uvm_reg_field tx_start;
        rand uvm_reg_field cal_trig;
        function new(string name = "RF_TRIGGER");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            tx_start = uvm_reg_field::type_id::create("tx_start");
            tx_start.configure(this, 1, 0, "WO", 0, 32'h0, 1, 1, 0);
            cal_trig = uvm_reg_field::type_id::create("cal_trig");
            cal_trig.configure(this, 1, 1, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_irq_status extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_irq_status)
        rand uvm_reg_field adc_done;
        rand uvm_reg_field rf_locked;
        rand uvm_reg_field wdt_expire;
        rand uvm_reg_field over_temp;
        function new(string name = "IRQ_STATUS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            adc_done = uvm_reg_field::type_id::create("adc_done");
            adc_done.configure(this, 1, 0, "W1C", 1, 32'h0, 1, 1, 0);
            rf_locked = uvm_reg_field::type_id::create("rf_locked");
            rf_locked.configure(this, 1, 1, "W1C", 1, 32'h0, 1, 1, 0);
            wdt_expire = uvm_reg_field::type_id::create("wdt_expire");
            wdt_expire.configure(this, 1, 2, "W1C", 1, 32'h0, 1, 1, 0);
            over_temp = uvm_reg_field::type_id::create("over_temp");
            over_temp.configure(this, 1, 3, "W1C", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_ch_0_threshold extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_ch_0_threshold)
        rand uvm_reg_field low_lim;
        rand uvm_reg_field high_lim;
        function new(string name = "CH_0_THRESHOLD");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            low_lim = uvm_reg_field::type_id::create("low_lim");
            low_lim.configure(this, 16, 0, "RW", 0, 32'h100, 1, 1, 0);
            high_lim = uvm_reg_field::type_id::create("high_lim");
            high_lim.configure(this, 16, 16, "RW", 0, 32'hFE00, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_ch_1_threshold extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_ch_1_threshold)
        rand uvm_reg_field low_lim;
        rand uvm_reg_field high_lim;
        function new(string name = "CH_1_THRESHOLD");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            low_lim = uvm_reg_field::type_id::create("low_lim");
            low_lim.configure(this, 16, 0, "RW", 0, 32'h100, 1, 1, 0);
            high_lim = uvm_reg_field::type_id::create("high_lim");
            high_lim.configure(this, 16, 16, "RW", 0, 32'hFE00, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_ch_2_threshold extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_ch_2_threshold)
        rand uvm_reg_field low_lim;
        rand uvm_reg_field high_lim;
        function new(string name = "CH_2_THRESHOLD");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            low_lim = uvm_reg_field::type_id::create("low_lim");
            low_lim.configure(this, 16, 0, "RW", 0, 32'h100, 1, 1, 0);
            high_lim = uvm_reg_field::type_id::create("high_lim");
            high_lim.configure(this, 16, 16, "RW", 0, 32'hFE00, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_ch_3_threshold extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_ch_3_threshold)
        rand uvm_reg_field low_lim;
        rand uvm_reg_field high_lim;
        function new(string name = "CH_3_THRESHOLD");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            low_lim = uvm_reg_field::type_id::create("low_lim");
            low_lim.configure(this, 16, 0, "RW", 0, 32'h100, 1, 1, 0);
            high_lim = uvm_reg_field::type_id::create("high_lim");
            high_lim.configure(this, 16, 16, "RW", 0, 32'hFE00, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_telem_fifo extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_telem_fifo)
        rand uvm_reg_field data;
        function new(string name = "TELEM_FIFO");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            data = uvm_reg_field::type_id::create("data");
            data.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_cmd_mbox extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_cmd_mbox)
        rand uvm_reg_field opcode;
        rand uvm_reg_field arg;
        function new(string name = "RF_CMD_MBOX");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            opcode = uvm_reg_field::type_id::create("opcode");
            opcode.configure(this, 8, 0, "RW", 0, 32'h0, 1, 1, 0);
            arg = uvm_reg_field::type_id::create("arg");
            arg.configure(this, 16, 8, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_pkt_hdr extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_pkt_hdr)
        rand uvm_reg_field dst_id;
        rand uvm_reg_field len;
        function new(string name = "RF_PKT_HDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            dst_id = uvm_reg_field::type_id::create("dst_id");
            dst_id.configure(this, 8, 0, "RW", 0, 32'h0, 1, 1, 0);
            len = uvm_reg_field::type_id::create("len");
            len.configure(this, 8, 8, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_pkt_data extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_pkt_data)
        rand uvm_reg_field word;
        function new(string name = "RF_PKT_DATA");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            word = uvm_reg_field::type_id::create("word");
            word.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_pkt_commit extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_pkt_commit)
        rand uvm_reg_field launch_tag;
        function new(string name = "RF_PKT_COMMIT");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            launch_tag = uvm_reg_field::type_id::create("launch_tag");
            launch_tag.configure(this, 16, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'h70267F44, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_health_flags)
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

    class spacecraft_ctrl_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 12, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class spacecraft_ctrl_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_err_counters)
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

    class spacecraft_ctrl_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_sec_counters)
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

    class spacecraft_ctrl_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(spacecraft_ctrl_reg_rf_scrub_ctrl)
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

    class spacecraft_ctrl_reg_block extends uvm_reg_block;
        `uvm_object_utils(spacecraft_ctrl_reg_block)
        rand spacecraft_ctrl_reg_flight_lock flight_lock;
        rand spacecraft_ctrl_reg_boot_cfg_lock boot_cfg_lock;
        rand spacecraft_ctrl_reg_flight_ctrl flight_ctrl;
        rand spacecraft_ctrl_reg_nav_gain nav_gain;
        rand spacecraft_ctrl_reg_attitude_ref attitude_ref;
        rand spacecraft_ctrl_reg_sensor_cfg sensor_cfg;
        rand spacecraft_ctrl_reg_pyro_arm pyro_arm;
        rand spacecraft_ctrl_reg_gpio_atomic gpio_atomic;
        rand spacecraft_ctrl_reg_adc_ctrl adc_ctrl;
        rand spacecraft_ctrl_reg_adc_sample_cnt adc_sample_cnt;
        rand spacecraft_ctrl_reg_rf_trigger rf_trigger;
        rand spacecraft_ctrl_reg_irq_status irq_status;
        rand spacecraft_ctrl_reg_ch_0_threshold ch_0_threshold;
        rand spacecraft_ctrl_reg_ch_1_threshold ch_1_threshold;
        rand spacecraft_ctrl_reg_ch_2_threshold ch_2_threshold;
        rand spacecraft_ctrl_reg_ch_3_threshold ch_3_threshold;
        rand spacecraft_ctrl_reg_telem_fifo telem_fifo;
        rand spacecraft_ctrl_reg_rf_cmd_mbox rf_cmd_mbox;
        rand spacecraft_ctrl_reg_rf_pkt_hdr rf_pkt_hdr;
        rand spacecraft_ctrl_reg_rf_pkt_data rf_pkt_data;
        rand spacecraft_ctrl_reg_rf_pkt_commit rf_pkt_commit;
        rand spacecraft_ctrl_reg_rf_magic_id rf_magic_id;
        rand spacecraft_ctrl_reg_rf_schema_hash rf_schema_hash;
        rand spacecraft_ctrl_reg_rf_health_flags rf_health_flags;
        rand spacecraft_ctrl_reg_rf_fault_addr rf_fault_addr;
        rand spacecraft_ctrl_reg_rf_err_counters rf_err_counters;
        rand spacecraft_ctrl_reg_rf_sec_counters rf_sec_counters;
        rand spacecraft_ctrl_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "spacecraft_ctrl_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            flight_lock = spacecraft_ctrl_reg_flight_lock::type_id::create("flight_lock");
            flight_lock.configure(this);
            flight_lock.build();
            default_map.add_reg(flight_lock, 'h0, "RW");
            boot_cfg_lock = spacecraft_ctrl_reg_boot_cfg_lock::type_id::create("boot_cfg_lock");
            boot_cfg_lock.configure(this);
            boot_cfg_lock.build();
            default_map.add_reg(boot_cfg_lock, 'h4, "RW");
            flight_ctrl = spacecraft_ctrl_reg_flight_ctrl::type_id::create("flight_ctrl");
            flight_ctrl.configure(this);
            flight_ctrl.build();
            default_map.add_reg(flight_ctrl, 'h10, "RW");
            nav_gain = spacecraft_ctrl_reg_nav_gain::type_id::create("nav_gain");
            nav_gain.configure(this);
            nav_gain.build();
            default_map.add_reg(nav_gain, 'h14, "RW");
            attitude_ref = spacecraft_ctrl_reg_attitude_ref::type_id::create("attitude_ref");
            attitude_ref.configure(this);
            attitude_ref.build();
            default_map.add_reg(attitude_ref, 'h18, "RW");
            sensor_cfg = spacecraft_ctrl_reg_sensor_cfg::type_id::create("sensor_cfg");
            sensor_cfg.configure(this);
            sensor_cfg.build();
            default_map.add_reg(sensor_cfg, 'h1C, "RW");
            pyro_arm = spacecraft_ctrl_reg_pyro_arm::type_id::create("pyro_arm");
            pyro_arm.configure(this);
            pyro_arm.build();
            default_map.add_reg(pyro_arm, 'h20, "RW");
            gpio_atomic = spacecraft_ctrl_reg_gpio_atomic::type_id::create("gpio_atomic");
            gpio_atomic.configure(this);
            gpio_atomic.build();
            default_map.add_reg(gpio_atomic, 'h24, "RW");
            adc_ctrl = spacecraft_ctrl_reg_adc_ctrl::type_id::create("adc_ctrl");
            adc_ctrl.configure(this);
            adc_ctrl.build();
            default_map.add_reg(adc_ctrl, 'h30, "RW");
            adc_sample_cnt = spacecraft_ctrl_reg_adc_sample_cnt::type_id::create("adc_sample_cnt");
            adc_sample_cnt.configure(this);
            adc_sample_cnt.build();
            default_map.add_reg(adc_sample_cnt, 'h34, "RO");
            rf_trigger = spacecraft_ctrl_reg_rf_trigger::type_id::create("rf_trigger");
            rf_trigger.configure(this);
            rf_trigger.build();
            default_map.add_reg(rf_trigger, 'h38, "WO");
            irq_status = spacecraft_ctrl_reg_irq_status::type_id::create("irq_status");
            irq_status.configure(this);
            irq_status.build();
            default_map.add_reg(irq_status, 'h3C, "RW");
            ch_0_threshold = spacecraft_ctrl_reg_ch_0_threshold::type_id::create("ch_0_threshold");
            ch_0_threshold.configure(this);
            ch_0_threshold.build();
            default_map.add_reg(ch_0_threshold, 'h40, "RW");
            ch_1_threshold = spacecraft_ctrl_reg_ch_1_threshold::type_id::create("ch_1_threshold");
            ch_1_threshold.configure(this);
            ch_1_threshold.build();
            default_map.add_reg(ch_1_threshold, 'h44, "RW");
            ch_2_threshold = spacecraft_ctrl_reg_ch_2_threshold::type_id::create("ch_2_threshold");
            ch_2_threshold.configure(this);
            ch_2_threshold.build();
            default_map.add_reg(ch_2_threshold, 'h48, "RW");
            ch_3_threshold = spacecraft_ctrl_reg_ch_3_threshold::type_id::create("ch_3_threshold");
            ch_3_threshold.configure(this);
            ch_3_threshold.build();
            default_map.add_reg(ch_3_threshold, 'h4C, "RW");
            telem_fifo = spacecraft_ctrl_reg_telem_fifo::type_id::create("telem_fifo");
            telem_fifo.configure(this);
            telem_fifo.build();
            default_map.add_reg(telem_fifo, 'h50, "RW");
            rf_cmd_mbox = spacecraft_ctrl_reg_rf_cmd_mbox::type_id::create("rf_cmd_mbox");
            rf_cmd_mbox.configure(this);
            rf_cmd_mbox.build();
            default_map.add_reg(rf_cmd_mbox, 'h54, "RW");
            rf_pkt_hdr = spacecraft_ctrl_reg_rf_pkt_hdr::type_id::create("rf_pkt_hdr");
            rf_pkt_hdr.configure(this);
            rf_pkt_hdr.build();
            default_map.add_reg(rf_pkt_hdr, 'h60, "RW");
            rf_pkt_data = spacecraft_ctrl_reg_rf_pkt_data::type_id::create("rf_pkt_data");
            rf_pkt_data.configure(this);
            rf_pkt_data.build();
            default_map.add_reg(rf_pkt_data, 'h64, "RW");
            rf_pkt_commit = spacecraft_ctrl_reg_rf_pkt_commit::type_id::create("rf_pkt_commit");
            rf_pkt_commit.configure(this);
            rf_pkt_commit.build();
            default_map.add_reg(rf_pkt_commit, 'h68, "RW");
            rf_magic_id = spacecraft_ctrl_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = spacecraft_ctrl_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = spacecraft_ctrl_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = spacecraft_ctrl_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = spacecraft_ctrl_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = spacecraft_ctrl_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = spacecraft_ctrl_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : spacecraft_ctrl_ral_pkg
