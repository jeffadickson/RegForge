using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Execute generated C99 and C++20 MMIO accessors on aligned volatile storage.</summary>
public sealed class EndianDriverTests
{
    [Fact]
    public async Task NativeDriversTranslateOnlyActiveLanesAtTheTransportBoundary()
    {
        var directory = Directory.CreateTempSubdirectory("rf-endian-driver-");
        try
        {
            // Unique block names allow one compilation per language. Each assertion's
            // enclosing function identifies the width and all three order settings.
            var c = new StringBuilder("#include <assert.h>\n");
            var cpp = new StringBuilder("#include <cassert>\n");
            var main = new StringBuilder("int main(void) {\n");
            foreach (int width in new[] { 8, 16, 24, 32, 64 })
            for (int mode = 0; mode < 8; mode++)
            {
                bool big = (mode & 4) != 0, busBig = (mode & 2) != 0, msb0 = (mode & 1) != 0;
                string name = $"lanes_{width}_{mode}";
                string prefix = name.ToUpperInvariant();
                string source = EndianMatrix.Source(width, big, busBig, msb0).Replace("lanes", name, StringComparison.Ordinal);
                var result = RegForgePipeline.RunFromSource(source, targets: EmitTargets.CHeader | EmitTargets.Cpp);
                Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
                foreach (var header in result.Files.Where(f => f.Category is "c" or "cpp"))
                    File.WriteAllText(Path.Combine(directory.FullName, Path.GetFileName(header.RelativePath)), header.Content);

                ulong mask = ulong.MaxValue >> (64 - width);
                ulong reset = 0x817263544536271AUL & mask;
                // Sentinel padding must remain in the carrier's high byte. A write
                // supplies its own padding and must not merge with the prior cell.
                ulong initial = reset | (width == 24 ? 0xD3000000UL : 0UL);
                ulong next = (0xDA583147276ABEC9UL & mask) | (width == 24 ? 0x92000000UL : 0UL);
                ulong wireInitial = Wire(initial, width, big, busBig);
                ulong wireNext = Wire(next, width, big, busBig);
                ulong wireUpdate = Wire((next & ~15UL) | 5, width, big, busBig);
                string word = $"uint{(width == 24 ? 32 : width)}_t";
                c.AppendLine($$"""
                    #include "{{name}}_regs.h"
                    static void check_{{name}}(void) {
                        volatile {{word}} cell = 0x{{wireInitial:X}}ULL;
                        const uintptr_t base = (uintptr_t)&cell;
                        assert({{prefix}}_DATA_OFFSET == 0);
                        assert({{prefix}}_DATA_RESET == 0x{{reset:X}}ULL);
                        const {{word}} readback = {{name}}_mmio_read(base, {{prefix}}_DATA_OFFSET);
                        assert(readback == 0x{{initial:X}}ULL);
                        assert({{prefix}}_DATA_LOW_GET(readback) == 10);
                        assert({{prefix}}_DATA_HIGH_GET(readback) == 0x{{reset >> 4:X}}ULL);
                        {{name}}_mmio_write(base, {{prefix}}_DATA_OFFSET, 0x{{next:X}}ULL);
                        assert(cell == 0x{{wireNext:X}}ULL);
                        const {{word}} old = {{name}}_mmio_read(base, {{prefix}}_DATA_OFFSET);
                        {{name}}_mmio_write(base, {{prefix}}_DATA_OFFSET,
                            (old & ~{{prefix}}_DATA_LOW_MASK) | {{prefix}}_DATA_LOW_SET(5));
                        assert(cell == 0x{{wireUpdate:X}}ULL);
                    }
                    """);
                cpp.AppendLine($$"""
                    #include "{{name}}_regs.hpp"
                    static void check_{{name}}() {
                        using namespace regforge::{{name}};
                        static_assert(reg_data::kOffset == 0);
                        static_assert(reg_data::kResetValue == 0x{{reset:X}}ULL);
                        volatile Word cell = 0x{{wireInitial:X}}ULL;
                        Device<> device{MmioBus{reinterpret_cast<uintptr_t>(&cell)} };
                        const Word readback = device.read_data();
                        assert(readback == 0x{{initial:X}}ULL);
                        assert(reg_data::LOW::extract(readback) == 10);
                        assert(reg_data::HIGH::extract(readback) == 0x{{reset >> 4:X}}ULL);
                        device.write_data(0x{{next:X}}ULL);
                        assert(cell == 0x{{wireNext:X}}ULL);
                        device.write_data_masked(reg_data::LOW::kMask, reg_data::LOW::encode(5));
                        assert(cell == 0x{{wireUpdate:X}}ULL);
                        // Custom transports exchange logical values. Device must not swap twice.
                        struct LogicalBus {
                            Word* value;
                            Word read(uintptr_t offset) const { assert(offset == 0); return *value; }
                            void write(uintptr_t offset, Word v) const { assert(offset == 0); *value = v; }
                        };
                        Word stored = 0x{{initial:X}}ULL;
                        Device<LogicalBus> custom{LogicalBus{&stored} };
                        assert(custom.read_data() == 0x{{initial:X}}ULL);
                        custom.write_data(0x{{next:X}}ULL);
                        assert(stored == 0x{{next:X}}ULL);
                    }
                    """);
                main.AppendLine($"    check_{name}();");
            }
            main.AppendLine("    return 0;\n}");
            File.WriteAllText(Path.Combine(directory.FullName, "probe.c"), c.Append(main).ToString());
            File.WriteAllText(Path.Combine(directory.FullName, "probe.cpp"), cpp.Append(main).ToString());
            await CompileAndRun(directory.FullName);
        }
        finally { await EndianMatrix.CleanAsync(directory); }
    }

