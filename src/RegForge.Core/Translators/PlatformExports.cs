using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Analysis;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>Describe audited address windows and existing AXI4-Lite wrappers to platform integration tools.</summary>
public static class PlatformExports
{
    /// <summary>One physical device, its Linux binding and its byte aperture.</summary>
    public sealed record Device(string Name, string Compatible, ulong Base, ulong Size)
    {
        /// <summary>Optional board-owned clock and interrupt connections, with raw provider cells.</summary>
        public Binding? Wiring { get; init; }
    }

    /// <summary>Device tree label and binding-specific unsigned cells for a provider.</summary>
    public sealed record Provider(string Label, uint[] Cells);

    /// <summary>Compatible value and board resources. Hardware routes must be supplied explicitly.</summary>
    public sealed record Binding(string Compatible, Provider? Clock = null, Provider? Interrupt = null);

    /// <summary>Bind each physical leaf once, rejecting unknown or omitted paths.</summary>
    public static string DeviceTreeWithBindings(SocLayout layout, IReadOnlyDictionary<string, Binding> bindings)
    {
        var leaves = layout.Windows.Where(w => w.Kind == "leaf").ToArray();
        if (bindings.Count != leaves.Length) throw new InvalidDataException("One device binding per leaf required.");
        return DeviceTree(leaves.Select(w =>
        {
            if (!bindings.TryGetValue(w.Path, out var entry) || entry == null || string.IsNullOrWhiteSpace(entry.Compatible))
                throw new InvalidDataException($"Missing compatible for {w.Path}.");
            return new Device(w.Path, entry.Compatible, w.Base, w.Size) { Wiring = entry };
        }));
    }

    /// <summary>Render leaf devices using assigned physical windows. Every binding must be explicit.</summary>
    public static string DeviceTree(SocLayout layout, IReadOnlyDictionary<string, string> bindings) =>
        DeviceTree(layout.Windows.Where(w => w.Kind == "leaf").Select(w => new Device(
            w.Path, bindings.TryGetValue(w.Path, out string? value) ? value :
                throw new InvalidDataException($"Missing compatible for {w.Path}."), w.Base, w.Size)));

    /// <summary>Generate a root include using two address cells and two size cells in most-significant-first order.</summary>
    public static string DeviceTree(IEnumerable<Device> devices)
    {
        static string Pair(ulong n) => $"0x{n >> 32:x} 0x{n & uint.MaxValue:x}";
        var sb = new StringBuilder("/ {\n    #address-cells = <2>;\n    #size-cells = <2>;\n");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        UInt128 end = 0;
        foreach (var d in devices.OrderBy(d => d.Base))
        {
            string name = d.Name.ToLowerInvariant().Replace('_', '-').Replace('.', '-');
            if (!Regex.IsMatch(name, @"\A[a-z][a-z0-9-]{0,30}\z") ||
                !Regex.IsMatch(d.Compatible, @"\A[a-z0-9][a-z0-9.-]*,[a-z0-9][a-z0-9.+_-]*\z"))
                throw new InvalidDataException($"Invalid device name or compatible for {d.Name}.");
            if (d.Size == 0 || d.Base < end || !seen.Add(name))
                throw new InvalidDataException($"Duplicate or overlapping device {name}.");
            end = (UInt128)d.Base + d.Size;
            if (end > (UInt128)ulong.MaxValue + 1) throw new InvalidDataException("Device exceeds 64-bit address space.");
            sb.AppendLine($"    {name}@{d.Base:x} {{");
            sb.AppendLine($"        compatible = \"{d.Compatible}\";");
            sb.AppendLine($"        reg = <{Pair(d.Base)} {Pair(d.Size)}>;");
            // Use provider labels instead of assigning phandles. The board DTS owns providers.
            void Connection(string key, Provider? provider, int minimumCells)
            {
                if (provider == null) return;
                if (string.IsNullOrWhiteSpace(provider.Label) ||
                    !Regex.IsMatch(provider.Label, @"\A[A-Za-z_][A-Za-z0-9_]*\z") ||
                    provider.Cells == null || provider.Cells.Length < minimumCells || provider.Cells.Length > 16)
                    throw new InvalidDataException($"Invalid {key} provider or cells on {d.Name}.");
                string args = string.Concat(provider.Cells.Select(cell => $" 0x{cell:x}"));
                sb.AppendLine($"        {key} = <&{provider.Label}{args}>;");
            }
            Connection("clocks", d.Wiring?.Clock, 0);
            Connection("interrupts-extended", d.Wiring?.Interrupt, 1);
            sb.AppendLine("    };");
        }
        if (seen.Count == 0) throw new InvalidDataException("No device windows.");
        return sb.AppendLine("};").ToString();
    }

