using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using static RegForge.Core.Translators.TranslationRegistry;

namespace RegForge.Core.Translators;

/// <summary>Explicit external-tool boundary. No executable is searched for, installed or launched by native imports.</summary>
internal static class ReferenceInterchange
{
    // The upstream compiler exposes its elaborated nodes only through Python.
    // Isolate this adapter from the default compiler and retain native C# access policy.
    private const string Bridge = """
        import sys, json, importlib.metadata, os
        from systemrdl import RDLCompiler
        from systemrdl.rdltypes.user_enum import UserEnum, is_user_enum
        from systemrdl.node import AddrmapNode, RegfileNode, RegNode, FieldNode
        if importlib.metadata.version("systemrdl-compiler") != "1.33.0":
            raise RuntimeError("Expected systemrdl-compiler 1.33.0")
        compiler = RDLCompiler()
        compiler.compile_file(sys.argv[1], incl_search_paths=[sys.argv[2]])
        top = compiler.elaborate(top_def_name=sys.argv[3] or None).top
        registers, properties, locations = [], {}, {}
        # Key by elaborated path, including array indices. A bare register name
        # cannot distinguish the backing storage in two instances of a tile.
        physical_names = {}
        orders = set()
        def source(ref):
            if ref is None:
                return None
            # Only the temporary root file is an alias. Includes retain their own paths.
            file = ref.filename
            if os.path.normcase(os.path.abspath(file)) == os.path.normcase(os.path.abspath(sys.argv[1])):
                file = sys.argv[4]
            prefix = ref.line_text[:ref.line_selection[0]]
            return [file, ref.line, 1 + len(prefix.encode("utf-16-le")) // 2]
        def scalar(value):
            # An encode property is an enum class. Its name attribute is a
            # descriptor, not an instance name. Preserve sparse encodings and
            # the declaration scope independently of the flattened instance.
            if is_user_enum(value):
                return dict(type=value.type_name, scope=value.get_scope_path(),
                    members=[dict(name=m.name, value=m.value, display=m.rdl_name,
                        description=m.rdl_desc) for m in value])
            if isinstance(value, UserEnum):
                return dict(type=type(value).type_name, scope=type(value).get_scope_path(),
                    name=value.name, value=value.value)
            if hasattr(value, "name"):
                return value.name
            if isinstance(value, list):
                return [scalar(x) for x in value]
            if isinstance(value, (int, str, bool)) or value is None:
                return value
            raise ValueError("Unsupported elaborated value " + str(value))
        def annotate(n, mapped):
            attrs = {}
            for key in n.list_properties(list_all=True, include_native=False):
                value = n.get_property(key)
                if value is not None and key not in mapped:
                    attrs[key] = scalar(value)
            for key in n.list_properties(include_udp=False):
                if key not in mapped:
                    attrs["rdl:" + key] = scalar(n.get_property(key))
            if attrs:
                properties[n.get_path()] = attrs
                locations[n.get_path()] = {
                    key: source(n.property_src_ref.get(key.removeprefix("rdl:")) or n.inst_src_ref)
                    for key in attrs
                }
        def name(n):
            return n.get_path_segment(array_suffix="_{index:d}")
        def visit(n, parents):
            if len(parents) > 64 or len(registers) > 65536:
                raise ValueError("Hierarchy expansion too large")
            if isinstance(n, RegNode):
                annotate(n, ("regwidth", "desc"))
                orders.add(n.is_msb0_order)
                physical_names[n.get_path()] = "_".join([p["name"] for p in parents] + [name(n)])
                fields = []
                for f in n.children(unroll=True):
                    if not isinstance(f, FieldNode):
                        raise ValueError("Unsupported register child " + f.get_path())
                    keys = ("sw","hw","onread","onwrite","singlepulse","hwset","hwclr")
                    annotate(f, keys + ("reset", "desc", "fieldwidth"))
                    props = {}
                    for key in keys:
                        value = scalar(f.get_property(key))
                        if value is not None:
                            props[key] = str(value).lower()
                    fields.append(dict(origin=source(f.inst_src_ref), name=name(f), lsb=f.low, msb=f.high, reset=scalar(f.get_property("reset")),
                        description=f.get_property("desc") or "", rdl=props))
                registers.append(dict(origin=source(n.inst_src_ref), name=name(n), parents=parents, offset=n.absolute_address, width=n.get_property("regwidth"),
                    external=n.external, alias=n.alias_primary.get_path() if n.is_alias else None,
                    description=n.get_property("desc") or "", fields=fields))
            elif isinstance(n, (AddrmapNode, RegfileNode)):
                annotate(n, ("bigendian","littleendian","msb0","lsb0","rf_bus_big","rf_buses") if n is top else ())
                path = parents if n is top else parents + [dict(name=name(n), base=n.absolute_address, range=n.size)]
                for child in n.children(unroll=True):
                    visit(child, path)
            else:
                raise ValueError("Unsupported component " + n.get_path())
        visit(top, [])
        if len(orders) != 1:
            raise ValueError("Expected a nonempty map with one register bit order")
        for reg in registers:
            if reg["alias"] is not None:
                reg["alias"] = physical_names[reg["alias"]]
        big = top.get_property("bigendian")
        bus_big = big
        if "rf_bus_big" in top.list_properties(list_all=True, include_native=False):
            value = top.get_property("rf_bus_big")
            if value is not None:
                if not isinstance(value, bool):
                    raise ValueError("Expected boolean rf_bus_big")
                bus_big = value
        implementation = {}
        if "rf_buses" in top.list_properties(list_all=True, include_native=False):
            value = top.get_property("rf_buses")
            if value is not None:
                if not isinstance(value, str):
                    raise ValueError("Expected string rf_buses")
                implementation["buses"] = value.split(",")
        print(json.dumps(dict(version=1, name=name(top), origin=source(top.inst_src_ref or top.def_src_ref),
            width=max(r["width"] for r in registers),
            big=big, bus_big=bus_big, bit_order="msb0" if True in orders else "lsb0",
            registers=registers, properties=properties, locations=locations, **implementation)))
        """;

