# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for sensor_hub
# Apply with: read_xdc -ref sensor_hub_regblock sensor_hub_vivado.xdc
# =============================================================================

# Preserve Hsiao SECDED data and check-bit storage flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]

