-- Replay exactly the same transactions as the SystemVerilog bench.
library ieee;
use ieee.std_logic_1164.all;
use std.textio.all;
entity contract is end entity;
architecture replay of contract is
    signal clk, rst_n, valid, wr, ready, response, err : std_logic := '0';
    signal addr : std_logic_vector(7 downto 0) := (others => '0');
    signal data, result : std_logic_vector(31 downto 0);
    signal strb : std_logic_vector(3 downto 0);
    signal pins : std_logic_vector(15 downto 0);
begin
    clk <= not clk after 5 ns;
    dut: entity work.minimal_gpio_regblock port map (
        clk, rst_n, valid, ready, wr, addr, data, strb, response, result, err,
        open, open, open, open, pins, open, open, open);
    process
        file trace : text open read_mode is "transactions.txt";
        variable row : line;
        variable w, e : std_logic;
        variable a : std_logic_vector(addr'range);
        variable d, expected : std_logic_vector(data'range);
        variable s : std_logic_vector(strb'range);
        variable p : std_logic_vector(pins'range);
        variable n : natural := 0;
    begin
        wait until falling_edge(clk);
        wait until falling_edge(clk);
        rst_n <= '1';
        while not endfile(trace) loop
            readline(trace,row);
            read(row,w); hread(row,a); hread(row,d); hread(row,s); hread(row,p);
            read(row,e); hread(row,expected);
            valid <= '1'; wr <= w; addr <= a; data <= d; strb <= s; pins <= p;
            wait until rising_edge(clk); wait for 1 ns;
            n := n+1;
            assert ready='1' and response='1' and err=e and
                (w='1' or e='1' or result=expected)
                report "row " & natural'image(n) & " addr=" & to_hstring(a) &
                  " got=" & to_hstring(result) & " expected=" & to_hstring(expected) &
                  " err=" & std_logic'image(err) & " expected=" & std_logic'image(e) severity failure;
            wait until falling_edge(clk);
        end loop;
        assert n=8197 report "Incomplete replay" severity failure;
        report "VHDL: 8197 transactions passed";
        std.env.finish;
    end process;
end architecture;