    private enum EvaluatorOutput { SystemRdl, RegtoolJson, RegtoolHeader }

    private static MemoryStream Invoke(Stream input, TranslationOptions options, EvaluatorOutput outputKind)
    {
        bool rdl = outputKind == EvaluatorOutput.SystemRdl;
        if (options.Tool is not { } tool || !Path.IsPathFullyQualified(tool) || !File.Exists(tool))
            throw new InvalidDataException("Explicit --tool absolute executable path required.");
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.{(rdl ? "rdl" : "hjson")}");
        try
        {
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) input.CopyTo(file);
            var start = new ProcessStartInfo(tool)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            if (rdl)
            {
                start.ArgumentList.Add("-I");
                start.ArgumentList.Add("-c");
                start.ArgumentList.Add(Bridge);
                start.ArgumentList.Add(path);
                // Resolve includes on disk while retaining the caller's exact source URI
                // for diagnostics. Non-file URI inputs have no local base directory.
                string source = options.SourceName;
                if (Uri.TryCreate(source, UriKind.Absolute, out var uri))
                    source = uri.IsFile ? uri.LocalPath : "input.rdl";
                start.ArgumentList.Add(Path.GetDirectoryName(Path.GetFullPath(source))!);
                start.ArgumentList.Add(options.Top ?? "");
                start.ArgumentList.Add(options.SourceName);
            }
            else
            {
                start.ArgumentList.Add(outputKind == EvaluatorOutput.RegtoolHeader ? "-D" : "-j");
                start.ArgumentList.Add(path);
            }
            using var process = Process.Start(start) ?? throw new InvalidDataException("Cannot start evaluator.");
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60_000))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                throw new TimeoutException("Evaluator exceeded 60 seconds.");
            }
            string stdout = output.GetAwaiter().GetResult();
            string stderr = errors.GetAwaiter().GetResult();
            if (process.ExitCode != 0) throw new InvalidDataException($"Evaluator failed ({process.ExitCode}): {stderr} {stdout}");
            if (!string.IsNullOrWhiteSpace(stderr)) throw new InvalidDataException($"Evaluator diagnostics require review: {stderr}");
            return new(Encoding.UTF8.GetBytes(stdout));
        }
        finally { File.Delete(path); }
    }

    internal static ExchangeMap Rdl(Stream stream, TranslationOptions options)
    {
        using var canonical = Invoke(stream, options, EvaluatorOutput.SystemRdl);
        return ReadExchange(canonical, options, elaborated: true);
    }

    internal static ExchangeMap Regtool(Stream stream, TranslationOptions options)
    {
        // Both invocations must see identical bytes, including for non-seekable inputs.
        // regtool -j represents a multireg by its first pseudo-register only. The
        // -D C header is generated from fully elaborated physical registers.
        using var snapshot = new MemoryStream();
        stream.CopyTo(snapshot);
        snapshot.Position = 0;
        using var canonical = Invoke(snapshot, options, EvaluatorOutput.RegtoolJson);
        var repeated = new HashSet<RegisterDef>();
        var origins = HjsonOrigins.TryIndex(Encoding.UTF8.GetString(snapshot.GetBuffer(), 0, checked((int)snapshot.Length)), options);
        var map = ReadOpenTitan(canonical, options, repeated, origins);
        if (repeated.Count != 0)
        {
            snapshot.Position = 0;
            using var header = Invoke(snapshot, options, EvaluatorOutput.RegtoolHeader);
            using var reader = new StreamReader(header, Encoding.UTF8);
            OpenTitanResetWords.Apply(map, repeated, reader.ReadToEnd());
            ValidateIndexedEnables(map);
        }
        return map;
    }

    private static JsonElement Need(JsonElement node, string key) => node.TryGetProperty(key, out var value)
        ? value : throw new InvalidDataException($"Missing {key}.");
    private static string Str(JsonElement node, string key) => Need(node, key).ToString();
    private static string? Maybe(JsonElement node, string key) => node.TryGetProperty(key, out var value)
        && value.ValueKind != JsonValueKind.Null ? value.ToString() : null;

    internal static ExchangeMap Read(Stream stream, TranslationOptions options) =>
        ReadExchange(stream, options, elaborated: false);

    // Only the trusted upstream compiler bridge supplies remapped source locations.
    // Input exchange files cannot forge the filename of a diagnostic via an origin key.
    private static SourceSpan? Origin(JsonElement node) => node.ValueKind == JsonValueKind.Array
        ? new SourceSpan(node[0].GetString()!, node[1].GetInt32(), node[2].GetInt32()) : null;

    // A misspelled v1 member cannot simply disappear when the map is reserialized.
    // The properties bag is the supported way to retain arbitrary typed metadata.
    private static void ReportUnsupported(ExchangeMap map, JsonLocations? location, JsonElement node,
        string path, params ReadOnlySpan<string> supported)
    {
        foreach (var item in node.EnumerateObject())
            if (!supported.Contains(item.Name))
                map.Losses.Add(new(path, item.Name, item.Value.GetRawText(), "omitted")
                    { Location = location?.At(item.Name) });
    }

    private static ExchangeMap ReadExchange(Stream stream, TranslationOptions options, bool elaborated)
    {
        using var input = new StreamReader(stream, new UTF8Encoding(false, true), leaveOpen: true);
        string text = input.ReadToEnd();
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (Str(root, "version") != "1") throw new InvalidDataException("Expected exchange v1.");
        var block = new RegisterBlock { Name = Str(root, "name"), DataWidth = Integer(Str(root, "width")), AutoHealth = false, AddrWidth = 32 };
        // Optional exchange-v1 fields preserve implementation choices. Older
        // documents retain the original 32-bit address and default bus profile.
        if (root.TryGetProperty("addr_width", out var bits))
        {
            block.AddrWidth = bits.GetInt32();
            if (block.AddrWidth is < 1 or > 64) throw new InvalidDataException("Invalid address width.");
        }
        if (root.TryGetProperty("addr_stride", out var stride) && stride.ValueKind != JsonValueKind.Null)
        {
            block.ExplicitAddrStride = stride.GetUInt64();
            if (block.ExplicitAddrStride == 0) throw new InvalidDataException("Invalid address stride.");
        }
        if (root.TryGetProperty("buses", out var buses))
            SpecImporters.ReadBusNames(block, buses.EnumerateArray().Select(bus => bus.GetString()));
        if (Need(root, "big").GetBoolean()) block.Endian = block.BusEndian = Endianness.Big;
        // Exchange v1 originally carried only logical order. Its historical
        // meaning is that the bus uses that order unless explicitly overridden.
        if (root.TryGetProperty("bus_big", out var busBig))
            block.BusEndian = busBig.GetBoolean() ? Endianness.Big : Endianness.Little;
        // Existing exchange v1 documents omit this optional display convention.
        block.BitOrder = root.TryGetProperty("bit_order", out var order) ? order.GetString() switch
        {
            "msb0" => BitOrder.Msb0,
            "lsb0" => BitOrder.Lsb0,
            _ => throw new InvalidDataException("Expected bit_order msb0 or lsb0.")
        } : BitOrder.Lsb0;
        var map = new ExchangeMap(block);
        var locations = elaborated ? null : new JsonLocations(options.SourceName, text);
        block.Span = elaborated ? Origin(Need(root, "origin")) : locations?.At("name");
        // Public locations and origin members are untrusted diagnostic annotations.
        // Do not ingest their coordinates or attribute them to a hardware property.
        ReportUnsupported(map, locations, root, block.Name, "version", "name", "width", "big", "bus_big",
            "bit_order", "properties", "registers", "locations", "origin", "buses", "addr_width", "addr_stride");
        locations?.Bind(map, block.Name, "buses", "buses");
        locations?.Bind(map, block.Name, "addr_width", "addr_width");
        locations?.Bind(map, block.Name, "addr_stride", "addr_stride");
        locations?.Bind(map, block.Name, "data_width", "width");
        locations?.Bind(map, block.Name, "endian", "big");
        locations?.Bind(map, block.Name, "bus_endian", root.TryGetProperty("bus_big", out _) ? "bus_big" : "big");
        locations?.Bind(map, block.Name, "bit_order", "bit_order");
        foreach (var property in Need(root, "properties").EnumerateObject())
        {
            map.Properties.Add(property.Name, property.Value.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone()));
            locations?["properties"]?[property.Name]?.Track(map, property.Name, metadata: true);
        }
        if (elaborated)
            foreach (var path in Need(root, "locations").EnumerateObject())
            foreach (var item in path.Value.EnumerateObject())
                if (Origin(item.Value) is { } location)
                    map.MetadataLocations[(path.Name, item.Name)] = map.PropertyLocations[(path.Name, item.Name)] = location;
        foreach (var node in Need(root, "registers").EnumerateArray())
        {
            var registerLocation = locations?["registers"]?[block.Registers.Count];
            var scopes = Need(node, "parents").EnumerateArray().Select(x =>
                new MapScope(Str(x, "name"), Number(Str(x, "base")), Maybe(x, "range") is { } range ? Number(range) : null, bool.Parse(Maybe(x, "region") ?? "false")));
            var r = new RegisterDef
            {
                Name = Str(node, "name"), Offset = Number(Str(node, "offset")), Width = Integer(Str(node, "width")),
                Span = elaborated ? Origin(Need(node, "origin")) : registerLocation?.At("name"),
                Description = Maybe(node, "description") ?? "",
                IsExternal = bool.Parse(Maybe(node, "external") ?? "false"),
                // Preserve source expressions and physical bank identity. Resolved predicates
                // and route offsets are derived again during native design-rule checks.
                AliasOf = Maybe(node, "alias"), ReadWhen = Maybe(node, "read_when"),
                WriteWhen = Maybe(node, "write_when"), IndexedBank = Maybe(node, "indexed_bank"),
                IndexBy = Maybe(node, "index_by"), BankName = Maybe(node, "bank_name"),
                BankIndex = Maybe(node, "bank_index") is { } ordinal ? Integer(ordinal) : null,
                CommitGroup = Maybe(node, "commit"), SnapshotGroup = Maybe(node, "snapshot"),
                WideGroup = Maybe(node, "wide"), WideTotalBits = Integer(Maybe(node, "wide_bits") ?? "0"),
                WideWordIndex = Integer(Maybe(node, "wide_index") ?? "0"),
                Hardening = Enum.Parse<HardeningKind>(Maybe(node, "hardening") ?? "None")
            };
            map.Add(r, scopes);
            ReportUnsupported(map, registerLocation, node, r.Name, "name", "offset", "width", "description",
                "external", "alias", "read_when", "write_when", "indexed_bank", "index_by", "bank_name",
                "bank_index", "commit", "snapshot", "wide", "wide_bits", "wide_index", "hardening", "parents",
                "fields", "origin");
            int parentIndex = 0;
            string scopePath = "";
            foreach (var parent in Need(node, "parents").EnumerateArray())
            {
                scopePath = (scopePath.Length == 0 ? "" : scopePath + ".") + Str(parent, "name");
                registerLocation?["parents"]?[parentIndex]?.Bind(map, scopePath, "range", "range");
                ReportUnsupported(map, registerLocation?["parents"]?[parentIndex], parent,
                    $"{r.Name}.parents[{parentIndex}]", "name", "base", "range", "region");
                parentIndex++;
            }
            registerLocation?.Track(map, r.Name);
            registerLocation?.Bind(map, r.Name, "path", "parents");
            registerLocation?.Bind(map, r.Name, "commit_group", "commit");
            registerLocation?.Bind(map, r.Name, "snapshot_group", "snapshot");
            registerLocation?.Bind(map, r.Name, "wide_group", "wide");
            foreach (var item in Need(node, "fields").EnumerateArray())
            {
                string name = Str(item, "name");
                int low = Integer(Str(item, "lsb")), high = Integer(Str(item, "msb"));
                // Only the private compiler bridge carries declared indices.
                // Public exchange coordinates are always physical, including on replay.
                int declaredLow = low, declaredHigh = high;
                if (block.BitOrder == BitOrder.Msb0)
                {
                    var reflected = (r.Width - 1 - high, r.Width - 1 - low);
                    if (elaborated) (low, high) = reflected;
                    else (declaredLow, declaredHigh) = reflected;
                    // DeclaredHigh is the left endpoint of the printed field range.
                    (declaredLow, declaredHigh) = (declaredHigh, declaredLow);
                }
                FieldAccess access;
                HwAccess hw;
                var fieldLocation = registerLocation?["fields"]?[r.Fields.Count];
                string path = r.Name + "." + name;
                if (item.TryGetProperty("rdl", out var attrs))
                {
                    // Exchange v1 also accepts the original nested access spelling.
                    // Mixing the two spellings would silently pick one assignment.
                    if (item.TryGetProperty("sw", out _) || item.TryGetProperty("hw", out _))
                        throw new InvalidDataException($"Ambiguous RDL and flat access modes on {path}.");
                    if (!elaborated)
                    {
                        var origin = fieldLocation?["rdl"];
                        ReportUnsupported(map, origin, attrs, path, "sw", "hw", "onread", "onwrite", "singlepulse", "hwset", "hwclr");
                        origin?.Track(map, path);
                        foreach (var key in new[] { "onread", "onwrite", "singlepulse", "hwset", "hwclr" })
                            origin?.Bind(map, path, key.StartsWith("hw", StringComparison.Ordinal) ? "hw" : "sw", key);
                    }
                    var values = attrs.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.ToString());
                    (access, hw) = SpecImporters.RdlAccess(values, name);
                }
                else
                {
                    access = Access(Str(item, "sw"));
                    if (!Enum.TryParse(Str(item, "hw"), true, out hw) || !Enum.IsDefined(hw))
                        throw new InvalidDataException($"Invalid hardware access on {name}.");
                }
                if (!elaborated)
                    ReportUnsupported(map, fieldLocation, item, path, "name", "lsb", "msb", "reset",
                        "description", "sw", "hw", "rdl", "origin");
                fieldLocation?.Track(map, path);
                fieldLocation?.Bind(map, path, "mask", "lsb");
                var reset = Maybe(item, "reset");
                if (!elaborated && reset == null) throw new InvalidDataException($"Missing reset on {r.Name}.{name}. Use explicit x for unknown.");
                r.Fields.Add(new FieldDef
                {
                    Name = name, Lsb = low, Msb = high, DeclaredLow = declaredLow, DeclaredHigh = declaredHigh,
                    Span = elaborated ? Origin(Need(item, "origin")) : fieldLocation?.At("name"),
                    Description = Maybe(item, "description") ?? "", Access = access, HwAccess = hw, ResetOrUnknown = reset is null or "x" ? null : Number(reset)
                });
            }
        }
        return map;
    }

    internal static string Write(ExchangeMap map, TranslationOptions options) =>
        JsonSerializer.Serialize(new
        {
            version = 1, name = map.Block.Name, width = map.Block.DataWidth, big = map.Block.Endian == Endianness.Big,
            addr_width = map.Block.AddrWidth, addr_stride = map.Block.ExplicitAddrStride,
            buses = map.Block.Buses.Select(b => b.ToString()),
            bus_big = map.Block.BusEndian == Endianness.Big,
            bit_order = map.Block.BitOrder == BitOrder.Msb0 ? "msb0" : "lsb0",
            properties = map.Properties,
            registers = map.Block.Registers.Select(r => new
            {
                name = map.PathOf(r).Name, offset = r.Offset, width = r.Width, description = r.Description,
                external = r.IsExternal, hardening = r.Hardening.ToString(),
                alias = r.AliasOf, read_when = r.ReadWhen, write_when = r.WriteWhen,
                indexed_bank = r.IndexedBank, index_by = r.IndexBy, bank_name = r.BankName, bank_index = r.BankIndex,
                commit = r.CommitGroup, snapshot = r.SnapshotGroup,
                wide = r.WideGroup, wide_bits = r.WideTotalBits, wide_index = r.WideWordIndex,
                parents = map.PathOf(r).Parents.Select(p => new { name = p.Name, @base = p.Base, range = p.Range, region = p.Region }),
                fields = r.Fields.Select(f => new
                {
                    name = f.Name, lsb = f.Lsb, msb = f.Msb, reset = (object?)f.ResetOrUnknown ?? "x", description = f.Description,
                    sw = f.Access.ToString(), hw = f.HwAccess.ToString()
                })
            })
        }, new JsonSerializerOptions { WriteIndented = true });

    internal static ExchangeMap OpenTitan(Stream input, TranslationOptions options)
    {
        var map = ReadOpenTitan(input, options, null);
        ValidateIndexedEnables(map);
        return map;
    }

    // Resolve against the complete interface so a later declaration is allowed.
    // For regtool imports this must run AFTER -D has supplied the physical resets.
    // regtool -j can accept an indexed reference with no matching enable word.
    private static void ValidateIndexedEnables(ExchangeMap map)
    {
        Dictionary<string, RegisterDef>? words = null;
        foreach (var word in map.Block.Registers)
        {
            if (!map.Properties.TryGetValue(word.Name, out var properties) ||
                !properties.TryGetValue("regwen_multi", out var indexed) || !bool.Parse(indexed.ToString())) continue;

            words ??= map.Block.Registers.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
            string name = properties["regwen"].GetString()!;
            if (!words.TryGetValue(name, out var enable) || enable == word)
                throw new InvalidDataException($"Unresolved indexed REGWEN {name} on {word.Name}.");
            if (map.Properties.TryGetValue(enable.Name, out var metadata) &&
                (metadata.ContainsKey("async") || metadata.ContainsKey("reinit")))
                throw new InvalidDataException($"Unsupported asynchronous or reinitializable REGWEN {name}.");

            // Only ordinary one-bit controls are modeled here. MuBi encodings
            // have distinct reset and validity rules and require a separate check.
            if (enable.Fields.Count != 1 || enable.Fields[0] is not { Lsb: 0, Msb: 0 } bit ||
                !(bit is { Access: FieldAccess.W0c, ResetOrUnknown: 1 } or
                         { Access: FieldAccess.Ro, HwAccess: HwAccess.Write }))
                throw new InvalidDataException($"Invalid indexed REGWEN {name} on {word.Name}. " +
                    "Expected bit 0 with RW0C reset enabled or RO/HWO access.");

            // Store the exact declared spelling in the exchange link.
            properties["regwen"] = JsonSerializer.SerializeToElement(enable.Name);
        }
    }

    private static ExchangeMap ReadOpenTitan(Stream input, TranslationOptions options, HashSet<RegisterDef>? repeated,
        HjsonOrigins? origins = null)
    {
        using var reader = new StreamReader(input, new UTF8Encoding(false, true), leaveOpen: true);
        string text = reader.ReadToEnd();
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        // regtool -j emits synthesized registers without original Hjson byte offsets.
        // Never label the positions in that generated JSON as the user's Hjson source.
        var locations = new JsonLocations(repeated == null ? options.SourceName :
            $"generated:{options.SourceName}#regtool-j", text);
        int width = Integer(Str(root, "regwidth"));
        if (width is not (8 or 16 or 32 or 64)) throw new InvalidDataException("Unsupported reggen width.");
        var block = new RegisterBlock { Name = Str(root, "name"), DataWidth = width, AutoHealth = false, AddrWidth = 32 };
        var map = new ExchangeMap(block);
        var entries = Need(root, "registers");
        var entryLocations = locations["registers"];
        if (entries.ValueKind == JsonValueKind.Object)
        {
            var interfaces = entries.EnumerateObject().Where(p => options.Top == null || p.Name == options.Top).ToArray();
            if (interfaces.Length != 1) throw new InvalidDataException("Select a reggen register interface with --top.");
            entries = interfaces[0].Value;
            entryLocations = entryLocations?[interfaces[0].Name];
        }
        static bool Flag(JsonElement item, string key) => bool.Parse(Maybe(item, key) ?? "false");
        static void Record(ExchangeMap model, JsonLocations? origin, JsonElement node, string path, params string[] consumed)
        {
            origin?.Track(model, path);
            var remaining = node.EnumerateObject().Where(p => !consumed.Contains(p.Name))
                .ToDictionary(p => p.Name, p => p.Value.Clone());
            if (remaining.Count == 0) return;
            model.Properties.Add(path, remaining);
            foreach (var key in remaining.Keys)
                if (origin?.At(key) is { } token) model.MetadataLocations[(path, key)] = token;
        }
        Record(map, locations, root, block.Name, "name", "regwidth", "registers");
        block.Span = locations.At("name");
        locations.Bind(map, block.Name, "data_width", "regwidth");
        origins?.TrackBlock(map);
        ulong cursor = 0, stride = (ulong)width / 8;
        int ordinal = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            var entryLocation = entryLocations?[ordinal];
            ordinal++;
            if (Maybe(entry, "reserved") is { } count)
            {
                ReportUnsupported(map, entryLocation, entry, $"{block.Name}.registers[{ordinal - 1}]", "reserved");
                cursor = checked(cursor + stride * Number(count));
                continue;
            }
            if (Maybe(entry, "skipto") is { } target)
            {
                ReportUnsupported(map, entryLocation, entry, $"{block.Name}.registers[{ordinal - 1}]", "skipto");
                ulong address = Number(target);
                if (address < cursor || address % stride != 0) throw new InvalidDataException("Invalid skipto address.");
                cursor = address;
                continue;
            }
            if (entry.TryGetProperty("window", out var window))
            {
                ReportUnsupported(map, entryLocation, entry, $"{block.Name}.registers[{ordinal - 1}]", "window");
                ulong items = Number(Str(window, "items"));
                if (items == 0) throw new InvalidDataException("Empty reggen window.");
                ulong bytes = checked(items * stride);
                // reggen Window.from_raw aligns the base to a power of two,
                // but next_offset advances by the exact payload size.
                if (Maybe(window, "validbits") is { } valid &&
                    (Integer(valid) < 1 || Integer(valid) > width))
                    throw new InvalidDataException("Window validbits must fit the register width.");
                const ulong addressSpace = 1UL << 32;
                if (bytes > addressSpace) throw new InvalidDataException("Window exceeds the 32-bit address space.");
                ulong alignment = System.Numerics.BitOperations.RoundUpToPowerOf2(bytes);
                if (!Flag(window, "unusual") && alignment != bytes)
                    throw new InvalidDataException("Non-power-of-two window requires unusual=true.");
                cursor = checked(cursor + alignment - 1) & ~(alignment - 1);
                if (cursor > addressSpace - bytes)
                    throw new InvalidDataException("Window exceeds the 32-bit address space.");
                entryLocation?.Track(map, $"{block.Name}.window@{cursor:X}");
                origins?.TrackWindow(map, $"{block.Name}.window@{cursor:X}", Maybe(window, "name"));
                map.Properties.Add($"{block.Name}.window@{cursor:X}", new() { ["window"] = window.Clone() });
                cursor = checked(cursor + bytes);
                continue;
            }
            bool multiple = entry.TryGetProperty("multireg", out var multireg);
            if (multiple)
                ReportUnsupported(map, entryLocation, entry, $"{block.Name}.registers[{ordinal - 1}]", "multireg");
            var definition = multiple ? multireg : entry;
            var registerLocation = multiple ? entryLocation?["multireg"] : entryLocation;
            int copies = multiple ? Integer(Str(definition, "count")) : 1;
            if (copies is < 1 or > 65536) throw new InvalidDataException("Unresolved or excessive multireg count.");
            var fields = Need(definition, "fields").EnumerateArray().ToArray();
            if (fields.Length == 0) throw new InvalidDataException("Register has no fields.");
            bool indexedEnable = Flag(definition, "regwen_multi");
            bool compact = multiple && (Maybe(definition, "compact") is null
                ? fields.Length == 1 && !indexedEnable : Flag(definition, "compact"));
            if (compact && (fields.Length != 1 || indexedEnable))
                throw new InvalidDataException("Compact multireg requires one field and a shared enable.");
            string? enableBase = Maybe(definition, "regwen");
            if (indexedEnable && (!multiple || enableBase == null ||
                (enableBase != "REGWEN" && !enableBase.EndsWith("_REGWEN", StringComparison.Ordinal)) ||
                definition.TryGetProperty("regwen_template", out _)))
                throw new InvalidDataException("regwen_multi requires a multireg with a REGWEN base name and no precomputed regwen_template.");

            // reggen concatenates whole pseudo-registers, including any gap below the field.
            // The logical index on each field continues across physical word boundaries.
            int pitch = compact ? checked(Integer(Str(fields[0], "bits").Split(':')[0]) + 1) : width;
            if (pitch < 1 || pitch > width) throw new InvalidDataException("Invalid multireg field width.");
            int perWord = width / pitch;
            int words = (copies + perWord - 1) / perWord;
            for (int i = 0; i < words; i++)
            {
                string title = Str(definition, "name") + (words == 1 ? "" : $"_{i}");
                var r = new RegisterDef
                {
                    Span = registerLocation?.At("name"),
                    Name = title, Offset = cursor, Width = width, Description = Maybe(definition, "desc") ?? "",
                    Hardening = Flag(definition, "shadowed") ? HardeningKind.Shadow : HardeningKind.None,
                    IsExternal = Flag(definition, "hwext")
                };
                // OpenTitan REGWEN is an enable field and cannot be replaced by a key-sequence lock.
                if (multiple)
                    Record(map, registerLocation, definition, title, "name", "fields", "desc", "swaccess", "hwaccess", "resval", "count", "compact");
                else
                    Record(map, registerLocation, definition, title, "name", "fields", "desc", "swaccess", "hwaccess", "resval");
                registerLocation?.Bind(map, title, "hardening", "shadowed");
                registerLocation?.Bind(map, title, "external", "hwext");
                if (indexedEnable)
                {
                    // reggen appends the physical word suffix only for more than
                    // one concrete register. Preserve the template for provenance.
                    var properties = map.Properties[title];
                    properties.Add("regwen_template", properties["regwen"]);
                    registerLocation?.Bind(map, title, "regwen_template", "regwen");
                    properties["regwen"] = JsonSerializer.SerializeToElement(words == 1 ? enableBase : $"{enableBase}_{i}");
                }
                int first = i * perWord;
                for (int index = first; index < Math.Min(first + perWord, copies); index++)
                foreach (var field in fields)
                {
                    var fieldLocation = registerLocation?["fields"]?[r.Fields.Count % fields.Length];
                    int shift = (index - first) * pitch;
                    var bits = Str(field, "bits").Split(':');
                    if (bits.Length is < 1 or > 2) throw new InvalidDataException("Invalid bit range.");
                    int high = Integer(bits[0]), low = Integer(bits[^1]);
                    if (high >= width || high < low) throw new InvalidDataException("Field is outside its register.");
                    string name = Maybe(field, "name") ?? Str(definition, "name");
                    if (multiple) name += $"_{index}";
                    string sw = Maybe(field, "swaccess") ?? Str(definition, "swaccess");
                    string hw = Maybe(field, "hwaccess") ?? Str(definition, "hwaccess");
                    var f = new FieldDef
                    {
                        // A generated helper field (for example ALERT_TEST.regwen) has
                        // no source declaration. Keep its property tokens available
                        // under the generated identity without inventing a declaration.
                        Span = repeated == null ? fieldLocation?.At("name") ?? fieldLocation?.At("bits") : null,
                        Name = name, Description = Maybe(field, "desc") ?? "", Lsb = low + shift, Msb = high + shift,
                        DeclaredLow = low + shift, DeclaredHigh = high + shift,
                        Access = UtilityTranslators.MapOpenTitanSw(sw) ?? throw new InvalidDataException($"Unsupported swaccess {sw}."),
                        HwAccess = UtilityTranslators.MapOpenTitanHw(hw) ?? throw new InvalidDataException($"Unsupported hwaccess {hw}.")
                    };
                    string? reset = Maybe(field, "resval");
                    string? regReset = Maybe(definition, "resval");
                    // Explicit word resets supply missing or x field values.
                    // Without one, only ordinary local omissions default to zero.
                    if (field.TryGetProperty("resval", out var token) && token.ValueKind == JsonValueKind.Null)
                        throw new InvalidDataException($"Null resval on {title}.{name}.");
                    if (regReset == "x" || definition.TryGetProperty("resval", out var whole) && whole.ValueKind == JsonValueKind.Null)
                        throw new InvalidDataException($"Expected a numeric register reset on {title}.");
                    if (reset == "x" || reset == null && r.IsExternal) f.ResetOrUnknown = null;
                    // regtool -j serializes one-bit interrupt defaults as stringified Python
                    // booleans. Do not coerce wider values or unknown resets to zero.
                    if (reset is not (null or "x")) f.ResetValue = high == low && bool.TryParse(reset, out bool bit)
                        ? (bit ? 1UL : 0UL) : Number(reset);
                    if (regReset != null)
                    {
                        ulong slice = (Number(regReset) >> low) & f.RawMask;
                        if (reset is not (null or "x") && f.ResetValue != slice) throw new InvalidDataException($"Conflicting resets on {title}.{name}.");
                        f.ResetValue = slice;
                    }
                    string path = title + "." + name;
                    Record(map, fieldLocation, field, path, "name", "desc", "bits", "swaccess", "hwaccess", "resval");
                    fieldLocation?.Bind(map, path, "sw", "swaccess", registerLocation);
                    fieldLocation?.Bind(map, path, "hw", "hwaccess", registerLocation);
                    fieldLocation?.Bind(map, path, "mask", "bits");
                    fieldLocation?.Bind(map, path, "reset", "resval", registerLocation);
                    r.Fields.Add(f);
                }
                map.Add(r, []);
                origins?.TrackRegister(map, r, Str(definition, "name"), multiple);
                if (multiple) repeated?.Add(r);
                cursor = checked(cursor + stride);
            }
        }
        return map;
    }
}
