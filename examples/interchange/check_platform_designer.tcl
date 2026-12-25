# RF-EXCHANGE-PLATFORM. Run with qsys-script in the fresh directory
# containing the channels component and its generated rtl files.
package require qsys
set here [file dirname [file normalize [info script]]]
set expected [dict create]
set f [open [file join $here channels.ports] r]
while {[gets $f row] >= 0} {
    if {[llength $row] != 5} {error "Expected five columns in $row"}
    lassign $row iface port role direction width
    if {[dict exists $expected $port]} {error "Duplicate pin $port"}
    dict set expected $port [list $iface $role [string tolower $direction] $width]
}
close $f
if {[dict size $expected] != 28} {error "Incomplete reviewed inventory"}
if {![file isfile channels_axi4_lite_hw.tcl] || [file exists rf_import.qsys]} {
    error "Use a fresh channels directory"
}

# Inspect the discovered child, independently of the producer's Tcl text.
create_system rf_import
add_instance channels_0 channels_axi4_lite 1.0
set names [lsort [get_instance_interfaces channels_0]]
if {$names ne {clock peripheral reset s_axi}} {error "Unexpected interfaces $names"}
foreach iface $names {
    foreach port [get_instance_interface_ports channels_0 $iface] {
        set role [get_instance_port_property channels_0 $port ROLE]
        set direction [string tolower [get_instance_port_property channels_0 $port DIRECTION]]
        set width [get_instance_port_property channels_0 $port WIDTH]
        set actual [list $iface $role $direction $width]
        if {$actual ne [dict get $expected $port]} {error "Wrong mapping for $port ($actual)"}
        dict unset expected $port
    }
}
if {[dict size $expected]} {error "Missing ports [dict keys $expected]"}
foreach {iface property value} {
    reset associatedClock clock
    s_axi associatedClock clock
    s_axi associatedReset reset
} {
    if {[get_instance_interface_property channels_0 $iface $property] ne $value} {
        error "$iface $property must refer to $value"
    }
}
foreach {name kind} {clock clock reset reset s_axi axi4lite peripheral conduit} {
    add_interface $name $kind end
    set_interface_property $name EXPORT_OF channels_0.$name
}
save_system rf_import.qsys
puts "REGFORGE_PD_IMPORT_PASS"
