using System.Text;
using System.Text.RegularExpressions;
using RegForge.Cameo;
using RegForge.Core;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check WaveForge's event inventory separately from hits recorded by the generated SV sampler.</summary>
public sealed class RegisterCoverageTests
{
    private static RegisterBlock Fixture(bool uart)
    {
        var block = new RegisterBlock
        {
            Name = "sample", AddrWidth = 8, DataWidth = 24, AutoHealth = false,
            Endian = Endianness.Big, BusEndian = Endianness.Little,
            Reset = uart ? ResetStyle.SyncHigh : ResetStyle.AsyncLow
        };
        block.UartDebug.Enabled = uart;
        // Deliberately not declared in address order. A 24-bit word has a
        // four-byte address stride but only three physical strobe lanes.
        block.Registers.Add(new() { Name = "BUFFER", Offset = 16, Width = 24, Kind = RegisterKind.MemWindow, MemDepth = 3 });
        foreach (var (name, offset, access) in new[]
            { ("STATUS", 4UL, FieldAccess.Ro), ("CTRL", 0UL, FieldAccess.Rw), ("KICK", 8UL, FieldAccess.W1p) })
        {
            var word = new RegisterDef { Name = name, Offset = offset, Width = 24 };
            word.Fields.Add(new() { Name = "F", Access = access, Lsb = 0, Msb = 0 });
            block.Registers.Add(word);
        }
        return block;
    }

    [Fact]
    public void ExpectedBinsMatchSiteIdsAndRespectRegisterPermissions()
    {
        var block = Fixture(false);
        block.Registers.Add(new RegisterDef
        {
            Name = "LONG_REGISTER_NAME_REQUIRING_MORE_THAN_THIRTY_TWO_BYTES", Offset = 32, Width = 24,
            Fields = { new FieldDef { Name = "BIT", Access = FieldAccess.Ro } }
        });
        string text = RegisterCoverageGenerator.Generate(block);
        string manifest = RegisterCoverageGenerator.GenerateManifest(block);
        Assert.EndsWith("`endif" + Environment.NewLine + manifest, text);
        var entries = manifest.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(new[]
        {
            "// RF_WF_BIN 1 READ_ERR", "// RF_WF_BIN 2 WRITE_ERR",
            "// RF_WF_BIN 3 WSTRB 0", "// RF_WF_BIN 4 WSTRB 1", "// RF_WF_BIN 5 WSTRB 2",
            "// RF_WF_BIN 100 READ_OK CTRL", "// RF_WF_BIN 101 WRITE_OK CTRL",
            "// RF_WF_BIN 102 READ_OK STATUS", "// RF_WF_BIN 105 WRITE_OK KICK",
            "// RF_WF_BIN 106 READ_OK BUFFER", "// RF_WF_BIN 107 WRITE_OK BUFFER",
            "// RF_WF_BIN 108 READ_OK LONG_REGISTER_NAME_REQUIRING_MORE_THAN_THIRTY_TWO_BYTES"
        }, entries);
        var hits = Regex.Matches(text, """`WF_COVER\(1, ([0-9]+), "([A-Za-z0-9_ ]{1,32})"\);""");
        Assert.Equal(entries.Length, hits.Count);
        foreach (var hit in hits.Cast<Match>())
        {
            string entry = Assert.Single(entries, line => line.StartsWith($"// RF_WF_BIN {hit.Groups[1].Value} ", StringComparison.Ordinal));
            Assert.Contains(hit.Groups[2].Value, entry);
        }
        Assert.Equal(hits.Count, hits.Cast<Match>().Select(hit => hit.Groups[1].Value).Distinct().Count());
        block.Registers.Reverse();
        Assert.Equal(text, RegisterCoverageGenerator.Generate(block));
    }