    internal static string DeviceTree(ExchangeMap map, TranslationOptions options)
    {
        ulong minimum = map.Block.Registers.Max(r => checked(r.Offset + (ulong)((r.Width + 7) / 8)));
        if (options.Size is not { } size || size < minimum || options.Compatible == null || options.BaseAddress is not { } address)
            throw new InvalidDataException($"Supply --compatible, --base and --size >= {minimum} bytes.");
        return DeviceTree([new Device(map.Block.Name, options.Compatible, address, size)]);
    }

    // Take ports and file dependencies from the same audited RTL that generation publishes.
    private static (string Top, List<GeneratedFile> Files, string Wrapper) Setup(ExchangeMap map)
    {
        var b = map.Block;
        if (b.DataWidth is not (32 or 64) || !b.Buses.Contains(BusProtocol.Axi4Lite))
            throw new InvalidDataException("Packaging requires a 32- or 64-bit AXI4-Lite target.");
        string top = SemanticRegisterCheck.Identifier(b.Name) + "_axi4_lite";
        var result = RegForgePipeline.ElaborateAndGenerate(b, [], EmitTargets.Verilog | EmitTargets.Axi4Lite);
        if (result.HasErrors || result.Audit?.Passed != true)
            throw new InvalidDataException("Cannot package invalid RTL: " + string.Join("\n", result.Diagnostics));
        var files = result.Files.Where(f => f.RelativePath.EndsWith(".sv", StringComparison.Ordinal)).ToList();
        return (top, files, files.Single(f => f.RelativePath == $"rtl/{top}.sv").Content);
    }

    // Require every port declaration to match so an unfamiliar type cannot
    // silently remove a peripheral signal from either vendor's metadata.
    private static List<(string Direction, string Range, string Name, int Width)> Ports(string wrapper)
    {
        var matches = Regex.Matches(wrapper, @"(?m)^\s*(input|output)\s+(wire|reg)\s+(?:\[(\d+):0\]\s+)?(\w+)\s*,?\s*$");
        if (matches.Count == 0 || matches.Count != Regex.Matches(wrapper, @"(?m)^\s*(?:input|output|inout)\b").Count)
            throw new InvalidDataException("Unexpected AXI4-Lite port declaration.");
        return matches.Select(m => (m.Groups[1].Value,
            m.Groups[3].Success ? $"[{m.Groups[3].Value}:0] " : "",
            m.Groups[4].Value, m.Groups[3].Success ? checked(1 + TranslationRegistry.Integer(m.Groups[3].Value)) : 1)).ToList();
    }

