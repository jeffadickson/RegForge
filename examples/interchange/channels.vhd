-- @regforge_block name="channels" data_width=32
signal divisor : std_logic_vector(7 downto 0); -- @regforge rw offset=0x10 reset=4 desc="Prescale"
signal busy : std_logic; -- @regforge ro offset=0x14 hw=w
