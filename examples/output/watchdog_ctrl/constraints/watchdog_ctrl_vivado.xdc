# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for watchdog_ctrl
# Apply with: read_xdc -ref watchdog_ctrl_regblock watchdog_ctrl_vivado.xdc
# =============================================================================

# Prevent Vivado from merging or optimizing away TMR replica flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_a_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_b_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_c_reg*}]

# Preserve Hsiao SECDED data and check-bit storage flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]

# Debug UART RX Input Synchronizer
set_false_path -to [get_cells -hier -filter {NAME =~ *u_uart_bridge/rx_sync_reg[0]*}]
