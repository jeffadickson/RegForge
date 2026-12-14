// Requires an existing Questa installation and Accellera 1800.2-2020.3.1 sources.
// No automatic downloads, substitute models or fallback simulator.
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args.Length != 3 || !File.Exists(args[0]) || !Directory.Exists(args[1]) || !Directory.Exists(args[2]))
    throw new ArgumentException("Expected Release CLI DLL, empty output directory and Accellera UVM source root.");
string cli = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]), uvm = Path.GetFullPath(args[2]);
if (Directory.EnumerateFileSystemEntries(output).Any()) throw new IOException("Use a fresh results directory.");
string pkg = Path.Combine(uvm, "src", "uvm_pkg.sv"), seq = Path.GetFullPath("tests/rtl_verify/ral_sequence.sv");
string example = Path.GetFullPath("examples/uvm/rack.soc.rfg");
foreach (string path in new[] { pkg, seq, example }) if (!File.Exists(path)) throw new FileNotFoundException(path);
await Run("tools", "vsim", ["-version"]);
await Run("generate", "dotnet", [cli, "soc", example, "-o", output, "--jobs", "1"]);
string folder = Path.Combine(output, "soc");
if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "rtl.json")));
string[] rtl = index.RootElement.GetProperty("sources").EnumerateArray().Select(path =>
    Path.GetFullPath(path.GetString()!, folder)).ToArray();
await Run("library", "vlib", ["work"]);
await Run("compile", "vlog", ["-sv", "+define+UVM_NO_DPI", "+incdir+" + Path.GetDirectoryName(pkg), pkg,
    .. rtl, Path.Combine(folder, "rack_uvm_ral.sv"), seq]);
string good = await Run("normal", "vsim", ["-c", "-coverage", "work.ral_sequence", "-do",
    "coverage save -onexit -cvg normal.ucdb; run -all; quit -f"]);
if (!good.Contains("RF_RAL_PASS fields=2 access_crosses=2 coverage=100") ||
    !Regex.IsMatch(good, @"UVM_ERROR\s*:\s*0\b") || !Regex.IsMatch(good, @"UVM_FATAL\s*:\s*0\b") ||
    new FileInfo(Path.Combine(output, "normal.ucdb")).Length == 0)
    throw new InvalidDataException("Missing clean UVM result or functional coverage database.");
string bad = await Run("injected", "vsim", ["-c", "-coverage", "work.ral_sequence", "+RF_INJECT",
    "-do", "run -all; quit -f"]);
if (!Regex.IsMatch(bad, @"UVM_FATAL[^\n]*\[RF_READBACK\]") || bad.Contains("RF_RAL_PASS"))
    throw new InvalidDataException("Corrupted lane 1 readback was not detected by the UVM sequence.");
Console.WriteLine("Hierarchical RAL frontdoor regression and injected readback fault detected.");

async Task<string> Run(string name, string program, string[] arguments)
{
    var start = new ProcessStartInfo(program) { UseShellExecute = false, WorkingDirectory = output,
        RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (string arg in arguments) start.ArgumentList.Add(arg);
    using var process = Process.Start(start) ?? throw new IOException($"Cannot start {program}.");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(5)); }
    catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
    string log = await stdout + await stderr;
    File.WriteAllText(Path.Combine(output, name + ".log"), log);
    if (process.ExitCode != 0 && name != "injected") throw new IOException(log);
    return log;
}
