-- -----------------------------------------------------------------------------
-- UNCLASSIFIED // FLIGHT INSTRUMENTATION
-- Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
-- SPDX-License-Identifier: MIT
-- Author: Avionics FPGA & Embedded Team
-- 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
-- File: rtl/vhdl/adc24_ctrl_regblock.vhd | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: adc24_ctrl_regblock
-- Version: 1.0.0 | Schema Hash: 0x905DE9C1
-- Addr Width: 10 | Data Width: 24 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity adc24_ctrl_regblock is
    port (
        clk              : in  std_logic;
        rst_n            : in  std_logic;
        req_valid        : in  std_logic;
        req_ready        : out std_logic;
        req_write        : in  std_logic;
        req_addr         : in  std_logic_vector(9 downto 0);
        req_wdata        : in  std_logic_vector(23 downto 0);
        req_wstrb        : in  std_logic_vector(2 downto 0);
        resp_valid       : out std_logic;
        resp_rdata       : out std_logic_vector(23 downto 0);
        resp_err         : out std_logic;
        irq_fault_o      : out std_logic;
        irq_o            : out std_logic;
        adc_ctrl_enable_o : out std_logic;
        adc_ctrl_cont_o : out std_logic;
        adc_ctrl_osr_o : out std_logic_vector(3 downto 0);
        adc_ctrl_gain_o : out std_logic_vector(2 downto 0);
        cal_offset_24_trim_o : out std_logic_vector(23 downto 0);
        cal_scale_24_scale_o : out std_logic_vector(23 downto 0);
        sample_data_code_i : in  std_logic_vector(23 downto 0)
    );
end entity adc24_ctrl_regblock;

architecture rtl of adc24_ctrl_regblock is
    attribute syn_preserve : boolean;
    attribute dont_touch   : string;

    function xor_reduce(v : std_logic_vector) return std_logic is
        variable acc : std_logic := '0';
    begin
        for i in v'range loop acc := acc xor v(i); end loop;
        return acc;
    end function;

    signal wdata_int      : std_logic_vector(23 downto 0);
    signal wstrb_int      : std_logic_vector(2 downto 0);
    signal wmask          : std_logic_vector(23 downto 0);
    signal bus_wr, bus_rd : std_logic;
    signal health_flags_r : std_logic_vector(7 downto 0) := (others => '0');
    signal fault_addr_r   : std_logic_vector(9 downto 0) := (others => '0');

    signal lk_cal_lock_unlocked : std_logic;
    signal lk_cal_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_cal_lock_viol     : std_logic := '0';
    signal reg_adc_ctrl_a, reg_adc_ctrl_b, reg_adc_ctrl_c : std_logic_vector(23 downto 0);
    attribute syn_preserve of reg_adc_ctrl_a, reg_adc_ctrl_b, reg_adc_ctrl_c : signal is true;
    attribute dont_touch   of reg_adc_ctrl_a, reg_adc_ctrl_b, reg_adc_ctrl_c : signal is "true";
    signal reg_adc_ctrl_q   : std_logic_vector(23 downto 0);
    signal reg_adc_ctrl_err : std_logic;
    signal reg_cal_offset_24_q   : std_logic_vector(23 downto 0);
    signal reg_cal_scale_24_q   : std_logic_vector(23 downto 0);
    signal reg_cal_scale_24_p   : std_logic;
    signal reg_cal_scale_24_err : std_logic;
    signal reg_sample_data_q   : std_logic_vector(23 downto 0);
