-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: watchdog_ctrl_regblock
-- Version: 1.0.0 | Schema Hash: 0x8C864F37
-- Addr Width: 10 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity watchdog_ctrl_regblock is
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
        wdt_ctrl_enable_o : out std_logic;
        wdt_ctrl_reset_en_o : out std_logic;
        wdt_ctrl_window_en_o : out std_logic;
        wdt_ctrl_freeze_dis_o : out std_logic;
        wdt_kick_kick_pulse_o : out std_logic;
        wdt_period_ticks_o : out std_logic_vector(31 downto 0);
        wdt_status_warn_irq_set_i : in  std_logic;
        wdt_status_reset_flag_set_i : in  std_logic;
        wdt_status_active_i : in  std_logic
    );
end entity watchdog_ctrl_regblock;

architecture rtl of watchdog_ctrl_regblock is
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

    signal lk_wdt_lock_unlocked : std_logic;
    signal lk_wdt_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_wdt_lock_viol     : std_logic := '0';
    signal lk_wdt_prescale_lock_unlocked : std_logic;
    signal lk_wdt_prescale_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_wdt_prescale_lock_viol     : std_logic := '0';
    signal reg_wdt_ctrl_a, reg_wdt_ctrl_b, reg_wdt_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_wdt_ctrl_a, reg_wdt_ctrl_b, reg_wdt_ctrl_c : signal is true;
    attribute dont_touch   of reg_wdt_ctrl_a, reg_wdt_ctrl_b, reg_wdt_ctrl_c : signal is "true";
    signal reg_wdt_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_wdt_ctrl_err : std_logic;
    signal reg_wdt_kick_q   : std_logic_vector(31 downto 0);
    signal pulse_wdt_kick_kick : std_logic_vector(0 downto 0) := (others => '0');
    signal reg_wdt_period_q   : std_logic_vector(31 downto 0);
    signal reg_wdt_status_q   : std_logic_vector(31 downto 0);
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

    lk_wdt_lock_unlocked <= '1' when lk_wdt_lock_step = to_unsigned(3, 4) else '0';
    lk_wdt_prescale_lock_unlocked <= '1' when lk_wdt_prescale_lock_step = to_unsigned(3, 4) else '0';
    -- Register WDT_CTRL @ 0x10 (reset=0xB)
    -- +--------+------------+-----------+----------+--------+
    -- | [31:4] |    [3]     |    [2]    |   [1]    |  [0]   |
    -- +--------+------------+-----------+----------+--------+
    -- |  rsvd  | FREEZE_DIS | WINDOW_EN | RESET_EN | ENABLE |
    -- |   --   |     RW     |    RW     |    RW    |   RW   |
    -- +--------+------------+-----------+----------+--------+
    reg_wdt_ctrl_q   <= (reg_wdt_ctrl_a and reg_wdt_ctrl_b) or (reg_wdt_ctrl_b and reg_wdt_ctrl_c) or (reg_wdt_ctrl_a and reg_wdt_ctrl_c);
    reg_wdt_ctrl_err <= '1' when (reg_wdt_ctrl_a /= reg_wdt_ctrl_b) or (reg_wdt_ctrl_b /= reg_wdt_ctrl_c) else '0';
    wdt_ctrl_enable_o <= reg_wdt_ctrl_q(0);
    wdt_ctrl_reset_en_o <= reg_wdt_ctrl_q(1);
    wdt_ctrl_window_en_o <= reg_wdt_ctrl_q(2);
    wdt_ctrl_freeze_dis_o <= reg_wdt_ctrl_q(3);
    -- Register WDT_KICK @ 0x14 (reset=0x0)
    -- +--------+------+
    -- | [31:1] | [0]  |
    -- +--------+------+
    -- |  rsvd  | KICK |
    -- |   --   | W1P  |
    -- +--------+------+
    wdt_kick_kick_pulse_o <= pulse_wdt_kick_kick(0);
    -- Register WDT_PERIOD @ 0x18 (reset=0x2FAF080)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | TICKS  |
    -- |   RW   |
    -- +--------+
    wdt_period_ticks_o <= reg_wdt_period_q(31 downto 0);
    -- Register WDT_STATUS @ 0x1C (reset=0x4)
    -- +--------+--------+------------+----------+
    -- | [31:3] |  [2]   |    [1]     |   [0]    |
    -- +--------+--------+------------+----------+
    -- |  rsvd  | ACTIVE | RESET_FLAG | WARN_IRQ |
    -- |   --   |   RO   |    W1C     |   W1C    |
    -- +--------+--------+------------+----------+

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
            lk_wdt_lock_step <= (others => '0');
            lk_wdt_lock_viol <= '0';
            lk_wdt_prescale_lock_step <= (others => '0');
            lk_wdt_prescale_lock_viol <= '0';
            reg_wdt_ctrl_a <= "00000000000000000000000000001011"; reg_wdt_ctrl_b <= "00000000000000000000000000001011"; reg_wdt_ctrl_c <= "00000000000000000000000000001011";
            reg_wdt_kick_q <= "00000000000000000000000000000000";
            pulse_wdt_kick_kick <= (others => '0');
            reg_wdt_period_q <= "00000010111110101111000010000000";
            reg_wdt_status_q <= "00000000000000000000000000000100";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_wdt_lock_viol <= '0';
            lk_wdt_prescale_lock_viol <= '0';
            reg_wdt_ctrl_a <= reg_wdt_ctrl_q; reg_wdt_ctrl_b <= reg_wdt_ctrl_q; reg_wdt_ctrl_c <= reg_wdt_ctrl_q;
            pulse_wdt_kick_kick <= (others => '0');
            if wdt_status_warn_irq_set_i = '1' then reg_wdt_status_q(0) <= '1'; end if;
            if wdt_status_reset_flag_set_i = '1' then reg_wdt_status_q(1) <= '1'; end if;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_wdt_lock_step, 32), 1));
                    v_rdata(0) := lk_wdt_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_wdt_lock_step = to_unsigned(0, 4) and wdata_int(7 downto 0) = "10100101" then lk_wdt_lock_step <= to_unsigned(1, 4);
                        elsif lk_wdt_lock_step = to_unsigned(1, 4) and wdata_int(7 downto 0) = "01011010" then lk_wdt_lock_step <= to_unsigned(2, 4);
                        elsif lk_wdt_lock_step = to_unsigned(2, 4) and wdata_int(7 downto 0) = "11000011" then lk_wdt_lock_step <= to_unsigned(3, 4);
                        else lk_wdt_lock_step <= (others => '0'); v_err := '1'; lk_wdt_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_wdt_prescale_lock_step, 32), 1));
                    v_rdata(0) := lk_wdt_prescale_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_wdt_prescale_lock_step = to_unsigned(0, 4) and wdata_int(7 downto 0) = "01010111" then lk_wdt_prescale_lock_step <= to_unsigned(1, 4);
                        elsif lk_wdt_prescale_lock_step = to_unsigned(1, 4) and wdata_int(7 downto 0) = "01000100" then lk_wdt_prescale_lock_step <= to_unsigned(2, 4);
                        elsif lk_wdt_prescale_lock_step = to_unsigned(2, 4) and wdata_int(7 downto 0) = "01010100" then lk_wdt_prescale_lock_step <= to_unsigned(3, 4);
                        else lk_wdt_prescale_lock_step <= (others => '0'); v_err := '1'; lk_wdt_prescale_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(16, 10) then
                    v_matched := true;
                    v_rdata := reg_wdt_ctrl_q;
                    if bus_wr = '1' then
                        if lk_wdt_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_wdt_ctrl_q;
                            v_next := (reg_wdt_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000001111") or (reg_wdt_ctrl_q and "11111111111111111111111111110000");
                            reg_wdt_ctrl_a <= v_next; reg_wdt_ctrl_b <= v_next; reg_wdt_ctrl_c <= v_next;
                            lk_wdt_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(20, 10) then
                    v_matched := true;
                    v_rdata := reg_wdt_kick_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_wdt_kick_q;
                            v_next := (reg_wdt_kick_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000001") or (reg_wdt_kick_q and "11111111111111111111111111111110");
                            reg_wdt_kick_q <= v_next;
                            pulse_wdt_kick_kick <= wdata_int(0 downto 0);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(24, 10) then
                    v_matched := true;
                    v_rdata := reg_wdt_period_q;
                    if bus_wr = '1' then
                        if lk_wdt_prescale_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_wdt_period_q;
                            v_next := (reg_wdt_period_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_wdt_period_q and "00000000000000000000000000000000");
                            reg_wdt_period_q <= v_next;
                            lk_wdt_prescale_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(28, 10) then
                    v_matched := true;
                    v_rdata := reg_wdt_status_q;
                    v_rdata(2) := wdt_status_active_i;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_wdt_status_q;
                            v_next := (reg_wdt_status_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000011") or (reg_wdt_status_q and "11111111111111111111111111111100");
                            v_next(0 downto 0) := reg_wdt_status_q(0 downto 0) and not (wdata_int(0 downto 0) and wmask(0 downto 0));
                            v_next(1 downto 1) := reg_wdt_status_q(1 downto 1) and not (wdata_int(1 downto 1) and wmask(1 downto 1));
                            v_next(0) := v_next(0) or wdt_status_warn_irq_set_i;
                            v_next(1) := v_next(1) or wdt_status_reset_flag_set_i;
                            reg_wdt_status_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "10001100100001100100111100110111"; if bus_wr = '1' then v_err := '1'; end if;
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

    irq_fault_o <= lk_wdt_lock_viol or lk_wdt_prescale_lock_viol or reg_wdt_ctrl_err or health_flags_r(0);
    irq_o       <= reg_wdt_status_q(0) or reg_wdt_status_q(1);
end architecture rtl;
