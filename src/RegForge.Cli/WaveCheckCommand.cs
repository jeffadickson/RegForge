using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace RegForge.Cli;

/// <summary>Validate one complete generated Icarus VCD against its matching annotated bench.</summary>
internal static class WaveCheckCommand
{
    internal static int Run(string[] args)
    {
        if (args.Length != 3 || !File.Exists(args[0]) || !File.Exists(args[1]) ||
            !Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(args[2]))))
            throw new ArgumentException("Expected wave-check <bench.sv> <trace.vcd> <new-report.json>.");

        var check = new Check(File.ReadAllLines(args[0]));
        try { check.Read(args[1]); }
        catch (InvalidDataException e) { check.Error = e.Message; }
        // A rejected trace is still useful evidence. Never truncate an input or a prior report.
        string report = JsonSerializer.Serialize(check.Report(), new JsonSerializerOptions { WriteIndented = true });
        using (var file = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(file))
            writer.Write(report);
        if (check.Error != null) Console.Error.WriteLine(check.Error);
        else Console.WriteLine($"Validated {check.Events} WaveForge events. See {args[2]}.");
        return check.Error == null ? 0 : 2;
    }
}

// A channel owns one sequence and one set of held companion values, even when
// two scopes use the same source, tick, transaction ID or coverage bin.
file sealed class Channel(string name)
{
    public readonly string Name = name;
    public readonly HashSet<int> Declared = [];
    public readonly ulong?[] Values = new ulong?[6];
    public readonly Dictionary<uint, Queue<ulong>> Pending = [];
    public ushort Sequence;
    public bool IsWord => Name.EndsWith(".rf_word_cov", StringComparison.Ordinal) ||
        Name.Contains(".rf_word_cov.lane_", StringComparison.Ordinal);
}