begin
    req_ready <= '1';
    bus_wr    <= req_valid and req_write;
    bus_rd    <= req_valid and (not req_write);
    wdata_int <= req_wdata;
    wstrb_int <= req_wstrb;
    wmask(7 downto 0) <= (others => wstrb_int(0));
    wmask(15 downto 8) <= (others => wstrb_int(1));
    wmask(23 downto 16) <= (others => wstrb_int(2));

    lk_cal_lock_unlocked <= '1' when lk_cal_lock_step = to_unsigned(3, 4) else '0';
    -- Register ADC_CTRL @ 0x4 (reset=0x91)
    -- +--------+-------+-------+------+--------+
    -- | [23:9] | [8:6] | [5:2] | [1]  |  [0]   |
    -- +--------+-------+-------+------+--------+
    -- |  rsvd  | GAIN  |  OSR  | CONT | ENABLE |
    -- |   --   |  RW   |  RW   |  RW  |   RW   |
    -- +--------+-------+-------+------+--------+
    reg_adc_ctrl_q   <= (reg_adc_ctrl_a and reg_adc_ctrl_b) or (reg_adc_ctrl_b and reg_adc_ctrl_c) or (reg_adc_ctrl_a and reg_adc_ctrl_c);
    reg_adc_ctrl_err <= '1' when (reg_adc_ctrl_a /= reg_adc_ctrl_b) or (reg_adc_ctrl_b /= reg_adc_ctrl_c) else '0';
    adc_ctrl_enable_o <= reg_adc_ctrl_q(0);
    adc_ctrl_cont_o <= reg_adc_ctrl_q(1);
    adc_ctrl_osr_o <= reg_adc_ctrl_q(5 downto 2);
    adc_ctrl_gain_o <= reg_adc_ctrl_q(8 downto 6);
    -- Register CAL_OFFSET_24 @ 0x8 (reset=0x123456)
    -- +--------+
    -- | [23:0] |
    -- +--------+
    -- |  TRIM  |
    -- |   RW   |
    -- +--------+
    cal_offset_24_trim_o <= reg_cal_offset_24_q(23 downto 0);
    -- Register CAL_SCALE_24 @ 0xC (reset=0x800000)
    -- +--------+
    -- | [23:0] |
    -- +--------+
    -- | SCALE  |
    -- |   RW   |
    -- +--------+
    reg_cal_scale_24_err <= reg_cal_scale_24_p xor (xor_reduce(reg_cal_scale_24_q));
    cal_scale_24_scale_o <= reg_cal_scale_24_q(23 downto 0);
    -- Register SAMPLE_DATA @ 0x10 (reset=0x0)
    -- +--------+
    -- | [23:0] |
    -- +--------+
    -- |  CODE  |
    -- |   RO   |
    -- +--------+

    p_regs : process(clk, rst_n)
        variable v_next  : std_logic_vector(23 downto 0);
        variable v_rdata : std_logic_vector(23 downto 0);
        variable v_err   : std_logic;
        variable v_matched : boolean;
    begin
        if rst_n = '0' then
            resp_valid     <= '0';
            resp_rdata     <= (others => '0');
            resp_err       <= '0';
            health_flags_r <= (others => '0');
            fault_addr_r   <= (others => '0');
            lk_cal_lock_step <= (others => '0');
            lk_cal_lock_viol <= '0';
            reg_adc_ctrl_a <= "000000000000000010010001"; reg_adc_ctrl_b <= "000000000000000010010001"; reg_adc_ctrl_c <= "000000000000000010010001";
            reg_cal_offset_24_q <= "000100100011010001010110";
            reg_cal_scale_24_q <= "100000000000000000000000"; reg_cal_scale_24_p <= '1';
            reg_sample_data_q <= "000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_cal_lock_viol <= '0';
            reg_adc_ctrl_a <= reg_adc_ctrl_q; reg_adc_ctrl_b <= reg_adc_ctrl_q; reg_adc_ctrl_c <= reg_adc_ctrl_q;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_cal_lock_step, 24), 1));
                    v_rdata(0) := lk_cal_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_cal_lock_step = to_unsigned(0, 4) and wdata_int(7 downto 0) = "10101101" then lk_cal_lock_step <= to_unsigned(1, 4);
                        elsif lk_cal_lock_step = to_unsigned(1, 4) and wdata_int(7 downto 0) = "11000010" then lk_cal_lock_step <= to_unsigned(2, 4);
                        elsif lk_cal_lock_step = to_unsigned(2, 4) and wdata_int(7 downto 0) = "01000000" then lk_cal_lock_step <= to_unsigned(3, 4);
                        else lk_cal_lock_step <= (others => '0'); v_err := '1'; lk_cal_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    v_rdata := reg_adc_ctrl_q;
                    if bus_wr = '1' then
                        if lk_cal_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_adc_ctrl_q;
                            v_next := (reg_adc_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "000000000000000111111111") or (reg_adc_ctrl_q and "111111111111111000000000");
                            reg_adc_ctrl_a <= v_next; reg_adc_ctrl_b <= v_next; reg_adc_ctrl_c <= v_next;
                            lk_cal_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 10) then
                    v_matched := true;
                    v_rdata := reg_cal_offset_24_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_cal_offset_24_q;
                            v_next := (reg_cal_offset_24_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "111111111111111111111111") or (reg_cal_offset_24_q and "000000000000000000000000");
                            reg_cal_offset_24_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 10) then
                    v_matched := true;
                    v_rdata := reg_cal_scale_24_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_cal_scale_24_q;
                            v_next := (reg_cal_scale_24_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "111111111111111111111111") or (reg_cal_scale_24_q and "000000000000000000000000");
                            reg_cal_scale_24_q <= v_next; reg_cal_scale_24_p <= xor_reduce(v_next);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(16, 10) then
                    v_matched := true;
                    v_rdata := reg_sample_data_q;
                    v_rdata(23 downto 0) := sample_data_code_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "010111011110100111000001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(264, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(health_flags_r), 24));
                    if bus_wr = '1' then health_flags_r <= health_flags_r and (not wdata_int(7 downto 0)); end if;
                end if;
                if unsigned(req_addr) = to_unsigned(268, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(fault_addr_r), 24)); if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(272, 10) then
                    v_matched := true;
                    v_rdata := "000000000000000000000001";
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= lk_cal_lock_viol or reg_adc_ctrl_err or reg_cal_scale_24_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
-- -----------------------------------------------------------------------------
-- End of RegForge auto-generated artifact — Do not edit manually.
-- UNCLASSIFIED // FLIGHT INSTRUMENTATION
-- -----------------------------------------------------------------------------
