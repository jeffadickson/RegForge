# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for spacecraft_ctrl
# Apply with: read_xdc -ref spacecraft_ctrl_regblock spacecraft_ctrl_vivado.xdc
# =============================================================================

# CDC Synchronizer Stage-0 Async Input False Paths & Tight Inter-Stage Delays
set_false_path -to [get_cells -hier -filter {NAME =~ *u_*/sync_pipe_reg[0]*}]
set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *src_hold_reg*}] -to [get_cells -hier -filter {NAME =~ *dst_data_reg*}] 4.0
set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *msg_reg_reg*}] -to [get_cells -hier -filter {NAME =~ *dst_data_reg*}] 4.0
set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *src_gray_r_reg*}] -to [get_cells -hier -filter {NAME =~ *u_gray_ff/sync_pipe_reg[0]*}] 4.0

# Prevent Vivado from merging or optimizing away TMR replica flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_a_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_b_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_c_reg*}]

# Preserve Hsiao SECDED data and check-bit storage flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]

# Debug UART RX Input Synchronizer
set_false_path -to [get_cells -hier -filter {NAME =~ *u_uart_bridge/rx_sync_reg[0]*}]
