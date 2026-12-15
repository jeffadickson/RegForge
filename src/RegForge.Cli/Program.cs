using System.Globalization;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Ecc;
using RegForge.Core.Analysis;
using RegForge.Core.Model;
using RegForge.Hse;
using RegForge.Core.Diagnostics;

namespace RegForge.Cli;

public static class Program
{
    // Registered commands share one parser and handler across the process and stdio tools.
    internal static IReadOnlyDictionary<string, Func<string[], int>> Commands { get; } =
        new Dictionary<string, Func<string[], int>>(StringComparer.Ordinal)
        {
            ["wave-check"] = WaveCheckCommand.Run,
            ["pack"] = args => RunPack(args),
            ["measure-pack"] = args => RunMeasurePack(args),
            ["audit"] = args => RunGenerate(args, auditOnly: true),
            ["generate"] = args => RunGenerate(args),
            ["gen"] = args => RunGenerate(args),
            ["validate"] = args => RunValidate(args),
            ["check"] = args => RunValidate(args),
            ["inspect"] = args => RunInspect(args),
            ["info"] = args => RunInspect(args),
            ["hse"] = args => RunHse(args),
            ["diff"] = args => RunDiff(args),
            ["soc"] = args => RunSoc(args),
            ["translate"] = args => RunTranslate(args),
            ["tr"] = args => RunTranslate(args),
            ["llm-guide"] = args => RunLlmGuide(),
            ["llm"] = args => RunLlmGuide(),
            ["init"] = args => RunInit(args),
        };