    [Theory]
    [InlineData("01_spacecraft_telemetry.rfg", "FLIGHT_CTRL", "reg FLIGHT_CTRL {")]
    [InlineData("11_cameo_script_phased_array.cameo", "ARRAY_CTRL", "rf.reg(\"ARRAY_CTRL\",")]
    [InlineData("11_cameo_script_phased_array.cameo", "CH0_PHASE_GAIN", "rf.reg(\"PHASE_GAIN\",")]
    [InlineData("11_cameo_script_phased_array.cameo", "RF_TX_LOCK", "rf.lock(\"RF_TX_LOCK\",")]
    [InlineData("11_cameo_script_phased_array.cameo", "BEAM_WEIGHT_LUT", "rf.mem_window(\"BEAM_WEIGHT_LUT\",")]
    public void RegisterBinsPointToTheirDeclarationInTheExample(string file, string name, string declaration)
    {
        string path = Path.Combine(WaveForgeTests.Root, "examples", file);
        var result = CameoRegScriptHost.RunFromFile(path, EmitTargets.None);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        // Locate the declaration independently, including a cloned group member
        // whose declaration and instantiation are on different source lines.
        var lines = File.ReadAllLines(path);
        int line = Array.FindIndex(lines, s => s.TrimStart().StartsWith(declaration, StringComparison.Ordinal)) + 1;
        Assert.True(line > 0);
        var word = Assert.Single(result.Block.Registers, r => r.Name == name);
        Assert.Equal(line, word.Span?.Line);
        string manifest = RegisterCoverageGenerator.GenerateManifest(result.Block);
        string[] entries = manifest.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        foreach (string direction in new[] { "READ_OK", "WRITE_OK" })
        {
            string entry = Assert.Single(entries, s => s.EndsWith($" {direction} {name}", StringComparison.Ordinal));
            string id = entry.Split(' ')[2];
            Assert.Contains($"// RF_WF_SOURCE {id} {file}:{line}", entries);
        }
        Assert.DoesNotContain(path, manifest);
    }

