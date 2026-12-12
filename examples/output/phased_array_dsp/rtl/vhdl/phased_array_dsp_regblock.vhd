-- -----------------------------------------------------------------------------
-- CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
-- Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
-- SPDX-License-Identifier: MIT
-- Author: RF FPGA Architecture Team
-- Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
-- File: rtl/vhdl/phased_array_dsp_regblock.vhd | Block: phased_array_dsp v1.0.0 | Schema: 0xF7498B30
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: phased_array_dsp_regblock
-- Version: 1.0.0 | Schema Hash: 0xF7498B30
-- Addr Width: 10 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity phased_array_dsp_regblock is
    port (
        clk              : in  std_logic;
        rst_n            : in  std_logic;
        req_valid        : in  std_logic;
        req_ready        : out std_logic;
        req_write        : in  std_logic;
        req_addr         : in  std_logic_vector(9 downto 0);
        req_wdata        : in  std_logic_vector(31 downto 0);
        req_wstrb        : in  std_logic_vector(3 downto 0);
        resp_valid       : out std_logic;
        resp_rdata       : out std_logic_vector(31 downto 0);
        resp_err         : out std_logic;
        irq_fault_o      : out std_logic;
        irq_o            : out std_logic;
        array_ctrl_tx_en_o : out std_logic;
        array_ctrl_mode_o : out std_logic_vector(2 downto 0);
        array_ctrl_sync_trig_pulse_o : out std_logic;
        tr_power_lna_en_o : out std_logic_vector(3 downto 0);
        tr_power_pa_en_o : out std_logic_vector(3 downto 0);
        dac_ctrl_vbias_o : out std_logic_vector(11 downto 0);
        dac_ctrl_vsteer_o : out std_logic_vector(15 downto 0);
        temp_sns_pa_temp_o : out std_logic_vector(11 downto 0);
        ch0_phase_gain_phase_deg_o : out std_logic_vector(11 downto 0);
        ch0_phase_gain_atten_db_o : out std_logic_vector(7 downto 0);
        ch0_phase_gain_active_o : out std_logic;
        ch0_rssi_rssi_raw_i : in  std_logic_vector(15 downto 0);
        ch1_phase_gain_phase_deg_o : out std_logic_vector(11 downto 0);
        ch1_phase_gain_atten_db_o : out std_logic_vector(7 downto 0);
        ch1_phase_gain_active_o : out std_logic;
        ch1_rssi_rssi_raw_i : in  std_logic_vector(15 downto 0);
        ch2_phase_gain_phase_deg_o : out std_logic_vector(11 downto 0);
        ch2_phase_gain_atten_db_o : out std_logic_vector(7 downto 0);
        ch2_phase_gain_active_o : out std_logic;
        ch2_rssi_rssi_raw_i : in  std_logic_vector(15 downto 0);
        ch3_phase_gain_phase_deg_o : out std_logic_vector(11 downto 0);
        ch3_phase_gain_atten_db_o : out std_logic_vector(7 downto 0);
        ch3_phase_gain_active_o : out std_logic;
        ch3_rssi_rssi_raw_i : in  std_logic_vector(15 downto 0);
        mem_beam_weight_lut_en_o    : out std_logic;
        mem_beam_weight_lut_we_o    : out std_logic;
        mem_beam_weight_lut_addr_o  : out std_logic_vector(3 downto 0);
        mem_beam_weight_lut_wdata_o : out std_logic_vector(31 downto 0);
        mem_beam_weight_lut_rdata_i : in  std_logic_vector(31 downto 0)
    );
end entity phased_array_dsp_regblock;

