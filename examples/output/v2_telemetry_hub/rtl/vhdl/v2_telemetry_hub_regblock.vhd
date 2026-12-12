-- -----------------------------------------------------------------------------
-- DO-254 DAL-B SHARED LIBRARY
-- Copyright (c) 2026 RegForge Aerospace Systems
-- SPDX-License-Identifier: MIT
-- File: rtl/vhdl/v2_telemetry_hub_regblock.vhd | Block: v2_telemetry_hub v2.0.0 | Schema: 0x0781348B
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: v2_telemetry_hub_regblock
-- Version: 2.0.0 | Schema Hash: 0x0781348B
-- Addr Width: 10 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity v2_telemetry_hub_regblock is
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
        master_ctrl_enable_o : out std_logic;
        master_ctrl_safe_mode_o : out std_logic;
        master_ctrl_rate_hz_o : out std_logic_vector(7 downto 0);
        cal_scale_coeff_o : out std_logic_vector(31 downto 0);
        ch0_ctrl_state_o : out std_logic_vector(1 downto 0);
        ch0_ctrl_gain_o : out std_logic_vector(7 downto 0);
        ch0_data_sample_i : in  std_logic_vector(31 downto 0);
        ch1_ctrl_state_o : out std_logic_vector(1 downto 0);
        ch1_ctrl_gain_o : out std_logic_vector(7 downto 0);
        ch1_data_sample_i : in  std_logic_vector(31 downto 0)
    );
end entity v2_telemetry_hub_regblock;

