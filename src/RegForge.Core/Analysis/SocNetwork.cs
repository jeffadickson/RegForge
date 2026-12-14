using RegForge.Core.Validation;

namespace RegForge.Core.Analysis;

/// <summary>Restrict one already-visible master alias to one operation.</summary>
public sealed record SocPermission(string Master, string Alias, string Access);

/// <summary>
/// Optional network on a resolved address view. Depth counts dispatched, unretired operations per
/// master. Each elastic decode stage adds one upstream buffer per master. Timeout is in bus clocks.
/// </summary>
public sealed record SocNetwork(string Arbitration, int Depth, int Stages, int Timeout, List<SocPermission> Restrict)
{
    internal void Validate(List<SocViewRoute> routes, IReadOnlyList<SocComposedInstance> leaves)
    {
        int masters = routes.Select(r => r.Id).Distinct().Count();
        if (Arbitration is not ("fixed" or "round_robin") || Depth is < 1 or > 16 ||
            Stages is < 0 or > 8 || Timeout is < 0 or > 65535 || Restrict == null ||
            masters is < 1 or > 32 || leaves.Count == 0)
            throw new InvalidDataException("Expected fixed or round_robin, depth 1..16, stages 0..8, timeout 0..65535 and 1..32 masters.");
        var seen = new HashSet<(string, string)>();
        foreach (var p in Restrict)
            if (p is null || p.Access is not ("read" or "write") || !seen.Add((p.Master, p.Alias)) ||
                !routes.Any(r => r.Master == p.Master && r.Alias == p.Alias))
                throw new InvalidDataException("Restrict each visible master and alias at most once, to read or write.");
        foreach (var leaf in leaves)
        {
            var b = leaf.Block;
            if (b.DataWidth is not (8 or 16 or 32 or 64) || b.AddrStride < (ulong)b.ByteWidth ||
                (b.AddrStride & (b.AddrStride - 1)) != 0 || leaf.Spec.BaseAddress % b.AddrStride != 0)
                throw new InvalidDataException($"Network leaf {leaf.Spec.InstanceName} needs aligned power-of-two byte addressing.");
        }
    }

    internal string Permission(SocViewRoute route) =>
        Restrict.SingleOrDefault(p => p.Master == route.Master && p.Alias == route.Alias)?.Access ?? "both";

    internal void Emit(string key, List<SocViewRoute> routes, List<SocComposedInstance> leaves, List<GeneratedFile> files)
    {
        Validate(routes, leaves);
        int masters = routes.Select(r => r.Id).Distinct().Count();
        var owners = leaves.GroupBy(i => i.Block).ToDictionary(g => g.Key, g => g.First().Spec.InstanceName);
        string[] modules = leaves.Select(i => $"rfv_{owners[i.Block]}_regblock").ToArray();
        files.Add(new($"soc/{key}_network.sv", NetworkRtl.Emit(key, routes, leaves, this), "network"));
        files.Add(new($"soc/{key}_network_top.sv", SocTop.Generate(key, leaves, modules, masters), "network-top"));
        foreach (string protocol in NetworkBridges.Protocols)
            files.Add(new($"soc/{key}_{protocol}_top.sv", SocTop.Generate(key, leaves, modules, masters, protocol), "top-" + protocol));
        files.Add(new($"soc/{key}_bridges.sv", NetworkBridges.Generate(key), "network-bridges"));
        files.Add(new($"soc/{key}_network_checks.sv", NetworkAssertions.Emit(key, masters, Depth + Stages), "network-checks"));
    }

    internal string Verify(string key, List<SocViewRoute> routes, List<SocComposedInstance> leaves, List<GeneratedFile> files)
    {
        var expected = new List<GeneratedFile>();
        Emit(key, routes, leaves, expected);
        foreach (var item in expected)
            if (files.Single(f => f.Category == item.Category) != item)
                throw new InvalidDataException($"Network output changed at {item.RelativePath}.");
        var dir = Directory.CreateTempSubdirectory("regforge-network-");
        try
        {
            var units = new List<string>();
            foreach (var f in files.Where(f => f.Category.StartsWith("top-", StringComparison.Ordinal) || f.Category is "module" or "fabric" or "wired-top" or
                         "network" or "network-top" or "network-bridges" or "network-checks"))
            {
                string file = $"part{units.Count}.sv";
                File.WriteAllText(Path.Combine(dir.FullName, file), f.Content);
                units.Add(file);
            }
            HardwareAudit.Run(dir.FullName, "iverilog", ["-g2012", "-Wall", "-tnull", .. units]);
            File.WriteAllText(Path.Combine(dir.FullName, "network.sv"), expected.Single(f => f.Category == "network").Content);
            HardwareAudit.Run(dir.FullName, "yosys", ["-Q", "-T", "-p",
                $"read_verilog -sv network.sv; hierarchy -check -top rf_{key}_network; proc; opt; check -assert; select -assert-none t:$dlatch t:$adlatch"]);
            File.WriteAllText(Path.Combine(dir.FullName, "probe.sv"), NetworkProbe.Generate(key, routes, leaves, this));
            HardwareAudit.Run(dir.FullName, "iverilog", ["-g2012", "-s", "probe", "-o", "sim.vvp", "network.sv", "probe.sv"]);
            string output = HardwareAudit.Run(dir.FullName, "vvp", ["sim.vvp"]);
            if (!output.Contains("NETWORK_OK", StringComparison.Ordinal))
                throw new InvalidDataException("Incomplete network simulation.");
            return $". {routes.Count} aliases checked for network visibility and ownership, depth {Depth}, stages {Stages}";
        }
        finally { dir.Delete(true); }
    }
}
