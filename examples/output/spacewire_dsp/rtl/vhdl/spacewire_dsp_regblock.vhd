-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: spacewire_dsp_regblock
-- Version: 2.0.0 | Schema Hash: 0x3FD47C99
-- Addr Width: 10 | Data Width: 32 | Endian: Big (Bus: Little) | BitOrder: Msb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity spacewire_dsp_regblock is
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
        link_ctrl_pkt_tag_o : out std_logic_vector(15 downto 0);
        link_ctrl_tx_div_o : out std_logic_vector(7 downto 0);
        link_ctrl_link_dis_o : out std_logic;
        link_ctrl_auto_start_o : out std_logic;
        link_ctrl_link_start_o : out std_logic;
        route_key_key_word_o : out std_logic_vector(31 downto 0);
        link_status_tx_cred_i : in  std_logic_vector(7 downto 0);
        link_status_rx_err_set_i : in  std_logic;
        link_status_state_i : in  std_logic_vector(3 downto 0)
    );
end entity spacewire_dsp_regblock;

architecture rtl of spacewire_dsp_regblock is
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

    signal lk_link_lock_unlocked : std_logic;
    signal lk_link_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_link_lock_viol     : std_logic := '0';
    signal reg_link_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_link_ctrl_p   : std_logic;
    signal reg_link_ctrl_err : std_logic;
    signal reg_route_key_q   : std_logic_vector(31 downto 0);
    signal reg_link_status_q   : std_logic_vector(31 downto 0);
begin
    req_ready <= '1';
    bus_wr    <= req_valid and req_write;
    bus_rd    <= req_valid and (not req_write);
    wdata_int(7 downto 0) <= req_wdata(31 downto 24);
    wstrb_int(0) <= req_wstrb(3);
    wdata_int(15 downto 8) <= req_wdata(23 downto 16);
    wstrb_int(1) <= req_wstrb(2);
    wdata_int(23 downto 16) <= req_wdata(15 downto 8);
    wstrb_int(2) <= req_wstrb(1);
    wdata_int(31 downto 24) <= req_wdata(7 downto 0);
    wstrb_int(3) <= req_wstrb(0);
    wmask(7 downto 0) <= (others => wstrb_int(0));
    wmask(15 downto 8) <= (others => wstrb_int(1));
    wmask(23 downto 16) <= (others => wstrb_int(2));
    wmask(31 downto 24) <= (others => wstrb_int(3));

    lk_link_lock_unlocked <= '1' when lk_link_lock_step = to_unsigned(1, 4) else '0';
    -- Register LINK_CTRL @ 0x4 (reset=0x400A1234)
    -- +------------+------------+----------+---------+---------+---------+
    -- |    [31]    |    [30]    |   [29]   | [28:24] | [23:16] | [15:0]  |
    -- +------------+------------+----------+---------+---------+---------+
    -- | LINK_START | AUTO_START | LINK_DIS |  rsvd   | TX_DIV  | PKT_TAG |
    -- |     RW     |     RW     |    RW    |   --    |   RW    |   RW    |
    -- +------------+------------+----------+---------+---------+---------+
    reg_link_ctrl_err <= reg_link_ctrl_p xor (not xor_reduce(reg_link_ctrl_q));
    link_ctrl_pkt_tag_o <= reg_link_ctrl_q(15 downto 0);
    link_ctrl_tx_div_o <= reg_link_ctrl_q(23 downto 16);
    link_ctrl_link_dis_o <= reg_link_ctrl_q(29);
    link_ctrl_auto_start_o <= reg_link_ctrl_q(30);
    link_ctrl_link_start_o <= reg_link_ctrl_q(31);
    -- Register ROUTE_KEY @ 0x8 (reset=0xABCD0102)
    -- +----------+
    -- |  [31:0]  |
    -- +----------+
    -- | KEY_WORD |
    -- |    RW    |
    -- +----------+
    route_key_key_word_o <= reg_route_key_q(31 downto 0);
    -- Register LINK_STATUS @ 0xC (reset=0x0)
    -- +---------+--------+--------+---------+
    -- | [31:28] |  [27]  | [26:8] |  [7:0]  |
    -- +---------+--------+--------+---------+
    -- |  STATE  | RX_ERR |  rsvd  | TX_CRED |
    -- |   RO    |  W1C   |   --   |   RO    |
    -- +---------+--------+--------+---------+

    p_regs : process(clk)
        variable v_next  : std_logic_vector(31 downto 0);
        variable v_rdata : std_logic_vector(31 downto 0);
        variable v_err   : std_logic;
        variable v_matched : boolean;
    begin
        if rising_edge(clk) then
            if rst_n = '0' then
            resp_valid     <= '0';
            resp_rdata     <= (others => '0');
            resp_err       <= '0';
            health_flags_r <= (others => '0');
            fault_addr_r   <= (others => '0');
            lk_link_lock_step <= (others => '0');
            lk_link_lock_viol <= '0';
            reg_link_ctrl_q <= "01000000000010100001001000110100"; reg_link_ctrl_p <= '1';
            reg_route_key_q <= "10101011110011010000000100000010";
            reg_link_status_q <= "00000000000000000000000000000000";
            else
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_link_lock_viol <= '0';
            if link_status_rx_err_set_i = '1' then reg_link_status_q(27) <= '1'; end if;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_link_lock_step, 32), 1));
                    v_rdata(0) := lk_link_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_link_lock_step = to_unsigned(0, 4) and wdata_int(31 downto 0) = "01010011010100000101011101010010" then lk_link_lock_step <= to_unsigned(1, 4);
                        else lk_link_lock_step <= (others => '0'); v_err := '1'; lk_link_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    v_rdata := reg_link_ctrl_q;
                    if bus_wr = '1' then
                        if lk_link_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_link_ctrl_q;
                            v_next := (reg_link_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11100000111111111111111111111111") or (reg_link_ctrl_q and "00011111000000000000000000000000");
                            reg_link_ctrl_q <= v_next; reg_link_ctrl_p <= not xor_reduce(v_next);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 10) then
                    v_matched := true;
                    v_rdata := reg_route_key_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_route_key_q;
                            v_next := (reg_route_key_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_route_key_q and "00000000000000000000000000000000");
                            reg_route_key_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 10) then
                    v_matched := true;
                    v_rdata := reg_link_status_q;
                    v_rdata(31 downto 28) := link_status_state_i;
                    v_rdata(7 downto 0) := link_status_tx_cred_i;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_link_status_q;
                            v_next := (reg_link_status_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00001000000000000000000000000000") or (reg_link_status_q and "11110111111111111111111111111111");
                            v_next(27 downto 27) := reg_link_status_q(27 downto 27) and not (wdata_int(27 downto 27) and wmask(27 downto 27));
                            v_next(27) := v_next(27) or link_status_rx_err_set_i;
                            reg_link_status_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "00111111110101000111110010011001"; if bus_wr = '1' then v_err := '1'; end if;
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
            resp_rdata(7 downto 0) <= v_rdata(31 downto 24);
            resp_rdata(15 downto 8) <= v_rdata(23 downto 16);
            resp_rdata(23 downto 16) <= v_rdata(15 downto 8);
            resp_rdata(31 downto 24) <= v_rdata(7 downto 0);
            resp_err   <= v_err;
            end if;
        end if;
    end process;

    irq_fault_o <= lk_link_lock_viol or reg_link_ctrl_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
