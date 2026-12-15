using System.Text;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Compare the physical bus image independently of the input numbering convention.</summary>
public sealed class RdlGeometryTests
{
    private static string Example(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", file));

    private static TranslationResult Export(string source, string from)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(source));
        return TranslationRegistry.Standard().Translate(input, from, "exchange",
            new("geometry.rdl", Tool: from == "systemrdl2" ? Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON") : null));
    }

    private static RegisterBlock Replay(string source, string from)
    {
        var result = Export(source, from);
        Assert.True(result.Success, result.Error);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
        return TranslationRegistry.Standard().Read("exchange", input, new()).Block;
    }

    private static void CheckWord(RegisterBlock block)
    {
        Assert.Equal(BitOrder.Msb0, block.BitOrder);
        var word = Assert.Single(block.Registers);
        Assert.Equal(0xA0000001UL, word.ResetValue);
        var mode = word.Fields.Single(f => f.Name == "MODE");
        Assert.Equal(0xF0000000UL, mode.Mask);
        Assert.Equal((0, 3), (mode.DeclaredLow, mode.DeclaredHigh));
        Assert.Equal(1UL, word.Fields.Single(f => f.Name == "FLAG").Mask);
    }

    [Fact]
    public void NativeExchangeKeepsPhysicalCoordinatesAndRejectsBrokenOrder()
    {
        string input = Example("numbering.rdl");
        CheckWord(Replay(input, "rdl"));
        var json = Export(input, "rdl").Output!;
        Assert.Null(Export(json.Replace("msb0", "middle"), "exchange").Output);
        // Exhaust each declared bit, including both word boundaries.
        for (int i = 0; i < 32; ++i)
        {
            string source = $"addrmap chip {{ msb0; reg {{ field {{ sw=rw; hw=r; }} B[{i}:{i}]=1; }} CTRL @ 0; }};";
            Assert.Equal(0x80000000UL >> i, Assert.Single(Replay(source, "rdl").Registers).ResetValue);
        }
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void ElaboratedRegistersKeepNumberingExternalStorageAndLocalAliasIdentity()
    {
        string input = Example("numbering.rdl");
        CheckWord(Replay(input, "systemrdl2"));
        var external = Replay(input.Replace("reg {", "external reg {"), "systemrdl2");
        Assert.True(Assert.Single(external.Registers).IsExternal);
        CheckWord(external);

        var fabric = Replay(Example("alias_tiles.rdl"), "systemrdl2");
        Assert.Equal(4, fabric.Registers.Count);
        foreach (int tile in new[] { 0, 1 })
        {
            var second = fabric.Registers.Single(r => r.Name == $"TILE_{tile}_SECOND");
            Assert.Equal($"TILE_{tile}_CTRL", second.AliasOf);
            Assert.Equal((ulong)(0x104 + tile * 16), second.Offset);
        }
        // Two valid register orders in different scopes cannot share one block convention.
        var mixed = Export(input + """
            addrmap other { lsb0; reg { field { sw=rw; hw=r; } F[3:0]=1; } CTRL @ 0; };
            addrmap top { numbering FIRST @ 0; other SECOND @ 4; };
            """, "systemrdl2");
        Assert.Null(mixed.Output);
        Assert.Contains("one register bit order", mixed.Error);
    }
}
