-- Replay exactly the same transactions as the SystemVerilog bench.
library ieee;
use ieee.std_logic_1164.all;
use std.textio.all;
entity contract is
    generic (fixture : natural range 0 to 2 := 0; trace_name : string := "transactions.txt"; total : natural := 8197);
end entity;
architecture replay of contract is
    signal clk, rst_n, valid, wr, ready, response, err : std_logic := '0';
    signal addr : std_logic_vector(7 downto 0) := (others => '0');
    signal data, result : std_logic_vector(31 downto 0);
    signal strb : std_logic_vector(3 downto 0);
    signal gpio_out, gpio_dir, period : std_logic_vector(15 downto 0);
    signal duty : std_logic_vector(7 downto 0);
    signal enable, start_link, auto_start, disable_link : std_logic;
    signal tag : std_logic_vector(15 downto 0);
    signal divisor : std_logic_vector(7 downto 0);
    signal route : std_logic_vector(31 downto 0);
    signal pins : std_logic_vector(15 downto 0);
begin
    clk <= not clk after 5 ns;
    events: if fixture=2 generate
        dut: entity work.masked_events_regblock port map (
            clk, rst_n, valid, ready, wr, addr, data, strb, response, result, err,
            open, open, pins);
    end generate;
    spacewire: if fixture=1 generate
        dut: entity work.spacewire_dsp_regblock port map (
            clk, rst_n, valid, ready, wr, "00" & addr, data, strb, response, result, err,
            open, open, tag, divisor, disable_link, auto_start, start_link, route,
            pins(7 downto 0), pins(12), pins(11 downto 8));
    end generate;
    gpio: if fixture=0 generate
        dut: entity work.minimal_gpio_regblock port map (
            clk, rst_n, valid, ready, wr, addr, data, strb, response, result, err,
            open, open, gpio_out, gpio_dir, pins, enable, duty, period);
    end generate;
    process
        file trace : text open read_mode is trace_name;
        variable row : line;
        variable w, e : std_logic;
        variable a : std_logic_vector(addr'range);
        variable d, expected : std_logic_vector(data'range);
        variable s : std_logic_vector(strb'range);
        variable p : std_logic_vector(pins'range);
        variable expected_pins : std_logic_vector(63 downto 0);
        variable n : natural := 0;
    begin
        wait until falling_edge(clk);
        wait until falling_edge(clk);
        rst_n <= '1';
        while not endfile(trace) loop
            readline(trace,row);
            read(row,w); hread(row,a); hread(row,d); hread(row,s); hread(row,p);
            read(row,e); hread(row,expected);
            if fixture/=2 then hread(row, expected_pins); end if;
            valid <= '1'; wr <= w; addr <= a; data <= d; strb <= s; pins <= p;
            wait until rising_edge(clk); wait for 1 ns;
            n := n+1;
            assert ready='1' and response='1' and err=e and
                (w='1' or e='1' or result=expected)
                report "row " & natural'image(n) & " addr=" & to_hstring(a) &
                  " got=" & to_hstring(result) & " expected=" & to_hstring(expected) &
                  " err=" & std_logic'image(err) & " expected=" & std_logic'image(e) severity failure;
            if fixture=0 then
                assert (gpio_out & gpio_dir & period & duty & "0000000" & enable) = expected_pins
                    report "pin mismatch row " & natural'image(n) severity failure;
            elsif fixture=1 then
                assert (start_link & auto_start & disable_link & "00000" & divisor & tag & route) = expected_pins
                    report "SpaceWire pin mismatch row " & natural'image(n) severity failure;
            end if;
            wait until falling_edge(clk);
        end loop;
        assert n=total report "Incomplete replay" severity failure;
        report "VHDL: " & natural'image(n) & " transactions passed";
        std.env.finish;
    end process;
end architecture;