    public static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintHelp();
            return 0;
        }

        try
        {
            ConfigureLogForgeFromArgs(args);
            // Never log the argument list. It can contain user paths or transport options.
            string command = args[0].ToLowerInvariant();
            using var stage = RegForgeLog.Stage("command");
            int exitCode = command switch
            {
                "lsp" => new LanguageServer().Run(Console.OpenStandardInput(), Console.OpenStandardOutput()),
                "mcp" => CommandService.Run(true, args[1..]).GetAwaiter().GetResult(),
                "explorer" => CommandService.Run(false, args[1..]).GetAwaiter().GetResult(),
                _ => Commands.TryGetValue(command, out var execute) ? execute(args[1..]) : UnknownCommand(args[0])
            };
            RegForgeLog.Info("result", $"Command completed", ("command", command), ("exitCode", exitCode));
            return exitCode;
        }
        catch (Exception ex)
        {
            RegForge.Core.Diagnostics.RegForgeLog.Error("cli", $"Unhandled error: {ex.Message}");
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        finally
        {
            RegForge.Core.Diagnostics.RegForgeLog.Shutdown();
        }
    }

    private static void ConfigureLogForgeFromArgs(string[] args)
    {
        var level = RegForge.Core.Diagnostics.LogForgeLevel.Off;
        bool console = false;
        string? logFile = null;
        string? logUrl = null;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--trace": level = RegForge.Core.Diagnostics.LogForgeLevel.Trace; console = true; break;
                case "--debug" or "--verbose" or "-v":
                    if (level > RegForge.Core.Diagnostics.LogForgeLevel.Debug) level = RegForge.Core.Diagnostics.LogForgeLevel.Debug;
                    console = true;
                    break;
                case "--log-file" when i + 1 < args.Length:
                    logFile = args[++i];
                    if (level == RegForge.Core.Diagnostics.LogForgeLevel.Off) level = RegForge.Core.Diagnostics.LogForgeLevel.Debug;
                    break;
                case "--logforge-url" when i + 1 < args.Length:
                    logUrl = args[++i];
                    if (level == RegForge.Core.Diagnostics.LogForgeLevel.Off) level = RegForge.Core.Diagnostics.LogForgeLevel.Debug;
                    break;
            }
        }
        if (level != RegForge.Core.Diagnostics.LogForgeLevel.Off)
            RegForge.Core.Diagnostics.RegForgeLog.Configure(level, console, logFile, logUrl);
    }

    // Only publish after optimality, model validation and the compiler checks.
    // A same-directory move without overwrite also protects a concurrent writer.
    private static RegForge.Core.Packing.PackingMode ParseMode(string value) => value switch
    {
        "fast" => RegForge.Core.Packing.PackingMode.Fast,
        "optimal" => RegForge.Core.Packing.PackingMode.Optimal,
        "verified" => RegForge.Core.Packing.PackingMode.Verified,
        _ => throw new ArgumentException("Choose --packing-mode fast, optimal or verified.")
    };

    private static int RunMeasurePack(string[] args)
    {
        if (args.Length < 4)
            throw new ArgumentException("Usage: regforge measure-pack <objective> <empty-directory> <first-spec> <second-spec> ...");
        string output = Path.GetFullPath(args[1]);
        if (!Directory.Exists(output) || Directory.EnumerateFileSystemEntries(output).Any())
            throw new ArgumentException("Supply an existing empty measurement directory.");
        var candidates = args.Skip(2).Select(path => new RegForge.Core.Packing.PackingCandidate(Path.GetFileName(path),
            CameoRegScriptHost.RunFromFile(path, EmitTargets.None))).ToArray();
        var result = RegForge.Core.Packing.PackingCost.Measure(candidates, args[0], output);
        string json = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        string file = Path.Combine(output, "selection.json");
        using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
        using (var writer = new StreamWriter(stream)) writer.Write(json);
        Console.WriteLine(json);
        return 0;
    }

    private static int RunPack(string[] args)
    {
        if (args.Length < 3 || args[1] is not ("-o" or "--out"))
            throw new ArgumentException("Usage: regforge pack input.json -o new-layout.rfg");
        var mode = RegForge.Core.Packing.PackingMode.Optimal;
        for (int i = 3; i < args.Length; i++)
        {
            if (args[i] == "--packing-mode" && i + 1 < args.Length) { mode = ParseMode(args[++i]); continue; }
            if (args[i] is "--trace" or "--debug" or "--verbose" or "-v") continue;
            if ((args[i] is "--log-file" or "--logforge-url") && ++i < args.Length) continue;
            throw new ArgumentException("Unexpected pack option or missing value.");
        }
        string output = Path.GetFullPath(args[2]);
        if (!Path.GetExtension(output).Equals(".rfg", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a new .rfg file.");
        if (File.Exists(output)) throw new IOException("Output already exists. Choose a new proposal path.");
        string directory = Path.GetDirectoryName(output)!;
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
        var plan = RegForge.Core.Packing.RegisterPacker.Pack(File.ReadAllText(args[0]), mode);
        if (!plan.Success)
        {
            Console.Error.WriteLine(plan.Error);
            return 2;
        }
        RegForgePipeline.WriteProposal(output, plan);
        Console.WriteLine($"{(plan.IsOptimal ? "Optimal" : "Greedy")} layout: {plan.RegisterCount} registers, {plan.Probes} probes. Proposal: {output}");
        return 0;
    }

    private static int RunGenerate(string[] args, bool auditOnly = false)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        string input = args[0];
        string? report = null, locked = null, prior = null;
        bool preserve = false;
        var mode = RegForge.Core.Packing.PackingMode.Optimal;
        string outDir = "generated";
        string emitSpec = "all";
        BitPackingMode? bitPacking = null;
        var catDirs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var paramOverrides = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        bool jsonDiags = false;
        string? cliHeader = null, cliFooter = null, cliCopy = null, cliLic = null, cliAuth = null, cliClass = null;

        for (int i = 1; i < args.Length; i++)
        {
            // A missing value must never consume another switch as an output path.
            string Value()
            {
                string option = args[i];
                if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException($"Missing value for {option}.");
                return args[i];
            }
            switch (args[i])
            {
                case "-o" or "--out" or "--output": outDir = Value(); break;
                case "-P" or "--param": ParseParamOverride(Value(), paramOverrides); break;
                case "--diagnostics-format": jsonDiags = Value().ToLowerInvariant() switch
                {
                    "json" => true,
                    "text" => false,
                    _ => throw new ArgumentException("Expected json or text diagnostics.")
                }; break;
                case "--trace" or "--debug" or "--verbose" or "-v": break;
                case "--log-file" or "--logforge-url": Value(); break;
                case "--out-rtl": catDirs["rtl"] = Value(); break;
                case "--out-cpp": catDirs["cpp"] = Value(); break;
                case "--out-c": catDirs["c"] = Value(); break;
                case "--out-docs": catDirs["docs"] = Value(); break;
                case "--out-config": catDirs["config"] = Value(); break;
                case "--out-tb": catDirs["testbench"] = Value(); break;
                case "--out-formal": catDirs["formal"] = Value(); break;
                case "--header-file": cliHeader = File.ReadAllText(Value()).TrimEnd(); break;
                case "--footer-file": cliFooter = File.ReadAllText(Value()).TrimEnd(); break;
                case "--header": cliHeader = Value(); break;
                case "--footer": cliFooter = Value(); break;
                case "--copyright": cliCopy = Value(); break;
                case "--license": cliLic = Value(); break;
                case "--author": cliAuth = Value(); break;
                case "--classification": cliClass = Value(); break;
                case "--emit" or "-e": emitSpec = Value();
                    if (emitSpec.Split(',').Any(string.IsNullOrWhiteSpace))
                        throw new ArgumentException("Expected a nonempty list of emission targets.");
                    break;
                case "--packing-mode":
                    if (++i >= args.Length) throw new ArgumentException("Missing packing mode.");
                    mode = ParseMode(args[i]);
                    break;
                case "--preserve-layout" or "--prefer-layout":
                    preserve = args[i] == "--preserve-layout";
                    if (prior != null || ++i == args.Length) throw new ArgumentException("Supply one previous specification.");
                    prior = Path.GetFullPath(args[i]);
                    break;
                case "--packing-report" or "--freeze-layout":
                    if (report != null || ++i == args.Length) throw new ArgumentException("Supply one new report path.");
                    report = Path.GetFullPath(args[i]);
                    break;
                case "--locked-layout":
                    if (locked != null || ++i == args.Length) throw new ArgumentException("Supply one lock path.");
                    locked = Path.GetFullPath(args[i]);
                    break;
                case "--bit-packing":
                    bitPacking = Value().ToLowerInvariant() switch
                    {
                        "none" => BitPackingMode.None,
                        "packed" or "packed_views" => BitPackingMode.PackedViews,
                        "bitfields" => BitPackingMode.Bitfields,
                        var v => throw new ArgumentException($"Unknown --bit-packing '{v}'")
                    };
                    break;
                default: throw new ArgumentException($"Unknown generation option '{args[i]}'.");
            }
        }

        if (report != null && mode == RegForge.Core.Packing.PackingMode.Fast)
            throw new ArgumentException("Use optimal or verified for a certified report.");
        RegForge.Core.Packing.PackingSession packing;
        if (prior != null)
        {
            if (locked != null) throw new ArgumentException("Cannot optimize during locked replay.");
            var baseline = CameoRegScriptHost.RunFromFile(prior, EmitTargets.None);
            if (baseline.HasErrors || baseline.Audit?.Passed != true)
                throw new ArgumentException($"Invalid previous map: {string.Join(" ", baseline.Diagnostics)}");
            packing = new(baseline.Block, preserve, mode);
        }
        else packing = new(locked == null ? null : File.ReadAllText(locked), mode);
        var targets = RegForgePipeline.ParseTargets(emitSpec);
        var result = CameoRegScriptHost.RunFromFile(input, targets, bitPacking, b =>
        {
            if (cliHeader is not null) b.Header = cliHeader;
            if (cliFooter is not null) b.Footer = cliFooter;
            if (cliCopy is not null) b.Copyright = cliCopy;
            if (cliLic is not null) b.License = cliLic;
            if (cliAuth is not null) b.Author = cliAuth;
            if (cliClass is not null) b.Classification = cliClass;
        }, paramOverrides.Count > 0 ? paramOverrides : null, packing: packing);
        PrintDiagnostics(result.Diagnostics, jsonDiags);
        if (auditOnly && result.Audit != null) Console.WriteLine(result.Audit.ToJson());
        if (result.HasErrors)
        {
            if (!auditOnly && result.Audit != null) Console.Error.WriteLine(result.Audit.ToJson());
            return 2;
        }
        if (auditOnly) return 0;
        RegForgePipeline.Publish(outDir, result, catDirs, report, locked);
        Console.WriteLine($"RegForge generated {result.Files.Count} file(s) for '{result.Block.Name}' (Schema 0x{result.Block.SchemaHash:X8}) -> {Path.GetFullPath(outDir)}");
        foreach (var f in result.Files)
            Console.WriteLine($"  [{f.Category,-11}] {f.RelativePath}");
        return 0;
    }

    private static int RunValidate(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        var paramOverrides = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        bool jsonDiags = false;
        for (int i = 1; i < args.Length; i++)
        {
            if (args[i] is "-P" or "--param" && i + 1 < args.Length) ParseParamOverride(args[++i], paramOverrides);
            else if (args[i] == "--diagnostics-format" && i + 1 < args.Length) jsonDiags = args[++i].Equals("json", StringComparison.OrdinalIgnoreCase);
        }
        var result = CameoRegScriptHost.RunFromFile(args[0], EmitTargets.None, paramOverrides: paramOverrides.Count > 0 ? paramOverrides : null);
        PrintDiagnostics(result.Diagnostics, jsonDiags);
        if (result.HasErrors) return 2;
        if (!jsonDiags)
            Console.WriteLine($"OK: '{result.Block.Name}' passed DRC ({result.Block.Registers.Count} registers, {result.Block.Locks.Count} locks, {result.Block.ClockDomains.Count} CDC domains, Schema 0x{result.Block.SchemaHash:X8}).");
        return 0;
    }

    private static int RunInspect(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("Missing input specification file."); return 1; }
        var result = CameoRegScriptHost.RunFromFile(args[0], EmitTargets.None);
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
        if (args.Length == 0) { Console.Error.WriteLine("Usage: regforge hse <file.regmap.json> [--sim | --tcp host:port | --serial PORT [--baud N]] [--ping] [--health] [--dump]"); return 1; }
        var manifest = RegMapManifest.LoadFromFile(args[0]);
        string? mode = null, endpoint = null;
        int? baud = null;
        bool doPing = false, doHealth = false, doDump = false;

        // Parse the entire request before touching a device, even for read-only operations.
        for (int i = 1; i < args.Length; i++)
        {
            string option = args[i];
            string Value()
            {
                if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith('-'))
                    throw new ArgumentException($"Missing value for {option}.");
                return args[i];
            }
            switch (option)
            {
                case "--sim" or "--tcp" or "--serial":
                    if (mode != null) throw new ArgumentException("Choose only one HSE transport.");
                    mode = option;
                    if (mode != "--sim") endpoint = Value();
                    break;
                case "--baud":
                    if (baud != null || !int.TryParse(Value(), NumberStyles.None, CultureInfo.InvariantCulture, out int rate) || rate <= 0)
                        throw new ArgumentException("Specify one positive --baud value.");
                    baud = rate;
                    break;
                case "--ping": doPing = true; break;
                case "--health": doHealth = true; break;
                case "--dump": doDump = true; break;
                case "--trace" or "--debug" or "--verbose" or "-v": break;
                case "--log-file" or "--logforge-url": Value(); break;
                default: throw new ArgumentException($"Unknown HSE option '{option}'.");
            }
        }
        if (baud != null && mode != "--serial") throw new ArgumentException("--baud requires --serial.");
        if (!doPing && !doHealth && !doDump) doPing = doHealth = true;

        static TcpRfgpTransport Connect(string address)
        {
            var parts = address.Split(':');
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) ||
                !ushort.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) || port == 0)
                throw new ArgumentException("Expected --tcp host:port.");
            return new TcpRfgpTransport(parts[0], port);
        }

        IRfgpTransport transport = mode switch
        {
            "--serial" => new SerialRfgpTransport(endpoint!, baud ?? 115200),
            "--tcp" => Connect(endpoint!),
            _ => new InMemorySimTransport(manifest)
        };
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

    private static void ParseParamOverride(string kv, Dictionary<string, ulong> map)
    {
        int eq = kv.IndexOf('=');
        if (eq <= 0) throw new ArgumentException($"Invalid --param '{kv}', expected KEY=VALUE.");
        string k = kv[..eq].Trim();
        string v = kv[(eq + 1)..].Trim();
        if (v.Equals("true", StringComparison.OrdinalIgnoreCase)) map[k] = 1;
        else if (v.Equals("false", StringComparison.OrdinalIgnoreCase)) map[k] = 0;
        else if (v.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) map[k] = ulong.Parse(v[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        else map[k] = ulong.Parse(v, CultureInfo.InvariantCulture);
    }

    private static void PrintDiagnostics(List<Diagnostic> diags, bool json = false)
    {
        foreach (var d in diags)
        {
            if (d.Severity == DiagnosticSeverity.Error)
                RegForgeLog.Error("diagnostic", $"Validation error", ("code", d.Code), ("line", d.Span?.Line));
            else if (d.Severity == DiagnosticSeverity.Warning)
                RegForgeLog.Warn("diagnostic", $"Validation warning", ("code", d.Code), ("line", d.Span?.Line));
        }
        if (json)
        {
            var payload = diags.Select(d => new
            {
                severity = d.Severity.ToString().ToLowerInvariant(),
                code = d.Code,
                message = d.Message,
                file = d.Span?.File,
                line = d.Span?.Line,
                column = d.Span?.Column
            });
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        foreach (var d in diags)
            Console.Error.WriteLine(d.ToString());
    }

    private static int UnknownCommand(string cmd)
    {
        Console.Error.WriteLine($"Unknown command '{cmd}'. Run 'regforge --help'.");
        return 1;
    }

    private static int RunDiff(string[] args)
    {
        if (args.Length < 2) { Console.Error.WriteLine("Usage: regforge diff <old_spec> <new_spec> [--system] [--md]"); return 1; }
        bool asMd = args.Any(a => a is "--md" or "--markdown");
        if (args.Contains("--system"))
        {
            var changes = SystemDiff.Compare(SystemDiff.Read(File.ReadAllText(args[0])), SystemDiff.Read(File.ReadAllText(args[1])));
            foreach (var item in changes)
                Console.WriteLine($"{(asMd ? "- " : "")}{(item.Breaking ? "BREAKING" : "ADDED")} {item.Path} {string.Join(", ", item.Reasons)}");
            return changes.Any(c => c.Breaking) ? 3 : 0;
        }
        var oldRes = CameoRegScriptHost.RunFromFile(args[0], EmitTargets.None);
        var newRes = CameoRegScriptHost.RunFromFile(args[1], EmitTargets.None);
        PrintDiagnostics(oldRes.Diagnostics);
        PrintDiagnostics(newRes.Diagnostics);
        if (oldRes.HasErrors || newRes.HasErrors) return 2;

        var report = RegForge.Core.Analysis.SpecDiffAnalyzer.Compare(oldRes.Block, newRes.Block);
        RegForgeLog.Info("diff", $"Compared register maps", ("breaking", report.BreakingCount),
            ("additions", report.NonBreakingCount), ("changes", report.Changes.Count));
        if (asMd)
            Console.WriteLine(RegForge.Core.Analysis.SpecDiffAnalyzer.FormatMarkdown(report));
        else
        {
            Console.WriteLine($"RegForge ABI Diff: {report.OldBlock} (0x{report.OldSchemaHash:X8}) -> {report.NewBlock} (0x{report.NewSchemaHash:X8})");
            Console.WriteLine($"Breaking: {report.BreakingCount} | Non-Breaking: {report.NonBreakingCount}");
            foreach (var c in report.Changes)
                Console.WriteLine($"  [{c.Severity.ToString().ToUpperInvariant(),-11}] {c.Category,-10} {c.Target,-24} {c.Message}");
        }
        return report.HasBreakingChanges ? 3 : 0;
    }

    private static int RunSoc(string[] args)
    {
        if (args.Length == 0) throw new ArgumentException("Expected a system source.");
        string outDir = "generated_soc";
        string? freeze = null, locked = null, prior = null, views = null, packages = null;
        bool hierarchy = !args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        bool check = false;
        int jobs = Math.Min(Environment.ProcessorCount, 4);
        var seen = new HashSet<string>();
        for (int i = 1; i < args.Length; i++)
        {
            string key = args[i] is "--out" or "--output" ? "-o" : args[i];
            if (!seen.Add(key)) throw new ArgumentException($"Duplicate option {key}.");
            string Value() => ++i < args.Length && !args[i].StartsWith('-') ? args[i] :
                throw new ArgumentException($"Missing value for {key}.");
            switch (key)
            {
                case "-o": outDir = Value(); break;
                case "--jobs": jobs = int.Parse(Value(), NumberStyles.None, CultureInfo.InvariantCulture); break;
                case "--freeze-layout": freeze = Value(); break;
                case "--locked-layout": locked = Value(); break;
                case "--packages": packages = Value(); hierarchy = true; break;
                case "--views": views = Value(); hierarchy = true; break;
                case "--prefer-layout": prior = Value(); break;
                case "--hierarchy": hierarchy = true; break;
                case "--audit": check = true; break;
                default: throw new ArgumentException($"Unknown system option {key}.");
            }
        }
        if (jobs < 1 || freeze != null && (check || locked != null))
            throw new ArgumentException("Expected positive jobs and compatible layout options.");
        hierarchy |= prior != null || freeze != null || locked != null || seen.Contains("--jobs");
        var baseline = prior == null ? null : SystemDiff.Read(File.ReadAllText(prior));
        var review = locked == null ? null : File.ReadAllText(locked);
        var res = views != null ? SocViewProject.Build(args[0], views, jobs, review, check ? null : outDir, baseline, packages) :
            hierarchy ? SocProject.Build(args[0], jobs, review, check ? null : outDir, baseline, packages) :
            RegForge.Core.Analysis.SocComposer.ComposeFromJson(args[0], path =>
            {
                var r = CameoRegScriptHost.RunFromFile(path, EmitTargets.None);
                return (r.Block, r.Diagnostics);
            });
        PrintDiagnostics(res.Diagnostics);
        RegForgeLog.Info("soc", $"Checked peripheral windows", ("instances", res.Instances.Count),
            ("errors", res.HasErrors), ("files", res.Files.Count));
        if (res.HasErrors) return 2;
        if (check) { Console.WriteLine(res.Audit!.ToJson()); return 0; }
        res.Publish(outDir, freeze, locked);
        Console.WriteLine($"RegForge composed SoC '{res.Manifest.Name}' ({res.Instances.Count} peripherals, {res.Files.Count} files) -> {Path.GetFullPath(outDir)}");
        return 0;
    }

    private static int RunTranslate(string[] args) => TranslateCommand.Run(args);

    private static int RunLlmGuide()
    {
        Console.WriteLine("""
# RegForge Cameo-Reg (.rfg) Compact LLM Cheat Sheet
@regblock(name="my_ip", version="1.0.0", addr_width=10, data_width=32,
          bus="direct, axi4_lite, apb4", endian="little|big", bus_endian="little|big",
          bit_order="lsb0|msb0", bit_packing="none|packed_views|bitfields",
          vendor="GENERIC|XILINX|ACTEL|RTG4|RTAX|LATTICE|GOWIN",
          reset="async_low|sync_low|async_high|sync_high", auto_health=true)
@uart_debug(enable=true, clk_hz=50_000_000, baud=115_200, timeout_ms=25)
block my_ip {
    @clock_domain(name="adc_clk", reset="adc_rst_n", freq_mhz=100.0)
    enum Mode : u2 { IDLE = 0, RUN = 1 }
    @lock(name="SYS_LOCK", offset=0x00, keys=[0xCAFE_BABE, 0xA55A_1234], mode="auto_relock_after_write|sticky|lock_until_reset")
    @reg(offset=0x04, hardening="none|parity_even|parity_odd|secded|tmr|shadow",
         scrub=true, scrub_mode="auto|periodic", scrub_period=16,
         write_mask="byte_strobe|upper_half", lock="SYS_LOCK",
         domain="adc_clk", cdc="sync_ff|toggle_pulse|gray|mcp_handshake|mailbox", cdc_stages=3,
         irq=true, external=false)
    reg CTRL {
        field EN   [0]   : rw = 0             // access: rw,ro,wo,w1c,w1s,w0c,w0s,w1t,rc,rs,wrc,wrs,w1p,wo1,ro_const
        field MODE [2:1] : rw = Mode::IDLE    // modifiers: , hw=r|w|rw|set|clear|none, strobe=true, units="mV"
    }
    @bank(name="CH", count=4, offset=0x20, stride=0x04)
    reg THRESH { field VAL [15:0] : rw = 0 }
}
Rules: align offsets to data_width/8; no overlapping bits; upper_half fields must stay in [data_width/2-1:0].
Native packing: pack CONTROL { field MODE (3) : rw = 0, alignment = 4 reserved [15:12] }
Use generate --freeze-layout new.json and --locked-layout reviewed.json to stabilize positions.
Validate: regforge validate my_ip.rfg | Generate: regforge generate my_ip.rfg -o out/ --emit all
""");
        return 0;
    }

    private static int RunInit(string[] args)
    {
        string name = args.Length > 0 ? args[0] : "my_regblock";
        string outPath = args.Length > 2 && args[1] is "-o" or "--out" ? args[2] : $"{name}.rfg";
        string template = $$"""
/// {{name}} Hardware Register Block
@regblock(
    name        = "{{name}}",
    version     = "1.0.0",
    addr_width  = 10,
    data_width  = 32,
    bus         = "direct, axi4_lite",
    endian      = "little",
    bit_order   = "lsb0",
    bit_packing = "packed_views",
    vendor      = "XILINX",
    auto_health = true
)
@uart_debug(enable = true, clk_hz = 50_000_000, baud = 115_200, timeout_ms = 25)
block {{name}} {
    @lock(name = "SYS_LOCK", offset = 0x000, keys = [0xCAFE_BABE, 0xA55A_1234], mode = "auto_relock_after_write")

    @reg(offset = 0x004, hardening = "tmr", scrub = true, lock = "SYS_LOCK")
    reg CTRL {
        /// Master peripheral enable
        field ENABLE [0] : rw = 0
        /// Soft reset strobe
        field SRST   [1] : w1p = 0
    }

    @reg(offset = 0x008, hardening = "secded", scrub_mode = "auto")
    reg COEFF {
        field VALUE [31:0] : rw = 0x0001_0000
    }

    @reg(offset = 0x00C, write_mask = "upper_half")
    reg GPIO_MASKED {
        field OUT_PINS [15:0] : rw = 0x0000
    }

    @reg(offset = 0x010, irq = true)
    reg IRQ_STATUS {
        field DONE [0] : w1c = 0, hw = set
    }
}
""";
        // Scaffolding creates a source file. Never truncate an existing design.
        using (var stream = new FileStream(outPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream))
            writer.Write(template);
        Console.WriteLine($"Scaffolded Cameo-Reg specification: {Path.GetFullPath(outPath)}");
        return 0;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
RegForge — Aerospace-Grade Verilog/SystemVerilog Register Generator & HSE Toolchain

Usage:
  regforge generate  <spec.rfg|script.cameo> -o <dir> [--freeze-layout new.json | --packing-report new.json]
                     [--locked-layout reviewed.json]  (replay without Z3)
                     [--preserve-layout previous.rfg | --prefer-layout previous.rfg]
  regforge audit     <spec> [--emit <targets>]  (mandatory checks only, prints evidence, writes nothing)
  regforge diff      <old> <new> [--system] [--md]  (--system compares SoC layout locks)
  regforge soc       <system.soc.rfg|system.soc.cameo|soc.json> [-o <dir>] [--jobs N] [--prefer-layout old.json] [--packages catalog.json] [--views file.views.rfg] [--hierarchy] [--audit] [--freeze-layout file | --locked-layout file]
  regforge translate <input> [--from FORMAT] [--to FORMAT] [-o PATH] [--allow-loss] (see translate --help)
  regforge pack      <fields.json> -o <new-layout.rfg>
  regforge measure-pack <area|routing|switching|frequency> <empty-directory> <first-spec> <second-spec> ...
  pack and generate  [--packing-mode optimal|fast|verified]  (only verified requires Z3 on PATH)
  regforge generate  <spec.(rfg|rdl|yaml|json)> -o <outdir> [--emit <targets>] [--bit-packing <mode>]
  regforge validate  <spec.(rfg|rdl|yaml|json)>
  regforge inspect   <spec.(rfg|rdl|yaml|json)>
  regforge hse       <file.regmap.json> [--sim | --tcp host:port | --serial PORT [--baud N]] [--ping] [--health] [--dump]
  regforge wave-check <bench.sv> <trace.vcd> <new-report.json>
  regforge init      <block_name> [-o new-file.rfg]
  regforge lsp       (language server over stdio)
  regforge mcp       (MCP server over stdio)
  regforge explorer  <system.hse.json> [explorer.operation [arguments.json]]
  regforge llm-guide

Emit targets (comma-separated, default: all):
  all, verilog, axi4_lite, apb4, uart, constraints, testbench, cocotb, sharptestbench,
  formal, cpp, c, json, html, markdown, asciidoc, rst, latex, csv, wavedrom, ipxact, svg, docs

Bit packing modes:
  none | packed_views | bitfields
""");
    }
}
