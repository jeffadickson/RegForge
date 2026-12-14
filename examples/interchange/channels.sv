module channels;
    // @regforge_block name="channels" data_width=32
    logic [7:0] divisor; // @regforge rw offset=0x10 reset=4 desc="Prescale"
    logic busy;          // @regforge ro offset=0x14 hw=w
endmodule
