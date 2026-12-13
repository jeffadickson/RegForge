using RegForge.Core;
using RegForge.Core.Model;
using CsCheck;
using Xunit;

namespace RegForge.Tests;

/// <summary>Boundary cases for half-open register spans, including the last byte of a window.</summary>
public sealed class AddressProofTests
{
    [Theory]
    [InlineData("0xFFFFFFFFFFFFFFFC", 2, 4, "DRC022")]
    [InlineData("0xFC", 2, 4, "DRC022")]
    [InlineData("0xF8", 2, 4, null)]
    [InlineData("0xF8", 1, 4, null)]
    [InlineData("0xFD", 1, 4, "DRC021")]
    [InlineData("0", 2, 0, "DRC021")]
    [InlineData("0", 2, 0x8000000000000000UL, "DRC022")]
    public void BoundsAreCheckedBeforePublishing(string start, int depth, ulong stride, string? error)
    {
        var result = RegForgePipeline.RunFromSource($$"""
            @regblock(name = "bounds", data_width = 32, addr_width = 8, addr_stride = {{stride}}, auto_health = false)
            block bounds {
              @mem_window(offset = {{start}}, depth = {{depth}})
              mem_window BUF;
            }
            """, targets: EmitTargets.RegMapJson);
        if (error is null)
        {
            Assert.False(result.HasErrors);
            Assert.Single(result.Files);
            return;
        }
        Assert.Contains(result.Diagnostics, d => d.Code == error && d.Message.Contains("BUF", StringComparison.Ordinal));
        Assert.Empty(result.Files);
    }

    [Fact]
    public void DirectModelRejectsEmptyWindowsButIgnoresDepthOnScalarRegisters()
    {
        // The text frontend normalizes zero depths. The public model also
        // accepts caller-supplied metadata, including stale fields after edits.
        var block = new RegisterBlock { Name = "bounds", AddrWidth = 8, AutoHealth = false };
        block.Registers.Add(new RegisterDef { Name = "EMPTY_BUF", Kind = RegisterKind.MemWindow, MemDepth = 0 });
        block.Registers.Add(new RegisterDef
        {
            Name = "LAST_WORD", Offset = 252, MemDepth = 10,
            Fields = { new FieldDef { Name = "FLAG", Lsb = 0, Msb = 0 } }
        });
        var result = RegForgePipeline.ElaborateAndGenerate(block, [], EmitTargets.RegMapJson);
        var error = Assert.Single(result.Diagnostics, d => d.Code == "DRC022");
        Assert.Contains("EMPTY_BUF", error.Message);
        Assert.Empty(result.Files);
    }

    [Fact]
    public void WindowsAgreeWithIndependentSlotEnumeration()
    {
        // An eight-bit address space has 64 four-byte slots. Compare set
        // intersection with the checker's sorted, exclusive-end sweep.
        var cases = from a in Gen.Int[0, 63]
                    from b in Gen.Int[0, 63]
                    from n in Gen.Int[1, 16]
                    from m in Gen.Int[1, 16]
                    select (a, b, n, m);
        cases.Sample(t =>
        {
            var first = Enumerable.Range(t.a, t.n).ToHashSet();
            var second = Enumerable.Range(t.b, t.m).ToHashSet();
            bool overflow = first.Concat(second).Any(x => x >= 64);
            bool collision = first.Overlaps(second);
            var result = RegForgePipeline.RunFromSource($$"""
                @regblock(name = "bounds", data_width = 32, addr_width = 8, auto_health = false)
                block bounds {
                  @mem_window(offset = {{4*t.a}}, depth = {{t.n}})
                  mem_window FIRST_BUF;
                  @mem_window(offset = {{4*t.b}}, depth = {{t.m}})
                  mem_window SECOND_BUF;
                }
                """, targets: EmitTargets.RegMapJson);
            Assert.Equal(overflow, result.Diagnostics.Any(d => d.Code == "DRC022"));
            Assert.Equal(collision, result.Diagnostics.Any(d => d.Code == "DRC023"));
            Assert.Equal(overflow || collision, result.HasErrors);
            Assert.Equal(result.HasErrors, !result.Files.Any());
        }, iter: 512, threads: 1);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(12, true)]
    [InlineData(16, false)]
    public void NestedWordDoesNotShortenOuterWindow(int start, bool overlaps)
    {
        var result = RegForgePipeline.RunFromSource($$"""
            @regblock(name = "bounds", data_width = 32, addr_width = 8, auto_health = false)
            block bounds {
              @mem_window(offset = 0, depth = 4)
              mem_window BUF;
              @reg(offset = 4) reg INNER { field A [0] : rw = 0 }
              @reg(offset = {{start}}) reg NEXT { field B [0] : rw = 0 }
            }
            """, targets: EmitTargets.RegMapJson);
        var collisions = result.Diagnostics.Where(d => d.Code == "DRC023").ToArray();
        Assert.Equal(overlaps ? 2 : 1, collisions.Length);
        Assert.All(collisions, d => Assert.Contains("BUF", d.Message));
        Assert.Empty(result.Files);
    }
}
