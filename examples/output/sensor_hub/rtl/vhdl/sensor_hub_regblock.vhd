-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: sensor_hub_regblock
-- Version: 1.0.0 | Schema Hash: 0x3943EEB6
-- Addr Width: 12 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity sensor_hub_regblock is
    port (
        clk              : in  std_logic;
        rst_n            : in  std_logic;
        req_valid        : in  std_logic;
        req_ready        : out std_logic;
        req_write        : in  std_logic;
        req_addr         : in  std_logic_vector(11 downto 0);
        req_wdata        : in  std_logic_vector(31 downto 0);
        req_wstrb        : in  std_logic_vector(3 downto 0);
        resp_valid       : out std_logic;
        resp_rdata       : out std_logic_vector(31 downto 0);
        resp_err         : out std_logic;
        irq_fault_o      : out std_logic;
        irq_o            : out std_logic;
        ctrl_enable_o : out std_logic;
        ctrl_osr_o : out std_logic_vector(2 downto 0);
        ctrl_trig_pulse_o : out std_logic;
        cal_coeff_gain_o : out std_logic_vector(31 downto 0);
        irq_stat_data_rdy_o : out std_logic;
        irq_stat_overflow_o : out std_logic
    );
end entity sensor_hub_regblock;

architecture rtl of sensor_hub_regblock is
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
    signal fault_addr_r   : std_logic_vector(11 downto 0) := (others => '0');

    signal reg_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_ctrl_p   : std_logic;
    signal reg_ctrl_err : std_logic;
    signal pulse_ctrl_trig : std_logic_vector(0 downto 0) := (others => '0');
    signal reg_cal_coeff_q   : std_logic_vector(31 downto 0);
    signal reg_irq_stat_q   : std_logic_vector(31 downto 0);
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

    -- Register CTRL @ 0x0 (reset=0x4)
    -- +--------+------+-------+--------+
    -- | [31:5] | [4]  | [3:1] |  [0]   |
    -- +--------+------+-------+--------+
    -- |  rsvd  | TRIG |  OSR  | ENABLE |
    -- |   --   | W1P  |  RW   |   RW   |
    -- +--------+------+-------+--------+
    reg_ctrl_err <= reg_ctrl_p xor (xor_reduce(reg_ctrl_q));
    ctrl_enable_o <= reg_ctrl_q(0);
    ctrl_osr_o <= reg_ctrl_q(3 downto 1);
    ctrl_trig_pulse_o <= pulse_ctrl_trig(0);
    -- Register CAL_COEFF @ 0x4 (reset=0x10000)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  GAIN  |
    -- |   RW   |
    -- +--------+
    cal_coeff_gain_o <= reg_cal_coeff_q(31 downto 0);
    -- Register IRQ_STAT @ 0x8 (reset=0x0)
    -- +--------+----------+----------+
    -- | [31:2] |   [1]    |   [0]    |
    -- +--------+----------+----------+
    -- |  rsvd  | OVERFLOW | DATA_RDY |
    -- |   --   |   W1C    |   W1C    |
    -- +--------+----------+----------+
    irq_stat_data_rdy_o <= reg_irq_stat_q(0);
    irq_stat_overflow_o <= reg_irq_stat_q(1);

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
            reg_ctrl_q <= "00000000000000000000000000000100"; reg_ctrl_p <= '1';
            pulse_ctrl_trig <= (others => '0');
            reg_cal_coeff_q <= "00000000000000010000000000000000";
            reg_irq_stat_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            pulse_ctrl_trig <= (others => '0');
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 12) then
                    v_matched := true;
                    v_rdata := reg_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ctrl_q;
                            v_next := (reg_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000011111") or (reg_ctrl_q and "11111111111111111111111111100000");
                            reg_ctrl_q <= v_next; reg_ctrl_p <= xor_reduce(v_next);
                            pulse_ctrl_trig <= wdata_int(4 downto 4);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 12) then
                    v_matched := true;
                    v_rdata := reg_cal_coeff_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_cal_coeff_q;
                            v_next := (reg_cal_coeff_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_cal_coeff_q and "00000000000000000000000000000000");
                            reg_cal_coeff_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 12) then
                    v_matched := true;
                    v_rdata := reg_irq_stat_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_irq_stat_q;
                            v_next := (reg_irq_stat_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000011") or (reg_irq_stat_q and "11111111111111111111111111111100");
                            v_next(0 downto 0) := reg_irq_stat_q(0 downto 0) and not (wdata_int(0 downto 0) and wmask(0 downto 0));
                            v_next(1 downto 1) := reg_irq_stat_q(1 downto 1) and not (wdata_int(1 downto 1) and wmask(1 downto 1));
                            reg_irq_stat_q <= v_next;
                        end if;
                    end if;
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= reg_ctrl_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
