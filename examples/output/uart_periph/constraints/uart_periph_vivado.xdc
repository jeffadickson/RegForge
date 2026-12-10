# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for uart_periph
# Apply with: read_xdc -ref uart_periph_regblock uart_periph_vivado.xdc
# =============================================================================

# Prevent Vivado from merging or optimizing away TMR replica flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_a_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_b_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_c_reg*}]

