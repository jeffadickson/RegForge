using System.Text;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G53. Check two specializations of the same multidimensional register array.</summary>
public sealed class SystemRdlMatrixTests
{
    /// <summary>Check every physical address and field independently of the compiler's traversal order.</summary>
    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void NestedBankParametersAndTwoDimensionalStridesSurviveExchange()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "..", "examples", "interchange", "matrix_banks.rdl"));
        string source = File.ReadAllText(path);
        var registry = TranslationRegistry.Standard();
        var options = new TranslationOptions(path, Tool: Environment.GetEnvironmentVariable("REGFORGE_RDL_PYTHON"),
            Top: "matrix_banks");

        TranslationResult Compile(string text, bool allowLoss = false)
        {
            using var input = new MemoryStream(Encoding.UTF8.GetBytes(text));
            return registry.Translate(input, "systemrdl2", "exchange", options with { AllowLoss = allowLoss });
        }

        var result = Compile(source);
        Assert.True(result.Success, result.Error);
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
        var registers = registry.Read("exchange", bytes, new()).Block.Registers;
        Assert.Equal(12, registers.Count);
        // Literal expected values catch parameter leakage between instances.
        // The second row starts three slots after the first, not two.
        foreach (var (bank, start, mask, reset) in new[]
        {
            ("NARROW", 0x110, 0x0f0UL, 0x0a0UL),
            ("WIDE",   0x210, 0xff0UL, 0x860UL)
        })
        for (int row = 0; row < 2; row++)
        for (int column = 0; column < 3; column++)
        {
            var word = registers.Single(r => r.Name == $"{bank}_ENTRY_{row}_{column}");
            Assert.Equal((ulong)(start + 24 * row + 8 * column), word.Offset);
            var field = Assert.Single(word.Fields);
            Assert.Equal("VALUE", field.Name);
            Assert.Equal(mask, field.Mask);
            Assert.Equal(reset, word.ResetValue);
        }

        // Allowing representational losses must never publish an invalid elaboration.
        foreach (var (original, replacement, diagnostic) in new[]
        {
            (".BITS(8)", ".UNKNOWN(8)", "Parameter 'UNKNOWN'"),
            ("+= 0x8", "+= 0x2", "address stride 0x2")
        })
        {
            string invalid = source.Replace(original, replacement, StringComparison.Ordinal);
            Assert.NotEqual(source, invalid);
            var failure = Compile(invalid, allowLoss: true);
            Assert.Null(failure.Output);
            Assert.Contains(diagnostic, failure.Error);
        }
    }
}
