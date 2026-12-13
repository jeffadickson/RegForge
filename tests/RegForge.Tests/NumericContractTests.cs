using RegForge.Core;
using RegForge.Core.Model;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check the public compiler-to-manifest-to-client path against integer arithmetic.</summary>
public sealed class NumericContractTests
{
    private static FieldManifest Compile(int width, string calibration, bool signed = false)
    {
        var spec = $$"""
            @regblock(name = "numeric", data_width = 64, addr_width = 8, auto_health = false)
            block numeric {
              @reg(offset = 0) reg DATA {
                field CODE [{{width - 1}}:0] : rw = 0, {{calibration}}, signed = {{(signed ? "true" : "false")}}, units = "V"
              }
            }
            """;
        var r = RegForgePipeline.RunFromSource(spec, targets: EmitTargets.RegMapJson);
        Assert.False(r.HasErrors, string.Join("\n", r.Diagnostics));
        return RegMapManifest.LoadFromJson(Assert.Single(r.Files).Content).GetRegister("DATA").GetField("CODE");
    }

    [Fact]
    public void InvalidCalibrationPublishesNothing()
    {
        // Deterministic grammar-based fuzzing: a duplicated knot remains invalid
        // regardless of the positions or values of the other well-formed points.
        var random = new Random(87009);
        for (int i = 0; i < 96; i++)
        {
            int x = random.Next(1, 4094);
            int y = random.Next(2, 99);
            var r = RegForgePipeline.RunFromSource($$"""
                @regblock(name = "probe", data_width = 32, auto_health = false)
                block probe {
                  @reg(offset = 0) reg DATA {
                    field CODE [11:0] : rw = 0, lut = [(0,0.0),({{x}},1.0),({{x}},{{y}}.0),(4095,100.0)]
                  }
                }
                """);
            Assert.Contains(r.Diagnostics, d => d.Code == "DRC068");
            Assert.Empty(r.Files);
        }
        foreach (double slope in new[] { 0d, double.NaN, double.NegativeInfinity, double.MaxValue })
        {
            var field = new FieldDef { Name = "CODE", Msb = 15, Scale = slope };
            var block = new RegisterBlock { Registers = { new RegisterDef { Name = "DATA", Fields = { field } } } };
            var r = RegForgePipeline.ElaborateAndGenerate(block, [], EmitTargets.All);
            Assert.Contains(r.Diagnostics, d => d.Code == "DRC069");
            Assert.Empty(r.Files);
        }
    }

    [Fact]
    public void EverySelectionHasAUniqueRequirement()
    {
        string docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../docs"));
        Assert.True(Directory.Exists(docs));
        var ids = File.ReadLines(Path.Combine(docs, "compiler.sdoc"))
            .Where(line => line.StartsWith("UID: RF-EMIT-", StringComparison.Ordinal)).Order().ToArray();
        var expected = Enum.GetValues<EmitTargets>().Where(flag => ulong.IsPow2((ulong)flag))
            .Select(flag => "UID: RF-EMIT-" + flag.ToString().ToUpperInvariant()).Order().ToArray();
        Assert.Equal(expected, ids);
    }

    [Fact]
    public void SharedTargetVectors()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../tests/conformance"));
        Assert.True(Directory.Exists(dir));
        var result = RegForgePipeline.RunFromFile(Path.Combine(dir, "numeric.rfg"), EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
        var manifest = RegMapManifest.LoadFromJson(Assert.Single(result.Files).Content);
        var rows = File.ReadAllLines(Path.Combine(dir, "vectors.txt"));
        Assert.Equal(30, rows.Length);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var row in rows)
        {
            var v = row.Split(' ');
            var field = manifest.GetRegister(v[0]).GetField("CODE");
            ulong code = ulong.Parse(v[2], culture);
            Assert.Equal(code, field.PhysicalToRaw(double.Parse(v[1], culture)));
            Assert.Equal(double.Parse(v[3], culture), field.RawToPhysical(code));
        }
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RejectNonfiniteInput(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Compile(64, "scale = 1.0").PhysicalToRaw(value));
    }

    [Fact]
    public void DecreasingScaleUsesOrderedBounds()
    {
        var f = Compile(8, "scale = -1.0, phys_offset = 255.0");
        Assert.Equal(0d, f.PhysMin);
        Assert.Equal(255d, f.PhysMax);
        Assert.Equal(55UL, f.PhysicalToRaw(200));
        Assert.Equal(0UL, f.PhysicalToRaw(256));
        Assert.Equal(255UL, f.PhysicalToRaw(-1));
    }

    [Fact]
    public void UnsignedHighHalfAndRoundedUpperEndpointSaturate()
    {
        var f = Compile(64, "scale = 1.0");
        foreach (ulong code in new[] { 1UL << 63, (1UL << 63) + 2048, ulong.MaxValue - 2047 })
            Assert.Equal(code, f.PhysicalToRaw(f.RawToPhysical(code)));
        Assert.Equal(ulong.MaxValue, f.PhysicalToRaw(Math.ScaleB(1, 64)));
        Assert.Equal(ulong.MaxValue, f.PhysicalToRaw(double.MaxValue));
        Assert.Equal(0UL, f.PhysicalToRaw(-1));
    }

    [Fact]
    public void Signed64UsesFullTwosComplementRange()
    {
        var f = Compile(64, "scale = -1.0", true);
        Assert.Equal(1UL << 63, f.PhysicalToRaw(Math.ScaleB(1, 63)));
        Assert.Equal((ulong)long.MaxValue, f.PhysicalToRaw(-Math.ScaleB(1, 63)));
        Assert.Equal(ulong.MaxValue, f.PhysicalToRaw(0.5));
        Assert.Equal(1UL, f.PhysicalToRaw(-0.5));
    }

    [Fact]
    public void QuantizationDoesNotRoundTwice()
    {
        var f = Compile(64, "scale = 1.0");
        Assert.Equal(0UL, f.PhysicalToRaw(Math.BitDecrement(0.5)));
        Assert.Equal(1UL, f.PhysicalToRaw(0.5));
        Assert.Equal((1UL << 52) + 1, f.PhysicalToRaw((1UL << 52) + 1));
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, -1)]
    [InlineData(true, 1)]
    [InlineData(true, -1)]
    public void AllWidthsWithExactlyRepresentableInputs(bool signed, int direction)
    {
        var random = new Random(82209);
        for (int width = signed ? 2 : 1; width <= 64; ++width)
        {
            var f = Compile(width, $"scale = {direction}.0, phys_offset = 3.0", signed);
            long limit = 1L << Math.Min(51, signed ? width - 1 : width);
            // Enumerate through 16 bits. Wider fields sample exactly representable integers.
            int count = width <= 16 ? 1 << width : 256;
            for (int i = 0; i < count; ++i)
            {
                long integer = width <= 16 ? i - (signed ? limit : 0) : random.NextInt64(signed ? -limit : 0, limit);
                ulong bits = unchecked((ulong)integer) & (ulong.MaxValue >> (64 - width));
                double physical = integer * direction + 3;
                Assert.Equal(physical, f.RawToPhysical(bits));
                Assert.Equal(bits, f.PhysicalToRaw(physical));
            }
        }
    }
}
