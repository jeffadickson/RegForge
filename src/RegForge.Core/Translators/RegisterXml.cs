using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using RegForge.Core.Model;
using static RegForge.Core.Translators.TranslationRegistry;

namespace RegForge.Core.Translators;

/// <summary>Read untrusted XML with DTDs and network access disabled. External schemas are opt-in.</summary>
public static class MapSchema
{
    internal static XDocument Parse(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 32 * 1024 * 1024
        });
        return XDocument.Load(reader, LoadOptions.SetLineInfo);
    }

    private sealed class LocalSchemas(string root) : XmlResolver
    {
        public override ICredentials? Credentials { set { } }
        public override object GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn)
        {
            if (!absoluteUri.IsFile || absoluteUri.IsUnc ||
                !Path.GetFullPath(absoluteUri.LocalPath).StartsWith(root, StringComparison.Ordinal) ||
                !absoluteUri.LocalPath.EndsWith(".xsd", StringComparison.OrdinalIgnoreCase))
                throw new XmlException($"Only local XSD imports in {root} are permitted.");
            return File.OpenRead(absoluteUri.LocalPath);
        }
    }

    /// <summary>Validate against a caller-supplied, trusted offline XSD tree. Ignore instance schema locations.</summary>
    public static void Validate(XDocument document, string entryPoint)
    {
        string path = Path.GetFullPath(entryPoint);
        if (!File.Exists(path)) throw new InvalidDataException($"Cannot read XML schema {path}.");
        var resolver = new LocalSchemas(Path.GetDirectoryName(path)! + Path.DirectorySeparatorChar);
        var set = new XmlSchemaSet { XmlResolver = resolver };
        set.ValidationEventHandler += (_, e) => throw new XmlSchemaException(e.Message, e.Exception);
        using var reader = XmlReader.Create(path, new XmlReaderSettings { XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit });
        set.Add(null, reader);
        set.Compile();
        var root = document.Root ?? throw new InvalidDataException("Missing document element.");
        if (!set.GlobalElements.Contains(new XmlQualifiedName(root.Name.LocalName, root.Name.NamespaceName)))
            throw new XmlSchemaException($"No schema for {root.Name}.");
        document.Validate(set, (_, e) => throw new XmlSchemaException(e.Message, e.Exception));
    }
}

/// <summary>Explicit 1685-2014 and CMSIS-SVD register profile. Resolve offsets before flattening names.</summary>
internal static class RegisterXml
{
    private const string Ipxact = "http://www.accellera.org/XMLSchema/IPXACT/1685-2014";
    private static IEnumerable<XElement> Children(XElement e, string tag) => e.Elements(e.Name.Namespace + tag);
    private static XElement? One(XElement e, string tag)
    {
        var matches = Children(e, tag).Take(2).ToList();
        return matches.Count > 1 ? throw new InvalidDataException($"Ambiguous {tag} in {e.Name}.") : matches.FirstOrDefault();
    }
    private static string? Text(XElement e, string name) => One(e, name)?.Value.Trim();
    private static string Need(XElement e, string name) => Text(e, name) ?? throw new InvalidDataException($"Missing {name} in {e.Name}.");
    private static ulong Mask(int width) => width switch
    {
        64 => ulong.MaxValue, > 0 and < 64 => (1UL << width) - 1,
        _ => throw new InvalidDataException($"Unsupported XML width {width}.")
    };

    // The derivedFrom shorthand is resolved only within one sibling list.
    // A reference across scopes must not silently fall back to a homonym.
    private static XElement Resolve(XElement node, int depth = 0)
    {
        if (node.Attribute("derivedFrom") is not { } attr) return node;
        if (depth >= 64 || attr.Value.Contains('.')) throw new InvalidDataException($"Unsupported or cyclic derivedFrom {attr}.");
        var found = node.Parent!.Elements(node.Name).Where(s => Text(s, "name") == attr.Value).Take(2).ToList();
        if (found.Count != 1) throw new InvalidDataException($"Missing or ambiguous base {attr}.");
        var sibling = Resolve(found[0], depth + 1);
        // LINQ to XML drops line information when it clones already parented
        // children. Keep a link to the first declaration through every merge.
        var merged = new XElement(node.Name);
        foreach (var source in sibling.Elements().Where(e => node.Element(e.Name) == null).Concat(node.Elements()))
        {
            var copy = new XElement(source);
            foreach (var (original, clone) in source.DescendantsAndSelf().Zip(copy.DescendantsAndSelf()))
                clone.AddAnnotation(original.Annotation<XElement>() ?? original);
            merged.Add(copy);
        }
        return merged;
    }