architecture rtl of phased_array_dsp_regblock is
    attribute syn_preserve : boolean;
    attribute dont_touch   : string;

    function xor_reduce(v : std_logic_vector) return std_logic is
        variable acc : std_logic := '0';
    begin
        for i in v'range loop acc := acc xor v(i); end loop;
        return acc;
    end function;

    signal wdata_int      : std_logic_vector(31 downto 0);
    signal wstrb_int      : std_logic_vector(3 downto 0);
    signal wmask          : std_logic_vector(31 downto 0);
    signal bus_wr, bus_rd : std_logic;
    signal health_flags_r : std_logic_vector(7 downto 0) := (others => '0');
    signal fault_addr_r   : std_logic_vector(9 downto 0) := (others => '0');

    signal lk_rf_tx_lock_unlocked : std_logic;
    signal lk_rf_tx_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_rf_tx_lock_viol     : std_logic := '0';
    signal reg_array_ctrl_a, reg_array_ctrl_b, reg_array_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_array_ctrl_a, reg_array_ctrl_b, reg_array_ctrl_c : signal is true;
    attribute dont_touch   of reg_array_ctrl_a, reg_array_ctrl_b, reg_array_ctrl_c : signal is "true";
    signal reg_array_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_array_ctrl_err : std_logic;
    signal pulse_array_ctrl_sync_trig : std_logic_vector(0 downto 0) := (others => '0');
    signal reg_tr_power_q   : std_logic_vector(31 downto 0);
    signal reg_dac_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_temp_sns_q   : std_logic_vector(31 downto 0);
    signal reg_ch0_phase_gain_q   : std_logic_vector(31 downto 0);
    signal reg_ch0_rssi_q   : std_logic_vector(31 downto 0);
    signal reg_ch1_phase_gain_q   : std_logic_vector(31 downto 0);
    signal reg_ch1_rssi_q   : std_logic_vector(31 downto 0);
    signal reg_ch2_phase_gain_q   : std_logic_vector(31 downto 0);
    signal reg_ch2_rssi_q   : std_logic_vector(31 downto 0);
    signal reg_ch3_phase_gain_q   : std_logic_vector(31 downto 0);
    signal reg_ch3_rssi_q   : std_logic_vector(31 downto 0);
    signal mem_beam_weight_lut_hit : std_logic;
