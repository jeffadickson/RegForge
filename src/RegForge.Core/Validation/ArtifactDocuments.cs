using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using RegForge.Core.Model;
using RegForge.Core.Analysis;
using static RegForge.Core.Validation.DeepAudit;

namespace RegForge.Core.Validation;

/// <summary>Consume nested exchange documents and reconstruct register-local bit positions.</summary>
internal static partial class ArtifactChecks
{
    private static void Exchange(RegisterBlock block, string text, bool ip)
    {
        var root = XDocument.Parse(text).Root ?? throw new InvalidDataException("Missing root.");
        XNamespace ns = root.Name.Namespace;
        Require(root.Name.LocalName == (ip ? "component" : "device"), "Unexpected XML format.");
        var bank = root.Descendants(ns + (ip ? "addressBlock" : "peripheral")).Single();
        Require((int)(ip ? bank : root).Elements(ns + "width").Single() == block.DataWidth, "Incorrect bus width.");
        RegisterBank(block, bank, ip, false);
    }

    internal static void SystemDocuments(IReadOnlyList<SocComposedInstance> instances, string svd, string html, bool hierarchy)
    {
        var peripherals = XDocument.Parse(svd).Descendants("peripheral").ToDictionary(x => x.Elements("name").Single().Value);
        foreach (var instance in instances)
        {
            string id = instance.Spec.InstanceName;
            if (!peripherals.Remove(id, out var peripheral)) throw new InvalidDataException($"Missing peripheral {id}.");
            Require((string?)peripheral.Element("baseAddress") == $"0x{instance.Spec.BaseAddress:X8}" &&
                (string?)peripheral.Element("addressBlock")?.Element("size") == $"0x{instance.SizeBytes:X}",
                $"Inconsistent SVD window {id}.");
            RegisterBank(instance.Block, peripheral, false, true);
            if (!hierarchy) continue;
            string page = Section(html, $"<section id='ip-{id}'>", "</section>");
            Has(page, $"href='modules/{id}.regmap.json'", id);
            foreach (var reg in instance.Block.Registers)
            {
                var row = Section(page, $"<summary><code>0x{instance.Spec.BaseAddress + reg.Offset:X}</code> · {reg.Name} (+0x{reg.Offset:X})</summary>", "</details>");
                foreach (var f in reg.Fields)
                    Has(row, $"<tr><td>{f.Name}</td><td>{f.Msb}:{f.Lsb}</td><td>{f.Access}</td><td>0x{f.ResetValue:X}</td>", $"{id}.{reg.Name}.{f.Name}");
            }
        }
        Require(peripherals.Count == 0, "Unexpected SVD peripheral.");
    }

