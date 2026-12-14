-- Direct-bus transaction oracle for coherent.rfg and coherent.cameo.
library ieee;
use ieee.std_logic_1164.all;
use ieee.numeric_std.all;

entity wide_probe is end entity;
architecture test of wide_probe is
    subtype word is std_logic_vector(31 downto 0);
    function data(x : natural) return word is
    begin
        return std_logic_vector(to_unsigned(x, 32));
    end function;
    signal clk, rst_n, valid, wr, ready, done, err : std_logic := '0';
    signal addr : std_logic_vector(11 downto 0);
    signal strb : std_logic_vector(3 downto 0);
    signal wdata, rdata, w0, w1, w2, w3, lo, hi : word;
    signal tick1 : word := data(52);
    signal tick2 : word := data(53);
    signal rate : word := data(102);
begin
    clk <= not clk after 5 ns;
    dut : entity work.coherent_regblock port map (
        clk, rst_n, valid, ready, wr, addr, wdata, strb, done, rdata, err,
        open, open, w0, w1, w2, w3, data(51), tick1, tick2, lo, hi, data(101), rate);
    process
        procedure beat(write_mode : std_logic; offset, value, mask : natural; error : std_logic) is
        begin
            valid <= '1'; wr <= write_mode; addr <= std_logic_vector(to_unsigned(offset, 12));
            wdata <= data(value); strb <= std_logic_vector(to_unsigned(mask, 4));
            wait until rising_edge(clk); wait for 1 ns;
            assert ready = '1' and done = '1' and err = error
                report "bad response at " & integer'image(offset) severity failure;
            if write_mode = '0' and error = '0' then
                assert rdata = data(value)
                    report "bad data at " & integer'image(offset) & " got " & to_hstring(rdata) severity failure;
            end if;
            valid <= '0';
        end procedure;
    begin
        wait for 16 ns; rst_n <= '1';
        beat('1',12,77,15,'1');
        beat('1',0,1,15,'0'); beat('1',4,2,15,'0'); beat('1',8,3,15,'0');
        assert w3 & w2 & w1 & w0 = x"fedcba98765432100123456789abcdef" report "premature update" severity failure;
        beat('1',12,4,15,'0');
        assert w3 & w2 & w1 & w0 = x"00000004000000030000000200000001" report "commit" severity failure;
        beat('1',32,99,15,'0'); beat('1',40,98,3,'1'); beat('1',40,98,15,'1');
        beat('1',32,33,15,'0'); beat('1',32,44,15,'0');
        assert lo = data(1) and hi = data(9) report "partial write leaked" severity failure;
        beat('1',40,55,15,'0');
        assert lo = data(44) and hi = data(55) report "limits commit" severity failure;
        beat('0',20,0,0,'1'); beat('0',16,51,0,'0');
        tick1 <= data(62); tick2 <= data(63);
        beat('0',48,101,0,'0'); rate <= data(202);
        beat('0',20,52,0,'0'); beat('0',56,102,0,'0'); beat('0',24,53,0,'0');
        beat('0',24,0,0,'1'); beat('0',16,51,0,'0'); beat('0',20,62,0,'0');
        beat('1',32,73,15,'0');
        rst_n <= '0'; wait until rising_edge(clk); wait for 1 ns; rst_n <= '1';
        beat('1',40,93,15,'1'); beat('0',24,0,0,'1');
        report "wide probe passed";
        std.env.finish;
        wait;
    end process;
end architecture;
