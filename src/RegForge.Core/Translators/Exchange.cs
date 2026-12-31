using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml;
using RegForge.Core.Importers;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>One declared scope. Base is always the absolute byte address, including all ancestors.</summary>
public sealed record MapScope(string Name, ulong Base, ulong? Range = null, bool Region = false);

/// <summary>Identity of a leaf before collision-checked name flattening.</summary>
public sealed record MapPath(MapScope[] Parents, string Name);

/// <summary>Machine-readable semantic loss, including its source path and replacement.</summary>
public sealed record TranslationLoss(string Path, string Property, string Original, string Replacement)
{
    /// <summary>Original declaration when supplied by the reader. A missing location remains unknown.</summary>
    public SourceSpan? Location { get; init; }
}

/// <summary>Physical words and their hierarchy. Paths are keyed by physical register identity.</summary>
public sealed class ExchangeMap(RegisterBlock block)
{
    /// <summary>Unelaborated register map. Addresses are absolute bytes.</summary>
    public RegisterBlock Block { get; } = block;
    /// <summary>Original hierarchical scope of each register.</summary>
    public Dictionary<RegisterDef, MapPath> Paths { get; } = [];
    /// <summary>Typed user properties indexed by hierarchical path, then property name.</summary>
    public Dictionary<string, Dictionary<string, JsonElement>> Properties { get; } = new(StringComparer.Ordinal);
    /// <summary>Original property tokens keyed by source path and property. Readers can supply
    /// exact locations before conversion. Absent tokens fall back to declaration spans.</summary>
    public Dictionary<(string Path, string Property), SourceSpan> PropertyLocations { get; } = [];
    // Extension keys may have the same spelling as a modeled property.
    internal Dictionary<(string Path, string Property), SourceSpan> MetadataLocations { get; } = [];
    internal TranslationLoss MetadataLoss(string path, string property, string value, string replacement)
        => new(path, property, value, replacement)
        {
            Location = MetadataLocations.TryGetValue((path, property), out var token) ? token : null
        };
    /// <summary>Known translation differences. Strict publication requires an empty ledger.</summary>
    public List<TranslationLoss> Losses { get; } = [];
    /// <summary>Stable unflattened name for diagnostics and semantic comparisons.</summary>
    public MapPath PathOf(RegisterDef r) => Paths.GetValueOrDefault(r) ?? new([], r.Name);

    // Run on both success and exceptional writer exits. A writer rejecting one access
    // mode must not leave earlier property losses without their source locations.
    internal void LocateLosses()
    {
        if (Losses.Count == 0) return;
        var spans = new Dictionary<string, SourceSpan?>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in Block.Registers)
        {
            spans[word.Name] = word.Span;
            foreach (var field in word.Fields) spans[word.Name + "." + field.Name] = field.Span ?? word.Span;
        }
        for (int i = 0; i < Losses.Count; i++)
        {
            var loss = Losses[i];
            if (loss.Location != null) continue;
            if (PropertyLocations.TryGetValue((loss.Path, loss.Property), out var token))
                Losses[i] = loss with { Location = token };
            else if (loss.Path == Block.Name && Block.Span is { } blockSpan &&
                loss.Property is "data_width" or "endian" or "bus_endian" or "bit_order" or "auto_health" or "register_count")
                Losses[i] = loss with { Location = blockSpan };
            else if (spans.TryGetValue(loss.Path, out var declaration))
                Losses[i] = loss with { Location = declaration };
            else if (loss.Path == Block.Name)
                Losses[i] = loss with { Location = Block.Span };
        }
    }

    internal void Add(RegisterDef register, IEnumerable<MapScope> parents)
    {
        if (Block.Registers.Count >= 65536) throw new InvalidDataException("Map exceeds 65536 registers.");
        var path = new MapPath(parents.ToArray(), register.Name);
        if (path.Parents.Length > 64) throw new InvalidDataException("More than 64 levels of register scope.");
        register.Name = string.Join("_", path.Parents.Select(p => p.Name).Append(register.Name));
        Paths.Add(register, path);
        Block.Registers.Add(register);
    }
}

/// <summary>Context for one conversion. Optional paths are supplied explicitly by the caller.</summary>
public sealed record TranslationOptions(string SourceName = "input", bool AllowLoss = false,
    string? Schema = null, string? InputSchema = null, string? Tool = null, string? Top = null, string? Compatible = null, ulong? BaseAddress = null, ulong? Size = null);

