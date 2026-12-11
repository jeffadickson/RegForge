# -----------------------------------------------------------------------------
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
# SPDX-License-Identifier: MIT
# Author: Avionics FPGA & Embedded Team
# 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
# File: constraints/adc24_ctrl_vivado.xdc | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
# -----------------------------------------------------------------------------
# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for adc24_ctrl
# Apply with: read_xdc -ref adc24_ctrl_regblock adc24_ctrl_vivado.xdc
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
# End of RegForge auto-generated artifact — Do not edit manually.
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# -----------------------------------------------------------------------------
