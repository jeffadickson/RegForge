# =============================================================================
# RegForge Portable SDC Constraints (Microchip Libero/RTG4, Lattice, Gowin) for spacecraft_ctrl
# =============================================================================

# CDC Async First-Stage Synchronizer False Paths
set_false_path -to [get_pins -hierarchical *sync_pipe*0*/D]
# Tight inter-stage metastability settling delay (adjacent placement guidance)
set_max_delay 2.0 -from [get_cells -hierarchical *sync_pipe*0*] -to [get_cells -hierarchical *sync_pipe*1*]
# MCP & Bus Mailbox coherent payload crossing bound
set_max_delay 4.0 -from [get_cells -hierarchical *src_hold*] -to [get_cells -hierarchical *dst_data*]
set_max_delay 4.0 -from [get_cells -hierarchical *msg_reg*] -to [get_cells -hierarchical *dst_data*]