    private static void RegisterBank(RegisterBlock block, XElement bank, bool ip, bool system)
    {
        XNamespace ns = bank.Name.Namespace;
        string Value(XElement element, string name) => element.Elements(ns + name).Single().Value;
        ulong Num(XElement element, string name)
        {
            string value = Value(element, name);
            return value.StartsWith("0x", StringComparison.Ordinal)
                ? ulong.Parse(value[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                : ulong.Parse(value, CultureInfo.InvariantCulture);
        }
        var registers = bank.Descendants(ns + "register").ToDictionary(x => Value(x, "name"));
        foreach (var r in block.Registers)
        {
            bool memory = !ip && !system && r.Kind == RegisterKind.MemWindow;
            string label = memory ? r.Name + "[%s]" : r.Name;
            if (!registers.Remove(label, out var reg)) throw new InvalidDataException($"Missing register {label}.");
            var reset = ip ? Num(reg.Elements(ns + "reset").Single(), "value") : Num(reg, "resetValue");
            Require(Num(reg, "addressOffset") == r.Offset && Num(reg, "size") == (ulong)r.Width && reset == r.ResetValue,
                $"XML offset, size or reset mismatch at {label}.");
            if (memory) Require(Num(reg, "dim") == (ulong)r.MemDepth && Num(reg, "dimIncrement") == block.AddrStride,
                $"Incorrect array geometry at {label}.");
            var fields = reg.Descendants(ns + "field").ToDictionary(x => Value(x, "name"));
            foreach (var f in r.Fields)
            {
                string mode = f.Access == FieldAccess.Wo1 ? "writeOnce" : !f.IsSwWritable ? "read-only" :
                    !f.IsSwReadable ? "write-only" : "read-write";
                if (system)
                {
                    var write = f.Access switch
                    {
                        FieldAccess.W1c => "oneToClear", FieldAccess.W1s => "oneToSet", FieldAccess.W1t => "oneToToggle",
                        FieldAccess.W0c => "zeroToClear", FieldAccess.W0s => "zeroToSet", _ => null
                    };
                    var read = f.Access switch
                    {
                        FieldAccess.Rc or FieldAccess.Wrc => "clear", FieldAccess.Rs or FieldAccess.Wrs => "set", _ => null
                    };
                    Require((string?)fields[f.Name].Element("modifiedWriteValues") == write &&
                        (string?)fields[f.Name].Element("readAction") == read, $"SVD policy mismatch at {r.Name}.{f.Name}.");
                }
                Require(fields.Remove(f.Name, out var field) && Num(field, "bitOffset") == (ulong)f.Lsb &&
                    Num(field, "bitWidth") == (ulong)f.Width && Value(field, "access") == mode,
                    $"XML access or bit slice mismatch at {label}.{f.Name}.");
            }
            Require(fields.Count == 0, $"Extra XML field in {label}.");
        }
        Require(registers.Count == 0, "Extra XML register.");
    }

    private static void Wave(RegisterBlock b, string text)
    {
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var maps = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        foreach (var r in b.Registers)
        {
            if (!maps.Remove(r.Name, out var obj)) throw new InvalidDataException($"No WaveDrom map for {r.Name}.");
            var config = obj.GetProperty("config");
            Require(config.GetProperty("bits").GetInt32() == r.Width &&
                config.GetProperty("vflip").GetBoolean() == (b.BitOrder == BitOrder.Msb0), $"Wrong bit order or width at {r.Name}.");
            var fields = r.Fields.ToDictionary(f => f.Name);
            int cursor = 0;
            foreach (var segment in obj.GetProperty("reg").EnumerateArray())
            {
                int size = segment.GetProperty("bits").GetInt32();
                Require(size > 0 && size <= r.Width - cursor, $"Invalid WaveDrom segment at {r.Name}.");
                if (segment.TryGetProperty("name", out var id))
                {
                    var attr = segment.GetProperty("attr");
                    Require(fields.Remove(id.GetString()!, out var f) && f.Lsb == cursor && f.Width == size &&
                        attr[0].GetString() == Upper(f.Access) && attr[1].GetString() == $"0x{f.ResetValue:X}",
                        $"WaveDrom field mismatch in {r.Name} at bit {cursor}.");
                }
                cursor += size;
            }
            Require(cursor == r.Width && fields.Count == 0, $"Incomplete WaveDrom register {r.Name}.");
        }
        Require(maps.Count == 0, "Extra WaveDrom register.");
    }

    private static void Manual(RegisterBlock b, string text, string syntax)
    {
        text = text.ReplaceLineEndings("\n");
        static string Tex(string id) => id.Replace("_", @"\_");
        foreach (var r in b.Registers)
        {
            string section = syntax switch
            {
                "adoc" => Section(text, $"=== {r.Name} (`0x{r.Offset:X}`)", "\n=== "),
                "rst" => Section(text, $"\n{r.Name} (0x{r.Offset:X})\n", "\n.. _reg-"),
                "tex" => Section(text, $@"\subsection{{\texttt{{{Tex(r.Name)}}} @ \texttt{{0x{r.Offset:X}}}}}", @"\subsection"),
                _ => Section(text, $"<section id=\"reg-{r.Name}\"", "</section>")
            };
            if (syntax == "rst") section = Section(section, "   * - Bits", "\n\n");
            foreach (var f in r.Fields)
            {
                var slice = f.Width == 1 ? $"[{f.DeclaredHigh}]" : $"[{f.DeclaredHigh}:{f.DeclaredLow}]";
                string expected = syntax switch
                {
                    "adoc" => $"| `{slice}` | `{f.Name}` | `{Upper(f.Access)}` | `{Upper(f.HwAccess)}` | `0x{f.ResetValue:X}` |",
                    "rst" => $"   * - ``{slice}``\n     - ``{f.Name}``\n     - ``{Upper(f.Access)}``\n     - ``0x{f.ResetValue:X}`",
                    "tex" => $@"\texttt{{{slice}}} & \texttt{{{Tex(f.Name)}}} & \texttt{{{Upper(f.Access)}}} & \texttt{{0x{f.ResetValue:X}}}",
                    _ => $"<tr><td><code>{slice}</code></td><td><strong>{f.Name}</strong></td><td><code>{Upper(f.Access)}</code></td><td><code>{Upper(f.HwAccess)}</code></td><td><code>0x{f.ResetValue:X}</code></td>"
                };
                Has(section, expected, $"{r.Name}.{f.Name}");
            }
        }
    }

    private static string[] Labels(string text)
    {
        var svg = XDocument.Parse(text).Root ?? throw new InvalidDataException("Missing vector image.");
        Require(svg.Name.LocalName == "svg", "Incorrect vector image root.");
        return svg.Descendants(svg.Name.Namespace + "text").Select(e => e.Value).ToArray();
    }

    private static void MemoryLabels(RegisterBlock b, string text)
    {
        var labels = Labels(text);
        foreach (var r in b.Registers)
        {
            string address = $"0x{r.Offset:X4}";
            if (r.Kind == RegisterKind.MemWindow) address += $"..0x{r.Offset + (ulong)r.MemDepth * b.AddrStride - 1:X4}";
            int i = Array.IndexOf(labels, address);
            Require(i >= 0 && i + 2 < labels.Length && labels[i + 1] == r.Name && labels[i + 2] == $"RST=0x{r.ResetValue:X}",
                $"Memory-map labels disagree at {r.Name}.");
        }
    }
}
