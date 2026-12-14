// Run after the Release build. The second argument is a fresh artifact directory on the native filesystem.
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;

if (args.Length != 2 || !File.Exists(args[0]) || !Directory.Exists(args[1]))
    throw new ArgumentException("Expected the Release CLI DLL and an existing empty artifact directory.");
var output = Path.GetFullPath(args[1]);
if (Directory.EnumerateFileSystemEntries(output).Any()) throw new IOException("Results directory must be empty.");
string cli = Path.GetFullPath(args[0]);
string spec = Path.GetFullPath("examples/hierarchy/system.soc.rfg");
if (!File.Exists(spec)) throw new FileNotFoundException(spec);
string review = Path.Combine(output, "review.json");
var timer = Stopwatch.StartNew();
await Run(output, "dotnet", cli, "soc", spec, "-o", output, "--jobs", "3", "--freeze-layout", review);
var folder = Path.Combine(output, "soc");
if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
Console.WriteLine($"Five leaves, three distinct variants, cold publication {timer.ElapsedMilliseconds} ms");
var times = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);
timer.Restart();
await Run(output, "dotnet", cli, "soc", spec, "-o", output, "--jobs", "1", "--locked-layout",
    review);
if (times.Any(t => File.GetLastWriteTimeUtc(t.Key) != t.Value)) throw new IOException("Replay rewrote outputs.");
Console.WriteLine($"Audited replay {timer.ElapsedMilliseconds} ms, {times.Count} unchanged files");

File.WriteAllText(Path.Combine(folder,"Probe.csproj"), """
    <Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup><TargetFramework>net11.0</TargetFramework><OutputType>Exe</OutputType>
        <TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup>
    </Project>
    """);
File.WriteAllText(Path.Combine(folder,"Program.cs"), """
    using System;
    var gain = BOARD.EAST.ADC1.CONTROL.GAIN;
    if (gain.Read((address, bytes) => address == 0x40002800 && bytes == 4 ? 0xB0UL : 0) != 11)
        throw new Exception("Read mismatch");
    ulong bits = 0;
    gain.Write((f, value) => bits = f.Mask == 0xF0 ? value : 0, 7);
    if (bits != 0x70) throw new Exception("Write mismatch");
    try { gain.Write((_, _) => {}, 16); throw new Exception("Missing range check"); }
    catch (ArgumentOutOfRangeException) {}
    try { BOARD.WEST.ADC0.RESULT.VALUE.Write((_, _) => {}, 0); throw new Exception("Missing RO check"); }
    catch (InvalidOperationException) {}
    """);
File.WriteAllText(Path.Combine(folder,"probe.cpp"), """
    #include "board_fields.hpp"
    #include <cassert>
    int main() {
        constexpr auto g = BOARD::EAST::ADC1::CONTROL::GAIN;
        static_assert(g.address == 0x40002800 && g.mask == 0xF0 && g.bytes == 4);
        std::uint64_t out = 0;
        assert(g.read([](auto, auto){return 0xB0u;}, out) && out == 11);
        auto write = [](auto, auto bits){return bits == 0x70;};
        assert(g.write(write, 7) && !g.write(write, 16));
        assert(!BOARD::WEST::ADC0::RESULT::VALUE.write([](auto, auto){return true;}, 0));
    }
    """);
File.WriteAllText(Path.Combine(folder,"probe.rs"), """
    mod board_fields;
    use board_fields::BOARD;
    fn main() {
        let gain = BOARD::EAST::ADC1::CONTROL::GAIN;
        assert_eq!(gain.read(|a,n| {assert_eq!((a,n),(0x40002800,4)); 0xb0}),Some(11));
        assert!(gain.write(|f,v| f.1==0xf0 && v==0x70,7));
        assert!(!gain.write(|_,_|true,16));
        assert!(!BOARD::WEST::ADC0::RESULT::VALUE.write(|_,_|true,0));
    }
    """);