    private static FieldAccess AccessOf(XElement field, string? inherited)
    {
        string access = Text(field, "access") ?? inherited ?? throw new InvalidDataException("Missing field access.");
        return (access, Text(field, "modifiedWriteValue") ?? Text(field, "modifiedWriteValues"), Text(field, "readAction")) switch
        {
            ("read-write", null, null) => FieldAccess.Rw,
            ("read-only", null, null) => FieldAccess.Ro,
            ("write-only", null, null) => FieldAccess.Wo,
            ("read-writeOnce", null, null) => FieldAccess.Wo1,
            ("read-write", "oneToClear", null) => FieldAccess.W1c,
            ("read-write", "oneToSet", null) => FieldAccess.W1s,
            ("read-write", "oneToToggle", null) => FieldAccess.W1t,
            ("read-write", "zeroToSet", null) => FieldAccess.W0s,
            ("read-write", "zeroToClear", null) => FieldAccess.W0c,
            ("read-only", null, "clear") => FieldAccess.Rc,
            ("read-only", null, "set") => FieldAccess.Rs,
            ("read-write", null, "clear") => FieldAccess.Wrc,
            ("read-write", null, "set") => FieldAccess.Wrs,
            _ => throw new InvalidDataException($"Unrepresentable XML access on {Need(field, "name")}.")
        };
    }

    private sealed record Defaults(string? Size = null, string? Access = null, string? Reset = null, XElement? Mask = null)
    {
        internal Defaults Apply(XElement e) => new(Text(e, "size") ?? Size, Text(e, "access") ?? Access,
            Text(e, "resetValue") ?? Reset, One(e, "resetMask") ?? Mask);
    }

    private static SourceSpan? Location(XObject element, string file) =>
        (element.Annotation<XElement>() ?? element) is IXmlLineInfo line && line.HasLineInfo() ? new SourceSpan(file, line.LineNumber, line.LinePosition) : null;

    private static FieldDef Field(XElement raw, RegisterDef r, Defaults inherited, ExchangeMap map, bool ip, string file)
    {
        var f = Resolve(raw);
        string name = Need(f, "name");
        if (One(f, "dim") != null) throw new InvalidDataException($"Expand field arrays before importing {name}.");
        int representations = (One(f, "bitOffset") != null ? 1 : 0) + (One(f, "bitRange") != null ? 1 : 0) +
            (One(f, "lsb") != null || One(f, "msb") != null ? 1 : 0);
        if (representations != 1 || One(f, "bitWidth") != null && One(f, "bitOffset") == null ||
            One(f, "modifiedWriteValue") != null && One(f, "modifiedWriteValues") != null)
            throw new InvalidDataException($"Ambiguous or incomplete field properties on {r.Name}.{name} at {Location(raw, file)}.");
        int first, last;
        if (Text(f, "bitOffset") is { } offset)
        {
            first = Integer(offset);
            last = checked(first + Integer(Text(f, "bitWidth") ?? "1") - 1);
        }
        else if (Text(f, "bitRange") is { } range)
        {
            var match = Regex.Match(range, @"^\[(\d+):(\d+)\]$");
            if (!match.Success) throw new InvalidDataException($"Invalid bit range {range}.");
            first = Integer(match.Groups[2].Value);
            last = Integer(match.Groups[1].Value);
        }
        else
        {
            first = Integer(Need(f, "lsb"));
            last = Integer(Need(f, "msb"));
        }
        if (last < first || last >= r.Width) throw new InvalidDataException($"Field outside {r.Name}.");
        ulong mask = Mask(last - first + 1);
        ulong reset = 0, known = 0;
        XElement? maskToken = null;
        if (ip && One(f, "resets") is { } resets && One(resets, "reset") is { } entry)
        {
            reset = Number(Need(entry, "value"));
            maskToken = One(entry, "mask");
            known = maskToken == null ? mask : Number(maskToken.Value.Trim());
        }
        else if (inherited.Reset != null)
        {
            ulong rawReset = Number(inherited.Reset);
            if ((rawReset & ~Mask(r.Width)) != 0) throw new InvalidDataException("Reset wider than register.");
            reset = (rawReset >> first) & mask;
            maskToken = inherited.Mask;
            known = maskToken == null ? mask : (Number(maskToken.Value.Trim()) >> first) & mask;
        }
        var location = Location(raw, file) ?? r.Span;
        if (known != mask)
            map.Losses.Add(new(r.Name + "." + name, "resetMask", $"0x{known:X}", $"assumed known 0x{mask:X}")
                { Location = Location(maskToken ?? raw, file) ?? location });
        var access = AccessOf(f, inherited.Access);
        return new FieldDef
        {
            Name = name, Span = location, Description = Text(f, "description") ?? "", Lsb = first, Msb = last,
            DeclaredLow = first, DeclaredHigh = last, ResetValue = reset, Access = access, HwAccess = DefaultHardware(access)
        };
    }