/// <summary>Versioned extension contract for importers. Stream lifetime belongs to the caller.</summary>
public interface IRegisterImporter
{
    /// <summary>Required registry contract. Existing v1 adapters use the original default.</summary>
    int RequiredApiVersion => 1;
    /// <summary>Unique format identifier within the importer registry.</summary>
    string Format { get; }
    /// <summary>Parse without publishing. Reject unrepresentable input or add a loss record.</summary>
    ExchangeMap Read(Stream source, TranslationOptions options);
}

/// <summary>Versioned extension contract for text exporters. The registry controls publication.</summary>
public interface IRegisterExporter
{
    /// <summary>Required registry contract. Existing v1 adapters use the original default.</summary>
    int RequiredApiVersion => 1;
    /// <summary>Unique format identifier within the exporter registry.</summary>
    string Format { get; }
    /// <summary>Produce text and append known losses to the model ledger.</summary>
    string Write(ExchangeMap model, TranslationOptions options);
}

/// <summary>Conversion result. Output is absent on validation failure or unapproved loss.</summary>
public sealed record TranslationResult(string? Output, IReadOnlyList<TranslationLoss> Losses, string? Error)
{
    /// <summary>True when the caller may publish the complete output.</summary>
    public bool Success => Output != null && Error == null;
}

/// <summary>Explicit, per-host extension registry used by the CLI and embedding applications.</summary>
public sealed class TranslationRegistry
{
    /// <summary>Contract version for application-provided extensions.</summary>
    public const int ApiVersion = 1;
    private readonly Dictionary<string, IRegisterImporter> _readers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IRegisterExporter> _writers = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Readable format identifiers.</summary>
    public IEnumerable<string> Inputs => _readers.Keys.Order(StringComparer.Ordinal);
    /// <summary>Writable format identifiers.</summary>
    public IEnumerable<string> Outputs => _writers.Keys.Order(StringComparer.Ordinal);

    /// <summary>Register an importer. Duplicate IDs fail rather than replacing a host adapter.</summary>
    public void AddImporter(IRegisterImporter importer) =>
        _readers.Add(Compatible(importer.Format, importer.RequiredApiVersion), importer);
    /// <summary>Register an exporter. Duplicate IDs fail rather than replacing a host adapter.</summary>
    public void AddExporter(IRegisterExporter exporter) =>
        _writers.Add(Compatible(exporter.Format, exporter.RequiredApiVersion), exporter);

