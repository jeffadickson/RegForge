-- =============================================================================
-- RegForge Live GHDL IEEE 1076-2008 Self-Checking Simulation Testbench
-- Exercises startracker_g4_regblock.vhd: Magic/Hash, 3-Byte Lock, TMR, Alias,
-- Atomic Upper-Half Write-Mask, HW Counter, 16-Word Burst Memory Window,
-- 128-Bit Wide Register, and Unmapped Error Detection!
-- =============================================================================
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity tb_vhdl_startracker_g4 is
end entity tb_vhdl_startracker_g4;

architecture sim of tb_vhdl_startracker_g4 is
    signal clk        : std_logic := '0';
    signal rst_n      : std_logic := '0';
    signal req_valid  : std_logic := '0';
    signal req_ready  : std_logic;
    signal req_write  : std_logic := '0';
    signal req_addr   : std_logic_vector(11 downto 0) := (others => '0');
    signal req_wdata  : std_logic_vector(31 downto 0) := (others => '0');
    signal req_wstrb  : std_logic_vector(3 downto 0)  := (others => '1');
    signal resp_valid : std_logic;
    signal resp_rdata : std_logic_vector(31 downto 0);
    signal resp_err   : std_logic;
    signal irq_fault  : std_logic;
    signal irq_o      : std_logic;

    signal wheel_en   : std_logic;
    signal mode_o     : std_logic_vector(2 downto 0);
    signal expose_p   : std_logic;
    signal kalman_en  : std_logic;
    signal cam_pwr    : std_logic;
    signal gyro_pwr   : std_logic;
    signal rw_pwr     : std_logic_vector(2 downto 0);
    signal heater_en  : std_logic;

    signal cnt_incr   : std_logic := '0';
    signal cnt_decr   : std_logic := '0';
    signal cnt_ovf    : std_logic;
    signal cnt_val    : std_logic_vector(31 downto 0);

    signal mem_en     : std_logic;
    signal mem_we     : std_logic;
    signal mem_addr   : std_logic_vector(3 downto 0);
    signal mem_wdata  : std_logic_vector(31 downto 0);
    signal mem_rdata  : std_logic_vector(31 downto 0) := (others => '0');

    signal key_w0, key_w1, key_w2, key_w3 : std_logic_vector(31 downto 0);

    type ram_t is array (0 to 15) of std_logic_vector(31 downto 0);
    signal star_lut : ram_t := (others => (others => '0'));
    signal done     : boolean := false;
