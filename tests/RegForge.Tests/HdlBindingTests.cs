using System.Text.RegularExpressions;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check the common direct-bus ABI of wrappers. Native HDL simulation is a separate test.</summary>
public sealed class HdlBindingTests
{
    [Fact]
    public void FourBlackBoxesBindTheReferenceDut()
    {
        string file = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../examples/03_minimal_direct.rfg"));
        var result = RegForgePipeline.RunFromFile(file, EmitTargets.Chisel | EmitTargets.SpinalHdl |
            EmitTargets.Amaranth | EmitTargets.Clash | EmitTargets.Verilog | EmitTargets.Vhdl);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        string Image(string suffix) => Regex.Replace(result.Files.Single(x =>
            x.RelativePath.EndsWith(suffix, StringComparison.Ordinal)).Content, @"\s+", " ");
        var chisel = Image("_chisel.scala");
        var spinal = Image("_spinal.scala");
        var amaranth = Image("_amaranth.py");
        var clash = Image("RegBlock.hs");
        Assert.Contains("desiredName: String = \"minimal_gpio_regblock\"", chisel);
        Assert.Contains("setBlackBoxName(\"minimal_gpio_regblock\")", spinal);
        Assert.Contains("\"minimal_gpio_regblock\",", amaranth);
        Assert.Contains("minimal_gpio_regblock ~GENSYM", clash);
        Assert.Contains("type RegAddr = BitVector 8", clash);
        Assert.Contains("type RegData = BitVector 32", clash);
        Assert.Contains("type RegStrb = BitVector 4", clash);
        string[] names = ["req_valid", "req_write", "req_addr", "req_wdata", "req_wstrb",
            "resp_valid", "resp_rdata", "resp_err", "req_ready"];
        int[] widths = [1, 1, 8, 32, 4, 1, 32, 1, 1];
        for (int index = 0; index < names.Length; index++)
        {
            bool input = index < 5;
            int bits = widths[index];
            string name = names[index], signal = bits == 1 ? "Signal()" : $"Signal({bits})";
            string chiselType = bits == 1 ? "Bool()" : $"UInt({bits}.W)";
            string spinalType = bits == 1 ? "Bool()" : index == 2 ? "UInt(8 bits)" : $"Bits({bits} bits)";
            Assert.Contains($"val {name} = {(input ? "Input" : "Output")}({chiselType})", chisel);
            Assert.Contains($"val {name} = {(input ? "in" : "out")} {spinalType}", spinal);
            Assert.Contains($"self.{name} = {signal}", amaranth);
            Assert.Contains($"{(input ? "i" : "o")}_{name}=self.{name}", amaranth);
            // Clash has no ready result. Its primitive targets the always-ready register block.
            string mapping = index == 8 ? "" : input ? $"~ARG[{index + 2}]" : $"~RESULT[{index - 5}]";
            Assert.Contains($".{name}({mapping})", clash);
        }
    }
}