    private static IEnumerable<(string Name, ulong Delta)> Elements(XElement node, bool ip, ulong stride)
    {
        string name = Need(node, "name");
        if (Text(node, "dim") is not { } dim) { yield return (name, 0); yield break; }
        int count = Integer(dim);
        if (count is < 1 or > 65536 || Text(node, "dimIndex") is { } index && index != $"0-{count - 1}")
            throw new InvalidDataException("Only bounded zero-based dimensions are supported.");
        if (!ip) stride = Number(Need(node, "dimIncrement"));
        if (stride == 0) throw new InvalidDataException("Array stride must be positive.");
        for (int i = 0; i < count; i++)
        {
            string element = name.Contains("%s", StringComparison.Ordinal)
                ? name.Replace("[%s]", "_%s").Replace("%s", i.ToString(System.Globalization.CultureInfo.InvariantCulture))
                : $"{name}_{i}";
            yield return (element, checked((ulong)i * stride));
        }
    }

    internal static ExchangeMap Read(Stream input, string format, TranslationOptions options)
    {
        var document = MapSchema.Parse(input);
        if (options.InputSchema != null) MapSchema.Validate(document, options.InputSchema);
        var root = document.Root ?? throw new InvalidDataException("Missing document element.");
        bool ip = format == "ipxact";
        if (root.Name != (ip ? XName.Get("component", Ipxact) : XName.Get("device")))
            throw new InvalidDataException("Expected IEEE 1685-2014 component or unqualified CMSIS-SVD device.");
        foreach (var node in root.Descendants())
            if (node.Name.Namespace != root.Name.Namespace && node.Name.LocalName is
                "memoryMap" or "addressBlock" or "peripheral" or "registerFile" or "cluster" or "register" or "field")
                throw new InvalidDataException($"Mismatched namespace on {node.Name}.");
        var block = new RegisterBlock
        {
            Name = Need(root, "name"), Version = Text(root, "version") ?? "1.0.0",
            Description = Text(root, "description") ?? "", AutoHealth = false, AddrWidth = 32
        };
        block.Span = Location(root, options.SourceName);
        var result = new ExchangeMap(block);
        var maps = ip ? One(root, "memoryMaps") : One(root, "peripherals");
        if (maps == null) throw new InvalidDataException("Missing memory maps or peripherals.");
        var container = ip ? One(maps, "memoryMap") ?? throw new InvalidDataException("Missing memoryMap.") : maps;
        if (Integer(Text(container, "addressUnitBits") ?? Text(root, "addressUnitBits") ?? "8") != 8)
            throw new InvalidDataException("Only byte-addressed maps can be imported.");
        int? busWidth = ip ? null : Integer(Need(root, "width"));
        void Bind(string path, string property, XElement? element)
        {
            if (element != null && Location(element, options.SourceName) is { } origin)
                result.PropertyLocations.TryAdd((path, property), origin);
        }
        Bind(block.Name, "data_width", One(root, "width"));
        int budget = 131072;
        void Visit(XElement parent, List<MapScope> path, ulong origin, Defaults defaults)
        {
            if (path.Count > 64) throw new InvalidDataException("Hierarchy is too deep.");
            foreach (var raw in parent.Elements().Where(e => e.Name.Namespace == root.Name.Namespace &&
                e.Name.LocalName is "register" or "cluster" or "registerFile"))
            {
                var item = Resolve(raw);
                var local = defaults.Apply(item);
                ulong offset = checked(origin + Number(Need(item, "addressOffset")));
                bool leaf = item.Name.LocalName == "register";
                int width = leaf ? Integer(local.Size ?? throw new InvalidDataException("Missing register size.")) : 0;
                if (leaf) _ = Mask(width);
                ulong? range = !leaf && ip ? Number(Need(item, "range")) : null;
                foreach (var (name, delta) in Elements(item, ip, range ?? (ulong)((width + 7) / 8)))
                {
                    if (--budget < 0) throw new InvalidDataException("XML expansion limit exceeded.");
                    ulong address = checked(offset + delta);
                    if (!leaf)
                    {
                        if (ip) Bind(string.Join(".", path.Select(p => p.Name).Append(name)), "range", One(item, "range"));
                        Visit(item, [.. path, new MapScope(name, address, range)], address, local);
                        continue;
                    }
                    var r = new RegisterDef { Name = name, Width = width, Offset = address, Span = Location(raw, options.SourceName), Description = Text(item, "description") ?? "" };
                    // Add assigns the full instance name needed by field diagnostics.
                    result.Add(r, path);
                    Bind(r.Name, "offset", One(item, "addressOffset"));
                    Bind(r.Name, "width", One(item, "size"));
                    var fields = ip ? item : One(item, "fields");
                    if (fields != null)
                        foreach (var f in Children(fields, "field")) r.Fields.Add(Field(f, r, local, result, ip, options.SourceName));
                    if (r.Fields.Count == 0)
                    {
                        var synthetic = new XElement(item.Name.Namespace + "field", new XElement(item.Name.Namespace + "name", "VALUE"),
                            new XElement(item.Name.Namespace + "bitOffset", 0), new XElement(item.Name.Namespace + "bitWidth", width));
                        r.Fields.Add(Field(synthetic, r, local, result, ip, options.SourceName));
                    }
                }
            }
        }
        var regions = Children(container, ip ? "addressBlock" : "peripheral").ToList();
        foreach (var raw in regions)
        {
            var region = Resolve(raw);
            if (ip)
            {
                int w = Integer(Need(region, "width"));
                if (busWidth != null && busWidth != w) throw new InvalidDataException("Mixed address-block widths.");
                busWidth = w;
                Bind(block.Name, "data_width", One(region, "width"));
            }
            ulong start = Number(Need(region, "baseAddress"));
            ulong? range = ip ? Number(Need(region, "range")) : null;
            foreach (var (name, delta) in Elements(region, ip, 0))
            {
                var address = checked(start + delta);
                bool synthetic = regions.Count == 1 && address == 0 && name == block.Name + "_regs";
                if (ip) Bind(name, "range", One(region, "range"));
                var scope = new MapScope(name, address, range, Region: true);
                int firstWord = block.Registers.Count;
                Visit(ip ? region : One(region, "registers") ?? throw new InvalidDataException("Missing peripheral registers."),
                    synthetic ? [] : [scope], address, new Defaults().Apply(root).Apply(region));
                // A conventional flat wrapper has no path in the exchange map.
                // Its declared range may still reserve space past the last word.
                if (synthetic && range.HasValue)
                {
                    UInt128 end = 0;
                    for (int i = firstWord; i < block.Registers.Count; i++)
                    {
                        var word = block.Registers[i];
                        end = UInt128.Max(end, (UInt128)word.Offset + (uint)((word.Width + 7) / 8));
                    }
                    if (end > range.Value) throw new InvalidDataException($"Word outside {name}.");
                    if (end < range.Value)
                        result.Losses.Add(new(name, "range", range.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            "flat wrapper removed") { Location = Location(One(region, "range")!, options.SourceName) });
                }
            }
        }
        block.DataWidth = busWidth ?? throw new InvalidDataException("No data width.");
        RecordUnmapped(root, result, options.SourceName, ip);
        if (!ip)
        {
            RecordSvdControls(root, result, options.SourceName);
            RecordDeviceMetadata(root, result, options.SourceName);
        }
        return result;
    }

