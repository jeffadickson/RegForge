using RegForge.Core;
using RegForge.Core.Packing;
using Xunit;

namespace RegForge.Tests;

/// <summary>Word pins refer to physical labels, including holes and policy partitions.</summary>
public sealed class PinPackingTests
{
    [Fact]
    public void SparseLabelsDoNotIncreaseOccupiedCount()
    {
        var result = RegisterPacker.Pack("""
            {"name":"pins","fields":[
              {"name":"FREE","width":4,"access":"rw"},
              {"name":"FIXED","width":4,"access":"rw","bit":8,"word":7},
              {"name":"STATUS","width":1,"access":"ro","word":0},
              {"name":"NEXT","width":1,"access":"wo"}]}
            """);
        Assert.True(result.Success, result.Error);
        Assert.Equal(3, result.RegisterCount);
        var regs = RegForgePipeline.RunFromSource(result.Source!, targets: EmitTargets.None).Block.Registers;
        Assert.Equal(new ulong[] { 0, 4, 28 }, regs.Select(r => r.Offset));
        Assert.Equal(8, regs[2].Fields.Single(f => f.Name == "FIXED").Lsb);
    }

    [Theory]
    [InlineData(-1, 0, 1, false)]
    [InlineData(0, -1, 1, false)]
    [InlineData(0, 0, 1, true)]
    [InlineData(28, 0, 4, true)]
    [InlineData(29, 0, 1, false)]
    [InlineData(1, 1, 2, false)]
    [InlineData(2, 1, 2, true)]
    public void PinBoundaries(int bit, int word, int alignment, bool expected)
    {
        var result = RegisterPacker.Pack(new PackingRequest("pins",
            [new("F", 4, "rw", alignment, Bit: bit, Word: word)]));
        Assert.Equal(expected, result.Success);
        // A later UNSAT or DRC failure would mask broken input validation and require a solver.
        if (!expected) Assert.Equal("Invalid pin for F.", result.Error);
    }
}
