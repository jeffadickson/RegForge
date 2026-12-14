using System.Text.Json;
using System.Text.RegularExpressions;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Generators.Software;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>Small independent expectations for the bounded G95 campaign on real generators.</summary>
public sealed class CriticalGeneratorTests
{
    private static string Example(string file) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples", file));

    private static RegisterBlock Gpio()
    {
        var result = RegForgePipeline.RunFromFile(Example("03_minimal_direct.rfg"), EmitTargets.None);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        return result.Block;
    }

    private static string Normalize(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void NativePortWidthsAndByteEnables()
    {
        var block = Gpio();
        Assert.Contains("input wire [7:0] req_addr", Normalize(VerilogGenerator.GenerateRegBlock(block)));
        Assert.Contains("req_addr : in std_logic_vector(7 downto 0)", Normalize(VhdlGenerator.GenerateRegBlock(block)));
        Assert.Contains("input wire [3:0] s_axi_wstrb", Normalize(BusAdaptersGenerator.GenerateAxiToRisc(block)));
    }

    [Fact]
    public void HostWordMasksAndSchema()
    {
        var block = Gpio();
        Assert.Contains("MINIMAL_GPIO_DATA_MASK 0xFFFFFFFFU", Normalize(CHeaderGenerator.Generate(block)));
        // Include the suffix and terminator. A 64-bit mask has the same first eight digits.
        Assert.Contains("kDataMask = 0xFFFFFFFFU;", Normalize(CppHeaderGenerator.Generate(block)));
        using var map = JsonDocument.Parse(RegMapJsonGenerator.Generate(block));
        Assert.Equal("regforge.regmap.v1", map.RootElement.GetProperty("schema").GetString());
    }

    [Fact]
    public void TestbenchAndFormalAddresses()
    {
        var block = Gpio();
        // Last aligned 32-bit word in an 8-bit local byte address space.
        Assert.Contains("req_addr == 8'hFC", FormalContractGenerator.GenerateRegBlockVfc(block));
        Assert.Contains("reg [7:0] req_addr = 8'd0", Normalize(TestbenchGenerator.Generate(block)));
    }

    [Fact]
    public void HierarchyPreservesNativeAlignmentAndVariantIdentity()
    {
        var design = SocProject.Build(Example("network/bench.soc.rfg"), jobs: 1);
        Assert.False(design.HasErrors, string.Join(" ", design.Diagnostics));
        string fabric = design.Files.Single(f => f.Category == "fabric").Content;
        Assert.Contains("req_addr & 64'h3) == 0", fabric);
        Assert.Contains("req_addr & 64'h7) == 0", fabric);
        var top = design.Files.Single(f => f.Category == "wired-top").Content;
        Assert.Contains("rfv_FAST_regblock u_FAST", top);
        Assert.Contains("rfv_SLOW_regblock u_SLOW", top);
    }
}