    // Inspect the original tree once. A recognized spelling at the wrong
    // scope or in a foreign namespace is not evidence that it was consumed.
    // Stop at opaque extension boundaries so private tags cannot impersonate
    // public registers or produce duplicate ledger entries.
    private static void RecordUnmapped(XElement root, ExchangeMap map, string file, bool ip)
    {
        static bool Supported(string owner, string key, bool ip)
        {
            if (key is "name" or "description" or "displayName") return true;
            if (owner is "device" or "peripheral" or "cluster" or "register" or "registerFile" or "addressBlock")
            {
                if (key is "size" or "access" or "resetValue" or "resetMask") return true;
                if (!ip && key == "protection") return true;
            }
            if (owner is "peripheral" or "cluster" or "register" or "registerFile" &&
                (key is "dim" or "dimIndex" || !ip && key == "dimIncrement")) return true;
            return owner switch
            {
                "component" => key is "vendor" or "library" or "version" or "memoryMaps",
                "memoryMaps" => key == "memoryMap",
                "memoryMap" => key is "addressUnitBits" or "addressBlock",
                "addressBlock" => key is "baseAddress" or "range" or "width" or "register" or "registerFile",
                "registerFile" => key is "addressOffset" or "range" or "register" or "registerFile",
                "device" => key is "version" or "addressUnitBits" or "width" or "peripherals",
                "peripherals" => key == "peripheral",
                "peripheral" => key is "baseAddress" or "registers" or "disableCondition" or "alternatePeripheral",
                "registers" => key is "cluster" or "register",
                "cluster" => key is "addressOffset" or "cluster" or "register" or "alternateCluster",
                "register" => key == "addressOffset" || (ip ? key == "field" :
                    key is "fields" or "readAction" or "modifiedWriteValues" or "alternateGroup"),
                "fields" => key == "field",
                "field" => key is "bitOffset" or "bitWidth" or "bitRange" or "lsb" or "msb" or "access" or
                    "readAction" or "modifiedWriteValue" or "modifiedWriteValues" || ip && key == "resets",
                "resets" => key == "reset",
                "reset" => key is "value" or "mask",
                _ => false
            };
        }

        void Visit(XElement owner, string path, int depth = 0)
        {
            if (depth > 80) throw new InvalidDataException("XML property nesting limit exceeded.");
            string type = owner.Name.LocalName;
            foreach (var attr in owner.Attributes())
            {
                if (attr.IsNamespaceDeclaration ||
                    attr.Name.NamespaceName == XmlSchema.InstanceNamespace && attr.Name.LocalName is "schemaLocation" or "noNamespaceSchemaLocation" ||
                    attr.Name == "schemaVersion" && owner == root ||
                    attr.Name == "derivedFrom" && type is "register" or "cluster" or "peripheral" or "field" or "registerFile" or "addressBlock") continue;
                map.Losses.Add(new(path, "@" + attr.Name, attr.Value, "omitted") { Location = Location(attr, file) });
            }
            foreach (var child in owner.Elements())
            {
                string key = child.Name.LocalName;
                // These SVD containers have dedicated property-level visitors.
                if (!ip && child.Name.Namespace == XNamespace.None &&
                    (type == "device" && key == "cpu" || type == "peripheral" && key is "addressBlock" or "interrupt")) continue;
                if (child.Name.Namespace != root.Name.Namespace || !Supported(type, key, ip))
                {
                    string property = child.Name.Namespace == root.Name.Namespace ? key : child.Name.ToString();
                    map.Losses.Add(new(path, property, child.Value, "omitted") { Location = Location(child, file) });
                    continue;
                }
                string? name = child.Element(root.Name.Namespace + "name")?.Value.Trim();
                Visit(child, name == null ? path : path + "." + name, depth + 1);
            }
        }
        Visit(root, map.Block.Name);
    }

