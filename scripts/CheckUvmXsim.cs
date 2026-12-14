// Windows Vivado 2026.1 ships a precompiled UVM 1.2 library. Use only that installation,
// keeping all simulator products and coverage databases in a new caller-supplied directory.
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

if (!OperatingSystem.IsWindows() || args.Length != 3 || !File.Exists(args[0]) ||
    !Directory.Exists(args[1]) || !Directory.Exists(args[2]))
    throw new ArgumentException("Expected Windows, Release CLI DLL, empty output directory and Vivado installation directory.");
string cli = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]), root = Path.GetFullPath(args[2]).Replace('\\', '/');
if (Directory.EnumerateFileSystemEntries(output).Any()) throw new IOException("Use a fresh results directory.");
string bin = $"{root}/bin/unwrapped/win64.o", lib = $"{root}/lib/win64.o", data = $"{root}/data/xsim/system_verilog";
string sequence = Path.GetFullPath("tests/rtl_verify/ral_sequence.sv"), example = Path.GetFullPath("examples/uvm/rack.soc.rfg");
foreach (string path in new[] { sequence, example, $"{data}/uvm/uvm_pkg.sdb", $"{data}/uvm_include/uvm_macros.svh" })
    if (!File.Exists(path)) throw new FileNotFoundException(path);
await Run("generate", "dotnet", ["soc", example, "-o", output, "--jobs", "1"]);
string folder = Path.Combine(output, "soc");
if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "rtl.json")));
string[] rtl = index.RootElement.GetProperty("sources").EnumerateArray().Select(path =>
    Path.GetFullPath(path.GetString()!, folder)).ToArray();
await Run("compile", "xvlog", ["--sv", "-d", "RF_UVM12", "-L", "uvm", "-i", $"{data}/uvm_include", "--nolog",
    .. rtl, Path.Combine(folder, "rack_uvm_ral.sv"), sequence]);
await Run("elaborate", "xelab", ["-L", "uvm", "--mt", "off", "--timescale", "1ns/1ps",
    "--cov_db_dir", ".", "--cov_db_name", "normal", "--snapshot", "check", "work.ral_sequence"]);
string good = await Run("normal", "xsim", ["check", "--runall", "--cov_db_dir", ".", "--cov_db_name", "normal"]);
if (!good.Contains("RF_RAL_PASS fields=2 access_crosses=2 coverage=100") ||
    !Regex.IsMatch(good, @"UVM_ERROR\s*:\s*0\b") || !Regex.IsMatch(good, @"UVM_FATAL\s*:\s*0\b"))
    throw new InvalidDataException("No clean UVM result. See normal.log.");
string db = Path.Combine(output, "xsim.covdb", "normal");
if (!Directory.Exists(db) || !Directory.EnumerateFiles(db, "*", SearchOption.AllDirectories).Any(path => new FileInfo(path).Length > 0))
    throw new InvalidDataException("Missing functional coverage database.");
// Check each live covergroup independently. A zero simulator exit code can accompany a UVM fatal.
foreach (int i in new[] { 0, 1 })
    if (!good.Contains($"RF_RAL_LANE {i} reads=4 writes=2 coverage=100.00", StringComparison.Ordinal))
        throw new InvalidDataException($"Missing reads, writes or coverage for lane {i}. See normal.log.");
string bad = await Run("injected", "xsim", ["check", "--runall", "--testplusarg", "RF_INJECT",
    "--cov_db_dir", ".", "--cov_db_name", "injected"]);
if (!Regex.IsMatch(bad, @"UVM_FATAL[^\n]*\[RF_READBACK\]") || bad.Contains("RF_RAL_PASS"))
    throw new InvalidDataException("Corrupt lane 1 readback escaped detection. See injected.log.");
Console.WriteLine("XSim hierarchical RAL frontdoor, functional coverage and injected readback fault passed.");

// Start only the binaries from this Vivado tree and give them a process-local environment.
// Avoid batch-file tokenization of system paths when several products are installed.
async Task<string> Run(string tag, string executable, string[] arguments)
{
    bool generate = executable == "dotnet";
    string tool = generate ? executable : $"{bin}/{executable}.exe";
    var start = new ProcessStartInfo(tool)
    {
        WorkingDirectory = output, UseShellExecute = false,
        RedirectStandardOutput = true, RedirectStandardError = true
    };
    if (generate) start.ArgumentList.Add(cli);
    else
    {
        var env = start.Environment;
        env["XILINX_VIVADO"] = env["HDI_APPROOT"] = env["RDI_APPROOT"] = root;
        env["RDI_OPT_EXT"] = ".o";
        env["RDI_BUILD"] = "yes";
        env["TCL_LIBRARY"] = $"{root}/tps/tcl/tcl8.6";
        env["RDI_BASEROOT"] = Path.GetDirectoryName(root);
        env["RDI_PLATFORM"] = "win64";
        env["RDI_BINDIR"] = env["RDI_BINROOT"] = $"{root}/bin";
        env["RDI_DATADIR"] = $"{root}/data";
        env["RDI_LIBDIR"] = lib;
        // XSim's Tcl launcher loads the Java and Python runtimes shipped with Vivado 2026.1.
        string platform = $"{root}/tps/win64", java = $"{platform}/jre24.0.2_12", py = $"{platform}/python-3.13.0";
        env["RDI_JAVAROOT"] = java;
        env["PYTHONHOME"] = py;
        env["PYTHONPATH"] = $"{py};{py}/bin;{py}/lib;{py}/lib/site-packages;{lib}";
        env["PATH"] = $"{py};{py}/bin;{py}/lib;{platform};{java}/bin/server;{java}/bin;{lib};{bin};{Environment.SystemDirectory};{Environment.GetFolderPath(Environment.SpecialFolder.Windows)};{root}/bin;{root}/tps/mingw/6.2.0/win64.o/nt/bin";
    }
    foreach (string arg in arguments) start.ArgumentList.Add(arg);
    using var child = Process.Start(start) ?? throw new IOException(tool);
    var stdout = child.StandardOutput.ReadToEndAsync();
    var stderr = child.StandardError.ReadToEndAsync();
    try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(15)); }
    catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
    string log = await stdout + await stderr;
    File.WriteAllText(Path.Combine(output, tag + ".log"), log);
    if (child.ExitCode != 0 && tag != "injected") throw new IOException($"{tag} failed. See {tag}.log.");
    return log;
}
