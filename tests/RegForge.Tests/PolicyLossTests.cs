using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G63. Independent comparisons that cannot pass by counting declarations.</summary>
public sealed class PolicyLossTests
{
    private static ExchangeMap Baseline()
    {
        var block = new RegisterBlock { Name = "sensor", Span = new("chip", 1, 1) };
        var word = new RegisterDef { Name = "CTRL" };
        word.Fields.Add(new() { Name = "RUN" });
        block.Registers.Add(word);
        block.ClockDomains.Add(new() { Name = "fast", ResetName = "rst", Span = new("chip", 3, 7) });
        block.Enums.Add(new() { Name = "Mode", Width = 2, Entries = { new() { Name = "OFF", Value = 0 }, new() { Name = "ON", Value = 2 } } });
        block.Locks.Add(new() { Name = "GATE", Keys = { 42, 17 } });
        block.Invariants.Add(new() { Name = "safe", Expression = "RUN == 0" });
        return new(block);
    }

    [Fact]
    public void SameCountsDoNotProveSameDeclarations()
    {
        var original = Baseline();
        var target = Baseline();
        Assert.Empty(SemanticRegisterCheck.Compare(original, target));
        target.Block.ClockDomains[0].FreqMhz = 80;
        target.Block.Enums[0].Entries[0].Value = 1;
        target.Block.Locks[0].Keys[0] = 43;
        target.Block.Invariants[0].Expression = "RUN == 1";
        var changes = SemanticRegisterCheck.Compare(original, target);
        Assert.Equal(new[] { "enums", "locks", "clock_domain", "invariant" }, changes.Select(c => c.Property));
        Assert.Equal(new TranslationLoss("sensor.fast", "clock_domain", "rst:100", "rst:80")
            { Location = new("chip", 3, 7) }, changes[2]);
        Assert.Equal("2:OFF=0,ON=2", changes[0].Original);
        Assert.Equal("2:OFF=1,ON=2", changes[0].Replacement);
        Assert.Equal("sensor.GATE", changes[1].Path);
        Assert.Equal(new SourceSpan("chip", 1, 1), changes[1].Location);
        Assert.Equal("0:Sticky:0:42,17:0:0", changes[1].Original);
        Assert.Equal("0:Sticky:0:43,17:0:0", changes[1].Replacement);
        Assert.Equal("RUN == 0", changes[3].Original);
        target.Block.ClockDomains.Clear();
        target.Block.Invariants.Add(new() { Name = "other", Expression = "RUN == 2" });
        changes = SemanticRegisterCheck.Compare(original, target);
        Assert.Contains(changes, c => c.Path == "sensor.fast" && c.Replacement == "<missing>");
        Assert.Contains(changes, c => c.Path == "sensor.other" && c.Original == "<missing>" && c.Replacement == "RUN == 2");
    }

    [Fact]
    public void ImplementationSettingsRemainIndividuallyReviewable()
    {
        var source = Baseline();
        var block = source.Block;
        block.Reset = ResetStyle.SyncHigh;
        block.Buses.Add(BusProtocol.Apb4);
        block.Vendor = VendorTarget.Xilinx;
        block.BitPacking = Enum.GetValues<BitPackingMode>().First(x => x != block.BitPacking);
        block.DefaultScrubPeriod = 42;
        block.HealthBaseOffset = 0x200;
        block.BusClockHz = 100000000;
        block.CdcBridge = true;
        block.CdcBridgeStages = 3;
        block.CdcBridgeTimeoutW = 14;
        block.SpiSlaveEnabled = true;
        block.ExtChipAdapterEnabled = true;
        block.ExtChipClkDiv = 8;
        block.UartDebug = new() { Enabled = true, ClockHz = 1, BaudRate = 2, TimeoutMs = 3 };
        var word = block.Registers[0];
        word.ScrubMode = ScrubMode.Periodic;
        word.ScrubPeriod = 12;
        word.Saturate = true;
        word.Fields[0].Format = "u1";
        var changes = SemanticRegisterCheck.Compare(source, Baseline());
        Assert.Equal(new[] { "vendor", "buses", "bit_packing", "reset_style", "scrub_period",
            "health_base", "clk_hz", "cdc_bridge", "cdc_bridge_stages", "cdc_bridge_timeout_w",
            "spi_slave", "ext_chip", "ext_chip_div", "uart_debug", "uart_clk_hz", "uart_baud",
            "uart_timeout_ms", "scrub_mode", "scrub_period", "saturate", "format" },
            changes.Select(c => c.Property));
        Assert.Equal("42", changes.Single(c => c.Path == "sensor" && c.Property == "scrub_period").Original);
        Assert.Equal("12", changes.Single(c => c.Path == "CTRL" && c.Property == "scrub_period").Original);
        Assert.Equal("CTRL.RUN", changes.Last().Path);
    }
}
