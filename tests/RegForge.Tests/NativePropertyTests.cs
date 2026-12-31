using System.Text;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. The original token is distinct from its flattened register and field names.</summary>
public sealed class NativePropertyTests
{
    private static TranslationResult Translate(string text, string format, string to, bool allow = false)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return TranslationRegistry.Standard().Translate(input, format, to, new("source", AllowLoss: allow));
    }

    [Theory]
    [InlineData("rdl", false)]
    [InlineData("systemrdl", true)]
    [InlineData("peakrdl", false)]
    public void RegisterAndFieldOmissionsStaySeparateAcrossInstances(string format, bool allow)
    {
        const string text = """
            addrmap Leaf {
              reg {
                accesswidth = 8;
                field { sw=rw; volatile; desc="/*📌*/"; foo="bar"; } RUN[0]=0;
              } CTRL[2] @ 0 += 4;
            };
            addrmap Top { Leaf unit @ 0; };
            """;
        var result = Translate(text, format, "csv", allow);
        Assert.Equal(allow, result.Success);
        if (!allow) Assert.StartsWith("TR201", result.Error);
        Assert.Equal(6, result.Losses.Count);
        void Omitted(string path, string key, string value, int line, int column)
        {
            var loss = result.Losses.Single(l => l.Path == path && l.Property == key);
            Assert.Equal(value, loss.Original);
            Assert.Equal(new SourceSpan("source", line, column), loss.Location);
        }
        foreach (string name in new[] { "unit_CTRL_0", "unit_CTRL_1" })
        {
            Omitted(name, "accesswidth", "8", 3, 5);
            Omitted(name + ".RUN", "volatile", "true", 4, 20);
            Omitted(name + ".RUN", "foo", "bar", 4, 45);
        }
        // The direct parser has no opt-in to approve a lossy model.
        var (block, errors) = SpecImporters.ParseSystemRdl(text, "source");
        Assert.Empty(block.Registers);
        Assert.Equal(new SourceSpan("source", 3, 5), Assert.Single(errors).Span);
    }

    [Fact]
    public void MapRegfileAndEnumMetadataRetainOriginalScope()
    {
        const string text = """
            addrmap chip {
              addressing = regalign;
              enum Mode {
                OFF = 0 { owner="host"; };
                ON = 1;
              };
              regfile {
                shared;
                reg { field { sw=rw; } F[0]=0; } A @ 0;
              } BANK @ 4;
            };
            """;
        var result = Translate(text, "rdl", "csv");
        Assert.Null(result.Output);
        Assert.StartsWith("TR201", result.Error);
        Assert.Equal(new SourceSpan("source", 2, 3), result.Losses.Single(l =>
            l.Path == "chip" && l.Property == "addressing").Location);
        Assert.Equal(new SourceSpan("source", 4, 15), result.Losses.Single(l =>
            l.Path == "Mode.OFF" && l.Property == "owner").Location);
        Assert.Equal(new SourceSpan("source", 8, 5), result.Losses.Single(l =>
            l.Path == "BANK" && l.Property == "shared").Location);
        Assert.Equal(new SourceSpan("source", 3, 3), result.Losses.Single(l =>
            l.Property == "enums").Location);
    }

    [Theory]
    [InlineData("field { reset=BAD; } F[0];")]
    [InlineData("field { reset=1; } F[0]=0;")]
    [InlineData("field { sw=rw; sw=r; } F[0];")]
    [InlineData("rf_cdc=\"invalid\"; field {} F[0];")]
    [InlineData("counter = 42; field {} F[0];")]
    public void ApprovalDoesNotExcuseInvalidValuesOrConflicts(string declarations)
    {
        var result = Translate("addrmap unit { reg { " + declarations + " } CTRL @ 0; };", "rdl", "csv", true);
        Assert.Null(result.Output);
        Assert.StartsWith("TR200", result.Error);
    }

    [Theory]
    [InlineData("sv", "  /* 🚦 */ logic ctrl; // @regforge rw desc=\"hw=none\" hw=set", 55)]
    [InlineData("vhdl", "signal ctrl : std_logic; -- @regforge w1t", 39)]
    public void RejectedHdlOperandUsesActualTokenAfterMasking(string format, string line, int column)
    {
        var result = Translate("\r\n" + line, format, "opentitan", true);
        Assert.Null(result.Output);
        Assert.StartsWith("TR200 RF212", result.Error);
        Assert.Equal(new SourceSpan("source", 2, column), Assert.Single(result.Losses).Location);
    }

    [Fact]
    public void ProtectionAndImplicitScrubReferToTheSameOption()
    {
        var result = Translate("  logic ctrl; // @regforge rw hardening=tmr", "hdl", "csv");
        Assert.Null(result.Output);
        Assert.Equal(new[] { "hardening", "scrub" }, result.Losses.Select(l => l.Property).Order());
        Assert.All(result.Losses, l => Assert.Equal(new SourceSpan("source", 1, 31), l.Location));
    }

    [Fact]
    public void MalformedHdlAnnotationsIdentifyEachUnknownKey()
    {
        const string source = "  logic ctrl; // @regforge rw owner=\"fpga\" lock=true";
        var (_, errors) = SpecImporters.ParseHdlAnnotations(source, "source");
        Assert.Collection(errors,
            owner => Assert.Equal(new SourceSpan("source", 1, 31), owner.Span),
            gate => Assert.Equal(new SourceSpan("source", 1, 44), gate.Span));
        Assert.Null(Translate(source, "sv", "csv", true).Output);
    }
}