architecture rtl of v2_telemetry_hub_regblock is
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

    signal lk_arm_lock_unlocked : std_logic;
    signal lk_arm_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_arm_lock_viol     : std_logic := '0';
    signal reg_master_ctrl_a, reg_master_ctrl_b, reg_master_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_master_ctrl_a, reg_master_ctrl_b, reg_master_ctrl_c : signal is true;
    attribute dont_touch   of reg_master_ctrl_a, reg_master_ctrl_b, reg_master_ctrl_c : signal is "true";
    signal reg_master_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_master_ctrl_err : std_logic;
    signal reg_cal_scale_q   : std_logic_vector(31 downto 0);
    signal reg_ch0_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_ch0_data_q   : std_logic_vector(31 downto 0);
    signal reg_ch1_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_ch1_data_q   : std_logic_vector(31 downto 0);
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

    lk_arm_lock_unlocked <= '1' when lk_arm_lock_step = to_unsigned(3, 4) else '0';
    -- Register MASTER_CTRL @ 0x4 (reset=0x6402)
    -- +---------+--------------+-------+-----------+--------+
    -- | [31:16] |    [15:8]    | [7:2] |    [1]    |  [0]   |
    -- +---------+--------------+-------+-----------+--------+
    -- |  rsvd   |   RATE_HZ    | rsvd  | SAFE_MODE | ENABLE |
    -- |   --    | RW 10..250Hz |  --   |    RW     |   RW   |
    -- +---------+--------------+-------+-----------+--------+
    reg_master_ctrl_q   <= (reg_master_ctrl_a and reg_master_ctrl_b) or (reg_master_ctrl_b and reg_master_ctrl_c) or (reg_master_ctrl_a and reg_master_ctrl_c);
    reg_master_ctrl_err <= '1' when (reg_master_ctrl_a /= reg_master_ctrl_b) or (reg_master_ctrl_b /= reg_master_ctrl_c) else '0';
    master_ctrl_enable_o <= reg_master_ctrl_q(0);
    master_ctrl_safe_mode_o <= reg_master_ctrl_q(1);
    master_ctrl_rate_hz_o <= reg_master_ctrl_q(15 downto 8);
    -- Register CAL_SCALE @ 0x8 (reset=0x10000)
    -- +---------------------+
    -- |       [31:0]        |
    -- +---------------------+
    -- |        COEFF        |
    -- | RW 0..6.554E+04gain |
    -- +---------------------+
    cal_scale_coeff_o <= reg_cal_scale_q(31 downto 0);
    -- Register CH0_CTRL @ 0x40 (reset=0xA00)
    -- +---------+---------------+-------+-------+
    -- | [31:16] |    [15:8]     | [7:2] | [1:0] |
    -- +---------+---------------+-------+-------+
    -- |  rsvd   |     GAIN      | rsvd  | STATE |
    -- |   --    | RW 0.05..10dB |  --   |  RW   |
    -- +---------+---------------+-------+-------+
    ch0_ctrl_state_o <= reg_ch0_ctrl_q(1 downto 0);
    ch0_ctrl_gain_o <= reg_ch0_ctrl_q(15 downto 8);
    -- Register CH0_DATA @ 0x44 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | SAMPLE |
    -- |   RO   |
    -- +--------+
    -- Register CH1_CTRL @ 0x50 (reset=0xA00)
    -- +---------+---------------+-------+-------+
    -- | [31:16] |    [15:8]     | [7:2] | [1:0] |
    -- +---------+---------------+-------+-------+
    -- |  rsvd   |     GAIN      | rsvd  | STATE |
    -- |   --    | RW 0.05..10dB |  --   |  RW   |
    -- +---------+---------------+-------+-------+
    ch1_ctrl_state_o <= reg_ch1_ctrl_q(1 downto 0);
    ch1_ctrl_gain_o <= reg_ch1_ctrl_q(15 downto 8);
    -- Register CH1_DATA @ 0x54 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | SAMPLE |
    -- |   RO   |
    -- +--------+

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
            lk_arm_lock_step <= (others => '0');
            lk_arm_lock_viol <= '0';
            reg_master_ctrl_a <= "00000000000000000110010000000010"; reg_master_ctrl_b <= "00000000000000000110010000000010"; reg_master_ctrl_c <= "00000000000000000110010000000010";
            reg_cal_scale_q <= "00000000000000010000000000000000";
            reg_ch0_ctrl_q <= "00000000000000000000101000000000";
            reg_ch0_data_q <= "00000000000000000000000000000000";
            reg_ch1_ctrl_q <= "00000000000000000000101000000000";
            reg_ch1_data_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_arm_lock_viol <= '0';
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_arm_lock_step, 32), 1));
                    v_rdata(0) := lk_arm_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_arm_lock_step = to_unsigned(0, 4) and wdata_int(7 downto 0) = "01000001" then lk_arm_lock_step <= to_unsigned(1, 4);
                        elsif lk_arm_lock_step = to_unsigned(1, 4) and wdata_int(7 downto 0) = "01010010" then lk_arm_lock_step <= to_unsigned(2, 4);
                        elsif lk_arm_lock_step = to_unsigned(2, 4) and wdata_int(7 downto 0) = "01001101" then lk_arm_lock_step <= to_unsigned(3, 4);
                        else lk_arm_lock_step <= (others => '0'); v_err := '1'; lk_arm_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    v_rdata := reg_master_ctrl_q;
                    if bus_wr = '1' then
                        if lk_arm_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_master_ctrl_q;
                            v_next := (reg_master_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111100000011") or (reg_master_ctrl_q and "11111111111111110000000011111100");
                            reg_master_ctrl_a <= v_next; reg_master_ctrl_b <= v_next; reg_master_ctrl_c <= v_next;
                            lk_arm_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 10) then
                    v_matched := true;
                    v_rdata := reg_cal_scale_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_cal_scale_q;
                            v_next := (reg_cal_scale_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_cal_scale_q and "00000000000000000000000000000000");
                            reg_cal_scale_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(64, 10) then
                    v_matched := true;
                    v_rdata := reg_ch0_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch0_ctrl_q;
                            v_next := (reg_ch0_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111100000011") or (reg_ch0_ctrl_q and "11111111111111110000000011111100");
                            reg_ch0_ctrl_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(68, 10) then
                    v_matched := true;
                    v_rdata := reg_ch0_data_q;
                    v_rdata(31 downto 0) := ch0_data_sample_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(80, 10) then
                    v_matched := true;
                    v_rdata := reg_ch1_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch1_ctrl_q;
                            v_next := (reg_ch1_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111100000011") or (reg_ch1_ctrl_q and "11111111111111110000000011111100");
                            reg_ch1_ctrl_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(84, 10) then
                    v_matched := true;
                    v_rdata := reg_ch1_data_q;
                    v_rdata(31 downto 0) := ch1_data_sample_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "00000111100000010011010010001011"; if bus_wr = '1' then v_err := '1'; end if;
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

    irq_fault_o <= lk_arm_lock_viol or reg_master_ctrl_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