begin
    clk <= not clk after 5 ns when not done else '0';

    -- Backing SRAM for 16-word STAR_CATALOG_LUT burst memory window
    p_ram : process(clk)
    begin
        if rising_edge(clk) then
            if mem_en = '1' and mem_we = '1' then
                star_lut(to_integer(unsigned(mem_addr))) <= mem_wdata;
            end if;
        end if;
    end process;
    mem_rdata <= star_lut(to_integer(unsigned(mem_addr)));

    u_dut : entity work.startracker_g4_regblock
        port map (
            clk                               => clk,
            rst_n                             => rst_n,
            req_valid                         => req_valid,
            req_ready                         => req_ready,
            req_write                         => req_write,
            req_addr                          => req_addr,
            req_wdata                         => req_wdata,
            req_wstrb                         => req_wstrb,
            resp_valid                        => resp_valid,
            resp_rdata                        => resp_rdata,
            resp_err                          => resp_err,
            irq_fault_o                       => irq_fault,
            irq_o                             => irq_o,
            adcs_mode_ctrl_wheel_en_o         => wheel_en,
            adcs_mode_ctrl_mode_o             => mode_o,
            adcs_mode_ctrl_expose_trig_pulse_o => expose_p,
            adcs_mode_ctrl_kalman_en_o        => kalman_en,
            power_switches_cam_pwr_o          => cam_pwr,
            power_switches_gyro_pwr_o         => gyro_pwr,
            power_switches_rw_pwr_o           => rw_pwr,
            power_switches_heater_en_o        => heater_en,
            pid_kp_kp_o                       => open,
            pid_kd_kd_o                       => open,
            thruster_arm_arm_sig_o            => open,
            thruster_arm_valve_en_o           => open,
            fifo_star_centroid_fifo_pop_o     => open,
            fifo_star_centroid_fifo_rdata_i   => (others => '0'),
            fifo_star_centroid_fifo_empty_i   => '1',
            fifo_telem_downlink_fifo_push_o   => open,
            fifo_telem_downlink_fifo_wdata_o  => open,
            fifo_telem_downlink_fifo_full_i   => '0',
            cnt_frame_counter_incr_i          => cnt_incr,
            cnt_frame_counter_decr_i          => cnt_decr,
            cnt_frame_counter_overflow_o      => cnt_ovf,
            cnt_frame_counter_val_o           => cnt_val,
            adcs_irq_status_frame_ready_set_i => '0',
            adcs_irq_status_slew_done_set_i   => '0',
            adcs_irq_status_star_lost_set_i   => '0',
            adcs_irq_status_wheel_sat_set_i   => '0',
            target_ra_microdeg_o              => open,
            target_dec_microdeg_o             => open,
            target_commit_max_rate_mdps_o     => open,
            target_commit_maneuver_id_o       => open,
            mem_star_catalog_lut_en_o         => mem_en,
            mem_star_catalog_lut_we_o         => mem_we,
            mem_star_catalog_lut_addr_o       => mem_addr,
            mem_star_catalog_lut_wdata_o      => mem_wdata,
            mem_star_catalog_lut_rdata_i      => mem_rdata,
            mission_auth_key_w0_word0_o       => key_w0,
            mission_auth_key_w1_word1_o       => key_w1,
            mission_auth_key_w2_word2_o       => key_w2,
            mission_auth_key_w3_word3_o       => key_w3
        );

    p_stim : process
        variable rd  : std_logic_vector(31 downto 0);
        variable err : std_logic;
        variable pass_cnt : integer := 0;

        procedure bus_wr(addr_v : in natural; data_v : in std_logic_vector(31 downto 0); err_o : out std_logic) is
        begin
            wait until falling_edge(clk);
            req_valid <= '1';
            req_write <= '1';
            req_addr  <= std_logic_vector(to_unsigned(addr_v, 12));
            req_wdata <= data_v;
            req_wstrb <= "1111";
            wait until rising_edge(clk);
            wait until falling_edge(clk);
            req_valid <= '0';
            req_write <= '0';
            err_o     := resp_err;
        end procedure;

        procedure bus_rd(addr_v : in natural; data_o : out std_logic_vector(31 downto 0); err_o : out std_logic) is
        begin
            wait until falling_edge(clk);
            req_valid <= '1';
            req_write <= '0';
            req_addr  <= std_logic_vector(to_unsigned(addr_v, 12));
            wait until rising_edge(clk);
            wait until falling_edge(clk);
            req_valid <= '0';
            data_o    := resp_rdata;
            err_o     := resp_err;
        end procedure;

        procedure check(cond : in boolean; tag : in string) is
        begin
            assert cond report "VHDL TB FAIL: " & tag severity failure;
            pass_cnt := pass_cnt + 1;
        end procedure;
    begin
        rst_n <= '0';
        for i in 1 to 4 loop wait until rising_edge(clk); end loop;
        rst_n <= '1';
        wait until rising_edge(clk);

        -- 1. Verify Auto-Health RF_MAGIC_ID (0x100)
        bus_rd(16#100#, rd, err);
        check(err = '0' and rd = x"52464731", "MAGIC_ID");

        -- 2. Verify 3-Byte Lock blocks write to ADCS_MODE_CTRL (0x004) while locked
        bus_wr(16#004#, x"00000027", err);
        check(err = '1', "LOCKED_WRITE_REJECTED");

        -- 3. Unlock ADCS_SAFE_LOCK ("STA" = 0x53 -> 0x54 -> 0x41)
        bus_wr(16#000#, x"00000053", err); check(err = '0', "LOCK_STEP1");
        bus_wr(16#000#, x"00000054", err); check(err = '0', "LOCK_STEP2");
        bus_wr(16#000#, x"00000041", err); check(err = '0', "LOCK_STEP3");
        bus_rd(16#000#, rd, err);          check(rd(0) = '1', "LOCK_UNLOCKED");

        -- 4. Protected write to TMR ADCS_MODE_CTRL succeeds + auto-relocks!
        bus_wr(16#004#, x"00000027", err); check(err = '0', "TMR_PROTECTED_WR");
        bus_rd(16#004#, rd, err);          check(err = '0' and rd = x"00000027", "TMR_READBACK");
        check(wheel_en = '1' and mode_o = "011" and kalman_en = '1', "TMR_HW_PORTS");

        -- 5. Zero-Flop Alias MODE_ALIAS (0x008) reads back identical storage!
        bus_rd(16#008#, rd, err);
        check(err = '0' and rd = x"00000027", "ALIAS_READBACK");

        -- 6. Verify auto-relock rejected next write
        bus_wr(16#004#, x"00000000", err);
        check(err = '1', "AUTO_RELOCK_ACTIVE");

        -- 7. Atomic Upper-Half Write-Mask POWER_SWITCHES (0x00C): reset = 0x22 (GYRO+HEATER)
        -- Update ONLY CAM_PWR(bit0)=1 and RW_PWR(bits 4:2)=7 -> mask=0x001D, data=0x001D
        bus_wr(16#00C#, x"001D001D", err); check(err = '0', "ATOMIC_WMASK_WR");
        bus_rd(16#00C#, rd, err);          check(rd = x"0000003F", "ATOMIC_WMASK_PRESERVED");
        check(cam_pwr = '1' and gyro_pwr = '1' and rw_pwr = "111" and heater_en = '1', "ATOMIC_HW_PORTS");

        -- 8. Hardware Counter FRAME_COUNTER (0x024)
        wait until falling_edge(clk); cnt_incr <= '1';
        for i in 1 to 5 loop wait until rising_edge(clk); end loop;
        wait until falling_edge(clk); cnt_incr <= '0';
        bus_rd(16#024#, rd, err);
        check(err = '0' and rd = x"00000005", "HW_COUNTER_INCR");

        -- 9. 16-Word Burst Memory Window STAR_CATALOG_LUT (0x080..0x0BC)
        for i in 0 to 15 loop
            bus_wr(16#080# + i * 4, std_logic_vector(to_unsigned(16#57A00000# + i, 32)), err);
            check(err = '0', "MEM_WIN_WR");
        end loop;
        for i in 0 to 15 loop
            bus_rd(16#080# + i * 4, rd, err);
            check(err = '0' and rd = std_logic_vector(to_unsigned(16#57A00000# + i, 32)), "MEM_WIN_RD");
        end loop;

        -- 10. 128-Bit Wide Auto-Split MISSION_AUTH_KEY (0x0C0..0x0CC)
        for i in 0 to 3 loop
            bus_wr(16#0C0# + i * 4, x"CAFE000" & std_logic_vector(to_unsigned(i, 4)), err);
            check(err = '0', "WIDE128_WR");
        end loop;
        check(key_w0 = x"CAFE0000" and key_w3 = x"CAFE0003", "WIDE128_PORTS");

        -- 11. Unmapped Address Error
        bus_rd(16#3FC#, rd, err);
        check(err = '1', "UNMAPPED_ERR");

        report "=== GHDL VHDL-2008 Live Simulation (startracker_g4): " & integer'image(pass_cnt) & " PASSED, 0 FAILED ===";
        done <= true;
        wait;
    end process;
end architecture sim;
