using System.Globalization;

namespace RegForge.Tests;

/// <summary>Exercise the same physical word under every declaration and lane convention.</summary>
internal static class EndianMatrix
{
    // WSL can hold a Windows directory handle briefly after its child exits.
    // Retry only sharing violations on disposable, test-owned directories.
    internal static async Task CleanAsync(DirectoryInfo dir)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { dir.Delete(recursive: true); return; }
            catch (IOException e) when (OperatingSystem.IsWindows() && attempt < 7 &&
                (e.HResult & 0xffff) is 32 or 33 or 145)
            {
                await Task.Delay(25 << attempt);
            }
        }
    }

    internal static string Source(int width, bool big, bool busBig, bool msb0)
    {
        // LOW deliberately splits a byte with HIGH. The non-palindromic bytes
        // of the reset expose both an accidental reversal and a padded 24-bit swap.
        ulong high = (0x817263544536271AUL >> 4) & (ulong.MaxValue >> (68 - width));
        string bits(int msb, int lsb) => msb0 ? $"[{width - 1 - msb}:{width - 1 - lsb}]" : $"[{msb}:{lsb}]";
        return $$"""
            @regblock(
                name = "lanes",
                addr_width = 8,
                data_width = {{width}},
                bus = "direct",
                endian = "{{(big ? "big" : "little")}}",
                bus_endian = "{{(busBig ? "big" : "little")}}",
                bit_order = "{{(msb0 ? "msb0" : "lsb0")}}",
                auto_health = false
            )
            block lanes {
                @reg(offset = 0x00)
                reg DATA {
                    field LOW {{bits(3, 0)}} : rw = 0xA, hw = r
                    field HIGH {{bits(width - 1, 4)}} : rw = 0x{{high.ToString("X", CultureInfo.InvariantCulture)}}, hw = r
                }
            }
            """;
    }
}
