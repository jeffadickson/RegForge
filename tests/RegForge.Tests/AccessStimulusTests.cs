using CsCheck;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check the address used for deliberate decode faults against a dense map.</summary>
public sealed class AccessStimulusTests
{
    [Fact]
    public void HealthRequiresBothFaultRegistersButScrubIsOptional()
    {
        var block = new RegisterBlock { AddrWidth = 8, DataWidth = 32, AutoHealth = true };
        void Generate(System.Text.StringBuilder output) => AccessStimulus.Append(output, block, "rst", "1", "0");
        Assert.Throws<InvalidOperationException>(() => Generate(new()));
        block.Registers.Add(new RegisterDef { Name = "RF_HEALTH_FLAGS", Offset = 4 });
        Assert.Throws<InvalidOperationException>(() => Generate(new()));
        block.Registers.Add(new RegisterDef { Name = "RF_FAULT_ADDR", Offset = 8 });
        var text = new System.Text.StringBuilder();
        Generate(text);
        Assert.Contains("DECODE_CLEARED", text.ToString());
        Assert.DoesNotContain("SCRUB_ENABLE", text.ToString());
    }

    [Fact]
    public void AddressProbeIgnoresOutOfRangeMetadataAndDoesNotWrap()
    {
        // Check the helper on a malformed model before DRC. No claim that an
        // out-of-range declaration should pass validation.
        var block = new RegisterBlock { AddrWidth = 4, DataWidth = 32 };
        block.Registers.Add(new RegisterDef { Offset = 16 });
        block.Registers.Add(new RegisterDef { Offset = 12 });
        Assert.Equal(8UL, AccessStimulus.Hole(block));
    }

    [Fact]
    public void ScalarDepthMetadataCannotHideAHole()
    {
        var block = new RegisterBlock { AddrWidth = 4, DataWidth = 32 };
        // MemDepth only applies to windows, even if an importer retains a stale value.
        block.Registers.Add(new RegisterDef { Offset = 8, MemDepth = 2 });
        Assert.Equal(12UL, AccessStimulus.Hole(block));
    }

    [Fact]
    public void MixedMapReadsOnlyDirectWordsAndResetsBothDomains()
    {
        var block = new RegisterBlock { AddrWidth = 8, DataWidth = 32, AutoHealth = false };
        block.ClockDomains.Add(new ClockDomainDef { Name = "aux", ResetName = "aux_rst" });
        RegisterDef Add(string name, ulong offset, RegisterKind kind = RegisterKind.Standard)
        {
            var r = new RegisterDef { Name = name, Offset = offset, Kind = kind };
            r.Fields.Add(new FieldDef { Name = "VALUE", Access = FieldAccess.Ro });
            block.Registers.Add(r);
            return r;
        }
        Add("DATA", 0x28);
        Add("EXTERNAL", 4).IsExternal = true;
        Add("ALIAS", 8).AliasOf = "DATA";
        Add("RAM", 12, RegisterKind.MemWindow);
        Add("POP", 16, RegisterKind.FifoRx);
        Add("PUSH", 20, RegisterKind.FifoTx);
        Add("STREAM", 24, RegisterKind.FifoBi);
        Add("COMMAND", 28).Fields[0].Access = FieldAccess.Wo;
        block.Registers.Add(new RegisterDef { Name = "LOCK", Offset = 0, IsLockRegister = true });
        var text = new System.Text.StringBuilder();
        AccessStimulus.Append(text, block, "rst", "1'b1", "1'b0");
        string[] operations = text.ToString().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(new[]
        {
            "// Primary-port access checks", "repeat (2) @(posedge clk);",
            "@(negedge clk);", "rst = 1'b1;", "aux_rst = 1'b1;", "repeat (6) @(posedge clk);",
            "@(negedge clk);", "rst = 1'b0;", "aux_rst = 1'b0;", "repeat (6) @(posedge clk);",
            "bus_read(8'h0, rd_val, err_flag);", "check_eq(\"ACCESS_LOCK\", err_flag, 32'd0);",
            "bus_read(8'h28, rd_val, err_flag);", "check_eq(\"ACCESS_DATA\", err_flag, 32'd0);",
            "bus_write(8'hFC, 32'h0, {4{1'b1}}, err_flag);", "check_eq(\"UNMAPPED_WRITE_ERR\", err_flag, 32'd1);"
        }, operations);
    }

    [Fact]
    public void FaultReadbackAndClearPrecedeScrubEnable()
    {
        var block = new RegisterBlock { AddrWidth = 8, DataWidth = 32, AutoHealth = true };
        foreach (var (name, offset) in new[] { ("RF_FAULT_ADDR", 8UL), ("RF_SCRUB_CTRL", 12UL), ("RF_HEALTH_FLAGS", 4UL) })
            block.Registers.Add(new RegisterDef { Name = name, Offset = offset });
        var text = new System.Text.StringBuilder();
        AccessStimulus.Append(text, block, "rst_n", "0", "1");
        // These checks distinguish a read of the address from a second read of the flag register.
        var operations = text.ToString().Split('\n', StringSplitOptions.TrimEntries)
            .SkipWhile(line => !line.StartsWith("bus_write", StringComparison.Ordinal)).Where(line => line.Length != 0);
        Assert.Equal(new[]
        {
            "bus_write(8'hFC, 32'h0, {4{1'b1}}, err_flag);", "check_eq(\"UNMAPPED_WRITE_ERR\", err_flag, 32'd1);",
            "bus_read(8'h4, rd_val, err_flag);", "check_eq(\"FAULT_RF_HEALTH_FLAGS\", err_flag, 32'd0);",
            "check_eq(\"DECODE_STICKY\", rd_val & 32'h80, 32'h80);",
            "bus_read(8'h8, rd_val, err_flag);", "check_eq(\"FAULT_RF_FAULT_ADDR\", err_flag, 32'd0);",
            "check_eq(\"DECODE_ADDR\", rd_val, 32'hFC);",
            "bus_write(8'h4, 32'h80, {4{1'b1}}, err_flag);", "check_eq(\"CLEAR_BUS_FAULT\", err_flag, 32'd0);",
            "bus_read(8'h4, rd_val, err_flag);", "check_eq(\"CLEARED_RF_HEALTH_FLAGS\", err_flag, 32'd0);",
            "check_eq(\"DECODE_CLEARED\", rd_val & 32'h80, 32'd0);",
            "bus_write(8'hC, 32'h1, {4{1'b1}}, err_flag);", "check_eq(\"SCRUB_ENABLE\", err_flag, 32'd0);",
            "bus_read(8'hC, rd_val, err_flag);", "check_eq(\"ENABLED_RF_SCRUB_CTRL\", err_flag, 32'd0);",
            "check_eq(\"SCRUB_ENABLED\", rd_val & 32'd1, 32'd1);"
        }, operations);
    }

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
