-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: uart_periph_regblock
-- Version: 1.0.0 | Schema Hash: 0xACA6297F
-- Addr Width: 8 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity uart_periph_regblock is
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
        ctrl_tx_en_o : out std_logic;
        ctrl_rx_en_o : out std_logic;
        ctrl_parity_mode_o : out std_logic_vector(1 downto 0);
        baud_div_div_o : out std_logic_vector(15 downto 0);
        status_tx_full_i : in  std_logic;
        status_rx_valid_i : in  std_logic;
        status_frame_err_set_i : in  std_logic
    );
end entity uart_periph_regblock;

architecture rtl of uart_periph_regblock is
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

    signal reg_ctrl_a, reg_ctrl_b, reg_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_ctrl_a, reg_ctrl_b, reg_ctrl_c : signal is true;
    attribute dont_touch   of reg_ctrl_a, reg_ctrl_b, reg_ctrl_c : signal is "true";
    signal reg_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_ctrl_err : std_logic;
    signal reg_baud_div_q   : std_logic_vector(31 downto 0);
    signal reg_baud_div_p   : std_logic;
    signal reg_baud_div_err : std_logic;
    signal reg_status_q   : std_logic_vector(31 downto 0);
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

    -- Register CTRL @ 0x0 (reset=0x3)
    -- +--------+-------------+-------+-------+
    -- | [31:4] |    [3:2]    |  [1]  |  [0]  |
    -- +--------+-------------+-------+-------+
    -- |  rsvd  | PARITY_MODE | RX_EN | TX_EN |
    -- |   --   |     RW      |  RW   |  RW   |
    -- +--------+-------------+-------+-------+
    reg_ctrl_q   <= (reg_ctrl_a and reg_ctrl_b) or (reg_ctrl_b and reg_ctrl_c) or (reg_ctrl_a and reg_ctrl_c);
    reg_ctrl_err <= '1' when (reg_ctrl_a /= reg_ctrl_b) or (reg_ctrl_b /= reg_ctrl_c) else '0';
    ctrl_tx_en_o <= reg_ctrl_q(0);
    ctrl_rx_en_o <= reg_ctrl_q(1);
    ctrl_parity_mode_o <= reg_ctrl_q(3 downto 2);
    -- Register BAUD_DIV @ 0x4 (reset=0x1B2)
    -- +---------+--------+
    -- | [31:16] | [15:0] |
    -- +---------+--------+
    -- |  rsvd   |  DIV   |
    -- |   --    |   RW   |
    -- +---------+--------+
    reg_baud_div_err <= reg_baud_div_p xor (xor_reduce(reg_baud_div_q));
    baud_div_div_o <= reg_baud_div_q(15 downto 0);
    -- Register STATUS @ 0x8 (reset=0x0)
    -- +--------+-----------+----------+---------+
    -- | [31:3] |    [2]    |   [1]    |   [0]   |
    -- +--------+-----------+----------+---------+
    -- |  rsvd  | FRAME_ERR | RX_VALID | TX_FULL |
    -- |   --   |    W1C    |    RO    |   RO    |
    -- +--------+-----------+----------+---------+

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
            reg_ctrl_a <= "00000000000000000000000000000011"; reg_ctrl_b <= "00000000000000000000000000000011"; reg_ctrl_c <= "00000000000000000000000000000011";
            reg_baud_div_q <= "00000000000000000000000110110010"; reg_baud_div_p <= '1';
            reg_status_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            reg_ctrl_a <= reg_ctrl_q; reg_ctrl_b <= reg_ctrl_q; reg_ctrl_c <= reg_ctrl_q;
            if status_frame_err_set_i = '1' then reg_status_q(2) <= '1'; end if;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 8) then
                    v_matched := true;
                    v_rdata := reg_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ctrl_q;
                            v_next := (reg_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000001111") or (reg_ctrl_q and "11111111111111111111111111110000");
                            reg_ctrl_a <= v_next; reg_ctrl_b <= v_next; reg_ctrl_c <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 8) then
                    v_matched := true;
                    v_rdata := reg_baud_div_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_baud_div_q;
                            v_next := (reg_baud_div_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111111111111") or (reg_baud_div_q and "11111111111111110000000000000000");
                            reg_baud_div_q <= v_next; reg_baud_div_p <= xor_reduce(v_next);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 8) then
                    v_matched := true;
                    v_rdata := reg_status_q;
                    v_rdata(0) := status_tx_full_i;
                    v_rdata(1) := status_rx_valid_i;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_status_q;
                            v_next := (reg_status_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000100") or (reg_status_q and "11111111111111111111111111111011");
                            v_next(2 downto 2) := reg_status_q(2 downto 2) and not (wdata_int(2 downto 2) and wmask(2 downto 2));
                            v_next(2) := v_next(2) or status_frame_err_set_i;
                            reg_status_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 8) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(16, 8) then
                    v_matched := true;
                    v_rdata := "10101100101001100010100101111111"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(20, 8) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(health_flags_r), 32));
                    if bus_wr = '1' then health_flags_r <= health_flags_r and (not wdata_int(7 downto 0)); end if;
                end if;
                if unsigned(req_addr) = to_unsigned(24, 8) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(fault_addr_r), 32)); if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(28, 8) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(32, 8) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(36, 8) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000001";
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= reg_ctrl_err or reg_baud_div_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
