-- =============================================================================
-- RegForge Auto-Generated VHDL-2008 Register Block: spacecraft_ctrl_regblock
-- Version: 1.2.0 | Schema Hash: 0xA8F048DA
-- Addr Width: 12 | Data Width: 32 | Endian: Little (Bus: Little) | BitOrder: Lsb0
-- IEEE 1076-2008 Synthesizable | Zero Latches | GHDL --std=08 Verified
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity spacecraft_ctrl_regblock is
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
        flight_ctrl_enable_o : out std_logic;
        flight_ctrl_mode_o : out std_logic_vector(2 downto 0);
        flight_ctrl_wdt_kick_pulse_o : out std_logic;
        flight_ctrl_safe_req_o : out std_logic;
        flight_ctrl_pwm_lim_o : out std_logic_vector(7 downto 0);
        nav_gain_kp_o : out std_logic_vector(31 downto 0);
        attitude_ref_q0_o : out std_logic_vector(31 downto 0);
        sensor_cfg_sample_div_o : out std_logic_vector(15 downto 0);
        sensor_cfg_filter_en_o : out std_logic;
        sensor_cfg_gain_sel_o : out std_logic_vector(2 downto 0);
        pyro_arm_arm_code_o : out std_logic_vector(15 downto 0);
        pyro_arm_arm_en_o : out std_logic;
        gpio_atomic_heaters_o : out std_logic_vector(3 downto 0);
        gpio_atomic_pwr_rails_o : out std_logic_vector(3 downto 0);
        gpio_atomic_leds_o : out std_logic_vector(3 downto 0);
        adc_ctrl_start_o : out std_logic;
        adc_ctrl_ch_mask_o : out std_logic_vector(3 downto 0);
        adc_ctrl_avg_log2_o : out std_logic_vector(3 downto 0);
        adc_sample_cnt_count_i : in  std_logic_vector(15 downto 0);
        rf_trigger_tx_start_pulse_o : out std_logic;
        rf_trigger_cal_trig_pulse_o : out std_logic;
        irq_status_adc_done_set_i : in  std_logic;
        irq_status_rf_locked_set_i : in  std_logic;
        irq_status_wdt_expire_set_i : in  std_logic;
        irq_status_over_temp_set_i : in  std_logic;
        ch_0_threshold_low_lim_o : out std_logic_vector(15 downto 0);
        ch_0_threshold_high_lim_o : out std_logic_vector(15 downto 0);
        ch_1_threshold_low_lim_o : out std_logic_vector(15 downto 0);
        ch_1_threshold_high_lim_o : out std_logic_vector(15 downto 0);
        ch_2_threshold_low_lim_o : out std_logic_vector(15 downto 0);
        ch_2_threshold_high_lim_o : out std_logic_vector(15 downto 0);
        ch_3_threshold_low_lim_o : out std_logic_vector(15 downto 0);
        ch_3_threshold_high_lim_o : out std_logic_vector(15 downto 0);
        ext_telem_fifo_wr_o    : out std_logic;
        ext_telem_fifo_rd_o    : out std_logic;
        ext_telem_fifo_wdata_o : out std_logic_vector(31 downto 0);
        ext_telem_fifo_rdata_i : in  std_logic_vector(31 downto 0);
        rf_cmd_mbox_opcode_o : out std_logic_vector(7 downto 0);
        rf_cmd_mbox_arg_o : out std_logic_vector(15 downto 0);
        rf_pkt_hdr_dst_id_o : out std_logic_vector(7 downto 0);
        rf_pkt_hdr_len_o : out std_logic_vector(7 downto 0);
        rf_pkt_data_word_o : out std_logic_vector(31 downto 0);
        rf_pkt_commit_launch_tag_o : out std_logic_vector(15 downto 0)
    );
end entity spacecraft_ctrl_regblock;