    internal static string Vivado(ExchangeMap map, TranslationOptions options)
    {
        var (top, files, wrapper) = Setup(map);
        // UG1118 supports Verilog and VHDL tops. Keep the actual AXI implementation
        // in SystemVerilog and wrap only its checked, fixed-width interface.
        var ports = Ports(wrapper);
        string shell = top + "_ip";
        var sb = new StringBuilder("# Run with Vivado in batch mode. Pass target part and a new output directory.\n");
        sb.AppendLine("if {[llength $argv] != 2} {error {expected PART and OUTPUT}}");
        sb.AppendLine("set here [file dirname [file normalize [info script]]]");
        sb.AppendLine("set output [file normalize [lindex $argv 1]]");
        sb.AppendLine("if {[file exists $output]} {error {output already exists}}");
        sb.AppendLine("set work [string cat $output .project]");
        sb.AppendLine("if {[file exists $work]} {error {project already exists}}");
        sb.AppendLine("create_project rf_package $work -part [lindex $argv 0]");
        sb.AppendLine($"set wrapper [file join $work {shell}.v]");
        sb.AppendLine("set channel [open $wrapper {WRONLY CREAT EXCL}]");
        sb.AppendLine("puts $channel {");
        sb.AppendLine($"`timescale 1ns/1ps\nmodule {shell} (");
        sb.AppendLine(string.Join(",\n", ports.Select(p => $"    {p.Direction} wire {p.Range}{p.Name}")));
        sb.AppendLine($");\n    {top} implementation (");
        sb.AppendLine(string.Join(",\n", ports.Select(p => $"        .{p.Name}({p.Name})")));
        sb.AppendLine("    );\nendmodule\n}");
        sb.AppendLine("close $channel");
        sb.AppendLine("add_files -norecurse $wrapper");
        foreach (var f in files) sb.AppendLine($"add_files -norecurse [file join $here {f.RelativePath}]");
        sb.AppendLine($"set_property top {shell} [current_fileset]");
        sb.AppendLine("update_compile_order -fileset sources_1");
        sb.AppendLine("ipx::package_project -root_dir $output -vendor regforge.local -library user -taxonomy /UserIP -import_files -force_update_compile_order");
        sb.AppendLine("set core [ipx::current_core]");
        sb.AppendLine($"set_property name {top} $core");
        sb.AppendLine($"set_property description {{RegForge AXI4-Lite register bank for {top}}} $core");
        sb.AppendLine($"if {{[llength [ipx::get_ports -of_objects $core]] != {ports.Count}}} {{error {{wrong number of ports}}}}");
        sb.AppendLine("if {[llength [ipx::get_bus_interfaces -of_objects $core -filter {BUS_TYPE_VLNV =~ *:aximm:*}]] == 0} {error {missing AXI interface}}");
        sb.AppendLine("ipx::create_xgui_files $core");
        sb.AppendLine("ipx::update_checksums $core");
        sb.AppendLine("ipx::check_integrity $core");
        sb.AppendLine("ipx::save_core $core");
        return sb.ToString();
    }

    internal static string Quartus(ExchangeMap map, TranslationOptions options)
    {
        var (top, files, wrapper) = Setup(map);
        var sb = new StringBuilder("package require qsys\n");
        sb.AppendLine($"set_module_property NAME {top}");
        sb.AppendLine("set_module_property VERSION 1.0");
        sb.AppendLine("set_module_property GROUP RegForge");
        sb.AppendLine("add_fileset synth QUARTUS_SYNTH");
        sb.AppendLine($"set_fileset_property synth TOP_LEVEL {top}");
        foreach (var f in files)
        {
            string suffix = f.RelativePath == $"rtl/{top}.sv" ? " TOP_LEVEL_FILE" : "";
            sb.AppendLine($"add_fileset_file {Path.GetFileName(f.RelativePath)} SYSTEM_VERILOG PATH {f.RelativePath}{suffix}");
        }
        sb.AppendLine("add_interface clock clock end");
        sb.AppendLine("add_interface_port clock s_axi_aclk clk Input 1");
        sb.AppendLine("add_interface reset reset end");
        sb.AppendLine("set_interface_property reset associatedClock clock");
        sb.AppendLine("add_interface_port reset s_axi_aresetn reset_n Input 1");
        sb.AppendLine("add_interface s_axi axi4lite end");
        sb.AppendLine("set_interface_property s_axi associatedClock clock");
        sb.AppendLine("set_interface_property s_axi associatedReset reset");
        sb.AppendLine("add_interface peripheral conduit end");
        int bus = 0;
        foreach (var (kind, _, port, width) in Ports(wrapper))
        {
            if (port is "s_axi_aclk" or "s_axi_aresetn") continue;
            string direction = kind == "input" ? "Input" : "Output";
            bool axi = port.StartsWith("s_axi_", StringComparison.Ordinal);
            if (axi) bus++;
            string channel = axi ? "s_axi" : "peripheral", role = axi ? port[6..] : port;
            sb.AppendLine($"add_interface_port {channel} {port} {role} {direction} {width}");
        }
        if (bus != 19) throw new InvalidDataException("Unexpected AXI4-Lite wrapper port set.");
        return sb.ToString();
    }
}
