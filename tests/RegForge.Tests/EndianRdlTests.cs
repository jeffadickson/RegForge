using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check physical bits without using either translator to compute the expected geometry.</summary>
public sealed class EndianRdlTests
{
    /// <summary>All five word sizes and all eight independent byte and bit order choices.</summary>
    public static TheoryData<int, bool, bool, bool> Cases
    {
        get
        {
            var cases = new TheoryData<int, bool, bool, bool>();
            foreach (int width in new[] { 8, 16, 24, 32, 64 })
                for (int flags = 0; flags < 8; flags++)
                    cases.Add(width, (flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0);
            return cases;
        }
    }

    private static MemoryStream Input(string text) => new(Encoding.UTF8.GetBytes(text));

    private static TranslationResult Export(int width, bool big, bool busBig, bool msb0)
    {
        using var input = Input(EndianMatrix.Source(width, big, busBig, msb0));
        return TranslationRegistry.Standard().Translate(input, "rfg", "rdl", new("lanes.rfg"));
    }

    private static void AssertPhysical(RegisterBlock block, int width, bool big, bool busBig, bool msb0)
    {
        // Literal expected reset words expose swaps, nibble shifts and accidental
        // sign extension without repeating the source's truncation calculation.
        ulong reset = width switch
        {
            8 => 0x1AUL,
            16 => 0x271AUL,
            32 => 0x4536271AUL,
            64 => 0x817263544536271AUL,
            _ => throw new ArgumentOutOfRangeException(nameof(width))
        };
        Assert.Equal(width, block.DataWidth);
        Assert.Equal(BusProtocol.Direct, Assert.Single(block.Buses));
        Assert.Equal(big ? Endianness.Big : Endianness.Little, block.Endian);
        Assert.Equal(busBig ? Endianness.Big : Endianness.Little, block.BusEndian);
        Assert.Equal(msb0 ? BitOrder.Msb0 : BitOrder.Lsb0, block.BitOrder);
        var word = Assert.Single(block.Registers);
        Assert.Equal("DATA", word.Name);
        Assert.Equal(0UL, word.Offset);
        Assert.Equal(width, word.Width);
        Assert.Equal(reset, word.ResetValue);
        Assert.Equal(2, word.Fields.Count);
        var low = word.Fields.Single(f => f.Name == "LOW");
        var high = word.Fields.Single(f => f.Name == "HIGH");
        Assert.Equal((3, 0), (low.Msb, low.Lsb));
        Assert.Equal((width - 1, 4), (high.Msb, high.Lsb));
        Assert.Equal(0xFUL, low.Mask);
        Assert.Equal((ulong.MaxValue >> (64 - width)) ^ 0xFUL, high.Mask);
        Assert.Equal(10UL, low.ResetValue);
        Assert.Equal(reset >> 4, high.ResetValue);
        Assert.Equal(msb0 ? (width - 4, width - 1) : (3, 0), (low.DeclaredHigh, low.DeclaredLow));
        Assert.Equal(msb0 ? (0, width - 5) : (width - 1, 4), (high.DeclaredHigh, high.DeclaredLow));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void NativeRdlPreservesBothOrdersAndPhysicalFields(int width, bool big, bool busBig, bool msb0)
    {
        var result = Export(width, big, busBig, msb0);
        if (width == 24)
        {
            Assert.Null(result.Output);
            Assert.Contains("regwidth", result.Error);
            return;
        }

        Assert.True(result.Success, result.Error);
        string text = result.Output!;
        Assert.Contains("rf_buses = \"Direct\";", text);
        using var invalidBuses = Input(text.Replace("\"Direct\"", "\"Direct,Direct\""));
        Assert.Null(TranslationRegistry.Standard().Translate(invalidBuses, "rdl", "exchange", new(AllowLoss: true)).Output);
        Assert.Contains(big ? "bigendian;" : "littleendian;", text);
        Assert.Contains(msb0 ? "msb0;" : "lsb0;", text);
        if (width != 32) Assert.Contains($"regwidth = {width};", text);
        if (busBig != big) Assert.Contains(busBig ? "rf_bus_big = true;" : "rf_bus_big = false;", text);
        else Assert.DoesNotContain("rf_bus_big", text);
        Assert.Contains(msb0 ? $"LOW[{width - 4}:{width - 1}]" : "LOW[3:0]", text);
        Assert.Contains(msb0 ? $"HIGH[0:{width - 5}]" : $"HIGH[{width - 1}:4]", text);
        using var input = Input(text);
        var parsed = TranslationRegistry.Standard().Read("rdl", input, new("lanes.rdl"));
        AssertPhysical(parsed.Block, width, big, busBig, msb0);
    }

    [Theory]
    [InlineData("regwidth = 24;")]
    [InlineData("regwidth = 8; regwidth = 16;")]
    [InlineData("regwidth = DW;")]
    public void NativeImporterRejectsAmbiguousOrUnsupportedWidths(string declaration)
    {
        using var input = Input($"addrmap a {{ reg {{ {declaration} field {{ sw=rw; hw=r; }} F[3:0]=0; }} A @ 0; }};");
        var result = TranslationRegistry.Standard().Translate(input, "rdl", "exchange", new(AllowLoss: true));
        Assert.Null(result.Output);
        Assert.Contains("regwidth", result.Error);
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void UpstreamCompilerElaboratesEverySupportedCombination()
    {
        var registry = TranslationRegistry.Standard();
        var options = new TranslationOptions("lanes.rdl", Tool: Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"));
        foreach (int width in new[] { 8, 16, 32, 64 })
        for (int flags = 0; flags < 8; ++flags)
        {
            bool big = (flags & 1) != 0, busBig = (flags & 2) != 0, msb0 = (flags & 4) != 0;
            var exported = Export(width, big, busBig, msb0);
            Assert.True(exported.Success, exported.Error);
            using var input = Input(exported.Output!);
            var map = registry.Read("systemrdl2", input, options);
            AssertPhysical(map.Block, width, big, busBig, msb0);
        }
    }
}
