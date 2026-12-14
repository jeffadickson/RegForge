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
    if (gain.TryRead((_, _) => (9, 0UL)).Transport != 9 || gain.TryWrite((_, _) => 11, 3).Transport != 11)
        throw new Exception("Lost transport code");
    foreach (int code in new[] { 21, 22, 23, 24 })
        if (gain.TryRead((_, _) => (code, 0xB0UL)).Transport != code || gain.TryWrite((_, _) => code, 3).Transport != code)
            throw new Exception("Lost transport status");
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
        assert(g.try_read([](auto, auto, auto&){ return 9; }).transport == 9);
        assert(g.try_write([](auto, auto){ return 11; }, 3).transport == 11);
        for (int code = 21; code <= 24; ++code) {
            assert(g.try_read([code](auto, auto, auto& v){ v = 0xb0; return code; }).transport == code);
            assert(g.try_write([code](auto, auto){return code;}, 3).transport == code);
        }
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
        assert_eq!(gain.try_read(|_,_| Err(9)), Err(board_fields::RfError::Transport(9)));
        assert_eq!(gain.try_write(|_,_| Err(11), 3, false), Err(board_fields::RfError::Transport(11)));
        for code in 21..=24 {
            assert_eq!(gain.try_read(|_,_| Err(code)), Err(board_fields::RfError::Transport(code)));
            assert_eq!(gain.try_write(|_,_| Err(code), 3, false), Err(board_fields::RfError::Transport(code)));
        }
        assert!(!BOARD::WEST::ADC0::RESULT::VALUE.write(|_,_|true,0));
    }
    """);
File.WriteAllText(Path.Combine(folder,"probe.py"), """
    from board_fields import BOARD
    gain = BOARD.EAST.ADC1.CONTROL.GAIN
    for code in range(21, 25):
        assert gain.try_read(lambda *_: (code, 0xb0)).transport == code
        assert gain.try_write(lambda *_: code, 3).transport == code
    assert gain.try_read(lambda *_: (9, 0)).transport == 9
    assert gain.try_write(lambda *_: 11, 3).transport == 11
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
File.WriteAllText(Path.Combine(folder,"probe.c"), """
    #include <assert.h>
    #include "board_fields.h"
    static int read_word(void *ctx, uint64_t address, unsigned bytes, uint64_t *word) {
        assert(address == 0x40002800 && bytes == 4);
        *word = 0xb0;
        return *(int *)ctx;
    }
    static int write_masked(void *ctx, rf_field field, uint64_t bits) {
        assert(field.mask == 0xf0 && bits == 0x70);
        return *(int *)ctx;
    }
    int main(void) {
        int code = 0;
        rf_field gain = RF_BOARD__EAST__ADC1__CONTROL__GAIN;
        assert(rf_read(&code, read_word, gain).value == 11);
        assert(rf_write(&code, write_masked, gain, 7).status == RF_OK);
        assert(rf_write(&code, write_masked, gain, 16).status == RF_RANGE);
        assert(rf_write(&code, write_masked, RF_BOARD__WEST__ADC0__RESULT__VALUE, 1).status == RF_MODE);
        for (code = 21; code <= 24; ++code) {
            assert(rf_read(&code, read_word, gain).transport == code);
            assert(rf_write(&code, write_masked, gain, 7).transport == code);
        }
        code = -7;
        assert(rf_read(&code, read_word, gain).transport == -7);
        assert(rf_write(&code, write_masked, gain, 7).status == RF_IO);
        return 0;
    }
    """);
async Task Cpp()
{
    if (OperatingSystem.IsWindows())
        await Run(folder, "wsl.exe", "-d", "Ubuntu-24.04", "--", "sh", "-ec",
            "test -d . && gcc -std=c99 -Wall -Wextra -Werror -pedantic probe.c -o ccheck && ./ccheck && g++ -std=c++20 -Wall -Wextra -Werror -pedantic probe.cpp -o cppcheck && ./cppcheck");
    else
    {
        await Run(folder, "gcc", "-std=c99", "-Wall", "-Wextra", "-Werror", "-pedantic", "probe.c", "-o", "ccheck");
        await Run(folder, Path.Combine(folder, "ccheck"));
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
async Task PythonHost()
{
    var bench = Path.GetFullPath("examples/hierarchy/explorer.soc.rfg");
    string build = Path.Combine(output, "explorer");
    await Run(output, "dotnet", cli, "soc", bench, "-o", build, "--jobs", "1");
    await Run(output, OperatingSystem.IsWindows() ? "python" : "python3", "-B", "-c",
        "import runpy, sys; sys.path.insert(0, sys.argv.pop(1)); runpy.run_path(sys.argv.pop(1),run_name='__main__')",
        Path.GetFullPath("runtime/python"), Path.GetFullPath("examples/hierarchy/explorer.py"),
        Path.Combine(build, "soc", "bench.hse.json"));
}
await Task.WhenAll(PythonHost(), Board(), MultiClock(), Rust(), Cpp(), Run(folder, OperatingSystem.IsWindows() ? "python" : "python3", "-B", "probe.py"),
    Run(folder, "dotnet", "run", "--project", "Probe.csproj", "-c", "Release"));
Console.WriteLine("C99, C#, C++, Rust and Python register API checks passed.");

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