    [Fact]
    public void SourceCommentsStayPortableAndDoNotGuessUnresolvedLocations()
    {
        var block = Fixture(false);
        var word = block.Registers.Single(r => r.Name == "CTRL");
        word.Span = new SourceSpan(@"Z:\different checkout\tile #3.rfg", 27, 9);
        string expected = RegisterCoverageGenerator.GenerateManifest(block);
        Assert.Contains("// RF_WF_SOURCE 100 tile%20%233.rfg:27", expected);
        Assert.Contains("// RF_WF_SOURCE 101 tile%20%233.rfg:27", expected);
        word.Span = new SourceSpan("/other/place/tile #3.rfg", 27, 1);
        Assert.Equal(expected, RegisterCoverageGenerator.GenerateManifest(block));
        word.Span = new SourceSpan("<input>", 27, 1);
        Assert.DoesNotContain("RF_WF_SOURCE", RegisterCoverageGenerator.GenerateManifest(block));
        word.Span = new SourceSpan("missing.cameo", 0, 1);
        Assert.DoesNotContain("RF_WF_SOURCE", RegisterCoverageGenerator.GenerateManifest(block));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcceptedWordsUseTheirOwnResponseAndEveryConcurrentLane(bool uart)
    {
        var block = Fixture(uart);
        string coverage = RegisterCoverageGenerator.Generate(block);
        string core = uart ? "u_top.u_regblock" : "u_dut";
        string instance = uart ? "dual u_top();" : "endpoint u_dut();";
        string reset = uart ? "rst" : "rst_n";
        // Observe the real WaveForge payloads rather than substituting print
        // macros. A simultaneous write and two lanes must use three channels.
        var preamble = new StringBuilder();
        WaveForgeTags.Open(preamble, "probe");
        string watchers = string.Join(Environment.NewLine,
            new[] { "rf_word_cov", "rf_word_cov.lane_0", "rf_word_cov.lane_1", "rf_word_cov.lane_2" }
                .Select(scope => $$"""
                    always @({{scope}}.wf_tag) begin
                        if ({{scope}}.wf_tag !== 64'd0) begin
                            if ({{scope}}.wf_tag[63:32] !== 32'h57470001 ||
                                {{scope}}.wf_fields[63:48] !== 16'h0400 ||
                                {{scope}}.wf_fields[47:32] !== {{scope}}.wf_tag[15:0])
                                $fatal(1,"invalid coverage metadata");
                            $display("HIT %0d %0d",cycle,{{scope}}.wf_fields[31:0]);
                        end
                    end
                    """));
        string source = $$"""
            `timescale 1ns/1ps
            `define WAVEFORGE_TAGS
            module endpoint;
                reg req_valid, req_ready, req_write, resp_valid, resp_err;
                reg [7:0] req_addr;
                reg [2:0] req_wstrb;
            endmodule
            module dual;
                endpoint u_regblock();
            endmodule
            module probe;
                reg clk=0, {{reset}}={{(uart ? 1 : 0)}};
                integer cycle=0;
                {{instance}}
            {{preamble}}
            {{coverage}}
            {{watchers}}
                task automatic beat(input valid, ready, wr, input [7:0] addr, input [2:0] strb, input response, err);
                    begin
                        cycle=cycle+1;
                        {{core}}.req_valid=valid;
                        {{core}}.req_ready=ready;
                        {{core}}.req_write=wr;
                        {{core}}.req_addr=addr;
                        {{core}}.req_wstrb=strb;
                        #2; clk=1;
                        {{core}}.resp_valid <= response;
                        {{core}}.resp_err <= err;
                        // Remove or change the request before observing the reply.
                        #1; {{core}}.req_addr=8'h04; {{core}}.req_wstrb=3'b010;
                        {{core}}.req_valid=0; {{core}}.req_write=~wr;
                        #4; clk=0; #3;
                    end
                endtask
                initial begin
                    beat(1,1,0,0,7,1,0); // reset
                    {{reset}}={{(uart ? 0 : 1)}};
                    beat(0,1,0,0,7,1,0); // no request
                    beat(1,0,1,0,7,1,0); // not accepted
                    beat(1,1,0,0,7,0,0); // no response
                    beat(1,1,0,0,7,1,0);
                    beat(1,1,1,0,5,1,0); // physical lanes 0 and 2
                    beat(1,1,1,0,7,1,1); // error, no write or lane hits
                    beat(1,1,0,252,7,1,1);
                    beat(1,1,0,4,7,1,0);
                    beat(1,1,1,8,2,1,0);
                    beat(1,1,0,24,7,1,0); // last word of BUFFER
                    beat(1,1,0,17,7,1,0); // misaligned
                    beat(1,1,0,28,7,1,0); // beyond BUFFER
                    beat(1,1,0,0,7,1,1'bx);
                    beat(1,1,1'bx,0,7,1,0);
                    beat(1,1,1,0,0,1,0); // accepted, no lanes enabled
                    beat(1,1,0,0,7,1,0);
                    $finish;
                end
            endmodule
            """;
        var dir = Directory.CreateTempSubdirectory("rf-wave-cov-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "probe.sv"), source);
            string compiler = await WaveForgeTests.Run(dir, "iverilog", "-g2012", "-Wall", "-s", "probe", "-o", "probe.vvp", "probe.sv");
            Assert.DoesNotContain("warning:", compiler, StringComparison.OrdinalIgnoreCase);
            string trace = await WaveForgeTests.Run(dir, "vvp", "probe.vvp");
            var actual = trace.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Where(s => s.StartsWith("HIT ", StringComparison.Ordinal));
            string[] expected = ["HIT 5 100", "HIT 6 101", "HIT 6 3", "HIT 6 5", "HIT 7 2", "HIT 8 1",
                "HIT 9 102", "HIT 10 105", "HIT 10 4", "HIT 11 106", "HIT 16 101", "HIT 17 100"];
            // Concurrent channels have no prescribed scheduler order.
            Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
        }
        finally { await EndianMatrix.CleanAsync(dir); }
    }
}
