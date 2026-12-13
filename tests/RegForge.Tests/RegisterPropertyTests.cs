using CsCheck;
using Hedgehog.Linq;
using RegForge.Core;
using RegForge.Core.Ecc;
using RegForge.Hse;
using Xunit;
using HGen = Hedgehog.Linq.Gen;
using HRange = Hedgehog.Linq.Range;
using CGen = CsCheck.Gen;

namespace RegForge.Tests;

/// <summary>Independent arithmetic and structural properties for compiler and client boundaries.</summary>
public sealed class RegisterPropertyTests
{
    [Fact]
    public void LinearEncodingMatchesIntegerQuarterSteps()
    {
        // Work in quarter-code increments to cover both sides of a tie without
        // relying on floating point rounding as the reference implementation.
        var cases = from width in CGen.Int[2, 32]
                    from quarters in CGen.Long[-20000000000L, 20000000000L]
                    from signed in CGen.Bool
                    from reverse in CGen.Bool
                    select (width, quarters, signed, reverse);
        cases.Sample(t =>
        {
            long unit = 1L << (t.width - (t.signed ? 1 : 0));
            long min = t.signed ? -unit : 0;
            // Keep narrow fields exercising the interior as well as saturation.
            long quarters = t.quarters % (5 * unit);
            long rounded = Math.Sign(quarters) * ((Math.Abs(quarters) + 2) / 4);
            long expected = Math.Clamp(rounded, min, unit - 1);
            var field = new FieldManifest { Width = t.width, IsSigned = t.signed,
                Scale = t.reverse ? -2 : 2, PhysOffset = 3 };
            double input = 3 + (t.reverse ? -quarters : quarters) / 2d;
            ulong actual = field.PhysicalToRaw(input);
            Assert.Equal(unchecked((ulong)expected) & ((1UL << t.width) - 1), actual);
            Assert.Equal(3d + (t.reverse ? -2 : 2) * expected, field.RawToPhysical(actual));
        }, iter: 4096, threads: 1);
    }

    [Fact]
    public void DataFaultIsCorrectedAndPairedCheckFaultIsDetected()
    {
        var ecc = HsiaoCode.Create(64);
        var cases = from word in CGen.Long
                    from bit in CGen.Int[0, 63]
                    from check in CGen.Int[0, 7]
                    select (word, bit, check);
        cases.Sample(t =>
        {
            ulong original = unchecked((ulong)t.word);
            uint parity = ecc.EncodeCheckBits(original);
            ulong damaged = original ^ (1UL << t.bit);
            var (data, checks, _, single, twice) = ecc.Decode(damaged, parity);
            Assert.Equal((original, parity, true, false), (data, checks, single, twice));
            // A second fault in the parity bits must prevent single-bit correction.
            var (_, _, _, corrected, detected) = ecc.Decode(damaged, parity ^ (1U << t.check));
            Assert.False(corrected);
            Assert.True(detected);
        }, iter: 4096, threads: 1);
    }

    [Fact]
    public void DuplicateRawKeysCannotPublishArtifacts()
    {
        var property = from key in HGen.Int32(HRange.Constant(1, 4094)).ForAll()
                       from gap in HGen.Int32(HRange.Constant(1, 999)).ForAll()
                       select RejectsDuplicate(key, gap);
        property.Check();
    }

    private static bool RejectsDuplicate(int key, int gap)
    {
        // Keep readings strictly increasing so only the raw axis is invalid.
        var result = RegForgePipeline.RunFromSource($$"""
            @regblock(name = "probe", data_width = 32, auto_health = false)
            block probe {
              @reg(offset = 0) reg DATA {
                field CODE [11:0] : rw = 0, lut = [(0,0.0),({{key}},1.0),({{key}},{{1 + gap}}.0),(4095,1001.0)]
              }
            }
            """);
        return result.HasErrors && result.Diagnostics.Any(d => d.Code == "DRC068") && !result.Files.Any();
    }

    [Fact]
    public void InteriorKnotRetainsStoredValue()
    {
        // A small middle reading can disappear when interpolating from the
        // previous point. Exact table keys must return the stored reading.
        Assert.True(ExactKnot(53, 1)); // Minimized counterexample from issue #16.
        var property = from exponent in HGen.Int32(HRange.Constant(1, 80)).ForAll()
                       from code in HGen.Int32(HRange.Constant(1, 4094)).ForAll()
                       select ExactKnot(exponent, code);
        property.Check();
    }

    private static bool ExactKnot(int exponent, int code)
    {
        foreach (int direction in new[] { 1, -1 })
        {
            var field = new FieldManifest
            {
                Width = 12, Units = "V",
                Lut = [new() { Raw = 0, Phys = -direction * Math.ScaleB(1, exponent) },
                       new() { Raw = (ulong)code, Phys = direction },
                       new() { Raw = 4095, Phys = 2 * direction }]
            };
            if (field.RawToPhysical((ulong)code) != direction ||
                field.RawToPhysical((ulong)code, "mV") != 1000 * direction ||
                field.PhysicalToRaw(direction) != (ulong)code) return false;
            // When the following segment has an integer midpoint, check that
            // the exact-key shortcut leaves interpolation between keys intact.
            if ((code & 1) != 0 && field.RawToPhysical((ulong)(code + 4095) / 2) != 1.5 * direction)
                return false;
        }
        return true;
    }
}
