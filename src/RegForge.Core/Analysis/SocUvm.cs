using System.Text;
using RegForge.Core.Generators.Software;

namespace RegForge.Core.Analysis;

/// <summary>Build a UVM map tree in byte units. Define child types before parents and lock once at the root.</summary>
internal static class SocUvm
{
    internal static void Emit(SocLayout layout, List<SocComposedInstance> instances, List<GeneratedFile> files)
    {
        string system = "rf_" + layout.Name.ToLowerInvariant();
        string Leaf(string path) => system + "_leaf_" + SocLayout.Symbol(path);
        string Block(string path) => path.Length == 0 ? system + "_root" : system + "_group_" + SocLayout.Symbol(path);
        string Type(SocWindow node) => node.Kind == "leaf"
            ? $"{Leaf(node.Path)}_ral_pkg::{Leaf(node.Path)}_reg_block" : Block(node.Path);
        static string Parent(string path) => path.Contains('.') ? path[..path.LastIndexOf('.')] : "";
        static string Handle(string path) => "child_" + path[(path.LastIndexOf('.') + 1)..];

        var nodes = layout.Windows.Where(n => n.Kind is "system" or "leaf").ToArray();
        var byName = instances.ToDictionary(i => i.Spec.InstanceName);
        var text = new StringBuilder("// Physical byte map. Master-specific views are separate translations.\n");
        foreach (var leaf in nodes.Where(n => n.Kind == "leaf"))
        {
            var b = byName[SocLayout.Symbol(leaf.Path)].Block;
            text.AppendLine(EcosystemGenerators.GenerateUvmRal(b, Leaf(leaf.Path)));
        }
        text.AppendLine($"package {system}_ral_pkg;");
        text.AppendLine("    import uvm_pkg::*;");
        text.AppendLine("    `include \"uvm_macros.svh\"");
        int width = instances.Max(i => i.Block.ByteWidth);

        void Group(string path, ulong address)
        {
            var members = nodes.Where(node => Parent(node.Path) == path).OrderBy(n => n.Base).ToList();
            string id = Block(path);
            text.AppendLine($"    class {id} extends uvm_reg_block;");
            text.AppendLine($"        `uvm_object_utils({id})");
            foreach (var node in members)
                text.AppendLine($"        rand {Type(node)} {Handle(node.Path)};");
            text.AppendLine($"        function new(string name=\"{id}\");");
            text.AppendLine("            super.new(name, UVM_NO_COVERAGE);");
            text.AppendLine("        endfunction");
            text.AppendLine("        virtual function void build();");
            text.AppendLine($"            default_map=create_map(\"default_map\", 64'h0, {width}, UVM_LITTLE_ENDIAN, 1);");
            foreach (var node in members)
            {
                string name = Handle(node.Path);
                ulong offset = checked(node.Base - address);
                text.AppendLine($"            {name}=new(\"{name}\");");
                text.AppendLine($"            {name}.configure(this);");
                text.AppendLine($"            {name}.build();");
                text.AppendLine($"            default_map.add_submap({name}.default_map, 64'h{offset:X});");
            }
            if (path.Length == 0) text.AppendLine("            lock_model();");
            text.AppendLine("        endfunction");
            text.AppendLine("    endclass");
        }

        foreach (var group in nodes.Where(n => n.Kind == "system").OrderByDescending(n => n.Path.Count(c => c == '.')))
            Group(group.Path, group.Base);
        Group("", 0);
        text.AppendLine($"endpackage : {system}_ral_pkg");
        files.Add(new($"soc/{layout.Name.ToLowerInvariant()}_uvm_ral.sv", text.ToString(), "hierarchy-uvm"));
    }

    internal static void Check(SocLayout layout, List<SocComposedInstance> instances, List<GeneratedFile> files)
    {
        var image = files.Single(f => f.Category == "hierarchy-uvm");
        var replay = new List<GeneratedFile>();
        Emit(layout, instances, replay);
        if (image != replay.Single()) throw new InvalidDataException("Modified hierarchical RAL model.");
        // Preserve topology even when several instances use identical leaf variants.
        int maps = image.Content.Split("default_map.add_submap(", StringSplitOptions.None).Length - 1;
        int locks = image.Content.Split("lock_model();", StringSplitOptions.None).Length - 1;
        if (locks != 1 || maps != layout.Windows.Count(w => w.Kind is "leaf" or "system"))
            throw new InvalidDataException("Expected a single root lock and a submap per physical instance.");
    }
}
