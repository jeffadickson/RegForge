using System.Text;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63 source coordinates in the native SystemRDL subset, without an external compiler.</summary>
public sealed class NativeRdlLocationTests
{
    private const string Origin = "mem://project/drive%20map.rdl";
    private const string Source = """
        // addrmap fake { reg { field {} VALUE[0]; } CTRL; };
        addrmap Leaf {
          desc = "https://example.org/{reg;field}";
          /* multiline
             field {} VALUE[0]; */
          reg {
            field { desc = ""; } ENABLE[0];
            /* 🚦 */ field { sw = rw; onwrite = wot; } VALUE[1];
          } CTRL[2] @ 0 += 4;
        };
        addrmap Pair { Leaf left @ 0; Leaf right @ 16; };
        addrmap Top { Pair unit @ 32; };
        """;

    [Theory]
    [InlineData("\n", "rdl")]
    [InlineData("\r\n", "systemrdl")]
    [InlineData("\r", "peakrdl")]
    public void NestedInstancesAndArrayElementsReferToTheOriginalLeaf(string newline, string format)
    {
        string source = Source.ReplaceLineEndings(newline);
        var (block, diagnostics) = SpecImporters.ParseSystemRdl(source, Origin);
        Assert.Empty(diagnostics);
        Assert.Equal(new SourceSpan(Origin, 12, 1), block.Span);
        Assert.Equal(new[] { "unit_left_CTRL_0", "unit_left_CTRL_1", "unit_right_CTRL_0", "unit_right_CTRL_1" },
            block.Registers.Select(r => r.Name));
        Assert.All(block.Registers, reg =>
        {
            Assert.Equal(new SourceSpan(Origin, 6, 3), reg.Span);
            Assert.Equal(new SourceSpan(Origin, 7, 5), reg.Fields[0].Span);
            Assert.Equal(new SourceSpan(Origin, 8, 14), reg.Fields[1].Span);
        });

        using var input = new MemoryStream(Encoding.UTF8.GetBytes(source));
        var result = TranslationRegistry.Standard().Translate(input, format, "opentitan", new(Origin));
        Assert.Null(result.Output);
        var loss = Assert.Single(result.Losses);
        Assert.Equal("unit_left_CTRL_0.VALUE", loss.Path);
        Assert.Equal("access", loss.Property);
        // The declaration stays at column 14. The unsupported side effect starts at onwrite.
        Assert.Equal(new SourceSpan(Origin, 8, 31), loss.Location);
    }

    [Fact]
    public void FlattenedRegfilesDoNotShiftFollowingDeclarations()
    {
        const string source = """
            addrmap One {
              regfile {
                reg { field {} F[0]; } A @ 4;
                reg { field {} F[0]; } B @ 8;
              } long_prefix @ 16;
              reg { field {} F[0]; } C @ 32;
            };
            """;
        var (block, diagnostics) = SpecImporters.ParseSystemRdl(source, Origin);
        Assert.Empty(diagnostics);
        Assert.Equal(new[] { "long_prefix_A", "long_prefix_B", "C" }, block.Registers.Select(r => r.Name));
        Assert.Equal(new SourceSpan(Origin, 4, 5), block.Registers[1].Span);
        Assert.Equal(new SourceSpan(Origin, 4, 11), block.Registers[1].Fields[0].Span);
        Assert.Equal(new SourceSpan(Origin, 6, 3), block.Registers[2].Span);
        Assert.Equal(new SourceSpan(Origin, 6, 9), block.Registers[2].Fields[0].Span);
    }

    [Fact]
    public void UnsupportedAccessInLeafReportsFieldDeclarationAndReturnsNoPartialMap()
    {
        var (block, diagnostics) = SpecImporters.ParseSystemRdl(Source.Replace("wot", "unsupported"), Origin);
        Assert.Empty(block.Registers);
        var error = Assert.Single(diagnostics);
        Assert.Contains("Unsupported access", error.Message);
        Assert.Equal(new SourceSpan(Origin, 8, 14), error.Span);
    }
}