begin
    req_ready <= '1';
    bus_wr    <= req_valid and req_write;
    bus_rd    <= req_valid and (not req_write);
    wdata_int <= req_wdata;
    wstrb_int <= req_wstrb;
    wmask(7 downto 0) <= (others => wstrb_int(0));
    wmask(15 downto 8) <= (others => wstrb_int(1));
    wmask(23 downto 16) <= (others => wstrb_int(2));
    wmask(31 downto 24) <= (others => wstrb_int(3));

    lk_rf_tx_lock_unlocked <= '1' when lk_rf_tx_lock_step = to_unsigned(3, 4) else '0';
    -- Register ARRAY_CTRL @ 0x4 (reset=0x0)
    -- +--------+-----------+-------+-------+
    -- | [31:5] |    [4]    | [3:1] |  [0]  |
    -- +--------+-----------+-------+-------+
    -- |  rsvd  | SYNC_TRIG | MODE  | TX_EN |
    -- |   --   |    W1P    |  RW   |  RW   |
    -- +--------+-----------+-------+-------+
    reg_array_ctrl_q   <= (reg_array_ctrl_a and reg_array_ctrl_b) or (reg_array_ctrl_b and reg_array_ctrl_c) or (reg_array_ctrl_a and reg_array_ctrl_c);
    reg_array_ctrl_err <= '1' when (reg_array_ctrl_a /= reg_array_ctrl_b) or (reg_array_ctrl_b /= reg_array_ctrl_c) else '0';
    array_ctrl_tx_en_o <= reg_array_ctrl_q(0);
    array_ctrl_mode_o <= reg_array_ctrl_q(3 downto 1);
    array_ctrl_sync_trig_pulse_o <= pulse_array_ctrl_sync_trig(0);
    -- Register TR_POWER @ 0x8 (reset=0xF)
    -- +--------+-------+--------+
    -- | [31:8] | [7:4] | [3:0]  |
    -- +--------+-------+--------+
    -- |  rsvd  | PA_EN | LNA_EN |
    -- |   --   |  RW   |   RW   |
    -- +--------+-------+--------+
    tr_power_lna_en_o <= reg_tr_power_q(3 downto 0);
    tr_power_pa_en_o <= reg_tr_power_q(7 downto 4);
    -- Register DAC_CTRL @ 0xC (reset=0x0)
    -- +-------------+---------+------------+
    -- |   [31:16]   | [15:12] |   [11:0]   |
    -- +-------------+---------+------------+
    -- |   VSTEER    |  rsvd   |   VBIAS    |
    -- | RW -10..10V |   --    | RW 0..3.3V |
    -- +-------------+---------+------------+
    dac_ctrl_vbias_o <= reg_dac_ctrl_q(11 downto 0);
    dac_ctrl_vsteer_o <= reg_dac_ctrl_q(31 downto 16);
    -- Register TEMP_SNS @ 0x10 (reset=0x800)
    -- +---------+--------------+
    -- | [31:12] |    [11:0]    |
    -- +---------+--------------+
    -- |  rsvd   |   PA_TEMP    |
    -- |   --    | RW -40..125C |
    -- +---------+--------------+
    temp_sns_pa_temp_o <= reg_temp_sns_q(11 downto 0);
    -- Register CH0_PHASE_GAIN @ 0x20 (reset=0x0)
    -- +---------+--------+--------------+--------------+
    -- | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
    -- +---------+--------+--------------+--------------+
    -- |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
    -- |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
    -- +---------+--------+--------------+--------------+
    ch0_phase_gain_phase_deg_o <= reg_ch0_phase_gain_q(11 downto 0);
    ch0_phase_gain_atten_db_o <= reg_ch0_phase_gain_q(19 downto 12);
    ch0_phase_gain_active_o <= reg_ch0_phase_gain_q(20);
    -- Register CH0_RSSI @ 0x24 (reset=0x0)
    -- +---------+----------------+
    -- | [31:16] |     [15:0]     |
    -- +---------+----------------+
    -- |  rsvd   |    RSSI_RAW    |
    -- |   --    | RO 0..655.4dBm |
    -- +---------+----------------+
    -- Register CH1_PHASE_GAIN @ 0x30 (reset=0x0)
    -- +---------+--------+--------------+--------------+
    -- | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
    -- +---------+--------+--------------+--------------+
    -- |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
    -- |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
    -- +---------+--------+--------------+--------------+
    ch1_phase_gain_phase_deg_o <= reg_ch1_phase_gain_q(11 downto 0);
    ch1_phase_gain_atten_db_o <= reg_ch1_phase_gain_q(19 downto 12);
    ch1_phase_gain_active_o <= reg_ch1_phase_gain_q(20);
    -- Register CH1_RSSI @ 0x34 (reset=0x0)
    -- +---------+----------------+
    -- | [31:16] |     [15:0]     |
    -- +---------+----------------+
    -- |  rsvd   |    RSSI_RAW    |
    -- |   --    | RO 0..655.4dBm |
    -- +---------+----------------+
    -- Register CH2_PHASE_GAIN @ 0x40 (reset=0x0)
    -- +---------+--------+--------------+--------------+
    -- | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
    -- +---------+--------+--------------+--------------+
    -- |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
    -- |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
    -- +---------+--------+--------------+--------------+
    ch2_phase_gain_phase_deg_o <= reg_ch2_phase_gain_q(11 downto 0);
    ch2_phase_gain_atten_db_o <= reg_ch2_phase_gain_q(19 downto 12);
    ch2_phase_gain_active_o <= reg_ch2_phase_gain_q(20);
    -- Register CH2_RSSI @ 0x44 (reset=0x0)
    -- +---------+----------------+
    -- | [31:16] |     [15:0]     |
    -- +---------+----------------+
    -- |  rsvd   |    RSSI_RAW    |
    -- |   --    | RO 0..655.4dBm |
    -- +---------+----------------+
    -- Register CH3_PHASE_GAIN @ 0x50 (reset=0x0)
    -- +---------+--------+--------------+--------------+
    -- | [31:21] |  [20]  |   [19:12]    |    [11:0]    |
    -- +---------+--------+--------------+--------------+
    -- |  rsvd   | ACTIVE |   ATTEN_DB   |  PHASE_DEG   |
    -- |   --    |   RW   | RW 0..63.5dB | RW 0..360deg |
    -- +---------+--------+--------------+--------------+
    ch3_phase_gain_phase_deg_o <= reg_ch3_phase_gain_q(11 downto 0);
    ch3_phase_gain_atten_db_o <= reg_ch3_phase_gain_q(19 downto 12);
    ch3_phase_gain_active_o <= reg_ch3_phase_gain_q(20);
    -- Register CH3_RSSI @ 0x54 (reset=0x0)
    -- +---------+----------------+
    -- | [31:16] |     [15:0]     |
    -- +---------+----------------+
    -- |  rsvd   |    RSSI_RAW    |
    -- |   --    | RO 0..655.4dBm |
    -- +---------+----------------+
    -- Register BEAM_WEIGHT_LUT @ 0x80 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   RW   |
    -- +--------+
    mem_beam_weight_lut_hit <= '1' when req_valid = '1' and unsigned(req_addr) >= to_unsigned(128, 10) and unsigned(req_addr) < to_unsigned(192, 10) else '0';
    mem_beam_weight_lut_en_o <= mem_beam_weight_lut_hit and ((not req_write) or std_logic'('1'));
    mem_beam_weight_lut_we_o <= mem_beam_weight_lut_hit and req_write and std_logic'('1');
    mem_beam_weight_lut_addr_o <= std_logic_vector(resize(shift_right(unsigned(req_addr) - to_unsigned(128, 10), 2), 4));
    mem_beam_weight_lut_wdata_o <= wdata_int;

    p_regs : process(clk, rst_n)
        variable v_next  : std_logic_vector(31 downto 0);
        variable v_rdata : std_logic_vector(31 downto 0);
        variable v_err   : std_logic;
        variable v_matched : boolean;
    begin
        if rst_n = '0' then
            resp_valid     <= '0';
            resp_rdata     <= (others => '0');
            resp_err       <= '0';
            health_flags_r <= (others => '0');
            fault_addr_r   <= (others => '0');
            lk_rf_tx_lock_step <= (others => '0');
            lk_rf_tx_lock_viol <= '0';
            reg_array_ctrl_a <= "00000000000000000000000000000000"; reg_array_ctrl_b <= "00000000000000000000000000000000"; reg_array_ctrl_c <= "00000000000000000000000000000000";
            pulse_array_ctrl_sync_trig <= (others => '0');
            reg_tr_power_q <= "00000000000000000000000000001111";
            reg_dac_ctrl_q <= "00000000000000000000000000000000";
            reg_temp_sns_q <= "00000000000000000000100000000000";
            reg_ch0_phase_gain_q <= "00000000000000000000000000000000";
            reg_ch0_rssi_q <= "00000000000000000000000000000000";
            reg_ch1_phase_gain_q <= "00000000000000000000000000000000";
            reg_ch1_rssi_q <= "00000000000000000000000000000000";
            reg_ch2_phase_gain_q <= "00000000000000000000000000000000";
            reg_ch2_rssi_q <= "00000000000000000000000000000000";
            reg_ch3_phase_gain_q <= "00000000000000000000000000000000";
            reg_ch3_rssi_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_rf_tx_lock_viol <= '0';
            reg_array_ctrl_a <= reg_array_ctrl_q; reg_array_ctrl_b <= reg_array_ctrl_q; reg_array_ctrl_c <= reg_array_ctrl_q;
            pulse_array_ctrl_sync_trig <= (others => '0');
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_rf_tx_lock_step, 32), 1));
                    v_rdata(0) := lk_rf_tx_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_rf_tx_lock_step = to_unsigned(0, 4) and wdata_int(7 downto 0) = "01010010" then lk_rf_tx_lock_step <= to_unsigned(1, 4);
                        elsif lk_rf_tx_lock_step = to_unsigned(1, 4) and wdata_int(7 downto 0) = "01000100" then lk_rf_tx_lock_step <= to_unsigned(2, 4);
                        elsif lk_rf_tx_lock_step = to_unsigned(2, 4) and wdata_int(7 downto 0) = "01010010" then lk_rf_tx_lock_step <= to_unsigned(3, 4);
                        else lk_rf_tx_lock_step <= (others => '0'); v_err := '1'; lk_rf_tx_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    v_rdata := reg_array_ctrl_q;
                    if bus_wr = '1' then
                        if lk_rf_tx_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_array_ctrl_q;
                            v_next := (reg_array_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000011111") or (reg_array_ctrl_q and "11111111111111111111111111100000");
                            reg_array_ctrl_a <= v_next; reg_array_ctrl_b <= v_next; reg_array_ctrl_c <= v_next;
                            pulse_array_ctrl_sync_trig <= wdata_int(4 downto 4);
                            lk_rf_tx_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 10) then
                    v_matched := true;
                    v_rdata := reg_tr_power_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_tr_power_q;
                            for bit_index in 0 to 15 loop
                                if wmask(bit_index) = '1' and wmask(bit_index + 16) = '1' and wdata_int(bit_index + 16) = '1' then
                                    v_next(bit_index) := wdata_int(bit_index);
                                end if;
                            end loop;
                            v_next := (v_next and "00000000000000000000000011111111") or (reg_tr_power_q and "11111111111111111111111100000000");
                            reg_tr_power_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 10) then
                    v_matched := true;
                    v_rdata := reg_dac_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_dac_ctrl_q;
                            v_next := (reg_dac_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111110000111111111111") or (reg_dac_ctrl_q and "00000000000000001111000000000000");
                            reg_dac_ctrl_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(16, 10) then
                    v_matched := true;
                    v_rdata := reg_temp_sns_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_temp_sns_q;
                            v_next := (reg_temp_sns_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000111111111111") or (reg_temp_sns_q and "11111111111111111111000000000000");
                            reg_temp_sns_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(32, 10) then
                    v_matched := true;
                    v_rdata := reg_ch0_phase_gain_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch0_phase_gain_q;
                            v_next := (reg_ch0_phase_gain_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000111111111111111111111") or (reg_ch0_phase_gain_q and "11111111111000000000000000000000");
                            reg_ch0_phase_gain_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(36, 10) then
                    v_matched := true;
                    v_rdata := reg_ch0_rssi_q;
                    v_rdata(15 downto 0) := ch0_rssi_rssi_raw_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(48, 10) then
                    v_matched := true;
                    v_rdata := reg_ch1_phase_gain_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch1_phase_gain_q;
                            v_next := (reg_ch1_phase_gain_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000111111111111111111111") or (reg_ch1_phase_gain_q and "11111111111000000000000000000000");
                            reg_ch1_phase_gain_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(52, 10) then
                    v_matched := true;
                    v_rdata := reg_ch1_rssi_q;
                    v_rdata(15 downto 0) := ch1_rssi_rssi_raw_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(64, 10) then
                    v_matched := true;
                    v_rdata := reg_ch2_phase_gain_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch2_phase_gain_q;
                            v_next := (reg_ch2_phase_gain_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000111111111111111111111") or (reg_ch2_phase_gain_q and "11111111111000000000000000000000");
                            reg_ch2_phase_gain_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(68, 10) then
                    v_matched := true;
                    v_rdata := reg_ch2_rssi_q;
                    v_rdata(15 downto 0) := ch2_rssi_rssi_raw_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(80, 10) then
                    v_matched := true;
                    v_rdata := reg_ch3_phase_gain_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch3_phase_gain_q;
                            v_next := (reg_ch3_phase_gain_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000111111111111111111111") or (reg_ch3_phase_gain_q and "11111111111000000000000000000000");
                            reg_ch3_phase_gain_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(84, 10) then
                    v_matched := true;
                    v_rdata := reg_ch3_rssi_q;
                    v_rdata(15 downto 0) := ch3_rssi_rssi_raw_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if mem_beam_weight_lut_hit = '1' then v_matched := true; v_rdata := mem_beam_weight_lut_rdata_i; end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "11110111010010011000101100110000"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(264, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(health_flags_r), 32));
                    if bus_wr = '1' then health_flags_r <= health_flags_r and (not wdata_int(7 downto 0)); end if;
                end if;
                if unsigned(req_addr) = to_unsigned(268, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(fault_addr_r), 32)); if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(272, 10) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(276, 10) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(280, 10) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000001";
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= lk_rf_tx_lock_viol or reg_array_ctrl_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
-- -----------------------------------------------------------------------------
-- Verify Schema Hash Against FPGA Bitstream
-- CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
-- -----------------------------------------------------------------------------
