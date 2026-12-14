// Run after generation. The result directory must be empty and dedicated to this invocation.
#:property PublishAot=false
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args.Length != 3 || args[0] is not ("timing" or "consumers") ||
    !Directory.Exists(args[1]) || !Directory.Exists(args[2]))
    throw new ArgumentException("Expected timing or consumers, generated minimal_gpio root and an empty artifact directory.");
string output = Path.GetFullPath(args[2]);
if (Directory.EnumerateFileSystemEntries(output).Any()) throw new IOException("Use a fresh results directory.");
string input = Path.GetFullPath(args[1]);
string rtl = Path.Combine(input, "rtl", "minimal_gpio_regblock.sv");
if (!File.Exists(rtl)) throw new FileNotFoundException(rtl);
File.Copy(rtl, Path.Combine(output, "gpio.sv"));
string baseline = Path.GetFullPath("tests/conformance/ice40-baseline.json");
if (!File.Exists(baseline)) throw new FileNotFoundException(baseline);
using var pin = JsonDocument.Parse(File.ReadAllText(baseline));
var config = pin.RootElement;
string Get(string key) => config.GetProperty(key).GetString() ?? throw new InvalidDataException(key);
await Version("yosys", "-V");
if (args[0] == "timing") await Timing();
else await Consumers();

async Task Version(string tool, string flag)
{
    string actual = await Run(tool + "-version", tool, [flag]);
    if (!actual.Contains(Get(tool), StringComparison.Ordinal)) throw new InvalidDataException($"Unpinned {tool} build: {actual}");
}

async Task Timing()
{
    await Version("nextpnr-ice40", "--version");
    string fixture = Path.GetFullPath("tests/rtl_verify/gpio_checkpoint.sv");
    if (!File.Exists(fixture)) throw new FileNotFoundException(fixture);
    string pins = Path.GetFullPath("tests/conformance/gpio.pcf");
    // Git can convert line endings on checkout. Pin fixture contents across
    // platforms while allowing a new generator revision to change the DUT.
    foreach (var (path,key) in new[] { (fixture, "checkpointSha256"), (pins, "pcfSha256") })
    {
        string digest = TextDigest(path);
        if (digest != Get(key)) throw new InvalidDataException($"Unreviewed fixture change at {path}: {digest}");
        File.Copy(path, Path.Combine(output, Path.GetFileName(path)));
    }
    Console.WriteLine($"RTL identical to baseline after LF normalization: {TextDigest(rtl) == Get("rtlSha256")}");
    int seed = config.GetProperty("seed").GetInt32(), frequency = config.GetProperty("constraintMhz").GetInt32();
    int cells = config.GetProperty("cells").GetInt32();
    double fmax = config.GetProperty("achievedMhz").GetDouble();
    double maxArea = cells * (1 + config.GetProperty("areaTolerance").GetDouble());
    double minSpeed = fmax * (1 - config.GetProperty("frequencyTolerance").GetDouble());
    foreach (string id in new[] { "good", "bad" })
    {
        string define = id == "bad" ? "-DREGRESSION" : "";
        await Run(id + "-synth", "yosys", ["-Q", "-T", "-p",
            $"read_verilog -sv {define} gpio.sv gpio_checkpoint.sv; synth_ice40 -noabc -top gpio_checkpoint -json {id}.json; check -assert"]);
        await Run(id + "-place", "nextpnr-ice40", ["--" + Get("device"), "--package", Get("package"),
            "--seed", seed.ToString(), "--threads", "1", "--freq", frequency.ToString(), "--pcf", "gpio.pcf", "--json", id + ".json",
            "--report", id + "-report.json"]);
        using var report = Read(id + "-report.json");
        var clock = report.RootElement.GetProperty("fmax").EnumerateObject().Single().Value;
        var usage = report.RootElement.GetProperty("utilization").GetProperty("ICESTORM_LC");
        double achieved = clock.GetProperty("achieved").GetDouble();
        int used = usage.GetProperty("used").GetInt32();
        if (!double.IsFinite(achieved) || achieved <= 0 || used <= 0 ||
            clock.GetProperty("constraint").GetDouble() != frequency || usage.GetProperty("available").GetInt32() != 7680)
            throw new InvalidDataException("Incompatible or missing target data.");
        bool areaFailed = used > maxArea, speedFailed = achieved < minSpeed;
        Console.WriteLine($"{id}: {used} logic cells, estimated Fmax {achieved:F3} MHz, area regression {areaFailed}, timing regression {speedFailed}");
        if (areaFailed != (id == "bad") || speedFailed != (id == "bad"))
            throw new InvalidDataException($"Unexpected regression result for {id}. Retain reports and review before changing the baseline.");
    }
}

static string TextDigest(string path) => Convert.ToHexString(SHA256.HashData(
    System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(path).ReplaceLineEndings("\n"))));

JsonDocument Read(string name) => JsonDocument.Parse(File.ReadAllText(Path.Combine(output, name)));

