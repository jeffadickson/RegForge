using System.Globalization;
using RegForge.Core;
using RegForge.Core.Ecc;
using RegForge.Core.Model;
using RegForge.Hse;

namespace RegForge.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintHelp();
            return 0;
        }

        try
        {
            return args[0].ToLowerInvariant() switch
            {
                "generate" or "gen" => RunGenerate(args[1..]),
                "validate" or "check" => RunValidate(args[1..]),
                "inspect" or "info" => RunInspect(args[1..]),
                "hse" => RunHse(args[1..]),
                _ => UnknownCommand(args[0])
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int RunGenerate(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        string input = args[0];
        string outDir = "generated";
        string emitSpec = "all";
        BitPackingMode? bitPacking = null;

        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-o" or "--out" or "--output":
                    outDir = args[++i];
                    break;
                case "--emit" or "-e":
                    emitSpec = args[++i];
                    break;
                case "--bit-packing":
                    bitPacking = args[++i].ToLowerInvariant() switch
                    {
                        "none" => BitPackingMode.None,
                        "packed" or "packed_views" => BitPackingMode.PackedViews,
                        "bitfields" => BitPackingMode.Bitfields,
                        var v => throw new ArgumentException($"Unknown --bit-packing '{v}'")
                    };
                    break;
            }
        }

        var targets = RegForgePipeline.ParseTargets(emitSpec);
        var result = RegForgePipeline.RunFromFile(input, targets, bitPacking);
        PrintDiagnostics(result.Diagnostics);
        if (result.HasErrors) return 2;

        RegForgePipeline.WriteFiles(outDir, result.Files);
        Console.WriteLine($"RegForge generated {result.Files.Count} file(s) for '{result.Block.Name}' (Schema 0x{result.Block.SchemaHash:X8}) -> {Path.GetFullPath(outDir)}");
        foreach (var f in result.Files)
            Console.WriteLine($"  [{f.Category,-11}] {f.RelativePath}");
        return 0;
    }

    private static int RunValidate(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        var result = RegForgePipeline.RunFromFile(args[0], EmitTargets.None);
        PrintDiagnostics(result.Diagnostics);
        if (result.HasErrors) return 2;
        Console.WriteLine($"OK: '{result.Block.Name}' passed DRC ({result.Block.Registers.Count} registers, {result.Block.Locks.Count} locks, {result.Block.ClockDomains.Count} CDC domains, Schema 0x{result.Block.SchemaHash:X8}).");
        return 0;
    }

    private static int RunInspect(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        var result = RegForgePipeline.RunFromFile(args[0], EmitTargets.None);
        PrintDiagnostics(result.Diagnostics);
        if (result.HasErrors) return 2;

        var b = result.Block;
        Console.WriteLine($"Block       : {b.Name} v{b.Version}");
        Console.WriteLine($"Schema Hash : 0x{b.SchemaHash:X8}");
        Console.WriteLine($"Geometry    : addr={b.AddrWidth}-bit, data={b.DataWidth}-bit, endian={b.Endian} (bus={b.BusEndian}), bit_order={b.BitOrder}");
        Console.WriteLine($"Bit Packing : {b.BitPacking} | Vendor: {b.Vendor} | Reset: {b.Reset}");
        Console.WriteLine($"Buses       : {string.Join(", ", b.Buses)} | Debug UART: {(b.UartDebug.Enabled ? $"{b.UartDebug.BaudRate} baud" : "disabled")}");
        if (b.HasAnySecded)
        {
            var code = HsiaoCode.Create(b.DataWidth);
            Console.WriteLine($"Hsiao ECC   : ({code.TotalBits}, {code.DataBits}) SECDED ({code.CheckBits} check bits)");
        }
        Console.WriteLine();
        Console.WriteLine($"{"Offset",-10} {"Register",-22} {"Reset",-12} {"Hardening",-16} {"WriteMask",-11} {"Lock",-14} {"CDC"}");
        Console.WriteLine(new string('-', 96));
        foreach (var r in b.Registers)
        {
            string hard = r.Hardening == HardeningKind.None ? "-" : (r.Scrub ? $"{r.Hardening}+Scrub" : r.Hardening.ToString());
            string cdc = r.UsesCdc ? $"{r.ClockDomain}({r.CdcKind})" : "bus_clk";
            Console.WriteLine($"0x{r.Offset:X4}     {r.Name,-22} 0x{r.ResetValue:X8}   {hard,-16} {r.WriteMask,-11} {r.LockName ?? "-",-14} {cdc}");
        }
        return 0;
    }

    private static int RunHse(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Usage: regforge hse <file.regmap.json> [--sim | --tcp host:port] [--ping | --health | --dump]"); return 1; }
        var manifest = RegMapManifest.LoadFromFile(args[0]);
        IRfgpTransport transport = new InMemorySimTransport(manifest);
        bool doPing = false, doHealth = false, doDump = false;

        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--sim": transport = new InMemorySimTransport(manifest); break;
                case "--tcp":
                    var parts = args[++i].Split(':');
                    transport = new TcpRfgpTransport(parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture));
                    break;
                case "--ping": doPing = true; break;
                case "--health": doHealth = true; break;
                case "--dump": doDump = true; break;
            }
        }
        if (!doPing && !doHealth && !doDump) { doPing = doHealth = doDump = true; }

        using var client = new RegForgeClient(manifest, transport);
        if (doPing)
        {
            var p = client.Ping();
            Console.WriteLine($"PING: proto=v{p.ProtoVersion} data_bytes={p.DataBytes} hash=0x{p.SchemaHash:X8} match={p.SchemaMatchesManifest}");
        }
        if (doHealth)
        {
            var h = client.ReadHealth();
            Console.WriteLine($"HEALTH: healthy={h.IsHealthy} flags=0x{h.Flags:X2} parity={h.ParityErrors} sbe={h.SecdedSbe} dbe={h.SecdedDbe} tmr={h.TmrMismatches} lock={h.LockErrors} shadow={h.ShadowErrors} bus={h.BusErrors}");
        }
        if (doDump)
        {
            foreach (var kv in client.DumpAll())
                Console.WriteLine($"  {kv.Key,-22} = 0x{kv.Value:X8}");
        }
        return 0;
    }

    private static void PrintDiagnostics(List<Diagnostic> diags)
    {
        foreach (var d in diags)
            Console.Error.WriteLine(d.ToString());
    }

    private static int UnknownCommand(string cmd)
    {
        Console.Error.WriteLine($"Unknown command '{cmd}'. Run 'regforge --help'.");
        return 1;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
RegForge — Aerospace-Grade Verilog/SystemVerilog Register Generator & HSE Toolchain

Usage:
  regforge generate <spec.(rfg|rdl|yaml|json)> -o <outdir> [--emit <targets>] [--bit-packing <mode>]
  regforge validate <spec.(rfg|rdl|yaml|json)>
  regforge inspect  <spec.(rfg|rdl|yaml|json)>
  regforge hse      <file.regmap.json> [--sim | --tcp host:port] [--ping] [--health] [--dump]

Emit targets (comma-separated, default: all):
  all, verilog, axi4_lite, apb4, uart, constraints, testbench, formal, cpp, json, html, markdown, svg, docs

Bit packing modes:
  none | packed_views | bitfields
""");
    }
}
