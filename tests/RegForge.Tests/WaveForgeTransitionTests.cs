using System.Diagnostics;
using System.Text;
using RegForge.Core;
using RegForge.Core.Generators.Rtl;
using Xunit;

namespace RegForge.Tests;

/// <summary>A real shadow register must recover by committing a retry, never by idling or reading.</summary>
public sealed class WaveForgeTransitionTests
{
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task ShadowRetryRequiresMatchingSecondWrite(bool activeHigh, int page)
    {
        // Each shadow contributes three detail channels. Word eight starts the second page.
        var source = new StringBuilder($$"""
            @regblock(name = "traced", bus = "direct", addr_width = 8, data_width = 32,
                      auto_health = false, reset = "{{(activeHigh ? "sync_high" : "async_low")}}")
            block traced {
            """);
        for (int i = 0; i <= 8; i++)
            source.AppendLine($$"""

                @reg(offset = {{4*i}}, hardening = "shadow")
                reg CFG{{i}} { field PAYLOAD [31:0] : rw = 0 }
                """);
        source.AppendLine("}");
        var result = RegForgePipeline.RunFromSource(source.ToString(), targets: EmitTargets.Verilog);
        Assert.False(result.HasErrors, string.Join("\n", result.Diagnostics));
        int index = page * 8;
        string channel = $"rf_wf_shadow_update_cfg{index}";
        string phase = $"rf_wf_shadow_phase_cfg{index}";
        string reset = activeHigh ? "rst" : "rst_n";
        var tb = new StringBuilder($$"""
            `timescale 1ns/1ps
            module probe;
                reg clk=0, reset_active=1, valid=0, wr=0;
                reg [31:0] payload=0;
                wire {{reset}} = {{(activeHigh ? "" : "~")}}reset_active;
                wire [31:0] rd;
                wire ready, reply;
                traced_regblock dut(.clk(clk), .{{reset}}({{reset}}),
                    .req_addr(8'd{{index * 4}}), .req_valid(valid), .req_write(wr),
                    .req_ready(ready), .req_wstrb(4'hF), .req_wdata(payload),
                    .resp_valid(reply), .resp_rdata(rd));

            """);
        WaveForgeTags.Open(tb, "probe");
        WaveForgeTransitions.Append(tb, result.Block, "dut", reset, activeHigh, "1");
        WaveForgeTags.Close(tb);

        // Read the encoded wire data, including the source line, after each clock
        // has settled. A different page, duplicate scope or stale event must fail.
        string[] lines = tb.ToString().ReplaceLineEndings("\n").Split('\n');
        int start = Array.FindIndex(lines, line => line.EndsWith("begin : " + channel, StringComparison.Ordinal));
        Assert.True(start >= 0);
        int checkpoint = Array.FindIndex(lines, start, line => line.Contains("`WF_CHECKPOINT(")) + 1;
        Assert.True(checkpoint > 0);
        tb.AppendLine($$"""
                task automatic tick(input bit en, input bit write_op, input [31:0] value);
                    begin
                        valid=en; wr=write_op; payload=value;
                        #5; clk=1; #1;
                        if (en && (ready !== 1 || reply !== 1)) $fatal(1,"request lost");
                        #4; clk=0;
                    end
                endtask
                task automatic event_check(input [7:0] code, input [15:0] seqno);
                    begin
                        if ({{channel}}.wf_tag[63:32] !== 32'h57470001 ||
                            {{channel}}.wf_tag[15:0] !== seqno ||
                            {{channel}}.wf_fields !== {code,8'd0,seqno,32'd16})
                            $fatal(1,"unexpected shadow event at sequence %0d", seqno);
                    end
                endtask
                initial begin
                    tick(0,0,0); tick(0,0,0); reset_active=0; tick(0,0,0);
                    tick(1,1,49); tick(1,1,66); tick(0,0,0);
                    event_check(4,1);
                    tick(1,1,87); tick(1,0,0);
                    if (rd !== 0) $fatal(1,"bad commit");
                    event_check(4,1);
                    tick(1,1,99); tick(1,1,99); tick(1,0,0);
                    if (rd !== 99) $fatal(1,"retry failed");
                    event_check(6,2);
                    if ({{channel}}.wf_tag[31:16] !== 16'd{{checkpoint}} ||
                        {{phase}}.wf_fields[63:56] !== 8'd5 || {{phase}}.wf_fields[31:0] !== 32'h00010000)
                        $fatal(1,"wrong source line or staged transition");
                    // A reset retires the pending mismatch. A later ordinary
                    // commit cannot serve as a checkpoint for that old fault.
                    tick(1,1,1); tick(1,1,2); tick(0,0,0); event_check(4,3);
                    reset_active=1; tick(0,0,0); reset_active=0;
                    tick(1,1,3); tick(1,1,3); tick(1,0,0);
                    if (rd !== 3) $fatal(1,"post-reset commit failed");
                    event_check(4,3);
                    $display("RF_SHADOW_EVENTS_PASS");
                    $finish;
                end
            endmodule
            """);

        var dir = Directory.CreateTempSubdirectory("rf-wave-shadow-");
        try
        {
            int n = 0;
            var files = new List<string>();
            foreach (var file in result.Files.Where(f => f.Category == "rtl"))
            {
                files.Add($"unit{n++}.sv");
                File.WriteAllText(Path.Combine(dir.FullName, files[^1]), file.Content);
            }
            File.WriteAllText(Path.Combine(dir.FullName, "probe.sv"), tb.ToString());
            var options = new List<string> { "-g2012", "-DWAVEFORGE_TAGS", "-s", "probe", "-o", "run.vvp" };
            if (page != 0) options.Add($"-DRF_WF_STATE_PAGE={page}");
            await Run("iverilog", [.. options, .. files, "probe.sv"]);
            Assert.Contains("RF_SHADOW_EVENTS_PASS", await Run("vvp", ["run.vvp"]));
        }
        finally { await EndianMatrix.CleanAsync(dir); }

        async Task<string> Run(string tool, string[] arguments)
        {
            var startInfo = new ProcessStartInfo(tool)
            {
                WorkingDirectory = dir.FullName, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (string arg in arguments) startInfo.ArgumentList.Add(arg);
            using var process = Process.Start(startInfo) ?? throw new IOException(tool);
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(1)); }
            catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
            string log = await stdout + await stderr;
            Assert.True(process.ExitCode == 0, log);
            return log;
        }
    }
}
