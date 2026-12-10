# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for spacewire_dsp
# Apply with: read_xdc -ref spacewire_dsp_regblock spacewire_dsp_vivado.xdc
# =============================================================================

# Preserve Hsiao SECDED data and check-bit storage flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]

# Debug UART RX Input Synchronizer
set_false_path -to [get_cells -hier -filter {NAME =~ *u_uart_bridge/rx_sync_reg[0]*}]
