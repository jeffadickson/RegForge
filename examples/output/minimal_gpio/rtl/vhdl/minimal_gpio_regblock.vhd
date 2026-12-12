-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: minimal_gpio_regblock
-- Version: 1.0.0 | Schema Hash: 0xC2D95A5F
-- Addr Width: 8 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity minimal_gpio_regblock is
    port (
        clk              : in  std_logic;
        rst_n            : in  std_logic;
        req_valid        : in  std_logic;
        req_ready        : out std_logic;
        req_write        : in  std_logic;
        req_addr         : in  std_logic_vector(7 downto 0);
        req_wdata        : in  std_logic_vector(31 downto 0);
        req_wstrb        : in  std_logic_vector(3 downto 0);
        resp_valid       : out std_logic;
        resp_rdata       : out std_logic_vector(31 downto 0);
        resp_err         : out std_logic;
        irq_fault_o      : out std_logic;
        irq_o            : out std_logic;
        gpio_out_pins_o : out std_logic_vector(15 downto 0);
        gpio_dir_dir_o : out std_logic_vector(15 downto 0);
        gpio_in_pins_i : in  std_logic_vector(15 downto 0);
        pwm_cfg_enable_o : out std_logic;
        pwm_cfg_duty_o : out std_logic_vector(7 downto 0);
        pwm_cfg_period_o : out std_logic_vector(15 downto 0)
    );
end entity minimal_gpio_regblock;

architecture rtl of minimal_gpio_regblock is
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
    signal fault_addr_r   : std_logic_vector(7 downto 0) := (others => '0');

    signal reg_gpio_out_q   : std_logic_vector(31 downto 0);
    signal reg_gpio_dir_q   : std_logic_vector(31 downto 0);
    signal reg_gpio_in_q   : std_logic_vector(31 downto 0);
    signal reg_pwm_cfg_q   : std_logic_vector(31 downto 0);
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

    -- Register GPIO_OUT @ 0x0 (reset=0x0)
    -- +---------+--------+
    -- | [31:16] | [15:0] |
    -- +---------+--------+
    -- |  rsvd   |  PINS  |
    -- |   --    |   RW   |
    -- +---------+--------+
    gpio_out_pins_o <= reg_gpio_out_q(15 downto 0);
    -- Register GPIO_DIR @ 0x4 (reset=0xFF)
    -- +---------+--------+
    -- | [31:16] | [15:0] |
    -- +---------+--------+
    -- |  rsvd   |  DIR   |
    -- |   --    |   RW   |
    -- +---------+--------+
    gpio_dir_dir_o <= reg_gpio_dir_q(15 downto 0);
    -- Register GPIO_IN @ 0x8 (reset=0x0)
    -- +---------+--------+
    -- | [31:16] | [15:0] |
    -- +---------+--------+
    -- |  rsvd   |  PINS  |
    -- |   --    |   RO   |
    -- +---------+--------+
    -- Register PWM_CFG @ 0xC (reset=0x3FF8000)
    -- +---------+--------+-------+--------+
    -- | [31:16] | [15:8] | [7:1] |  [0]   |
    -- +---------+--------+-------+--------+
    -- | PERIOD  |  DUTY  | rsvd  | ENABLE |
    -- |   RW    |   RW   |  --   |   RW   |
    -- +---------+--------+-------+--------+
    pwm_cfg_enable_o <= reg_pwm_cfg_q(0);
    pwm_cfg_duty_o <= reg_pwm_cfg_q(15 downto 8);
    pwm_cfg_period_o <= reg_pwm_cfg_q(31 downto 16);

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
            reg_gpio_out_q <= "00000000000000000000000000000000";
            reg_gpio_dir_q <= "00000000000000000000000011111111";
            reg_gpio_in_q <= "00000000000000000000000000000000";
            reg_pwm_cfg_q <= "00000011111111111000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 8) then
                    v_matched := true;
                    v_rdata := reg_gpio_out_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_gpio_out_q;
                            for bit_index in 0 to 15 loop
                                if wmask(bit_index) = '1' and wmask(bit_index + 16) = '1' and wdata_int(bit_index + 16) = '1' then
                                    v_next(bit_index) := wdata_int(bit_index);
                                end if;
                            end loop;
                            v_next := (v_next and "00000000000000001111111111111111") or (reg_gpio_out_q and "11111111111111110000000000000000");
                            reg_gpio_out_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 8) then
                    v_matched := true;
                    v_rdata := reg_gpio_dir_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_gpio_dir_q;
                            for bit_index in 0 to 15 loop
                                if wmask(bit_index) = '1' and wmask(bit_index + 16) = '1' and wdata_int(bit_index + 16) = '1' then
                                    v_next(bit_index) := wdata_int(bit_index);
                                end if;
                            end loop;
                            v_next := (v_next and "00000000000000001111111111111111") or (reg_gpio_dir_q and "11111111111111110000000000000000");
                            reg_gpio_dir_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 8) then
                    v_matched := true;
                    v_rdata := reg_gpio_in_q;
                    v_rdata(15 downto 0) := gpio_in_pins_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 8) then
                    v_matched := true;
                    v_rdata := reg_pwm_cfg_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_pwm_cfg_q;
                            v_next := (reg_pwm_cfg_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111100000001") or (reg_pwm_cfg_q and "00000000000000000000000011111110");
                            reg_pwm_cfg_q <= v_next;
                        end if;
                    end if;
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
