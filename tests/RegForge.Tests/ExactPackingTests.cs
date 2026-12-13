using CsCheck;
using Hedgehog.Linq;
using RegForge.Core.Packing;
using Xunit;
using HGen = Hedgehog.Linq.Gen;
using HRange = Hedgehog.Linq.Range;

namespace RegForge.Tests;

/// <summary>Independent lower bounds, constrained feasibility, and backend contracts.</summary>
public sealed class ExactPackingTests
{
    [Fact]
    public void GreedyCanLoseToExactSearch()
    {
        // First fit decreasing leaves a 2-bit field out. Two words fit 12+2+2 and 11+3+2.
        var fields = new[] { 12, 11, 3, 2, 2, 2 };
        var request = new PackingRequest("counterexample", fields.Select((w,i) => new PackingField($"F{i}",w,"rw")).ToArray(), 16);
        var fast = RegisterPacker.Pack(request, PackingMode.Fast);
        Assert.True(fast.Success, fast.Error);
        Assert.False(fast.IsOptimal);
        Assert.Equal(3, fast.RegisterCount);
        var exact = RegisterPacker.Pack(request);
        Assert.True(exact.Success, exact.Error);
        Assert.True(exact.IsOptimal);
        Assert.Equal(2, exact.RegisterCount);
    }

    [Fact]
    public void PinLabelsCannotBeExchangedBeforeLastAnchor()
    {
        var request = new PackingRequest("anchors",
            [new("Low", 4, "rw", Word: 7), new("High", 4, "rw", Word: 7, Bit: 0),
             new("Free", 8, "rw"), new("Status", 1, "ro", Word: 0)], 8);
        var exact = RegisterPacker.Pack(request);
        Assert.True(exact.Success, exact.Error);
        Assert.Equal(3, exact.RegisterCount);
        Assert.Contains("Low [7:4]", exact.Source);
        Assert.Contains("reg PACKED_7", exact.Source);
    }

    [Fact]
    public void GreedyCannotPublishEvidenceOrReplaceReplay()
    {
        var session = new PackingSession(mode: PackingMode.Fast);
        var result = Core.RegForgePipeline.RunFromSource("block demo { pack X { field A : rw } }",
            targets: Core.EmitTargets.None, packing: session);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.Throws<InvalidOperationException>(() => session.Export());
        Assert.Throws<ArgumentException>(() => new PackingSession("{}", PackingMode.Verified));
    }

    [Fact]
    public void CsCheckUnitFlagsFillAllAvailableBits()
    {
        CsCheck.Gen.Int[1, 24].Sample(n =>
        {
            var fields = Enumerable.Range(0, n).Select(i => new PackingField($"A{i}", 1, "rw")).ToArray();
            var result = RegisterPacker.Pack(new PackingRequest("flags", fields, 8, [new(2, 2)]));
            Assert.True(result.Success, result.Error);
            Assert.Equal((n + 5) / 6, result.RegisterCount);
        }, iter: 128, threads: 1);
    }

    [Fact]
    public void HedgehogPinnedFieldsRespectPhysicalBitZero()
    {
        var property = from w in HGen.Int32(HRange.Constant(1, 8)).ForAll()
                       from b in HGen.Int32(HRange.Constant(0, 7)).ForAll()
                       select PinFits(w, b);
        property.Check();

        static bool PinFits(int width, int bit)
        {
            var result = RegisterPacker.Pack(new PackingRequest("pins",
                [new("P", width, "rw", Bit: bit)], 8, [new(0, 1)]));
            return result.Success == (bit > 0 && bit + width <= 8);
        }
    }

    [Fact]
    public void FsCheckGroupsMustFitInOneWord()
    {
        FsCheck.Check.QuickThrowOnFailure(FsCheck.Fluent.Prop.ForAll<int, int>((a, b) =>
        {
            int x = (a & 7) + 1, y = (b & 7) + 1;
            var result = RegisterPacker.Pack(new PackingRequest("grouped",
                [new("A", x, "rw", Group: "g"), new("B", y, "rw", Group: "g")], 8));
            return result.Success == (x + y <= 8);
        }));
    }
}