file sealed class Check(string[] source)
{
    static readonly string[] Signals = ["wf_tag", "wf_fields", "wf_text0", "wf_text1", "wf_text2", "wf_text3"];
    static readonly string[] Kinds = ["NOTE", "ASSERT", "BEGIN", "END", "COVER", "STATE", "CHECKPOINT"];
    readonly Dictionary<string, Channel> channels = new(StringComparer.Ordinal);
    readonly Dictionary<string, (Channel Scope, int Index)> signals = new(StringComparer.Ordinal);
    readonly HashSet<Channel> updated = [];
    readonly SortedDictionary<uint, string> manifest = [];
    readonly Dictionary<uint, string> origins = [];
    readonly Dictionary<(string Scope, uint Id), long> hits = [];
    readonly Dictionary<(string Scope, uint Id), long> checkpoints = [];
    readonly Dictionary<(string Scope, uint Value), long> transitions = [];
    readonly Dictionary<string, long> byKind = Kinds.ToDictionary(k => k, _ => 0L);
    ulong tick;
    readonly HashSet<int> checks = [];
    long passed, failed, unknown, complete, unmatched, completionMarkers;
    string? firstIssue;
    public string? Error { get; set; }
    public long Events => byKind.Values.Sum();
    long Open => channels.Values.SelectMany(c => c.Pending.Values).Sum(q => (long)q.Count);

    public void Read(string path)
    {
        foreach (string line in source)
        {
            bool origin = line.TrimStart().StartsWith("// RF_WF_SOURCE ", StringComparison.Ordinal);
            if (!origin && !line.TrimStart().StartsWith("// RF_WF_BIN ", StringComparison.Ordinal)) continue;
            var fields = line.Trim().Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 4 || !uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint id)
                || !(origin ? origins.TryAdd(id, fields[3]) : manifest.TryAdd(id, fields[3])))
                throw new InvalidDataException($"Invalid or duplicate manifest entry: {line}");
        }
        // Source strings are provenance only. Never open a file named by the manifest.
        foreach (var (id, location) in origins)
        {
            int colon = location.LastIndexOf(':');
            if (!manifest.ContainsKey(id) || colon <= 0 || location[..colon].IndexOfAny(['/', '\\']) >= 0 ||
                !int.TryParse(location.AsSpan(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 1)
                throw new InvalidDataException($"Invalid source reference for bin {id}: {location}");
        }

        // Icarus writes one VCD directive, time or value per line. Ignore DUT
        // data and retain at most one pending marker per scope for the current tick.
        var scopes = new Stack<string>();
        bool header = true;
        foreach (string raw in File.ReadLines(path))
        {
            string line = raw.Trim();
            if (header)
            {
                if (!line.StartsWith('$')) continue;
                string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "$scope" when parts.Length >= 4: scopes.Push(parts[2]); break;
                    case "$upscope":
                        if (!scopes.TryPop(out _)) throw new InvalidDataException("Unbalanced VCD scopes.");
                        break;
                    case "$var" when parts.Length >= 6:
                        int index = Array.IndexOf(Signals, parts[4]);
                        if (index < 0) break;
                        string name = string.Join('.', scopes.Reverse());
                        if (!channels.TryGetValue(name, out var channel)) channels.Add(name, channel = new(name));
                        if (name.Length == 0 || parts[2] != "64" || !channel.Declared.Add(index) ||
                            !signals.TryAdd(parts[3], (channel, index)))
                            throw new InvalidDataException($"Invalid tag declaration: {line}");
                        break;
                    case "$enddefinitions":
                        if (scopes.Count != 0 || channels.Count == 0 ||
                            channels.Values.Any(c => c.Declared.Count != Signals.Length))
                            throw new InvalidDataException("Missing or incomplete WaveForge channels.");
                        header = false;
                        break;
                }
                continue;
            }

            if (line.Length == 0 || line[0] == '$') continue;
            if (line[0] == '#')
            {
                if (!ulong.TryParse(line.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out ulong next) || next < tick)
                    throw new InvalidDataException($"Invalid VCD tick: {line}");
                if (next > tick) Flush();
                tick = next;
                continue;
            }
            if (line[0] is not ('b' or 'B'))
            {
                if (signals.ContainsKey(line[1..]))
                    throw new InvalidDataException($"Expected vector data for a WaveForge signal at tick {tick}.");
                continue;
            }
            int sep = line.IndexOfAny([' ', '\t']);
            if (sep < 0 || !signals.TryGetValue(line[(sep + 1)..].Trim(), out var signal)) continue;
            var bits = line.AsSpan(1, sep - 1);
            if (bits.Length is < 1 or > 64 || bits.ContainsAnyExcept("01xXzZ"))
                throw new InvalidDataException($"Malformed {signal.Scope.Name} vector at tick {tick}.");
            ulong? value = bits.ContainsAnyExcept("01") ? null : ulong.Parse(bits, NumberStyles.BinaryNumber, CultureInfo.InvariantCulture);
            signal.Scope.Values[signal.Index] = value;
            if (signal.Index != 0) continue;
            if (value == 0 && tick == 0 && !updated.Contains(signal.Scope)) continue;
            if (value is null or 0 || !updated.Add(signal.Scope))
                throw new InvalidDataException($"Unknown, cleared or duplicate tag in {signal.Scope.Name} at tick {tick}.");
        }
        if (header) throw new InvalidDataException("Missing VCD enddefinitions.");
        Flush(); // Completion can be the final value change before EOF.
        if (manifest.Count != 0 && !channels.Values.Any(c => c.IsWord))
            throw new InvalidDataException("Declared bins but no rf_word_cov scope.");
        // Each generated check site is straight-line stimulus. A missing entire
        // scope can otherwise leave no gap in any surviving sequence.
        foreach (var (text, index) in source.Select((text, index) => (text, index)))
            if (text.Contains("`WF_ASSERT(1, check_eq.got", StringComparison.Ordinal) && !checks.Contains(index + 1))
                throw new InvalidDataException($"Missing comparison at line {index + 1}.");
        if (completionMarkers != 1) Error = $"Expected one completion checkpoint 1, observed {completionMarkers}.";
        else if (failed + unknown + unmatched + Open != 0)
            Error = $"Failed={failed}, unknown={unknown}, unmatched ends={unmatched}, open starts={Open}. {firstIssue}";
    }

    void Flush()
    {
        foreach (var c in updated) Sample(c);
        updated.Clear();
    }

    void Sample(Channel c)
    {
        InvalidDataException Bad(string why) => new($"{why} in {c.Name} at tick {tick}.");
        ulong word = c.Values[0]!.Value;
        ushort magic = (ushort)(word >> 48), id = (ushort)(word >> 32), line = (ushort)(word >> 16), sequence = (ushort)word;
        if (magic is not (0x5746 or 0x5747) || sequence != unchecked((ushort)(c.Sequence + 1)))
            throw Bad("Invalid magic or lost event sequence");
        c.Sequence = sequence;
        ulong meta = magic == 0x5746 ? 0 : c.Values[1] ?? throw Bad("Missing metadata");
        int kind = (byte)(meta >> 56);
        if (magic == 0x5747 && (kind is < 1 or > 6 || (byte)(meta >> 48) != 0 || (ushort)(meta >> 32) != sequence))
            throw Bad("Invalid kind, reserved bits or stale metadata");
        uint payload = (uint)meta;

        // SV right-aligns the message. The first printable byte belongs to the
        // highest used word, but wf_text0 always contains the last eight bytes.
        Span<byte> text = stackalloc byte[32];
        for (int i = 0; i < 4; i++)
            BinaryPrimitives.WriteUInt64BigEndian(text[(8 * i)..], c.Values[5 - i] ?? throw Bad("Missing tag text"));
        var body = text.TrimStart((byte)0);
        if (body.IsEmpty || body.ContainsAnyExceptInRange((byte)32, (byte)126)) throw Bad("Invalid ASCII tag text");
        string label = Encoding.ASCII.GetString(body);
        string macro = Kinds[kind];
        if (id != 1 || line == 0 || line > source.Length ||
            !source[line - 1].Contains($"`WF_{macro}(1,", StringComparison.Ordinal) ||
            !source[line - 1].Contains($"\"{label}\"", StringComparison.Ordinal))
            throw Bad($"Source mismatch for {macro} at line {line}");

        byKind[macro]++;
        var key = (c.Name, payload);
        switch (macro)
        {
            case "ASSERT":
                checks.Add(line);
                if (payload > 2) throw Bad("Invalid assertion verdict");
                if (payload == 1) passed++;
                else
                {
                    if (payload == 0) failed++; else unknown++;
                    firstIssue ??= $"{label} at line {line}, tick {tick}.";
                }
                break;
            case "BEGIN":
                if (!c.Pending.TryGetValue(payload, out var q)) c.Pending[payload] = q = new();
                q.Enqueue(tick);
                break;
            case "END":
                if (c.Pending.TryGetValue(payload, out var queue) && queue.TryDequeue(out _)) complete++;
                else { unmatched++; firstIssue ??= $"Unmatched {payload} at line {line}, tick {tick}."; }
                break;
            case "COVER":
                if (c.IsWord && (!manifest.TryGetValue(payload, out string? full) || label != full[..Math.Min(32, full.Length)]))
                    throw Bad($"Undeclared or mislabeled word bin {payload}");
                hits[key] = hits.GetValueOrDefault(key) + 1;
                break;
            case "STATE": transitions[key] = transitions.GetValueOrDefault(key) + 1; break;
            case "CHECKPOINT":
                if (payload == 1 && !c.Name.Contains('.')) completionMarkers++;
                checkpoints[key] = checkpoints.GetValueOrDefault(key) + 1;
                break;
        }
    }

    public object Report()
    {
        var bins = manifest.Select(pair => new
        {
            id = pair.Key, label = pair.Value, source = origins.GetValueOrDefault(pair.Key),
            hits = channels.Values.Where(c => c.IsWord).Sum(c => hits.GetValueOrDefault((c.Name, pair.Key)))
        }).ToArray();
        return new
        {
            valid = Error == null, error = Error, events = Events, byKind,
            assertions = new { pass = passed, fail = failed, unknown },
            transactions = new { complete, open = Open, unmatched },
            checkpoints = checkpoints.Select(e => new { scope = e.Key.Scope, id = e.Key.Id, count = e.Value }),
            coverageHits = hits.Select(e => new { scope = e.Key.Scope, id = e.Key.Id, count = e.Value }),
            states = transitions.Select(e => new { scope = e.Key.Scope, fromState = e.Key.Value >> 16,
                toState = e.Key.Value & 65535, count = e.Value }),
            bins, unhitBins = bins.Where(bin => bin.hits == 0)
        };
    }
}
