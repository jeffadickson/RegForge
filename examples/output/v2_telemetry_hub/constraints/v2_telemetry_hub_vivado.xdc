# -----------------------------------------------------------------------------
# DO-254 DAL-B SHARED LIBRARY
# Copyright (c) 2026 RegForge Aerospace Systems
# SPDX-License-Identifier: MIT
# File: constraints/v2_telemetry_hub_vivado.xdc | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
# -----------------------------------------------------------------------------
# =============================================================================
# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for v2_telemetry_hub
# Apply with: read_xdc -ref v2_telemetry_hub_regblock v2_telemetry_hub_vivado.xdc
# =============================================================================

# Prevent Vivado from merging or optimizing away TMR replica flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_a_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_b_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_c_reg*}]

# Preserve Hsiao SECDED data and check-bit storage flip-flops
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]
set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]

