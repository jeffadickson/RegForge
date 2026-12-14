using System.Diagnostics;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Drive real bus handshakes against generated RTL with independent expected outcomes.</summary>
public sealed class RegisterViewRtlTests
{
    [Theory]
    [InlineData("aliases")]
    [InlineData("gated")]
    [InlineData("indexed")]
    public async Task CheckAddressViews(string fixture)
    {
        string source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            $"../../../../../examples/relationships/{fixture}.rfg"));
        var result = RegForgePipeline.RunFromFile(source, targets: EmitTargets.Verilog);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        var dir = Directory.CreateTempSubdirectory("rf-views-");
        try
        {
            var inputs = new List<string>();
            foreach (var file in result.Files.Where(f => f.Category == "rtl"))
            {
                string name = $"unit{inputs.Count}.sv";
                File.WriteAllText(Path.Combine(dir.FullName, name), file.Content);
                inputs.Add(name);
            }
            File.WriteAllText(Path.Combine(dir.FullName, "probe.sv"), Probe(result.Block.Name, fixture));
            await Run("iverilog", ["-g2012", "-s", "probe", "-o", "test.vvp", .. inputs, "probe.sv"]);
            Assert.Contains("PASS", await Run("vvp", ["test.vvp"]));

            async Task<string> Run(string tool, string[] args)
            {
                var start = new ProcessStartInfo(tool) { UseShellExecute = false, WorkingDirectory = dir.FullName,
                    RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (string arg in args) start.ArgumentList.Add(arg);
                using var process = Process.Start(start) ?? throw new IOException($"Cannot start {tool}.");
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60)); }
                catch (TimeoutException) { process.Kill(entireProcessTree: true); throw; }
                string log = await stdout + await stderr;
                Assert.True(process.ExitCode == 0, log);
                return log;
            }
        }
        finally { dir.Delete(recursive: true); }
    }

    private static string Probe(string block, string fixture)
    {
        string vectors = fixture switch
        {
            "aliases" => """
                tx(1,0,'hA5,15,0); tx(1,8,'hAB01,15,0); tx(0,4,'hAB01,0,0);
                tx(1,4,0,15,1); tx(0,8,'hAB01,0,0);
                tx(1,0,'hA5,15,0); tx(1,4,0,1,0); tx(0,8,'hAB00,0,0);
                tx(1,16,55,15,0); tx(1,12,55,15,0); tx(0,16,55,0,0);
                tx(1,12,23,15,0); tx(0,16,55,0,0); tx(1,12,23,15,0); tx(0,12,55,0,0);
                // Initial set, then alias clear and a fresh event on the same clock.
                events=7; tx(1,28,0,15,0); events=0; tx(0,24,7,0,0);
                events=2; tx(1,28,3,15,0); events=0; tx(0,24,6,0,0);
                tx(1,24,6,15,0); tx(0,28,0,0,0);
                """,
            "gated" => """
                tx(0,4,0,0,1); tx(1,8,99,15,1);
                tx(1,0,'h20,15,0); tx(0,4,0,0,0); tx(1,8,5,15,0);
                tx(1,0,'h10,15,0); tx(1,4,99,15,1); tx(0,8,5,0,0);
                tx(1,0,0,15,0); tx(0,8,0,0,1);
                tx(1,0,'h60,15,0); tx(1,4,12,15,0); tx(0,8,12,0,0);
                """,
            _ => """
                tx(1,4,11,15,0); tx(0,32,11,0,0);
                tx(1,0,'h10,15,0); tx(1,4,22,15,0); tx(0,40,22,0,0);
                tx(1,0,'h20,15,0); tx(1,48,'hCAFE,15,0); tx(0,4,'hCAFE,0,0);
                tx(1,4,9,1,0); tx(0,48,'hCA09,0,0);
                tx(1,0,'h30,15,0); tx(1,4,42,15,1); tx(0,4,0,0,1);
                tx(0,32,11,0,0); tx(0,40,22,0,0); tx(0,48,'hCA09,0,0);
                """
        };
        return $$"""
            `timescale 1ns/1ps
            module probe;
              reg clk=0, rst_n=0, valid=0, wr=0;
              reg [7:0] addr=0;
              reg [31:0] data=0;
              reg [3:0] strobe=0, events=0;
              wire [31:0] value;
              wire ready, reply, err;
              always #5 clk = ~clk;
              {{block}}_regblock dut(.clk(clk),.rst_n(rst_n),.req_valid(valid),.req_ready(ready),
                  .req_write(wr),.req_addr(addr),.req_wdata(data),.req_wstrb(strobe),
                  .resp_valid(reply),.resp_err(err),.resp_rdata(value){{(fixture == "aliases" ? ",.pending_event_bits_set_i(events)" : "")}});
              task automatic tx(input bit w, input [7:0] a, input [31:0] d, input [3:0] s, input bit bad);
                begin
                  @(negedge clk); valid=1; wr=w; addr=a; data=d; strobe=s;
                  @(posedge clk); if (ready !== 1'b1) $fatal(1, "stall");
                  @(negedge clk); valid=0;
                  if (reply !== 1'b1 || err !== bad || (!w && value !== d))
                    $fatal(1,"address %h write %b expected %h error %b observed %h error %b",a,w,d,bad,value,err);
                end
              endtask
              initial begin
                repeat (4) @(negedge clk); rst_n=1;
                {{vectors}}
                $display("PASS"); $finish;
              end
            endmodule
            """;
    }
}