    // The field reader handles field-level effects. Register-wide effects
    // cannot be inferred from individual fields, particularly for holes.
    // Walk original declarations so derived copies and expanded arrays do
    // not duplicate losses or replace their token positions with synthetic ones.
    private static void RecordSvdControls(XElement root, ExchangeMap map, string file)
    {
        foreach (var property in root.Descendants())
        {
            if (property.Name.Namespace != XNamespace.None || property.Parent is not { } owner) continue;
            bool omitted = property.Name.LocalName switch
            {
                "readAction" or "modifiedWriteValues" or "alternateGroup" => owner.Name == "register",
                "alternateCluster" => owner.Name == "cluster",
                "disableCondition" or "alternatePeripheral" => owner.Name == "peripheral",
                "protection" => owner.Name.LocalName is "device" or "peripheral" or "cluster" or "register" or "addressBlock",
                _ => false
            };
            if (!omitted || owner.AncestorsAndSelf("vendorExtensions").Any()) continue;
            var names = owner.AncestorsAndSelf().Reverse()
                .Where(e => e.Name.LocalName is "device" or "peripheral" or "cluster" or "register")
                .Select(e => Need(e, "name"));
            string path = string.Join(".", names);
            if (owner.Name == "addressBlock") path += ".addressBlock@" + Need(owner, "offset");
            map.Losses.Add(new(path, property.Name.LocalName, property.Value, "omitted")
                { Location = Location(property, file) });
        }
    }

