-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: io_hub_regblock
-- Version: 1.0.0 | Schema Hash: 0x63F717C3
-- Addr Width: 10 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity io_hub_regblock is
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
        hub_ctrl_enable_o : out std_logic;
        hub_ctrl_loopback_o : out std_logic;
        hub_ctrl_go_pulse_o : out std_logic;
        fifo_cmd_fifo_push_o  : out std_logic;
        fifo_cmd_fifo_wdata_o : out std_logic_vector(31 downto 0);
        fifo_cmd_fifo_full_i  : in  std_logic;
        fifo_resp_fifo_pop_o   : out std_logic;
        fifo_resp_fifo_rdata_i : in  std_logic_vector(31 downto 0);
        fifo_resp_fifo_empty_i : in  std_logic;
        fifo_stream_fifo_push_o  : out std_logic;
        fifo_stream_fifo_wdata_o : out std_logic_vector(31 downto 0);
        fifo_stream_fifo_full_i  : in  std_logic;
        fifo_stream_fifo_pop_o   : out std_logic;
        fifo_stream_fifo_rdata_i : in  std_logic_vector(31 downto 0);
        fifo_stream_fifo_empty_i : in  std_logic;
        mem_wave_ram_en_o    : out std_logic;
        mem_wave_ram_we_o    : out std_logic;
        mem_wave_ram_addr_o  : out std_logic_vector(3 downto 0);
        mem_wave_ram_wdata_o : out std_logic_vector(31 downto 0);
        mem_wave_ram_rdata_i : in  std_logic_vector(31 downto 0);
        cnt_pkt_counter_incr_i     : in  std_logic;
        cnt_pkt_counter_decr_i     : in  std_logic;
        cnt_pkt_counter_overflow_o : out std_logic;
        cnt_pkt_counter_val_o      : out std_logic_vector(31 downto 0);
        aes_key_128_w0_word0_o : out std_logic_vector(31 downto 0);
        aes_key_128_w1_word1_o : out std_logic_vector(31 downto 0);
        aes_key_128_w2_word2_o : out std_logic_vector(31 downto 0);
        aes_key_128_w3_word3_o : out std_logic_vector(31 downto 0)
    );
end entity io_hub_regblock;

