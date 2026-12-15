using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Rust scalar access uses logical field values while raw MMIO transfers bus words unchanged.</summary>
public sealed class EndianRustTests
{
    [Fact]
    public async Task GeneratedRegisterModulesAndRawAccessAgreeOnWireWords()
    {
        var directory = Directory.CreateTempSubdirectory("rf-rust-lanes-");
        try
        {
            // Compile the generated headers as individual modules of one native
            // consumer. Module names identify each failing width/order combination.
            var modules = new StringBuilder();
            var probe = new StringBuilder("fn main() {\n");
            foreach (int width in new[] { 8, 16, 24, 32, 64 })
            for (int mode = 0; mode < 8; mode++)
            {
                bool big = (mode & 4) != 0, busBig = (mode & 2) != 0, msb0 = (mode & 1) != 0;
                var result = RegForgePipeline.RunFromSource(EndianMatrix.Source(width, big, busBig, msb0),
                    targets: EmitTargets.Rust);
                Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
                string module = $"lanes_{width}_{mode}";
                File.WriteAllText(Path.Combine(directory.FullName, module + ".rs"),
                    result.Files.Single(f => f.Category == "rust").Content);
                modules.AppendLine($"mod {module};");

                // Reverse an entire 64-bit reference word and shift out inactive
                // bytes. Keep unrelated padding in the carrier as a sentinel.
                ulong mask = ulong.MaxValue >> (64 - width);
                ulong Wire(ulong value) => big == busBig ? value :
                    (value & ~mask) | (BinaryPrimitives.ReverseEndianness(value & mask) >> (64 - width));
                ulong reset = 0x817263544536271AUL & mask;
                ulong initial = reset | (width == 24 ? 0xDA000000UL : 0UL);
                ulong next = (0x93512436592CBD72UL & mask) | (width == 24 ? 0x67000000UL : 0UL);
                ulong updated = (next & ~15UL) | 5;
                string word = $"u{(width == 24 ? 32 : width)}";
                probe.AppendLine($$"""
                    {
                        use {{module}}::{Device, reg_data};
                        assert_eq!(reg_data::OFFSET, 0);
                        assert_eq!(reg_data::RESET, 0x{{reset:X}});
                        let mut cell: {{word}} = 0x{{Wire(initial):X}};
                        // A single aligned word is live for the entire device access.
                        let ptr = core::ptr::addr_of_mut!(cell);
                        let dev = unsafe { Device::new(ptr as usize) };
                        assert_eq!(dev.read_raw(0), 0x{{Wire(initial):X}});
                        let logical = reg_data::read(&dev);
                        assert_eq!(logical, 0x{{initial:X}});
                        assert_eq!(reg_data::get_low(logical), 10);
                        assert_eq!(reg_data::get_high(logical), 0x{{reset >> 4:X}});
                        reg_data::write(&dev, 0x{{next:X}});
                        assert_eq!(unsafe { ptr.read_volatile() }, 0x{{Wire(next):X}});
                        reg_data::write(&dev, reg_data::set_low(reg_data::read(&dev), 5));
                        assert_eq!(dev.read_raw(0), 0x{{Wire(updated):X}});
                        dev.write_raw(0, 0x{{Wire(initial):X}});
                        assert_eq!(unsafe { ptr.read_volatile() }, 0x{{Wire(initial):X}});
                        assert_eq!(reg_data::read(&dev), 0x{{initial:X}});
                    }
                    """);
            }
            File.WriteAllText(Path.Combine(directory.FullName, "probe.rs"), modules.Append(probe).AppendLine("}").ToString());
            string exe = Path.Combine(directory.FullName, OperatingSystem.IsWindows() ? "probe.exe" : "probe");
            await Run("rustc", "--edition=2021", "-Dwarnings", "probe.rs", "-o", exe);
            await Run(exe);
        }
        finally { await EndianMatrix.CleanAsync(directory); }

        async Task Run(string program, params string[] arguments)
        {
            var info = new ProcessStartInfo(program)
            {
                WorkingDirectory = directory.FullName, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (string arg in arguments) info.ArgumentList.Add(arg);
            using var child = Process.Start(info) ?? throw new IOException(program);
            var output = child.StandardOutput.ReadToEndAsync();
            var error = child.StandardError.ReadToEndAsync();
            try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(3)); }
            catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
            string log = await output + await error;
            Assert.True(child.ExitCode == 0, $"{program} ({child.ExitCode}): {log}");
        }
    }
}