    // CPU byte order does not specify the register bus order or field numbering.
    // Report metadata at its declaration, before derived instances can multiply it.
    private static void RecordDeviceMetadata(XElement root, ExchangeMap map, string file)
    {
        void Omitted(string path, string property, string value, XObject token) =>
            map.Losses.Add(new(path, property, value, "omitted") { Location = Location(token, file) });

        void Scalars(XElement node, string path)
        {
            foreach (var attribute in node.Attributes().Where(a => !a.IsNamespaceDeclaration))
                Omitted(path, "@" + attribute.Name, attribute.Value, attribute);
            foreach (var child in node.Elements().Where(e => !e.HasElements))
                Omitted(path, child.Name.ToString(), child.Value, child);
        }

        foreach (var cpu in root.Elements("cpu"))
        {
            string path = map.Block.Name + ".cpu";
            Scalars(cpu, path);
            foreach (var config in cpu.Elements("sauRegionsConfig"))
            {
                string scope = path + ".sauRegionsConfig";
                Scalars(config, scope);
                int index = 0;
                foreach (var region in config.Elements("region"))
                    Scalars(region, FormattableString.Invariant($"{scope}.region[{index++}]"));
            }
        }
        foreach (var peripheral in root.Elements("peripherals").Elements("peripheral"))
        {
            string path = map.Block.Name + "." + Need(peripheral, "name");
            foreach (var block in peripheral.Elements("addressBlock"))
            {
                // RecordSvdControls already handles protection at this same path.
                string scope = path + ".addressBlock@" + Need(block, "offset");
                foreach (var item in block.Elements().Where(e => e.Name != "protection"))
                    Omitted(scope, item.Name.ToString(), item.Value, item);
            }
            foreach (var irq in peripheral.Elements("interrupt"))
                Scalars(irq, path + ".interrupt." + Need(irq, "name"));
        }
    }

