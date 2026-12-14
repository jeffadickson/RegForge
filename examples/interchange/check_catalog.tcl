# RF-EXCHANGE-PLATFORM. Test the channels example with a fresh packaging and
# consumer project. The working directory must contain the generated recipe.
if {[llength $argv] != 1} { error "Pass one installed FPGA part" }
set part [lindex $argv 0]
if {![file isfile package.tcl] || [file exists catalog]} {
    error "Run in a fresh channels output directory containing package.tcl"
}
set argv [list $part [file join [pwd] packaged]]
source package.tcl

# This independent inventory describes the reviewed 32-bit, 12-bit-address fixture.
set expected [dict create]
foreach {direction width signals} {
    in 1 {s_axi_aclk s_axi_aresetn s_axi_awvalid s_axi_wvalid s_axi_bready s_axi_arvalid s_axi_rready state_busy_i}
    in 3 {s_axi_awprot s_axi_arprot}
    in 4 {s_axi_wstrb}
    in 12 {s_axi_awaddr s_axi_araddr}
    in 32 {s_axi_wdata}
    out 1 {s_axi_awready s_axi_wready s_axi_bvalid s_axi_arready s_axi_rvalid irq_fault_o irq_o ecc_scrub_pulse_o ctrl_start_o}
    out 2 {s_axi_bresp s_axi_rresp}
    out 8 {ctrl_div_o}
    out 32 {s_axi_rdata}
    out 64 {health_summary_o}
} {
    foreach name $signals {dict set expected $name [list $direction $width]}
}
foreach port [ipx::get_ports -of_objects $core] {
    set name [get_property NAME $port]
    lassign [dict get $expected $name] direction width
    set left [get_property SIZE_LEFT $port]
    set right [get_property SIZE_RIGHT $port]
    set bits [expr {$left eq "" ? 1 : abs($left - $right) + 1}]
    if {$bits != $width || [get_property DIRECTION $port] ne $direction} {
        error "Wrong geometry for $name"
    }
    dict unset expected $name
}
if {[dict size $expected]} {error "Missing ports [dict keys $expected]"}
foreach {interface size} {s_axi 19 s_axi_aclk 1 s_axi_aresetn 1} {
    set bus [ipx::get_bus_interfaces $interface -of_objects $core]
    if {[llength [ipx::get_port_maps -of_objects $bus]] != $size} {
        error "Missing signals in $interface"
    }
}
close_project
create_project rf_probe [file join [pwd] catalog] -part $part
set_property ip_repo_paths [list $output] [current_project]
update_ip_catalog
set vlnv regforge.local:user:channels_axi4_lite:1.0
if {[llength [get_ipdefs -all $vlnv]] != 1} {error "Catalog lookup failed for $vlnv"}
create_ip -vlnv $vlnv -module_name checked_channels
generate_target all [get_ips checked_channels]
puts "REGFORGE_CATALOG_PASS"
