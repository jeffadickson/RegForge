using System.Globalization;
using System.Text.Json;
using RegForge.Core.Analysis;
using RegForge.Core.Diagnostics;
using RegForge.Core.Translators;

namespace RegForge.Cli;

/// <summary>CLI adapter for the stream-based translation registry. Validate before replacing the destination.</summary>
internal static class TranslateCommand
{
    internal static int Run(string[] args)
    {
        var registry = TranslationRegistry.Standard();
        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            Console.WriteLine("regforge translate INPUT [--from FORMAT] [--to FORMAT] [-o PATH] [--allow-loss]");
            Console.WriteLine("  --input-schema XSD --schema XSD --tool EXE --top NAME --compatible VENDOR,DEVICE --base N --size N --bindings FILE");
            Console.WriteLine("Inputs: " + string.Join(", ", registry.Inputs) + ", soc-layout");
            Console.WriteLine("Outputs: " + string.Join(", ", registry.Outputs));
            return args.Length == 0 ? 1 : 0;
        }
        string input = args[0];
        string from = Path.GetExtension(input).TrimStart('.').ToLowerInvariant() switch
        {
            "xml" => "ipxact",
            "json" when input.EndsWith(".exchange.json", StringComparison.OrdinalIgnoreCase) => "exchange",
            "" => "cameo",
            var extension => extension
        };
        string to = "cameo";
        string? path = null, bindings = null;
        var options = new TranslationOptions(input);
        static ulong Number(string v) => v.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? ulong.Parse(v.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : ulong.Parse(v, NumberStyles.None, CultureInfo.InvariantCulture);
        for (int i = 1; i < args.Length; i++)
        {
            string key = args[i];
            string Value() => ++i < args.Length ? args[i] : throw new ArgumentException($"Missing value for {key}.");
            switch (key)
            {
                case "--from": from = Value(); break;
                case "--to": to = Value(); break;
                case "-o" or "--out": path = Value(); break;
                case "--allow-loss": options = options with { AllowLoss = true }; break;
                case "--input-schema": options = options with { InputSchema = Value() }; break;
                case "--schema": options = options with { Schema = Value() }; break;
                case "--tool": options = options with { Tool = Value() }; break;
                case "--top": options = options with { Top = Value() }; break;
                case "--compatible": options = options with { Compatible = Value() }; break;
                case "--base": options = options with { BaseAddress = Number(Value()) }; break;
                case "--size": options = options with { Size = Number(Value()) }; break;
                case "--bindings": bindings = Value(); break;
                case "--trace" or "--debug" or "--verbose" or "-v": break;
                case "--log-file" or "--logforge-url": _ = Value(); break;
                default: throw new ArgumentException($"Unknown translation option {key}.");
            }
        }
        if (path != null && Path.GetFullPath(input).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Input and destination must differ.");
        using var stream = File.OpenRead(input);
        string text;
        if (from == "soc-layout" && to == "dtsi" && bindings != null)
        {
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.GetProperty("version").GetInt32() != 1)
                throw new InvalidDataException("Expected layout version 1.");
            var layout = doc.RootElement.Deserialize<SocLayout>(JsonSerializerOptions.Web)
                ?? throw new InvalidDataException("Missing layout.");
            using var wiring = JsonDocument.Parse(File.ReadAllText(bindings));
            var names = new Dictionary<string, PlatformExports.Binding>(StringComparer.Ordinal);
            foreach (var pair in wiring.RootElement.EnumerateObject())
            {
                // Retain the original compatible-only string syntax.
                var value = pair.Value.ValueKind == JsonValueKind.String
                    ? new PlatformExports.Binding(pair.Value.GetString()!)
                    : pair.Value.Deserialize<PlatformExports.Binding>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    {
                        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
                    });
                if (value == null || !names.TryAdd(pair.Name, value))
                    throw new InvalidDataException($"Duplicate or invalid binding for {pair.Name}.");
            }
            text = PlatformExports.DeviceTreeWithBindings(layout, names);
        }
        else
        {
            var result = registry.Translate(stream, from, to, options);
            RegForgeLog.Info("translation", $"Converted map", ("from", from), ("to", to),
                ("losses", result.Losses.Count), ("success", result.Success));
            foreach (var loss in result.Losses) Console.Error.WriteLine(JsonSerializer.Serialize(loss));
            if (!result.Success) { Console.Error.WriteLine(result.Error); return 2; }
            text = result.Output!;
        }
        if (path == null) Console.WriteLine(text);
        else
        {
            string destination = Path.GetFullPath(path);
            string parent = Path.GetDirectoryName(destination)!;
            if (!Directory.Exists(parent)) Directory.CreateDirectory(parent);
            string temp = Path.Combine(parent, ".translate-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(temp, text);
                File.Move(temp, destination, overwrite: true);
            }
            finally { File.Delete(temp); }
            Console.WriteLine($"Translated '{input}' ({from} -> {to}) -> {destination}");
        }
        return 0;
    }
}
