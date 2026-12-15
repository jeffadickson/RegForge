using CsCheck;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check the address used for deliberate decode faults against a dense map.</summary>
public sealed class AccessStimulusTests
{
    [Fact]
    public void HighestHoleMatchesIndependentByteMap()
    {
        Gen.Int[0, 65535].Sample(mask =>
        {
            var block = new RegisterBlock { AddrWidth = 6, DataWidth = 32 };
            ulong? expected = null;
            for (int i = 0; i < 16; i++)
            {
                ulong offset = (ulong)i * 4;
                if ((mask & (1 << i)) == 0) expected = offset;
                else block.Registers.Insert(0, new RegisterDef { Offset = offset });
            }
            Assert.Equal(expected, AccessStimulus.Hole(block));
        }, iter: 512, seed: "0N0XIzNsQ0O2", threads: 1);
    }

    [Fact]
    public void SkipsEntireWindowAndOmitsFaultWhenFull()
    {
        var block = new RegisterBlock { AddrWidth = 4, DataWidth = 32 };
        block.Registers.Add(new RegisterDef { Offset = 4, Kind = RegisterKind.MemWindow, MemDepth = 3 });
        Assert.Equal(0UL, AccessStimulus.Hole(block));
        block.Registers.Add(new RegisterDef { Offset = 0 });
        Assert.Null(AccessStimulus.Hole(block));
        block.AddrWidth = 64;
        Assert.Equal(ulong.MaxValue - 3, AccessStimulus.Hole(block));
    }
}
