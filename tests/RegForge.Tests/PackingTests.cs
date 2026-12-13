using RegForge.Core;
using RegForge.Core.Packing;
using Xunit;

namespace RegForge.Tests;

/// <summary>Compare exact layouts with an independent occupancy search and the compiler.</summary>
public sealed class PackingTests
{
    [Fact]
    public void ExampleBeatsFirstFitAndPreservesPolicies()
    {
        var input = Path.Combine(AppContext.BaseDirectory, "../../../../../examples/packing/sensor.json");
        var result = RegisterPacker.Pack(File.ReadAllText(input));
        Assert.True(result.Success, result.Error);
        Assert.Equal(5, result.RegisterCount);
        var compiled = RegForgePipeline.RunFromSource(result.Source!, targets: EmitTargets.RegMapJson | EmitTargets.Verilog);
        Assert.False(compiled.HasErrors);
        var regs = compiled.Block.Registers;
        Assert.Equal(5, regs.Count);
        Assert.All(regs.SelectMany(r => r.Fields), f => Assert.True(f.Msb < 12));
        var adc = Assert.Single(regs, r => r.ClockDomain == "adc_clk");
        Assert.Equal(2, adc.Fields.Count);
        Assert.Equal(0, adc.Fields.Single(f => f.Name == "PERIOD").Lsb % 4);
        Assert.Equal(3UL, regs.SelectMany(r => r.Fields).Single(f => f.Name == "MODE_A").ResetValue);
        Assert.Contains("hardening = \"shadow\"", result.Source);
        Assert.Contains(compiled.Files, f => f.Content.Contains("_shadow_reg"));
    }

    [Fact]
    public void GroupAlignmentCanMakeEvenAnEmptyWordInfeasible()
    {
        var request = new PackingRequest("align_check",
        [
            new("A", 1, "rw", Alignment: 8, Group: "pair"),
            new("B", 1, "rw", Alignment: 8, Group: "pair")
        ], DataWidth: 8);
        var impossible = RegisterPacker.Pack(request);
        Assert.Null(impossible.Source);
        Assert.Contains("No layout", impossible.Error);
        var feasible = RegisterPacker.Pack(request with { DataWidth = 16 });
        Assert.True(feasible.Success, feasible.Error);
        Assert.Equal(1, feasible.RegisterCount);
    }

    [Fact]
    public void DistinctWordsMayBeNeededAboveTheCapacityBound()
    {
        var result = RegisterPacker.Pack(new PackingRequest("thresholds",
            [new("A", 5, "rw"), new("B", 5, "rw"), new("C", 5, "rw")], DataWidth: 8));
        // ceil(15 / 8) is two, but no pair shares a byte.
        Assert.True(result.Success, result.Error);
        Assert.Equal(3, result.RegisterCount);
    }

    [Fact]
    public void FullWidthAndSideEffectFieldsRetainTheirEncoding()
    {
        var result = RegisterPacker.Pack(new PackingRequest("event_map",
        [
            new("DATA", 64, "rw", Reset: ulong.MaxValue),
            new("SETPOINT", 1, "wo"), new("EVENT_FLAGS", 1, "w1c"), new("START", 1, "w1p")
        ], DataWidth: 64));
        Assert.True(result.Success, result.Error);
        Assert.Equal(4, result.RegisterCount);
        Assert.Contains("0xFFFFFFFFFFFFFFFF", result.Source);
    }

    [Fact]
    public void GroupedFieldsCanStraddleAReservedGap()
    {
        var result = RegisterPacker.Pack(new PackingRequest("holes",
        [
            new("A", 2, "rw", Group: "pair"), new("B", 2, "rw", Group: "pair")
        ], DataWidth: 8, Reserved: [new(2, 4)]));
        Assert.True(result.Success, result.Error);
        Assert.Equal(1, result.RegisterCount);
        Assert.Contains("[7:6]", result.Source);
        Assert.Contains("[1:0]", result.Source);
    }

    [Theory]
    [InlineData("""{"name":"map","fields":[]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":0,"access":"rw"}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw","reset":2}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw","clock":"missing"}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw","aligment":4}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw","alignment":0}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw","group":"g"},{"name":"Y","width":2,"access":"ro","group":"g"}]}""")]
    [InlineData("""{"name":"map","fields":[null]}""")]
    [InlineData("""{"name":"map","dataWidth":8,"reserved":[{"lsb":3,"width":2}],"fields":[{"name":"A","width":4,"access":"rw"}]}""")]
    [InlineData("""{"name":"map","dataWidth":8,"fields":[{"name":"A","width":5,"access":"rw","group":"g"},{"name":"B","width":4,"access":"rw","group":"g"}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"A","width":1,"access":"rw"},{"name":"a","width":2,"access":"rw"}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"A","width":1,"access":"rw","access":"ro"}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"BAD","width":1,"access":"ro","shadow":true}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":2,"access":"rw","alignment":33}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"rw"}],"reserved":[{"lsb":31,"width":2}]}""")]
    [InlineData("""{"name":"map","fields":[{"name":"X","width":1,"access":"unknown"}]}""")]
    [InlineData("{")]
    public void InvalidOrImpossibleInputDoesNotProduceSource(string json)
    {
        var result = RegisterPacker.Pack(json);
        Assert.False(result.Success);
        Assert.Null(result.Source);
        Assert.NotEmpty(result.Error!);
    }

    [Fact]
    public void SmallRandomInstancesMatchByteMaskSearch()
    {
        // Enumerate every legal occupied byte for small instances. This oracle
        // has no solver, integer intervals, or symmetry assumptions from the planner.
        var rng = new Random(14803);
        for (int k = 0; k < 16; k++)
        {
            int hole = rng.Next(8);
            var fields = Enumerable.Range(0, 5).Select(i => new
            {
                name = $"F{i}", width = rng.Next(1, 5), access = "rw", alignment = 1 << rng.Next(3)
            }).ToArray();
            bool Fits(int[] words, int i)
            {
                if (i == fields.Length) return true;
                var f = fields[i];
                for (int w = 0; w < words.Length; w++)
                for (int bit = 0; bit + f.width <= 8; bit += f.alignment)
                {
                    int mask = ((1 << f.width) - 1) << bit;
                    if ((words[w] & mask) != 0) continue;
                    words[w] |= mask;
                    if (Fits(words, i + 1)) return true;
                    words[w] ^= mask;
                }
                return false;
            }
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                name = "probe", dataWidth = 8, fields, reserved = new[] { new { lsb = hole, width = 1 } }
            });
            var result = RegisterPacker.Pack(json);
            int expected = Enumerable.Range(1, 5).FirstOrDefault(n => Fits(Enumerable.Repeat(1 << hole, n).ToArray(), 0));
            Assert.True(expected == result.RegisterCount && (expected > 0) == result.Success, $"{json} {result.Error}");
        }
    }
}
