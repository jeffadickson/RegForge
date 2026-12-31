using System.Text.Json;
using RegForge.Core.Importers;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>Bind legacy reader tokens to canonical comparison properties at parse time.</summary>
internal static class LegacyOrigins
{
    internal static ExchangeMap? Read(string id, string text, string file)
    {
        var map = new ExchangeMap(new());
        var diagnostics = id switch
        {
            "toml" or "hdl-registers" or "hdl_registers" =>
                UtilityTranslators.ParseHdlRegistersToml(text, Path.GetFileNameWithoutExtension(file), file, map).Diagnostics,
            "hjson" or "opentitan" or "reggen" => UtilityTranslators.ParseOpenTitanHjson(text, file, map).Diagnostics,
            "yaml" or "yml" => SpecImporters.ParseYaml(text, file, map).Diagnostics,
            "json" => SpecImporters.ParseJson(text, file, map).Diagnostics,
            _ => null
        };
        if (diagnostics == null) return null;
        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
            throw new InvalidDataException(string.Join(Environment.NewLine, diagnostics));
        foreach (var d in diagnostics.Where(d => d.Severity == DiagnosticSeverity.Warning))
            map.Losses.Add(new(file, "warning", d.ToString(), "review") { Location = d.Span });
        if (map.PropertyLocations.TryGetValue((map.Block.Name, "endian"), out var endian))
            map.PropertyLocations.TryAdd((map.Block.Name, "bus_endian"), endian);
        map.Block.Span ??= map.Block.Registers.FirstOrDefault()?.Span;
        return map;
    }

    internal static void Record(ExchangeMap map, string path, string key, string value, SourceSpan origin, string? property)
    {
        if (property == null)
            map.Losses.Add(new(path, key, value, "omitted") { Location = origin });
        else
        {
            if (path == map.Block.Name && property is "name" or "module") map.Block.Span = origin;
            if (path == map.Block.Name + ".uart_debug")
            {
                path = map.Block.Name;
                property = property is "enable" or "enabled" ? "uart_debug" : "uart_" + property;
            }
            map.PropertyLocations[(path, property)] = origin;
        }
    }

    internal static void Json(ExchangeMap map, JsonElement root, JsonLocations positions)
    {
        var block = map.Block;
        bool manifest = root.TryGetProperty("schema", out var schema) && schema.ValueEquals("regforge.regmap.v1");
        void Members(JsonElement item, JsonLocations at, string path, Func<string, JsonElement, string?> classify)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in item.EnumerateObject())
            {
                if (!keys.Add(entry.Name))
                    throw new InvalidDataException($"Duplicate JSON property {path}.{entry.Name} at {at.At(entry.Name)}.");
                var property = classify(entry.Name, entry.Value);
                Record(map, path, entry.Name, property == null ? entry.Value.GetRawText() : "",
                    at.At(entry.Name)!.Value, property);
            }
        }

        // RegMapJsonGenerator emits redundant spellings and report-only metadata.
        // Empty optional declarations are defaults, not evidence of a design feature.
        Members(root, positions, block.Name, (key, value) => key switch
        {
            "name" or "version" or "description" or "addr_width" or "data_width" or "endian" or "bus_endian" or
            "bit_order" or "auto_health" or "vendor" or "buses" or "registers" => key,
            "uart_debug" when value.ValueKind == JsonValueKind.Object => key,
            "locks" or "clock_domains" when value.ValueKind == JsonValueKind.Array => key,
            "schema" or "_banner" or "magic_id" or "schema_hash" or "schema_hash_u32" or "secded_info" when manifest => key,
            "byte_width" when value.GetInt32() == block.ByteWidth => key,
            "addr_stride" when value.GetUInt64() == block.AddrStride => key,
            "bit_packing" when value.ValueEquals("packedviews") => key,
            "reset" when value.ValueEquals("asynclow") => key,
            "enums" or "invariants" when value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 0 => key,
            _ => null
        });
        if (root.TryGetProperty("uart_debug", out var debug) && debug.ValueKind == JsonValueKind.Object)
            Members(debug, positions["uart_debug"]!, block.Name + ".uart_debug", (key, _) => key switch
            {
                "enabled" or "clk_hz" or "baud" or "timeout_ms" => key,
                "protocol" or "crc" or "sof" when manifest => key,
                _ => null
            });
        foreach (string group in new[] { "clock_domains", "locks" })
        {
            if (!root.TryGetProperty(group, out var array) || array.ValueKind != JsonValueKind.Array) continue;
            int index = 0;
            foreach (var item in array.EnumerateArray())
                Members(item, positions[group]![index++]!, group + "." + item.GetProperty("name").GetString(),
                    (key, _) => key switch
                    {
                        "name" or "description" => key,
                        "reset" or "freq_mhz" when group == "clock_domains" => key,
                        "offset" or "mode" or "keys" or "timeout_cycles" or "seq_timeout_cycles" or "key_width"
                            when group == "locks" => key,
                        "offset_hex" or "keys_hex" when manifest && group == "locks" => key,
                        _ => null
                    });
        }

        for (int i = 0; i < block.ClockDomains.Count; i++)
            block.ClockDomains[i].Span = positions["clock_domains"]![i]!.At("name");
        for (int i = 0; i < block.Locks.Count; i++)
            block.Locks[i].Span = positions["locks"]![i]!.At("name");
        for (int i = 0; i < block.Registers.Count; i++)
        {
            var word = block.Registers[i];
            var register = root.GetProperty("registers")[i];
            var at = positions["registers"]![i]!;
            Members(register, at, word.Name, (key, value) => key switch
            {
                "domain" or "clock_domain" => "clock",
                "name" or "offset" or "width" or "description" or "hardening" or "scrub" or "scrub_mode" or
                "scrub_period" or "write_mask" or "lock" or "cdc" or "cdc_stages" or "fields" => key,
                "reg_num" or "offset_hex" or "reset_hex" when manifest => key,
                "reset_value" when value.GetUInt64() == word.ResetValue => key,
                "mailbox_group" or "bank" or "bank_index" when value.ValueKind == JsonValueKind.Null => key,
                "mailbox_commit" or "auto_generated" or "is_lock_register" when value.ValueKind == JsonValueKind.False => key,
                _ => null
            });
            for (int j = 0; j < word.Fields.Count; j++)
            {
                var field = word.Fields[j];
                Members(register.GetProperty("fields")[j], at["fields"]![j]!, word.Name + "." + field.Name,
                    (key, value) => key switch
                    {
                        "access" => "sw",
                        "hw" or "hw_access" => "hw",
                        "reset" or "reset_value" => "reset",
                        "lsb" => "mask",
                        "name" or "description" or "msb" or "width" => key,
                        "mask_hex" or "reset_hex" when manifest => key,
                        "mask" when value.GetUInt64() == field.Mask => "mask",
                        "declared_high" when value.GetInt32() == field.DeclaredHigh => key,
                        "declared_low" when value.GetInt32() == field.DeclaredLow => key,
                        "signed" when value.ValueKind == JsonValueKind.False => key,
                        "enum_type" or "units" or "unit_suffix" or "scale" or "phys_offset" or "phys_min" or
                        "phys_max" or "lut" or "min" or "max" or "format" when value.ValueKind == JsonValueKind.Null => key,
                        _ => null
                    });
            }
        }
    }
}
