// From the checkout root: dotnet run --file scripts/CheckOpenTitanShadow.cs --
// <regforge.dll> <OpenTitan hw/ip/prim/rtl directory> <empty results directory>.
// Use native Verilator on Linux and Ubuntu-24.04 WSL on Windows. No downloads.
#:property PublishAot=false
using System.Diagnostics;
using System.Security.Cryptography;

const string revision = "3310e7c95d005a0ef5b6e8a1576e52daae6b083a";
if (args.Length != 3 || !File.Exists(args[0]) || !Directory.Exists(args[1]) || !Directory.Exists(args[2]))
    throw new ArgumentException("Expected CLI DLL, OpenTitan primitive RTL directory and an empty output directory.");
string output = Path.GetFullPath(args[2]);
if (Directory.EnumerateFileSystemEntries(output).Any()) throw new IOException("Use a fresh results directory.");

// Only the pinned dependencies are visible in the build directory. This also
// works with sparse checkouts or a source archive lacking a .git directory.
var sources = new Dictionary<string, string>
{
    ["prim_assert_dummy_macros.svh"] = "CAC4A930105DA662547DE873F0B80246074FB22DF9A398663E1C8AC3E7998218",
    ["prim_assert_sec_cm.svh"] = "25DB89FE5F250C1BCBD808D0B4808206B9E85AC337B26E4EBB23F2AD569E1A13",
    ["prim_assert.sv"] = "D717D5DBCBA3B5AA8A731EF9F8AF18B036B49EDEF282F0A43A51F5AD2DD9BB40",
    ["prim_flop_macros.sv"] = "2E8E6C2EE484899AE5D0020EAF0C9732C31537C60C30CB2A0A0ACD2E92BAEE03",
    ["prim_mubi_pkg.sv"] = "11A2F1A16DDAF750D859C95E07FC48C54743FE6AD3B5C5EABE2E14A51D9FB1AF",
    ["prim_subreg_arb.sv"] = "16530C91931E97B25E33334BFC5942FD254324189115F942585F26F56D8AE758",
    ["prim_subreg_pkg.sv"] = "A38C3243535348FB4B0E5D233C0BAA89EEA3588B976D8BB050C7DE4A2FD09BF0",
    ["prim_subreg_shadow.sv"] = "A6ACD68064AB5F03BD66FBC7F7CFA184F216D0B5624B0A86F9F2F4EEC2B8F078",
    ["prim_subreg.sv"] = "200E9213932AB3AC02015DFBD620B878EEBAAF81D9861F0D2390C9C2EA4FC498"
};
foreach (var (name, expected) in sources)
{
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(args[1], name)).ReplaceLineEndings("\n"));
    if (Convert.ToHexString(SHA256.HashData(bytes)) != expected)
        throw new InvalidDataException($"Expected lowRISC/opentitan@{revision} hw/ip/prim/rtl/{name}.");
    File.WriteAllBytes(Path.Combine(output, name), bytes);
}
File.Copy("tests/rtl_verify/ot_shadow_diff.sv", Path.Combine(output, "ot_shadow_diff.sv"));
await Run("generate", "dotnet", [Path.GetFullPath(args[0]), "generate", Path.GetFullPath("examples/hierarchy/effects.rfg"),
    "-o", "generated", "--emit", "rtl"]);
Console.WriteLine($"OpenTitan {revision}");
Console.WriteLine((await Run("version", "verilator", ["--version"])).Trim());
await Run("build", "verilator", ["--timescale", "1ns/1ps", "--binary", "-j", "1", "--top-module", "ot_shadow_diff",
    "-I.", "prim_subreg_pkg.sv", "prim_mubi_pkg.sv", "prim_subreg_arb.sv", "prim_subreg.sv", "prim_subreg_shadow.sv",
    "generated/rtl/effects_hardening_prims.sv", "ot_shadow_diff.sv"]);
const string sim = "./obj_dir/Vot_shadow_diff";
string healthy = await Run("healthy", sim, []);
if (!healthy.Contains("RF_OT_STORAGE_PASS") || !healthy.Contains("RF_OT_PASS cycles=4114 ") || healthy.Contains("RF_OT_DIFF"))
    throw new InvalidDataException("Incomplete shadow comparison. See healthy.log.");
Console.WriteLine(healthy.Trim());
string injected = await Run("injected", sim, ["+RF_INJECT"]);
if (!injected.Contains("RF_OT_DIFF step=3 ") || injected.Contains("RF_OT_PASS"))
    throw new InvalidDataException("Expected detection of a corrupt matching write. See injected.log.");
Console.WriteLine("Detected injected update mismatch at step 3.");

async Task<string> Run(string tag, string executable, string[] arguments)
{
    bool wsl = executable != "dotnet" && OperatingSystem.IsWindows();
    var start = new ProcessStartInfo(wsl ? "wsl.exe" : executable)
    {
        WorkingDirectory = output, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
    };
    if (wsl)
        foreach (var arg in new[] { "-d", "Ubuntu-24.04", "--exec", executable }) start.ArgumentList.Add(arg);
    foreach (var arg in arguments) start.ArgumentList.Add(arg);
    using var child = Process.Start(start) ?? throw new IOException(executable);
    var stdout = child.StandardOutput.ReadToEndAsync();
    var stderr = child.StandardError.ReadToEndAsync();
    try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(5)); }
    catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
    string log = await stdout + await stderr;
    File.WriteAllText(Path.Combine(output, tag + ".log"), log);
    if ((child.ExitCode != 0) != (tag == "injected"))
        throw new InvalidDataException($"Unexpected exit code {child.ExitCode}. See {tag}.log.");
    return log;
}