    internal static string Write(ExchangeMap map, string format, TranslationOptions options)
    {
        bool ip = format == "ipxact";
        XNamespace ns = ip ? Ipxact : "";
        var block = map.Block;
        XElement E(string name, params object?[] children) => new(ns + name, children);
        static string Hex(ulong value) => $"0x{value:X}";
        XElement FieldElement(RegisterDef r, FieldDef f)
        {
            var (permission, write, read) = f.Access switch
            {
                FieldAccess.Rw => ("read-write", "", ""),
                FieldAccess.Ro => ("read-only", "", ""),
                FieldAccess.Wo => ("write-only", "", ""),
                FieldAccess.Wo1 => ("read-writeOnce", "", ""),
                FieldAccess.W1c => ("read-write", "oneToClear", ""),
                FieldAccess.W1s => ("read-write", "oneToSet", ""),
                FieldAccess.W1t => ("read-write", "oneToToggle", ""),
                FieldAccess.W0s => ("read-write", "zeroToSet", ""),
                FieldAccess.W0c => ("read-write", "zeroToClear", ""),
                FieldAccess.Rc => ("read-only", "", "clear"),
                FieldAccess.Rs => ("read-only", "", "set"),
                FieldAccess.Wrc => ("read-write", "", "clear"),
                FieldAccess.Wrs => ("read-write", "", "set"),
                _ => throw UtilityTranslators.AccessLoss(format, r, f)
            };
            return E("field", E("name", f.Name), E("description", string.IsNullOrEmpty(f.Description) ? f.Name : f.Description),
                E("bitOffset", f.Lsb), ip ? E("resets", E("reset", E("value", Hex(f.ResetValue)))) : null,
                E("bitWidth", f.Width), E("access", permission),
                write == "" ? null : E(ip ? "modifiedWriteValue" : "modifiedWriteValues", write),
                read == "" ? null : E("readAction", read));
        }
        var flat = new MapScope(block.Name + "_regs", 0);
        MapScope[] Route(RegisterDef r)
        {
            var path = map.PathOf(r).Parents;
            return path.Length != 0 && path[0].Region ? path : [flat, .. path];
        }
        ulong End(RegisterDef r) => checked(r.Offset + (ulong)((r.Width + 7) / 8));
        void Append(XElement parent, IEnumerable<RegisterDef> registers, int depth, ulong origin)
        {
            foreach (var r in registers.Where(r => Route(r).Length == depth))
            {
                var fields = r.Fields.OrderBy(f => f.Lsb).Select(f => FieldElement(r, f)).ToArray();
                parent.Add(E("register", E("name", map.PathOf(r).Name),
                    E("description", string.IsNullOrEmpty(r.Description) ? r.Name : r.Description),
                    E("addressOffset", Hex(checked(r.Offset - origin))), E("size", r.Width),
                    ip ? null : E("resetValue", Hex(r.ResetValue)), ip ? null : E("resetMask", Hex(Mask(r.Width))),
                    ip ? (object)fields : E("fields", fields)));
            }
            foreach (var group in registers.Where(r => Route(r).Length > depth).GroupBy(r => Route(r)[depth]))
            {
                var scope = group.Key;
                var node = E(ip ? "registerFile" : "cluster", E("name", scope.Name),
                    ip ? null : E("description", scope.Name), E("addressOffset", Hex(checked(scope.Base - origin))),
                    ip ? E("range", Hex(scope.Range ?? checked(group.Max(End) - scope.Base))) : null);
                Append(node, group, depth + 1, scope.Base);
                parent.Add(node);
            }
        }
        var regions = E(ip ? "memoryMap" : "peripherals");
        if (ip) regions.Add(E("name", block.Name + "_map"));
        foreach (var group in block.Registers.OrderBy(r => r.Offset).GroupBy(r => Route(r)[0]))
        {
            var scope = group.Key;
            var region = E(ip ? "addressBlock" : "peripheral", E("name", scope.Name), E("baseAddress", Hex(scope.Base)));
            if (ip)
            {
                region.Add(E("range", Hex(scope.Range ?? checked(group.Max(End) - scope.Base))), E("width", block.DataWidth));
                Append(region, group, 1, scope.Base);
            }
            else
            {
                var registers = E("registers");
                Append(registers, group, 1, scope.Base);
                region.Add(registers);
            }
            regions.Add(region);
        }
        var xml = ip
            ? E("component", new XAttribute(XNamespace.Xmlns + "ipxact", Ipxact), E("vendor", "RegForge"),
                E("library", "generated"), E("name", block.Name), E("version", block.Version), E("memoryMaps", regions))
            : E("device", new XAttribute("schemaVersion", "1.3"), E("name", block.Name), E("version", block.Version),
                E("description", string.IsNullOrEmpty(block.Description) ? block.Name : block.Description),
                E("addressUnitBits", 8), E("width", block.DataWidth), regions);
        var doc = new XDocument(xml);
        if (options.Schema != null) MapSchema.Validate(doc, options.Schema);
        return doc.ToString() + Environment.NewLine;
    }
}
