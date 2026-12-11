using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>
/// Generates vendor-specific scoped timing and preservation constraints (XDC / SDC)
/// for CDC synchronizers, MCP data-hold crossings, and TMR/SECDED flop protection.
/// </summary>
public static class ConstraintsGenerator
{
    public static string GenerateXdc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        sb.AppendLine($"# =============================================================================");
        sb.AppendLine($"# RegForge Scoped Xilinx/AMD Vivado Constraints (.xdc) for {pfx}");
        sb.AppendLine($"# Apply with: read_xdc -ref {pfx}_regblock {pfx}_vivado.xdc");
        sb.AppendLine($"# =============================================================================");
        sb.AppendLine();

        if (block.HasAnyCdc)
        {
            sb.AppendLine("# CDC Synchronizer Stage-0 Async Input False Paths & Tight Inter-Stage Delays");
            sb.AppendLine("set_false_path -to [get_cells -hier -filter {NAME =~ *u_*/sync_pipe_reg[0]*}]");
            sb.AppendLine("set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *src_hold_reg*}] -to [get_cells -hier -filter {NAME =~ *dst_data_reg*}] 4.0");
            sb.AppendLine("set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *msg_reg_reg*}] -to [get_cells -hier -filter {NAME =~ *dst_data_reg*}] 4.0");
            sb.AppendLine("set_max_delay -datapath_only -from [get_cells -hier -filter {NAME =~ *src_gray_r_reg*}] -to [get_cells -hier -filter {NAME =~ *u_gray_ff/sync_pipe_reg[0]*}] 4.0");
            sb.AppendLine();
        }

        if (block.HasAnyTmr)
        {
            sb.AppendLine("# Prevent Vivado from merging or optimizing away TMR replica flip-flops");
            sb.AppendLine("set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_a_reg*}]");
            sb.AppendLine("set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_b_reg*}]");
            sb.AppendLine("set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_tmr_*/q_c_reg*}]");
            sb.AppendLine();
        }

        if (block.HasAnySecded)
        {
            sb.AppendLine("# Preserve Hsiao SECDED data and check-bit storage flip-flops");
            sb.AppendLine("set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/data_q_reg*}]");
            sb.AppendLine("set_property DONT_TOUCH true [get_cells -hier -filter {NAME =~ *u_secded_*/cb_q_reg*}]");
            sb.AppendLine();
        }

        if (block.UartDebug.Enabled)
        {
            sb.AppendLine("# Debug UART RX Input Synchronizer");
            sb.AppendLine("set_false_path -to [get_cells -hier -filter {NAME =~ *u_uart_bridge/rx_sync_reg[0]*}]");
        }

        return sb.ToString();
    }

    public static string GenerateSdc(RegisterBlock block)
    {
        var sb = new StringBuilder();
        string pfx = block.Name;
        sb.AppendLine($"# =============================================================================");
        sb.AppendLine($"# RegForge Portable SDC Constraints (Microchip Libero/RTG4, Lattice, Gowin) for {pfx}");
        sb.AppendLine($"# =============================================================================");
        sb.AppendLine();
        if (block.HasAnyCdc)
        {
            sb.AppendLine("# CDC Async First-Stage Synchronizer False Paths");
            sb.AppendLine("set_false_path -to [get_pins -hierarchical *sync_pipe*0*/D]");
            sb.AppendLine("# Tight inter-stage metastability settling delay (adjacent placement guidance)");
            sb.AppendLine("set_max_delay 2.0 -from [get_cells -hierarchical *sync_pipe*0*] -to [get_cells -hierarchical *sync_pipe*1*]");
            sb.AppendLine("# MCP & Bus Mailbox coherent payload crossing bound");
            sb.AppendLine("set_max_delay 4.0 -from [get_cells -hierarchical *src_hold*] -to [get_cells -hierarchical *dst_data*]");
            sb.AppendLine("set_max_delay 4.0 -from [get_cells -hierarchical *msg_reg*] -to [get_cells -hierarchical *dst_data*]");
        }
        return sb.ToString();
    }
}
