// =============================================================================
// RegForge Auto-Generated IEEE 1800 UVM Register Abstraction Layer (io_hub_ral_pkg)
// Schema Hash: 0x2078FE33 | Data Width: 32 | Endian: Little
// =============================================================================
package io_hub_ral_pkg;
    import uvm_pkg::*;
    `include "uvm_macros.svh"

    class io_hub_reg_hub_ctrl extends uvm_reg;
        `uvm_object_utils(io_hub_reg_hub_ctrl)
        rand uvm_reg_field enable;
        rand uvm_reg_field loopback;
        rand uvm_reg_field go;
        function new(string name = "HUB_CTRL");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
            loopback = uvm_reg_field::type_id::create("loopback");
            loopback.configure(this, 1, 1, "RW", 0, 32'h0, 1, 1, 0);
            go = uvm_reg_field::type_id::create("go");
            go.configure(this, 1, 2, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_cmd_fifo extends uvm_reg;
        `uvm_object_utils(io_hub_reg_cmd_fifo)
        rand uvm_reg_field data;
        function new(string name = "CMD_FIFO");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            data = uvm_reg_field::type_id::create("data");
            data.configure(this, 32, 0, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_resp_fifo extends uvm_reg;
        `uvm_object_utils(io_hub_reg_resp_fifo)
        rand uvm_reg_field data;
        function new(string name = "RESP_FIFO");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            data = uvm_reg_field::type_id::create("data");
            data.configure(this, 32, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_stream_fifo extends uvm_reg;
        `uvm_object_utils(io_hub_reg_stream_fifo)
        rand uvm_reg_field data;
        function new(string name = "STREAM_FIFO");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            data = uvm_reg_field::type_id::create("data");
            data.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_pkt_counter extends uvm_reg;
        `uvm_object_utils(io_hub_reg_pkt_counter)
        rand uvm_reg_field count;
        function new(string name = "PKT_COUNTER");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            count = uvm_reg_field::type_id::create("count");
            count.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_hub_ctrl_alias extends uvm_reg;
        `uvm_object_utils(io_hub_reg_hub_ctrl_alias)
        rand uvm_reg_field enable;
        rand uvm_reg_field loopback;
        rand uvm_reg_field go;
        function new(string name = "HUB_CTRL_ALIAS");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            enable = uvm_reg_field::type_id::create("enable");
            enable.configure(this, 1, 0, "RW", 0, 32'h1, 1, 1, 0);
            loopback = uvm_reg_field::type_id::create("loopback");
            loopback.configure(this, 1, 1, "RW", 0, 32'h0, 1, 1, 0);
            go = uvm_reg_field::type_id::create("go");
            go.configure(this, 1, 2, "WO", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_aes_key_128_w0 extends uvm_reg;
        `uvm_object_utils(io_hub_reg_aes_key_128_w0)
        rand uvm_reg_field word0;
        function new(string name = "AES_KEY_128_W0");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            word0 = uvm_reg_field::type_id::create("word0");
            word0.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_aes_key_128_w1 extends uvm_reg;
        `uvm_object_utils(io_hub_reg_aes_key_128_w1)
        rand uvm_reg_field word1;
        function new(string name = "AES_KEY_128_W1");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            word1 = uvm_reg_field::type_id::create("word1");
            word1.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_aes_key_128_w2 extends uvm_reg;
        `uvm_object_utils(io_hub_reg_aes_key_128_w2)
        rand uvm_reg_field word2;
        function new(string name = "AES_KEY_128_W2");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            word2 = uvm_reg_field::type_id::create("word2");
            word2.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_aes_key_128_w3 extends uvm_reg;
        `uvm_object_utils(io_hub_reg_aes_key_128_w3)
        rand uvm_reg_field word3;
        function new(string name = "AES_KEY_128_W3");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            word3 = uvm_reg_field::type_id::create("word3");
            word3.configure(this, 32, 0, "RW", 0, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_rf_magic_id extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_magic_id)
        rand uvm_reg_field magic;
        function new(string name = "RF_MAGIC_ID");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            magic = uvm_reg_field::type_id::create("magic");
            magic.configure(this, 32, 0, "RO", 0, 32'h52464731, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_rf_schema_hash extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_schema_hash)
        rand uvm_reg_field hash;
        function new(string name = "RF_SCHEMA_HASH");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            hash = uvm_reg_field::type_id::create("hash");
            hash.configure(this, 32, 0, "RO", 0, 32'h2078FE33, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_rf_health_flags extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_health_flags)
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

    class io_hub_reg_rf_fault_addr extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_fault_addr)
        rand uvm_reg_field addr;
        function new(string name = "RF_FAULT_ADDR");
            super.new(name, 32, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            addr = uvm_reg_field::type_id::create("addr");
            addr.configure(this, 10, 0, "RO", 1, 32'h0, 1, 1, 0);
        endfunction
    endclass

    class io_hub_reg_rf_err_counters extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_err_counters)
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

    class io_hub_reg_rf_sec_counters extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_sec_counters)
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

    class io_hub_reg_rf_scrub_ctrl extends uvm_reg;
        `uvm_object_utils(io_hub_reg_rf_scrub_ctrl)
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

    class io_hub_reg_block extends uvm_reg_block;
        `uvm_object_utils(io_hub_reg_block)
        rand io_hub_reg_hub_ctrl hub_ctrl;
        rand io_hub_reg_cmd_fifo cmd_fifo;
        rand io_hub_reg_resp_fifo resp_fifo;
        rand io_hub_reg_stream_fifo stream_fifo;
        rand uvm_mem wave_ram;
        rand io_hub_reg_pkt_counter pkt_counter;
        rand io_hub_reg_hub_ctrl_alias hub_ctrl_alias;
        rand io_hub_reg_aes_key_128_w0 aes_key_128_w0;
        rand io_hub_reg_aes_key_128_w1 aes_key_128_w1;
        rand io_hub_reg_aes_key_128_w2 aes_key_128_w2;
        rand io_hub_reg_aes_key_128_w3 aes_key_128_w3;
        rand io_hub_reg_rf_magic_id rf_magic_id;
        rand io_hub_reg_rf_schema_hash rf_schema_hash;
        rand io_hub_reg_rf_health_flags rf_health_flags;
        rand io_hub_reg_rf_fault_addr rf_fault_addr;
        rand io_hub_reg_rf_err_counters rf_err_counters;
        rand io_hub_reg_rf_sec_counters rf_sec_counters;
        rand io_hub_reg_rf_scrub_ctrl rf_scrub_ctrl;
        uvm_reg_map default_map;

        function new(string name = "io_hub_reg_block");
            super.new(name, UVM_NO_COVERAGE);
        endfunction
        virtual function void build();
            default_map = create_map("default_map", 'h0, 4, UVM_LITTLE_ENDIAN);
            hub_ctrl = io_hub_reg_hub_ctrl::type_id::create("hub_ctrl");
            hub_ctrl.configure(this);
            hub_ctrl.build();
            default_map.add_reg(hub_ctrl, 'h0, "RW");
            cmd_fifo = io_hub_reg_cmd_fifo::type_id::create("cmd_fifo");
            cmd_fifo.configure(this);
            cmd_fifo.build();
            default_map.add_reg(cmd_fifo, 'h4, "WO");
            resp_fifo = io_hub_reg_resp_fifo::type_id::create("resp_fifo");
            resp_fifo.configure(this);
            resp_fifo.build();
            default_map.add_reg(resp_fifo, 'h8, "RO");
            stream_fifo = io_hub_reg_stream_fifo::type_id::create("stream_fifo");
            stream_fifo.configure(this);
            stream_fifo.build();
            default_map.add_reg(stream_fifo, 'hC, "RW");
            wave_ram = new("WAVE_RAM", 16, 32, "RW");
            wave_ram.configure(this);
            default_map.add_mem(wave_ram, 'h40, "RW");
            pkt_counter = io_hub_reg_pkt_counter::type_id::create("pkt_counter");
            pkt_counter.configure(this);
            pkt_counter.build();
            default_map.add_reg(pkt_counter, 'h80, "RW");
            hub_ctrl_alias = io_hub_reg_hub_ctrl_alias::type_id::create("hub_ctrl_alias");
            hub_ctrl_alias.configure(this);
            hub_ctrl_alias.build();
            default_map.add_reg(hub_ctrl_alias, 'h84, "RW");
            aes_key_128_w0 = io_hub_reg_aes_key_128_w0::type_id::create("aes_key_128_w0");
            aes_key_128_w0.configure(this);
            aes_key_128_w0.build();
            default_map.add_reg(aes_key_128_w0, 'h90, "RW");
            aes_key_128_w1 = io_hub_reg_aes_key_128_w1::type_id::create("aes_key_128_w1");
            aes_key_128_w1.configure(this);
            aes_key_128_w1.build();
            default_map.add_reg(aes_key_128_w1, 'h94, "RW");
            aes_key_128_w2 = io_hub_reg_aes_key_128_w2::type_id::create("aes_key_128_w2");
            aes_key_128_w2.configure(this);
            aes_key_128_w2.build();
            default_map.add_reg(aes_key_128_w2, 'h98, "RW");
            aes_key_128_w3 = io_hub_reg_aes_key_128_w3::type_id::create("aes_key_128_w3");
            aes_key_128_w3.configure(this);
            aes_key_128_w3.build();
            default_map.add_reg(aes_key_128_w3, 'h9C, "RW");
            rf_magic_id = io_hub_reg_rf_magic_id::type_id::create("rf_magic_id");
            rf_magic_id.configure(this);
            rf_magic_id.build();
            default_map.add_reg(rf_magic_id, 'h100, "RO");
            rf_schema_hash = io_hub_reg_rf_schema_hash::type_id::create("rf_schema_hash");
            rf_schema_hash.configure(this);
            rf_schema_hash.build();
            default_map.add_reg(rf_schema_hash, 'h104, "RO");
            rf_health_flags = io_hub_reg_rf_health_flags::type_id::create("rf_health_flags");
            rf_health_flags.configure(this);
            rf_health_flags.build();
            default_map.add_reg(rf_health_flags, 'h108, "RW");
            rf_fault_addr = io_hub_reg_rf_fault_addr::type_id::create("rf_fault_addr");
            rf_fault_addr.configure(this);
            rf_fault_addr.build();
            default_map.add_reg(rf_fault_addr, 'h10C, "RO");
            rf_err_counters = io_hub_reg_rf_err_counters::type_id::create("rf_err_counters");
            rf_err_counters.configure(this);
            rf_err_counters.build();
            default_map.add_reg(rf_err_counters, 'h110, "RO");
            rf_sec_counters = io_hub_reg_rf_sec_counters::type_id::create("rf_sec_counters");
            rf_sec_counters.configure(this);
            rf_sec_counters.build();
            default_map.add_reg(rf_sec_counters, 'h114, "RO");
            rf_scrub_ctrl = io_hub_reg_rf_scrub_ctrl::type_id::create("rf_scrub_ctrl");
            rf_scrub_ctrl.configure(this);
            rf_scrub_ctrl.build();
            default_map.add_reg(rf_scrub_ctrl, 'h118, "RW");
            lock_model();
        endfunction
    endclass
endpackage : io_hub_ral_pkg