    private static string Compatible(string format, int required)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        if (required != ApiVersion)
            throw new NotSupportedException($"{format} requires translation API {required}, host supplies {ApiVersion}.");
        return format;
    }

    private sealed record Reader(string Format, Func<Stream, TranslationOptions, ExchangeMap> Import) : IRegisterImporter
    {
        public ExchangeMap Read(Stream source, TranslationOptions options) => Import(source, options);
    }
    private sealed record Writer(string Format, Func<ExchangeMap, TranslationOptions, string> Export) : IRegisterExporter
    {
        public string Write(ExchangeMap model, TranslationOptions options) => Export(model, options);
    }

    /// <summary>Build the standard registry. Registration requires no reflection or dynamic loading.</summary>
    public static TranslationRegistry Standard()
    {
        var registry = new TranslationRegistry();
        foreach (var id in new[] { "rdl", "peakrdl", "systemrdl", "toml", "hdl-registers", "hdl_registers",
            "hjson", "opentitan", "reggen", "rfg", "cameo", "yaml", "yml", "json", "sv", "v", "vhd", "vhdl", "hdl" })
        {
            registry.AddImporter(new Reader(id, (stream, o) =>
            {
                using var reader = new StreamReader(stream, new UTF8Encoding(false, true), leaveOpen: true);
                string text = reader.ReadToEnd();
                if (id is "rdl" or "systemrdl" or "peakrdl" or "sv" or "v" or "vhd" or "vhdl" or "hdl")
                    return SpecImporters.ReadNativeTranslation(id, text, o.SourceName);
                if (LegacyOrigins.Read(id, text, o.SourceName) is { } legacy) return legacy;
                if (id is not ("rfg" or "cameo")) throw new InvalidDataException($"Missing reader for {id}.");
                var trace = new Dsl.CameoRegParser.TranslationTrace();
                var (block, diagnostics) = Dsl.CameoRegParser.ParseForTranslation(text, o.SourceName, trace);
                if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
                    throw new InvalidDataException(string.Join(Environment.NewLine, diagnostics));
                var result = new ExchangeMap(block);
                // Expanded groups reuse their template's declaration coordinates.
                void Bind(string path, SourceSpan? declaration)
                {
                    if (declaration is not { } span || !trace.Keys.TryGetValue(span, out var keys)) return;
                    foreach (var (key, token) in keys)
                    {
                        string property = key switch
                        {
                            "clk" => "clk_hz", "reset" => "reset_style", "uart_enable" => "uart_debug", "bus" => "buses",
                            "units" or "scale" or "signed" or "range" or "lut" => "conversion",
                            "alias_of" => "alias", "domain" => "clock", "protected_by" => "lock",
                            _ => key
                        };
                        result.PropertyLocations[(path, property)] = token;
                        if (key is "scrub_mode" or "scrub_period")
                            result.PropertyLocations.TryAdd((path, "scrub"), token);
                    }
                }
                Bind(block.Name, block.Span);
                foreach (var word in block.Registers)
                {
                    Bind(word.Name, word.Span);
                    foreach (var field in word.Fields) Bind(word.Name + "." + field.Name, field.Span);
                }
                foreach (var item in trace.Omissions)
                    result.Losses.Add(new(block.Name, item.Property, item.Value, "omitted") { Location = item.Span });
                foreach (var d in diagnostics.Where(d => d.Severity == DiagnosticSeverity.Warning))
                    result.Losses.Add(new(o.SourceName, "warning", d.ToString(), "review") { Location = d.Span });
                return result;
            }));
            if (id is "yaml" or "yml" or "json" or "sv" or "v" or "vhd" or "vhdl" or "hdl") continue;
            registry.AddExporter(new Writer(id, (map, _) => ExportProfile(map, id)));
        }
        foreach (var id in new[] { "ipxact", "svd" })
        {
            registry.AddImporter(new Reader(id, (stream, options) => RegisterXml.Read(stream, id, options)));
            registry.AddExporter(new Writer(id, (map, options) => RegisterXml.Write(map, id, options)));
        }
        registry.AddImporter(new Reader("csv", RegisterRows.Csv));
        registry.AddImporter(new Reader("xlsx", RegisterRows.Workbook));
        registry.AddExporter(new Writer("csv", RegisterRows.Write));
        registry.AddImporter(new Reader("exchange", ReferenceInterchange.Read));
        registry.AddExporter(new Writer("exchange", ReferenceInterchange.Write));
        registry.AddImporter(new Reader("systemrdl2", ReferenceInterchange.Rdl));
        registry.AddImporter(new Reader("reggen-json", ReferenceInterchange.OpenTitan));
        registry.AddImporter(new Reader("opentitan-full", ReferenceInterchange.Regtool));
        registry.AddExporter(new Writer("dtsi", PlatformExports.DeviceTree));
        registry.AddExporter(new Writer("vivado", PlatformExports.Vivado));
        registry.AddExporter(new Writer("platform-designer", PlatformExports.Quartus));
        return registry;
    }

    private static string ExportProfile(ExchangeMap map, string format)
    {
        // The TOML profiles have a fixed 32-bit register model. Reject fields that cannot
        // fit before an invalid text round trip obscures the originating declaration.
        bool toml = format is "toml" or "hdl-registers" or "hdl_registers";
        if (toml)
        {
            int start = map.Losses.Count;
            foreach (var word in map.Block.Registers)
            {
                bool oversized = word.Fields.Sum(f => f.Width) > 32;
                if (oversized)
                    map.Losses.Add(new(word.Name, "width", word.Width.ToString(CultureInfo.InvariantCulture),
                        "32-bit profile cannot represent these fields"));
            }
            if (map.Losses.Count != start)
                throw new InvalidDataException($"Cannot represent register fields in the 32-bit {format} profile.");
        }
        return UtilityTranslators.Export(format, map.Block);
    }

    /// <summary>Read and independently check dimensions, names and physical overlaps.</summary>
    public ExchangeMap Read(string format, Stream source, TranslationOptions options)
    {
        if (options.InputSchema != null && format.ToLowerInvariant() is not ("svd" or "ipxact"))
            throw new InvalidDataException("--input-schema requires an XML input.");
        if (!_readers.TryGetValue(format, out var reader)) throw new InvalidDataException($"Unknown input format '{format}'.");
        var result = reader.Read(source, options);
        SemanticRegisterCheck.Validate(result);
        return result;
    }

    /// <summary>Convert in memory, with a semantic re-import check for bidirectional built-in formats.</summary>
    public TranslationResult Translate(Stream source, string from, string to, TranslationOptions? options = null)
    {
        var o = options ?? new();
        ExchangeMap? map = null;
        try
        {
            if (o.Schema != null && to.ToLowerInvariant() is not ("svd" or "ipxact"))
                throw new InvalidDataException("--schema requires an XML output.");
            map = Read(from, source, o);
            if (!_writers.TryGetValue(to, out var writer)) throw new InvalidDataException($"Unknown output format '{to}'.");
            bool platform = to.ToLowerInvariant() is "dtsi" or "vivado" or "platform-designer";
            // The OpenTitan writers preserve x. Device trees only describe the window. Other writers
            // require concrete numbers. Even allow-loss cannot choose a reset.
            if (!to.Equals("exchange", StringComparison.OrdinalIgnoreCase) &&
                to.ToLowerInvariant() is not ("dtsi" or "hjson" or "opentitan" or "reggen"))
            {
                int prior = map.Losses.Count;
                foreach (var word in map.Block.Registers)
                foreach (var field in word.Fields)
                    if (!field.ResetOrUnknown.HasValue)
                        map.Losses.Add(new(word.Name + "." + field.Name, "reset", "x", "numeric reset required"));
                if (map.Losses.Count != prior)
                    throw new InvalidDataException("Resolve unknown reset values before numeric export.");
            }
            // A packaging recipe relies on generated RTL. An imported OpenTitan
            // enable is metadata only, so otherwise a write could bypass its gate.
            if (platform && !to.Equals("dtsi", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var (path, attrs) in map.Properties)
                    if (attrs.TryGetValue("regwen", out var enable))
                        map.Losses.Add(map.MetadataLoss(path, "regwen", enable.GetRawText(), "write gate missing from RTL"));
                if (map.Losses.Any(loss => loss.Property == "regwen"))
                    throw new InvalidDataException("Packaging requires implemented REGWEN hardware.");
            }
            if (!platform && !to.Equals("exchange", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var (path, attrs) in map.Properties)
                foreach (var (name, value) in attrs)
                    map.Losses.Add(map.MetadataLoss(path, name, value.GetRawText(), "omitted"));
            }
            string text = writer.Write(map, o);
            if (_readers.ContainsKey(to))
            {
                using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(text));
                var check = Read(to, bytes, o with { SourceName = "translated." + to, Schema = null, InputSchema = null });
                map.Losses.AddRange(check.Losses);
                map.Losses.AddRange(SemanticRegisterCheck.Compare(map, check));
            }
            map.LocateLosses();
            if (map.Losses.Count != 0 && !o.AllowLoss)
                return new(null, map.Losses, "TR201 Translation would lose information. Review each loss before opting in.");
            return new(text, map.Losses, null);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException or OverflowException
            or System.ComponentModel.Win32Exception or TimeoutException or InvalidOperationException or FormatException or XmlException or System.Xml.Schema.XmlSchemaException or JsonException or NotSupportedException)
        {
            if (e.Data[typeof(TranslationLoss)] is TranslationLoss loss)
            {
                if (map != null && e.Data[nameof(UtilityTranslators.AccessLoss)] is string operand &&
                    map.PropertyLocations.TryGetValue((loss.Path, operand), out var cell))
                    loss = loss with { Location = cell };
                map?.Losses.Add(loss);
            }
            else if (e.Message.StartsWith("RF212 ", StringComparison.Ordinal))
                map?.Losses.Add(new(o.SourceName, "access", e.Message, "unrepresentable"));
            map?.LocateLosses();
            return new(null, map?.Losses ?? [], "TR200 " + e.Message);
        }
    }

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ImportFile(string format, string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var map = Standard().Read(format, stream, new(path));
            if (map.Properties.Count > 0 || map.Losses.Count > 0 || map.Block.Registers.Any(w => w.UnknownResetMask != 0))
                throw new InvalidDataException("Native lowering would discard properties or unknown values. Use translate to review the loss ledger.");
            return (map.Block, []);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException or OverflowException
            or InvalidOperationException or FormatException or XmlException or JsonException or NotSupportedException)
        {
            return (new RegisterBlock(), [new(DiagnosticSeverity.Error, "TR200", e.Message, new SourceSpan(path, 1, 1))]);
        }
    }

    internal static ulong Number(string value)
    {
        string s = value.Trim().Replace("_", "");
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        if (s.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s.AsSpan(2), NumberStyles.AllowBinarySpecifier, CultureInfo.InvariantCulture);
        return ulong.Parse(s, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    internal static int Integer(string value) => checked((int)Number(value));

    internal static FieldAccess Access(string text) =>
        Enum.TryParse<FieldAccess>(text.Replace("_", ""), true, out var access) && Enum.IsDefined(access) &&
        access.ToString().Equals(text.Replace("_", ""), StringComparison.OrdinalIgnoreCase)
            ? access : throw new InvalidDataException($"Unsupported software access '{text}'.");

    internal static HwAccess DefaultHardware(FieldAccess access) => access switch
    {
        FieldAccess.Ro => HwAccess.Write,
        FieldAccess.RoConst => HwAccess.None,
        FieldAccess.W1c or FieldAccess.W0c => HwAccess.Set,
        _ => HwAccess.Read
    };
}
