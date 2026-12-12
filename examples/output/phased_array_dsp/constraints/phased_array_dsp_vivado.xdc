# -----------------------------------------------------------------------------
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
# SPDX-License-Identifier: MIT
# Author: RF FPGA Architecture Team
# Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
# File: constraints/phased_array_dsp_vivado.xdc | Block: phased_array_dsp v1.0.0 | Schema: 0x7B550336
# -----------------------------------------------------------------------------
# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for phased_array_dsp
# Apply with: read_xdc -ref phased_array_dsp_regblock phased_array_dsp_vivado.xdc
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
# -----------------------------------------------------------------------------
# Verify Schema Hash Against FPGA Bitstream
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# -----------------------------------------------------------------------------