architecture rtl of spacecraft_ctrl_regblock is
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

    signal lk_flight_lock_unlocked : std_logic;
    signal lk_flight_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_flight_lock_viol     : std_logic := '0';
    signal lk_boot_cfg_lock_unlocked : std_logic;
    signal lk_boot_cfg_lock_step     : unsigned(3 downto 0) := (others => '0');
    signal lk_boot_cfg_lock_viol     : std_logic := '0';
    signal reg_flight_ctrl_a, reg_flight_ctrl_b, reg_flight_ctrl_c : std_logic_vector(31 downto 0);
    attribute syn_preserve of reg_flight_ctrl_a, reg_flight_ctrl_b, reg_flight_ctrl_c : signal is true;
    attribute dont_touch   of reg_flight_ctrl_a, reg_flight_ctrl_b, reg_flight_ctrl_c : signal is "true";
    signal reg_flight_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_flight_ctrl_err : std_logic;
    signal pulse_flight_ctrl_wdt_kick : std_logic_vector(0 downto 0) := (others => '0');
    signal reg_nav_gain_q   : std_logic_vector(31 downto 0);
    signal reg_attitude_ref_q   : std_logic_vector(31 downto 0);
    signal reg_sensor_cfg_q   : std_logic_vector(31 downto 0);
    signal reg_sensor_cfg_p   : std_logic;
    signal reg_sensor_cfg_err : std_logic;
    signal reg_pyro_arm_q   : std_logic_vector(31 downto 0);
    signal reg_gpio_atomic_q   : std_logic_vector(31 downto 0);
    signal reg_adc_ctrl_q   : std_logic_vector(31 downto 0);
    signal reg_adc_sample_cnt_q   : std_logic_vector(31 downto 0);
    signal reg_rf_trigger_q   : std_logic_vector(31 downto 0);
    signal pulse_rf_trigger_tx_start : std_logic_vector(0 downto 0) := (others => '0');
    signal pulse_rf_trigger_cal_trig : std_logic_vector(0 downto 0) := (others => '0');
    signal reg_irq_status_q   : std_logic_vector(31 downto 0);
    signal reg_ch_0_threshold_q   : std_logic_vector(31 downto 0);
    signal reg_ch_1_threshold_q   : std_logic_vector(31 downto 0);
    signal reg_ch_2_threshold_q   : std_logic_vector(31 downto 0);
    signal reg_ch_3_threshold_q   : std_logic_vector(31 downto 0);
    signal reg_rf_cmd_mbox_q   : std_logic_vector(31 downto 0);
    signal reg_rf_pkt_hdr_q   : std_logic_vector(31 downto 0);
    signal reg_rf_pkt_data_q   : std_logic_vector(31 downto 0);
    signal reg_rf_pkt_commit_q   : std_logic_vector(31 downto 0);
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

    lk_flight_lock_unlocked <= '1' when lk_flight_lock_step = to_unsigned(2, 4) else '0';
    -- Register FLIGHT_CTRL @ 0x10 (reset=0x8000)
    -- +---------+----------+-------+----------+----------+-------+
    -- | [31:16] |  [15:8]  | [7:6] |   [5]    |   [4]    | [3:1] |
    -- +---------+----------+-------+----------+----------+-------+
    -- |  rsvd   | PWM_LIM  | rsvd  | SAFE_REQ | WDT_KICK | MODE  |
    -- |   --    | RW (pct) |  --   |   W1S    |   W1P    |  RW   |
    -- +---------+----------+-------+----------+----------+-------+
    -- +--------+
    -- |  [0]   |
    -- +--------+
    -- | ENABLE |
    -- |   RW   |
    -- +--------+
    reg_flight_ctrl_q   <= (reg_flight_ctrl_a and reg_flight_ctrl_b) or (reg_flight_ctrl_b and reg_flight_ctrl_c) or (reg_flight_ctrl_a and reg_flight_ctrl_c);
    reg_flight_ctrl_err <= '1' when (reg_flight_ctrl_a /= reg_flight_ctrl_b) or (reg_flight_ctrl_b /= reg_flight_ctrl_c) else '0';
    flight_ctrl_enable_o <= reg_flight_ctrl_q(0);
    flight_ctrl_mode_o <= reg_flight_ctrl_q(3 downto 1);
    flight_ctrl_wdt_kick_pulse_o <= pulse_flight_ctrl_wdt_kick(0);
    flight_ctrl_safe_req_o <= reg_flight_ctrl_q(5);
    flight_ctrl_pwm_lim_o <= reg_flight_ctrl_q(15 downto 8);
    -- Register NAV_GAIN @ 0x14 (reset=0x10000)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |   KP   |
    -- |   RW   |
    -- +--------+
    nav_gain_kp_o <= reg_nav_gain_q(31 downto 0);
    -- Register ATTITUDE_REF @ 0x18 (reset=0x40000000)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |   Q0   |
    -- |   RW   |
    -- +--------+
    attitude_ref_q0_o <= reg_attitude_ref_q(31 downto 0);
    -- Register SENSOR_CFG @ 0x1C (reset=0x50064)
    -- +---------+----------+-----------+------------+
    -- | [31:20] | [19:17]  |   [16]    |   [15:0]   |
    -- +---------+----------+-----------+------------+
    -- |  rsvd   | GAIN_SEL | FILTER_EN | SAMPLE_DIV |
    -- |   --    |    RW    |    RW     |     RW     |
    -- +---------+----------+-----------+------------+
    reg_sensor_cfg_err <= reg_sensor_cfg_p xor (xor_reduce(reg_sensor_cfg_q));
    sensor_cfg_sample_div_o <= reg_sensor_cfg_q(15 downto 0);
    sensor_cfg_filter_en_o <= reg_sensor_cfg_q(16);
    sensor_cfg_gain_sel_o <= reg_sensor_cfg_q(19 downto 17);
    -- Register PYRO_ARM @ 0x20 (reset=0x0)
    -- +---------+--------+----------+
    -- | [31:17] |  [16]  |  [15:0]  |
    -- +---------+--------+----------+
    -- |  rsvd   | ARM_EN | ARM_CODE |
    -- |   --    |   RW   |    RW    |
    -- +---------+--------+----------+
    pyro_arm_arm_code_o <= reg_pyro_arm_q(15 downto 0);
    pyro_arm_arm_en_o <= reg_pyro_arm_q(16);
    -- Register GPIO_ATOMIC @ 0x24 (reset=0x530)
    -- +---------+--------+-----------+---------+
    -- | [31:12] | [11:8] |   [7:4]   |  [3:0]  |
    -- +---------+--------+-----------+---------+
    -- |  rsvd   |  LEDS  | PWR_RAILS | HEATERS |
    -- |   --    |   RW   |    RW     |   RW    |
    -- +---------+--------+-----------+---------+
    gpio_atomic_heaters_o <= reg_gpio_atomic_q(3 downto 0);
    gpio_atomic_pwr_rails_o <= reg_gpio_atomic_q(7 downto 4);
    gpio_atomic_leds_o <= reg_gpio_atomic_q(11 downto 8);
    -- Register ADC_CTRL @ 0x30 (reset=0x2F0)
    -- +---------+----------+---------+-------+-------+
    -- | [31:12] |  [11:8]  |  [7:4]  | [3:1] |  [0]  |
    -- +---------+----------+---------+-------+-------+
    -- |  rsvd   | AVG_LOG2 | CH_MASK | rsvd  | START |
    -- |   --    |    RW    |   RW    |  --   |  RW   |
    -- +---------+----------+---------+-------+-------+
    adc_ctrl_start_o <= reg_adc_ctrl_q(0);
    adc_ctrl_ch_mask_o <= reg_adc_ctrl_q(7 downto 4);
    adc_ctrl_avg_log2_o <= reg_adc_ctrl_q(11 downto 8);
    -- Register ADC_SAMPLE_CNT @ 0x34 (reset=0x0)
    -- +---------+--------+
    -- | [31:16] | [15:0] |
    -- +---------+--------+
    -- |  rsvd   | COUNT  |
    -- |   --    |   RO   |
    -- +---------+--------+
    -- Register RF_TRIGGER @ 0x38 (reset=0x0)
    -- +--------+----------+----------+
    -- | [31:2] |   [1]    |   [0]    |
    -- +--------+----------+----------+
    -- |  rsvd  | CAL_TRIG | TX_START |
    -- |   --   |   W1P    |   W1P    |
    -- +--------+----------+----------+
    rf_trigger_tx_start_pulse_o <= pulse_rf_trigger_tx_start(0);
    rf_trigger_cal_trig_pulse_o <= pulse_rf_trigger_cal_trig(0);
    -- Register IRQ_STATUS @ 0x3C (reset=0x0)
    -- +--------+-----------+------------+-----------+----------+
    -- | [31:4] |    [3]    |    [2]     |    [1]    |   [0]    |
    -- +--------+-----------+------------+-----------+----------+
    -- |  rsvd  | OVER_TEMP | WDT_EXPIRE | RF_LOCKED | ADC_DONE |
    -- |   --   |    W1C    |    W1C     |    W1C    |   W1C    |
    -- +--------+-----------+------------+-----------+----------+
    -- Register CH_0_THRESHOLD @ 0x40 (reset=0xFE000100)
    -- +----------+---------+
    -- | [31:16]  | [15:0]  |
    -- +----------+---------+
    -- | HIGH_LIM | LOW_LIM |
    -- | RW (mV)  | RW (mV) |
    -- +----------+---------+
    ch_0_threshold_low_lim_o <= reg_ch_0_threshold_q(15 downto 0);
    ch_0_threshold_high_lim_o <= reg_ch_0_threshold_q(31 downto 16);
    -- Register CH_1_THRESHOLD @ 0x44 (reset=0xFE000100)
    -- +----------+---------+
    -- | [31:16]  | [15:0]  |
    -- +----------+---------+
    -- | HIGH_LIM | LOW_LIM |
    -- | RW (mV)  | RW (mV) |
    -- +----------+---------+
    ch_1_threshold_low_lim_o <= reg_ch_1_threshold_q(15 downto 0);
    ch_1_threshold_high_lim_o <= reg_ch_1_threshold_q(31 downto 16);
    -- Register CH_2_THRESHOLD @ 0x48 (reset=0xFE000100)
    -- +----------+---------+
    -- | [31:16]  | [15:0]  |
    -- +----------+---------+
    -- | HIGH_LIM | LOW_LIM |
    -- | RW (mV)  | RW (mV) |
    -- +----------+---------+
    ch_2_threshold_low_lim_o <= reg_ch_2_threshold_q(15 downto 0);
    ch_2_threshold_high_lim_o <= reg_ch_2_threshold_q(31 downto 16);
    -- Register CH_3_THRESHOLD @ 0x4C (reset=0xFE000100)
    -- +----------+---------+
    -- | [31:16]  | [15:0]  |
    -- +----------+---------+
    -- | HIGH_LIM | LOW_LIM |
    -- | RW (mV)  | RW (mV) |
    -- +----------+---------+
    ch_3_threshold_low_lim_o <= reg_ch_3_threshold_q(15 downto 0);
    ch_3_threshold_high_lim_o <= reg_ch_3_threshold_q(31 downto 16);
    -- Register TELEM_FIFO @ 0x50 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  DATA  |
    -- |   RW   |
    -- +--------+
    ext_telem_fifo_wr_o    <= '1' when bus_wr = '1' and unsigned(req_addr) = to_unsigned(80, 12) and std_logic'('1') = '1' else '0';
    ext_telem_fifo_rd_o    <= '1' when bus_rd = '1' and unsigned(req_addr) = to_unsigned(80, 12) else '0';
    ext_telem_fifo_wdata_o <= wdata_int;
    -- Register RF_CMD_MBOX @ 0x54 (reset=0x0)
    -- +---------+--------+--------+
    -- | [31:24] | [23:8] | [7:0]  |
    -- +---------+--------+--------+
    -- |  rsvd   |  ARG   | OPCODE |
    -- |   --    |   RW   |   RW   |
    -- +---------+--------+--------+
    rf_cmd_mbox_opcode_o <= reg_rf_cmd_mbox_q(7 downto 0);
    rf_cmd_mbox_arg_o <= reg_rf_cmd_mbox_q(23 downto 8);
    -- Register RF_PKT_HDR @ 0x60 (reset=0x0)
    -- +---------+--------+--------+
    -- | [31:16] | [15:8] | [7:0]  |
    -- +---------+--------+--------+
    -- |  rsvd   |  LEN   | DST_ID |
    -- |   --    |   RW   |   RW   |
    -- +---------+--------+--------+
    rf_pkt_hdr_dst_id_o <= reg_rf_pkt_hdr_q(7 downto 0);
    rf_pkt_hdr_len_o <= reg_rf_pkt_hdr_q(15 downto 8);
    -- Register RF_PKT_DATA @ 0x64 (reset=0x0)
    -- +--------+
    -- | [31:0] |
    -- +--------+
    -- |  WORD  |
    -- |   RW   |
    -- +--------+
    rf_pkt_data_word_o <= reg_rf_pkt_data_q(31 downto 0);
    -- Register RF_PKT_COMMIT @ 0x68 (reset=0x0)
    -- +---------+------------+
    -- | [31:16] |   [15:0]   |
    -- +---------+------------+
    -- |  rsvd   | LAUNCH_TAG |
    -- |   --    |     RW     |
    -- +---------+------------+
    rf_pkt_commit_launch_tag_o <= reg_rf_pkt_commit_q(15 downto 0);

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
            lk_flight_lock_step <= (others => '0');
            lk_flight_lock_viol <= '0';
            lk_boot_cfg_lock_unlocked <= '1';
            lk_boot_cfg_lock_viol <= '0';
            reg_flight_ctrl_a <= "00000000000000001000000000000000"; reg_flight_ctrl_b <= "00000000000000001000000000000000"; reg_flight_ctrl_c <= "00000000000000001000000000000000";
            pulse_flight_ctrl_wdt_kick <= (others => '0');
            reg_nav_gain_q <= "00000000000000010000000000000000";
            reg_attitude_ref_q <= "01000000000000000000000000000000";
            reg_sensor_cfg_q <= "00000000000001010000000001100100"; reg_sensor_cfg_p <= '1';
            reg_pyro_arm_q <= "00000000000000000000000000000000";
            reg_gpio_atomic_q <= "00000000000000000000010100110000";
            reg_adc_ctrl_q <= "00000000000000000000001011110000";
            reg_adc_sample_cnt_q <= "00000000000000000000000000000000";
            reg_rf_trigger_q <= "00000000000000000000000000000000";
            pulse_rf_trigger_tx_start <= (others => '0');
            pulse_rf_trigger_cal_trig <= (others => '0');
            reg_irq_status_q <= "00000000000000000000000000000000";
            reg_ch_0_threshold_q <= "11111110000000000000000100000000";
            reg_ch_1_threshold_q <= "11111110000000000000000100000000";
            reg_ch_2_threshold_q <= "11111110000000000000000100000000";
            reg_ch_3_threshold_q <= "11111110000000000000000100000000";
            reg_rf_cmd_mbox_q <= "00000000000000000000000000000000";
            reg_rf_pkt_hdr_q <= "00000000000000000000000000000000";
            reg_rf_pkt_data_q <= "00000000000000000000000000000000";
            reg_rf_pkt_commit_q <= "00000000000000000000000000000000";
        elsif rising_edge(clk) then
            resp_valid <= req_valid;
            v_rdata    := (others => '0');
            v_err      := '0';
            v_matched  := false;
            lk_flight_lock_viol <= '0';
            lk_boot_cfg_lock_viol <= '0';
            reg_flight_ctrl_a <= reg_flight_ctrl_q; reg_flight_ctrl_b <= reg_flight_ctrl_q; reg_flight_ctrl_c <= reg_flight_ctrl_q;
            pulse_flight_ctrl_wdt_kick <= (others => '0');
            pulse_rf_trigger_tx_start <= (others => '0');
            pulse_rf_trigger_cal_trig <= (others => '0');
            if irq_status_adc_done_set_i = '1' then reg_irq_status_q(0) <= '1'; end if;
            if irq_status_rf_locked_set_i = '1' then reg_irq_status_q(1) <= '1'; end if;
            if irq_status_wdt_expire_set_i = '1' then reg_irq_status_q(2) <= '1'; end if;
            if irq_status_over_temp_set_i = '1' then reg_irq_status_q(3) <= '1'; end if;
            if req_valid = '1' then
                if unsigned(req_addr) = to_unsigned(0, 12) then
                    v_matched := true;
                    v_rdata := std_logic_vector(shift_left(resize(lk_flight_lock_step, 32), 1));
                    v_rdata(0) := lk_flight_lock_unlocked;
                    if bus_wr = '1' then
                        if lk_flight_lock_step = to_unsigned(0, 4) and wdata_int(31 downto 0) = "11001010111111101011101010111110" then lk_flight_lock_step <= to_unsigned(1, 4);
                        elsif lk_flight_lock_step = to_unsigned(1, 4) and wdata_int(31 downto 0) = "10100101010110100001001000110100" then lk_flight_lock_step <= to_unsigned(2, 4);
                        else lk_flight_lock_step <= (others => '0'); v_err := '1'; lk_flight_lock_viol <= '1'; end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(4, 12) then
                    v_matched := true;
                    v_rdata(0) := lk_boot_cfg_lock_unlocked;
                    if bus_wr = '1' then if lk_boot_cfg_lock_unlocked = '1' and wdata_int(0) = '0' then lk_boot_cfg_lock_unlocked <= '0'; elsif lk_boot_cfg_lock_unlocked = '0' then v_err := '1'; lk_boot_cfg_lock_viol <= '1'; end if; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(16, 12) then
                    v_matched := true;
                    v_rdata := reg_flight_ctrl_q;
                    if bus_wr = '1' then
                        if lk_flight_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_flight_ctrl_q;
                            v_next := (reg_flight_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111100111111") or (reg_flight_ctrl_q and "11111111111111110000000011000000");
                            reg_flight_ctrl_a <= v_next; reg_flight_ctrl_b <= v_next; reg_flight_ctrl_c <= v_next;
                            pulse_flight_ctrl_wdt_kick <= wdata_int(4 downto 4);
                            lk_flight_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(20, 12) then
                    v_matched := true;
                    v_rdata := reg_nav_gain_q;
                    if bus_wr = '1' then
                        if lk_flight_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_nav_gain_q;
                            v_next := (reg_nav_gain_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_nav_gain_q and "00000000000000000000000000000000");
                            reg_nav_gain_q <= v_next;
                            lk_flight_lock_step <= (others => '0');
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(24, 12) then
                    v_matched := true;
                    v_rdata := reg_attitude_ref_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_attitude_ref_q;
                            v_next := (reg_attitude_ref_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_attitude_ref_q and "00000000000000000000000000000000");
                            reg_attitude_ref_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(28, 12) then
                    v_matched := true;
                    v_rdata := reg_sensor_cfg_q;
                    if bus_wr = '1' then
                        if lk_boot_cfg_lock_unlocked = '0' then
                            v_err := '1';
                        else
                            v_next := reg_sensor_cfg_q;
                            v_next := (reg_sensor_cfg_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000011111111111111111111") or (reg_sensor_cfg_q and "11111111111100000000000000000000");
                            reg_sensor_cfg_q <= v_next; reg_sensor_cfg_p <= xor_reduce(v_next);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(32, 12) then
                    v_matched := true;
                    v_rdata := reg_pyro_arm_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_pyro_arm_q;
                            v_next := (reg_pyro_arm_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000011111111111111111") or (reg_pyro_arm_q and "11111111111111100000000000000000");
                            reg_pyro_arm_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(36, 12) then
                    v_matched := true;
                    v_rdata := reg_gpio_atomic_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_gpio_atomic_q;
                            for bit_index in 0 to 15 loop
                                if wmask(bit_index) = '1' and wmask(bit_index + 16) = '1' and wdata_int(bit_index + 16) = '1' then
                                    v_next(bit_index) := wdata_int(bit_index);
                                end if;
                            end loop;
                            v_next := (v_next and "00000000000000000000111111111111") or (reg_gpio_atomic_q and "11111111111111111111000000000000");
                            reg_gpio_atomic_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(48, 12) then
                    v_matched := true;
                    v_rdata := reg_adc_ctrl_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_adc_ctrl_q;
                            v_next := (reg_adc_ctrl_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000111111110001") or (reg_adc_ctrl_q and "11111111111111111111000000001110");
                            reg_adc_ctrl_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(52, 12) then
                    v_matched := true;
                    v_rdata := reg_adc_sample_cnt_q;
                    v_rdata(15 downto 0) := adc_sample_cnt_count_i;
                    if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(56, 12) then
                    v_matched := true;
                    v_rdata := reg_rf_trigger_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_rf_trigger_q;
                            v_next := (reg_rf_trigger_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000000011") or (reg_rf_trigger_q and "11111111111111111111111111111100");
                            reg_rf_trigger_q <= v_next;
                            pulse_rf_trigger_tx_start <= wdata_int(0 downto 0);
                            pulse_rf_trigger_cal_trig <= wdata_int(1 downto 1);
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(60, 12) then
                    v_matched := true;
                    v_rdata := reg_irq_status_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_irq_status_q;
                            v_next := (reg_irq_status_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000000000000000001111") or (reg_irq_status_q and "11111111111111111111111111110000");
                            v_next(0 downto 0) := reg_irq_status_q(0 downto 0) and not (wdata_int(0 downto 0) and wmask(0 downto 0));
                            v_next(1 downto 1) := reg_irq_status_q(1 downto 1) and not (wdata_int(1 downto 1) and wmask(1 downto 1));
                            v_next(2 downto 2) := reg_irq_status_q(2 downto 2) and not (wdata_int(2 downto 2) and wmask(2 downto 2));
                            v_next(3 downto 3) := reg_irq_status_q(3 downto 3) and not (wdata_int(3 downto 3) and wmask(3 downto 3));
                            v_next(0) := v_next(0) or irq_status_adc_done_set_i;
                            v_next(1) := v_next(1) or irq_status_rf_locked_set_i;
                            v_next(2) := v_next(2) or irq_status_wdt_expire_set_i;
                            v_next(3) := v_next(3) or irq_status_over_temp_set_i;
                            reg_irq_status_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(64, 12) then
                    v_matched := true;
                    v_rdata := reg_ch_0_threshold_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch_0_threshold_q;
                            v_next := (reg_ch_0_threshold_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_ch_0_threshold_q and "00000000000000000000000000000000");
                            reg_ch_0_threshold_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(68, 12) then
                    v_matched := true;
                    v_rdata := reg_ch_1_threshold_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch_1_threshold_q;
                            v_next := (reg_ch_1_threshold_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_ch_1_threshold_q and "00000000000000000000000000000000");
                            reg_ch_1_threshold_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(72, 12) then
                    v_matched := true;
                    v_rdata := reg_ch_2_threshold_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch_2_threshold_q;
                            v_next := (reg_ch_2_threshold_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_ch_2_threshold_q and "00000000000000000000000000000000");
                            reg_ch_2_threshold_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(76, 12) then
                    v_matched := true;
                    v_rdata := reg_ch_3_threshold_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_ch_3_threshold_q;
                            v_next := (reg_ch_3_threshold_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_ch_3_threshold_q and "00000000000000000000000000000000");
                            reg_ch_3_threshold_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(80, 12) then
                    v_matched := true;
                    v_rdata := ext_telem_fifo_rdata_i;
                end if;
                if unsigned(req_addr) = to_unsigned(84, 12) then
                    v_matched := true;
                    v_rdata := reg_rf_cmd_mbox_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_rf_cmd_mbox_q;
                            v_next := (reg_rf_cmd_mbox_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000111111111111111111111111") or (reg_rf_cmd_mbox_q and "11111111000000000000000000000000");
                            reg_rf_cmd_mbox_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(96, 12) then
                    v_matched := true;
                    v_rdata := reg_rf_pkt_hdr_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_rf_pkt_hdr_q;
                            v_next := (reg_rf_pkt_hdr_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111111111111") or (reg_rf_pkt_hdr_q and "11111111111111110000000000000000");
                            reg_rf_pkt_hdr_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(100, 12) then
                    v_matched := true;
                    v_rdata := reg_rf_pkt_data_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_rf_pkt_data_q;
                            v_next := (reg_rf_pkt_data_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "11111111111111111111111111111111") or (reg_rf_pkt_data_q and "00000000000000000000000000000000");
                            reg_rf_pkt_data_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(104, 12) then
                    v_matched := true;
                    v_rdata := reg_rf_pkt_commit_q;
                    if bus_wr = '1' then
                        if std_logic'('1') = '0' then
                            v_err := '1';
                        else
                            v_next := reg_rf_pkt_commit_q;
                            v_next := (reg_rf_pkt_commit_q and (not wmask)) or (wdata_int and wmask);
                            v_next := (v_next and "00000000000000001111111111111111") or (reg_rf_pkt_commit_q and "11111111111111110000000000000000");
                            reg_rf_pkt_commit_q <= v_next;
                        end if;
                    end if;
                end if;
                if unsigned(req_addr) = to_unsigned(256, 12) then
                    v_matched := true;
                    v_rdata := "01010010010001100100011100110001"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(260, 12) then
                    v_matched := true;
                    v_rdata := "10101000111100000100100011011010"; if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(264, 12) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(health_flags_r), 32));
                    if bus_wr = '1' then health_flags_r <= health_flags_r and (not wdata_int(7 downto 0)); end if;
                end if;
                if unsigned(req_addr) = to_unsigned(268, 12) then
                    v_matched := true;
                    v_rdata := std_logic_vector(resize(unsigned(fault_addr_r), 32)); if bus_wr = '1' then v_err := '1'; end if;
                end if;
                if unsigned(req_addr) = to_unsigned(272, 12) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(276, 12) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000000";
                end if;
                if unsigned(req_addr) = to_unsigned(280, 12) then
                    v_matched := true;
                    v_rdata := "00000000000000000000000000000001";
                end if;
                if not v_matched then v_err := '1'; health_flags_r(7) <= '1'; fault_addr_r <= req_addr; end if;
            end if;
            resp_rdata <= v_rdata;
            resp_err   <= v_err;
        end if;
    end process;

    irq_fault_o <= lk_flight_lock_viol or lk_boot_cfg_lock_viol or reg_flight_ctrl_err or reg_sensor_cfg_err or health_flags_r(0);
    irq_o       <= reg_irq_status_q(0) or reg_irq_status_q(1) or reg_irq_status_q(2) or reg_irq_status_q(3);
end architecture rtl;