architecture rtl of io_hub_regblock is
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

    signal reg_hub_ctrl_a, reg_hub_ctrl_b, reg_hub_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_hub_ctrl_a, reg_hub_ctrl_b, reg_hub_ctrl_c : signal is true;
    attribute dont_touch   of reg_hub_ctrl_a, reg_hub_ctrl_b, reg_hub_ctrl_c : signal is "true";
    signal reg_hub_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_hub_ctrl_err : std_logic;
    signal pulse_hub_ctrl_go : std_logic_vector(0 downto 0) := (others => '0');
    signal mem_wave_ram_hit : std_logic;
    signal reg_pkt_counter_q   : std_logic_vector(31 downto 0);
    signal cnt_pkt_counter_ovf : std_logic := '0';
    signal reg_aes_key_128_w0_q   : std_logic_vector(31 downto 0);
    signal reg_aes_key_128_w1_q   : std_logic_vector(31 downto 0);
    signal reg_aes_key_128_w2_q   : std_logic_vector(31 downto 0);
    signal reg_aes_key_128_w3_q   : std_logic_vector(31 downto 0);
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

    -- Register HUB_CTRL @ 0x0 (reset=0x1)
    -- +--------+------+----------+--------+
    -- | [31:3] | [2]  |   [1]    |  [0]   |
    -- +--------+------+----------+--------+
    -- |  rsvd  |  GO  | LOOPBACK | ENABLE |
    -- |   --   | W1P  |    RW    |   RW   |
    -- +--------+------+----------+--------+
    reg_hub_ctrl_q   <= (reg_hub_ctrl_a and reg_hub_ctrl_b) or (reg_hub_ctrl_b and reg_hub_ctrl_c) or (reg_hub_ctrl_a and reg_hub_ctrl_c);
    reg_hub_ctrl_err <= '1' when (reg_hub_ctrl_a /= reg_hub_ctrl_b) or (reg_hub_ctrl_b /= reg_hub_ctrl_c) else '0';
    hub_ctrl_enable_o <= reg_hub_ctrl_q(0);
    hub_ctrl_loopback_o <= reg_hub_ctrl_q(1);
    hub_ctrl_go_pulse_o <= pulse_hub_ctrl_go(0);
    -- Register CMD_FIFO @ 0x4 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   WO   |
    -- +--------+
    fifo_cmd_fifo_push_o  <= '1' when bus_wr = '1' and unsigned(req_addr) = to_unsigned(4, 10) and std_logic'('1') = '1' and fifo_cmd_fifo_full_i = '0' else '0';
    fifo_cmd_fifo_wdata_o <= wdata_int;
    -- Register RESP_FIFO @ 0x8 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   RO   |
    -- +--------+
    fifo_resp_fifo_pop_o   <= '1' when bus_rd = '1' and unsigned(req_addr) = to_unsigned(8, 10) and fifo_resp_fifo_empty_i = '0' else '0';
    -- Register STREAM_FIFO @ 0xC (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   RW   |
    -- +--------+
    fifo_stream_fifo_push_o  <= '1' when bus_wr = '1' and unsigned(req_addr) = to_unsigned(12, 10) and std_logic'('1') = '1' and fifo_stream_fifo_full_i = '0' else '0';
    fifo_stream_fifo_wdata_o <= wdata_int;
    fifo_stream_fifo_pop_o   <= '1' when bus_rd = '1' and unsigned(req_addr) = to_unsigned(12, 10) and fifo_stream_fifo_empty_i = '0' else '0';
    -- Register WAVE_RAM @ 0x40 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   RW   |
    -- +--------+
    mem_wave_ram_hit <= '1' when req_valid = '1' and unsigned(req_addr) >= to_unsigned(64, 10) and unsigned(req_addr) < to_unsigned(128, 10) else '0';
    mem_wave_ram_en_o <= mem_wave_ram_hit and ((not req_write) or std_logic'('1'));
    mem_wave_ram_we_o <= mem_wave_ram_hit and req_write and std_logic'('1');
    mem_wave_ram_addr_o <= std_logic_vector(resize(shift_right(unsigned(req_addr) - to_unsigned(64, 10), 2), 4));
    mem_wave_ram_wdata_o <= wdata_int;
    -- Register PKT_COUNTER @ 0x80 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | COUNT  |
    -- |   RW   |
    -- +--------+
    cnt_pkt_counter_val_o      <= reg_pkt_counter_q;
    cnt_pkt_counter_overflow_o <= cnt_pkt_counter_ovf;
    -- Register AES_KEY_128_W0 @ 0x90 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | WORD0  |
    -- |   RW   |
    -- +--------+
    aes_key_128_w0_word0_o <= reg_aes_key_128_w0_q(31 downto 0);
    -- Register AES_KEY_128_W1 @ 0x94 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | WORD1  |
    -- |   RW   |
    -- +--------+
    aes_key_128_w1_word1_o <= reg_aes_key_128_w1_q(31 downto 0);
    -- Register AES_KEY_128_W2 @ 0x98 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | WORD2  |
    -- |   RW   |
    -- +--------+
    aes_key_128_w2_word2_o <= reg_aes_key_128_w2_q(31 downto 0);
    -- Register AES_KEY_128_W3 @ 0x9C (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- | WORD3  |
    -- |   RW   |
    -- +--------+
    aes_key_128_w3_word3_o <= reg_aes_key_128_w3_q(31 downto 0);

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
            reg_hub_ctrl_a <= "00000000000000000000000000000001"; reg_hub_ctrl_b <= "00000000000000000000000000000001"; reg_hub_ctrl_c <= "00000000000000000000000000000001";
            pulse_hub_ctrl_go <= (others => '0');
            reg_pkt_counter_q <= "00000000000000000000000000000000";
            cnt_pkt_counter_ovf <= '0';
            reg_aes_key_128_w0_q <= "00000000000000000000000000000000";
            reg_aes_key_128_w1_q <= "00000000000000000000000000000000";
            reg_aes_key_128_w2_q <= "00000000000000000000000000000000";
            reg_aes_key_128_w3_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            reg_hub_ctrl_a <= reg_hub_ctrl_q; reg_hub_ctrl_b <= reg_hub_ctrl_q; reg_hub_ctrl_c <= reg_hub_ctrl_q;
            pulse_hub_ctrl_go <= (others => '0');
            cnt_pkt_counter_ovf <= '0';
            if cnt_pkt_counter_incr_i = '1' then
                if unsigned(reg_pkt_counter_q) = (unsigned'(31 downto 0 => '1')) then cnt_pkt_counter_ovf <= '1'; else reg_pkt_counter_q <= std_logic_vector(unsigned(reg_pkt_counter_q) + 1); end if;
            elsif cnt_pkt_counter_decr_i = '1' then
                if unsigned(reg_pkt_counter_q) > 0 then reg_pkt_counter_q <= std_logic_vector(unsigned(reg_pkt_counter_q) - 1); end if;
            end if;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 10) then
                    v_matched := true;
                    v_rdata := reg_hub_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_hub_ctrl_q;
                            v_next := (reg_hub_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000111") or (reg_hub_ctrl_q and "11111111111111111111111111111000");
                            reg_hub_ctrl_a <= v_next; reg_hub_ctrl_b <= v_next; reg_hub_ctrl_c <= v_next;
                            pulse_hub_ctrl_go <= wdata_int(2 downto 2);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 10) then
                    v_matched := true;
                    if bus_wr = '1' and fifo_cmd_fifo_full_i = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(8, 10) then
                    v_matched := true;
                    if fifo_resp_fifo_empty_i = '0' then v_rdata := fifo_resp_fifo_rdata_i; elsif bus_rd = '1' then v_err := '1'; end if;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(12, 10) then
                    v_matched := true;
                    if fifo_stream_fifo_empty_i = '0' then v_rdata := fifo_stream_fifo_rdata_i; elsif bus_rd = '1' then v_err := '1'; end if;
                    if bus_wr = '1' and fifo_stream_fifo_full_i = '1' then v_err := '1'; end if;
                end if;
                if mem_wave_ram_hit = '1' then v_matched := true; v_rdata := mem_wave_ram_rdata_i; end if;
                if unsigned(req_addr) = to_unsigned(128, 10) then
                    v_matched := true;
                    v_rdata := reg_pkt_counter_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_pkt_counter_q;
                            v_next := (reg_pkt_counter_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_pkt_counter_q and "00000000000000000000000000000000");
                            reg_pkt_counter_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(132, 10) then
                    v_matched := true;
                    v_rdata := reg_hub_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_hub_ctrl_q;
                            v_next := (reg_hub_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000111") or (reg_hub_ctrl_q and "11111111111111111111111111111000");
                            reg_hub_ctrl_a <= v_next; reg_hub_ctrl_b <= v_next; reg_hub_ctrl_c <= v_next;
                            pulse_hub_ctrl_go <= wdata_int(2 downto 2);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(144, 10) then
                    v_matched := true;
                    v_rdata := reg_aes_key_128_w0_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_aes_key_128_w0_q;
                            v_next := (reg_aes_key_128_w0_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_aes_key_128_w0_q and "00000000000000000000000000000000");
                            reg_aes_key_128_w0_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(148, 10) then
                    v_matched := true;
                    v_rdata := reg_aes_key_128_w1_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_aes_key_128_w1_q;
                            v_next := (reg_aes_key_128_w1_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_aes_key_128_w1_q and "00000000000000000000000000000000");
                            reg_aes_key_128_w1_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(152, 10) then
                    v_matched := true;
                    v_rdata := reg_aes_key_128_w2_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_aes_key_128_w2_q;
                            v_next := (reg_aes_key_128_w2_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_aes_key_128_w2_q and "00000000000000000000000000000000");
                            reg_aes_key_128_w2_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(156, 10) then
                    v_matched := true;
                    v_rdata := reg_aes_key_128_w3_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_aes_key_128_w3_q;
                            v_next := (reg_aes_key_128_w3_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_aes_key_128_w3_q and "00000000000000000000000000000000");
                            reg_aes_key_128_w3_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 10) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 10) then
                    v_matched := true;
                    v_rdata := "01100011111101110001011111000011"; if bus_wr = '1' then v_err := '1'; end if;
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

    irq_fault_o <= reg_hub_ctrl_err or health_flags_r(0);
    irq_o       <= '0';
end architecture rtl;