async Task<string> Run(string id, string executable, string[] arguments)
{
    var info = new ProcessStartInfo(executable) { WorkingDirectory = output, UseShellExecute = false,
        RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (string arg in arguments) info.ArgumentList.Add(arg);
    using var child = Process.Start(info) ?? throw new IOException($"Cannot start {executable}.");
    var stdout = child.StandardOutput.ReadToEndAsync();
    var stderr = child.StandardError.ReadToEndAsync();
    try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(5)); }
    catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
    string log = await stdout + await stderr;
    var evidence = new { executable, arguments, child.ExitCode, rtlSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(rtl))) };
    File.WriteAllText(Path.Combine(output, id + ".json.log"), JsonSerializer.Serialize(evidence) + Environment.NewLine + log);
    if (child.ExitCode != 0) throw new IOException(log);
    return log;
}

async Task Consumers()
{
    await Version("slang", "--version");
    string manifest = Path.Combine(input, "config", "minimal_gpio.regmap.json");
    using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
    var root = doc.RootElement;
    int aw = root.GetProperty("addr_width").GetInt32();
    int dw = root.GetProperty("data_width").GetInt32();
    int bytes = root.GetProperty("byte_width").GetInt32();
    if (root.GetProperty("name").GetString() != "minimal_gpio" || aw != 8 || dw != 32 || bytes != 4)
        throw new InvalidDataException("This checkpoint requires the reference GPIO map.");
    // Mutate a private copy in two independent ways that remain syntactically legal.
    string bad = Regex.Replace(File.ReadAllText(rtl), @"\[7:0\](\s+)req_addr,", "[8:0]$1req_addr,")
        .Replace("ADDR_GPIO_DIR = 8'h4", "ADDR_GPIO_DIR = 8'h5", StringComparison.Ordinal);
    File.WriteAllText(Path.Combine(output, "fault.sv"), bad);
    foreach (string id in new[] { "gpio", "fault" })
    {
        await Run(id + "-slang", "slang", ["--top", "minimal_gpio_regblock", "--ast-json", id + "-ast.json", id + ".sv"]);
        await Run(id + "-yosys", "yosys", ["-Q", "-T", "-p",
            $"read_verilog -sv {id}.sv; hierarchy -check -top minimal_gpio_regblock; proc; write_json {id}-y.json"]);
        using var ast = Read(id + "-ast.json");
        using var net = Read(id + "-y.json");
        var ports = net.RootElement.GetProperty("modules").GetProperty("minimal_gpio_regblock").GetProperty("ports");
        var nodes = Descendants(ast.RootElement).Where(n => n.TryGetProperty("kind", out var k) &&
            k.GetString() is "Port" or "Parameter").ToArray();
        var errors = new List<string>();
        void CheckPort(string name, bool inputPin, int width)
        {
            var pin = ports.GetProperty(name);
            var decl = nodes.Single(n => n.GetProperty("kind").GetString() == "Port" && n.GetProperty("name").GetString() == name);
            if (pin.GetProperty("direction").GetString() != (inputPin ? "input" : "output") ||
                pin.GetProperty("bits").GetArrayLength() != width)
                errors.Add("yosys:" + name);
            string type = decl.GetProperty("type").GetString() ?? "";
            string expected = width == 1 ? "" : $"[{width-1}:0]";
            if (decl.GetProperty("direction").GetString() != (inputPin ? "In" : "Out") ||
                type != "logic" + expected && type != "reg" + expected)
                errors.Add("slang:" + name);
        }
        CheckPort("clk", true, 1);
        CheckPort("rst_n", true, 1);
        CheckPort("req_valid", true, 1);
        CheckPort("req_write", true, 1);
        CheckPort("req_addr", true, aw);
        CheckPort("req_wdata", true, dw);
        CheckPort("req_wstrb", true, bytes);
        CheckPort("req_ready", false, 1);
        CheckPort("resp_valid", false, 1);
        CheckPort("resp_rdata", false, dw);
        CheckPort("resp_err", false, 1);
        foreach (var reg in root.GetProperty("registers").EnumerateArray())
        {
            string name = "ADDR_" + reg.GetProperty("name").GetString();
            var address = nodes.Single(n => n.GetProperty("kind").GetString() == "Parameter" &&
                n.GetProperty("name").GetString() == name);
            string expected = $"{aw}'d{reg.GetProperty("offset").GetUInt64()}";
            if (address.GetProperty("value").GetString() != expected) errors.Add("slang:" + name);
        }
        Console.WriteLine($"{id}: {string.Join(", ", errors)}");
        string[] expectedErrors = id == "gpio" ? [] : ["yosys:req_addr", "slang:req_addr", "slang:ADDR_GPIO_DIR"];
        if (!errors.SequenceEqual(expectedErrors))
            throw new InvalidDataException("Consumer mismatch or missing injected fault. Inspect AST and lowered JSON.");
    }
}

static IEnumerable<JsonElement> Descendants(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Object)
    {
        yield return node;
        foreach (var property in node.EnumerateObject())
            foreach (var child in Descendants(property.Value)) yield return child;
    }
    else if (node.ValueKind == JsonValueKind.Array)
        foreach (var item in node.EnumerateArray())
            foreach (var child in Descendants(item)) yield return child;
}