    // Derive the wire word by mapping the logical value to ascending addresses,
    // then assigning bus lanes independently. Keep all bytes outside the payload.
    private static ulong Wire(ulong logical, int width, bool big, bool busBig)
    {
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, logical);
        var active = bytes[..(width / 8)];
        if (big) active.Reverse();
        if (busBig) active.Reverse();
        return BinaryPrimitives.ReadUInt64LittleEndian(bytes);
    }

    private static async Task CompileAndRun(string folder)
    {
        // Hosted Windows uses the native UCRT64 compiler via MSYS2. Keep
        // the existing Ubuntu toolchain for Windows developers using WSL.
        string? shell = OperatingSystem.IsWindows() ? Environment.GetEnvironmentVariable("REGFORGE_DRIVER_SHELL") : null;
        bool wsl = OperatingSystem.IsWindows() && string.IsNullOrWhiteSpace(shell);
        var info = new ProcessStartInfo(wsl ? "wsl.exe" : shell ?? "sh")
        {
            WorkingDirectory = folder, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        if (wsl)
            foreach (string arg in new[] { "-d", "Ubuntu-24.04", "--exec", "sh" }) info.ArgumentList.Add(arg);
        info.ArgumentList.Add("-ec");
        info.ArgumentList.Add("test -d . && test -f probe.c && test -f probe.cpp || exit 1\n" +
            "gcc -std=c99 -Wall -Wextra -Werror -pedantic probe.c -o check_c\n./check_c\n" +
            "g++ -std=c++20 -Wall -Wextra -Werror -pedantic -fno-exceptions -fno-rtti probe.cpp -o check_cpp\n./check_cpp");
        using var child = Process.Start(info) ?? throw new IOException("Cannot launch native driver checks.");
        var output = child.StandardOutput.ReadToEndAsync();
        var error = child.StandardError.ReadToEndAsync();
        try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(3)); }
        catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
        string log = await output + await error;
        Assert.True(child.ExitCode == 0, $"Native driver check failed ({child.ExitCode}): {log}");
    }
}