File.WriteAllText(Path.Combine(folder,"probe.py"), """
    from board_fields import BOARD
    gain = BOARD.EAST.ADC1.CONTROL.GAIN
    assert gain.read(lambda a,n: 0xB0 if (a,n)==(0x40002800,4) else 0) == 11
    assert gain.write(lambda f,v: (f.mask,v)==(0xF0,0x70),7)
    for field, value, error in [(gain,16,ValueError),(BOARD.WEST.ADC0.RESULT.VALUE,0,PermissionError)]:
        try:
            field.write(lambda *_: None, value)
        except error:
            continue
        raise AssertionError("Invalid write accepted")
    """);
// Independent native compilers write to separate paths. The existing Windows toolchain uses WSL GCC.
async Task Cpp()
{
    if (OperatingSystem.IsWindows())
        await Run(folder, "wsl.exe", "-d", "Ubuntu-24.04", "--", "sh", "-ec",
            "test -d . && g++ -std=c++20 -Wall -Wextra -Werror -pedantic probe.cpp -o cppcheck && ./cppcheck");
    else
    {
        await Run(folder, "g++", "-std=c++20", "-Wall", "-Wextra", "-Werror", "-pedantic", "probe.cpp", "-o", "cppcheck");
        await Run(folder, Path.Combine(folder, "cppcheck"));
    }
}
async Task Rust()
{
    string exe = Path.Combine(folder, OperatingSystem.IsWindows() ? "rustcheck.exe" : "rustcheck");
    await Run(folder, "rustc", "--edition=2021", "-Dwarnings", "-Adead_code", "probe.rs", "-o", exe);
    await Run(folder, exe);
}
async Task MultiClock()
{
    // Keep the second system independent from the board's reviewed artifact directory.
    var source = Path.Combine(Path.GetDirectoryName(spec)!, "cdc", "dual.soc.rfg");
    var root = Path.Combine(output, "dual");
    if (!File.Exists(source)) throw new FileNotFoundException(source);
    await Run(output, "dotnet", cli, "soc", source, "-o", root, "--jobs", "2");
    var rtl = Path.Combine(root, "soc");
    if (!Directory.Exists(rtl)) throw new DirectoryNotFoundException(rtl);
    using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(rtl, "rtl.json")));
    var sources = manifest.RootElement.GetProperty("sources").EnumerateArray().Select(e => e.GetString()!).ToArray();
    string bench = Path.Combine(Path.GetDirectoryName(source)!, "dual_probe.sv");
    await Run(rtl, "iverilog", ["-g2012", "-Wall", "-s", "dual_probe", "-o", "dual.vvp", .. sources, bench]);
    await Run(rtl, "vvp", "dual.vvp");
}

async Task Board()
{
    using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "rtl.json")));
    var sources = index.RootElement.GetProperty("sources").EnumerateArray().Select(e => e.GetString()!).ToArray();
    if (index.RootElement.GetProperty("top").GetString() != "rf_board_top" ||
        sources.Length != 5 || sources.Distinct().Count() != 5 || index.RootElement.GetProperty("slots").GetArrayLength() != 5)
        throw new InvalidDataException("Expected one wired top, one fabric and three register blocks for five slots.");
    string bench = Path.Combine(Path.GetDirectoryName(spec)!, "board_probe.sv");
    await Run(folder, "iverilog", ["-g2012", "-Wall", "-s", "board_probe", "-o", "board.vvp", .. sources, bench]);
    await Run(folder, "vvp", "board.vvp");
}
await Task.WhenAll(Board(), MultiClock(), Rust(), Cpp(), Run(folder, OperatingSystem.IsWindows() ? "python" : "python3", "-B", "probe.py"),
    Run(folder, "dotnet", "run", "--project", "Probe.csproj", "-c", "Release"));
Console.WriteLine("C#, C++, Rust and Python register API checks passed.");

static async Task Run(string directory, string executable, params string[] arguments)
{
    if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
    var info = new ProcessStartInfo(executable) { WorkingDirectory = directory, UseShellExecute = false };
    foreach (var arg in arguments) info.ArgumentList.Add(arg);
    using var child = Process.Start(info) ?? throw new IOException(executable);
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
    try { await child.WaitForExitAsync(timeout.Token); }
    catch (OperationCanceledException) { child.Kill(true); throw; }
    if (child.ExitCode != 0) throw new InvalidOperationException($"{executable} exited with {child.ExitCode}.");
}
