using System.Diagnostics;
using System.Text;
using RegForge.Core;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Send real RFGP frames through generated UART and register RTL, including mixed-order buses.</summary>
public sealed class EndianUartTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(32)]
    [InlineData(64)]
    public async Task WireFramesAndStrobesReachLogicalPins(int width)
    {
        var dir = Directory.CreateTempSubdirectory("rf-uart-lanes-");
        try
        {
            // Eight independent serial links run concurrently in a single simulator.
            var sv = new StringBuilder();
            for (int mode = 0; mode < 8; mode++)
            {
                bool big = (mode & 4) != 0, busBig = (mode & 2) != 0, msb0 = (mode & 1) != 0;
                string source = EndianMatrix.Source(width, big, busBig, msb0).Replace("block lanes {",
                    "@uart_debug(enable = true, clk_hz = 8_000_000, baud = 1_000_000)\nblock lanes {");
                var generated = RegForgePipeline.RunFromSource(source, targets: EmitTargets.Verilog | EmitTargets.Uart);
                Assert.False(generated.HasErrors, string.Join(" ", generated.Diagnostics));
                foreach (string unit in new[] { "regblock", "uart_bridge" })
                {
                    string name = "lanes_" + unit;
                    string rtl = generated.Files.Single(f => f.RelativePath == $"rtl/{name}.sv").Content;
                    sv.AppendLine(rtl.Replace(name, $"{name}_{mode}", StringComparison.Ordinal));
                }
                sv.AppendLine(Probe(width, mode, Transactions(width, big, busBig)));
            }
            sv.AppendLine("module probe; wire [7:0] done;");
            for (int mode = 0; mode < 8; mode++)
                sv.AppendLine($"link_{mode} u{mode}(.done(done[{mode}]));");
            sv.AppendLine("""
                initial begin wait (&done); $display("RF_UART_PASS"); $finish; end
                initial begin #1000000; $fatal(1,"UART timeout, completed links=%b",done); end
                endmodule
                """);
            File.WriteAllText(Path.Combine(dir.FullName, "links.sv"), sv.ToString());
            await Run("iverilog", "-g2012", "-s", "probe", "-o", "links.vvp", "links.sv");
            Assert.Contains("RF_UART_PASS", await Run("vvp", "links.vvp"));
        }
        finally { dir.Delete(recursive: true); }

        async Task<string> Run(string tool, params string[] arguments)
        {
            var start = new ProcessStartInfo(tool)
            {
                WorkingDirectory = dir.FullName, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (string arg in arguments) start.ArgumentList.Add(arg);
            using var child = Process.Start(start) ?? throw new IOException(tool);
            var stdout = child.StandardOutput.ReadToEndAsync();
            var stderr = child.StandardError.ReadToEndAsync();
            try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(2)); }
            catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
            string log = await stdout + await stderr;
            Assert.True(child.ExitCode == 0, $"{tool} ({width} bits): {log}");
            return log;
        }
    }

    // The host never needs the physical bus order to encode a frame. Track a
    // logical word separately and compare hardware pins after every command, so
    // equal and opposite bugs in the two serial directions cannot cancel out.
    private static string Transactions(int width, bool big, bool busBig)
    {
        int count = width / 8;
        ulong valid = ulong.MaxValue >> (64 - width);
        ulong word = 0x817263544536271AUL & valid;
        var steps = new StringBuilder();
        byte sequence = 0;
        byte[] Pack(ulong value)
        {
            var bytes = new byte[count];
            RfgpProtocol.PackWord(value, bytes, count, big);
            return bytes;
        }

        void Transfer(RfgpCommand command, byte[] request, byte[] response)
        {
            byte[] sent = RfgpProtocol.EncodeFrame(++sequence, command, request);
            byte[] expected = RfgpProtocol.EncodeFrame(sequence, command, response, isResponse: true);
            steps.AppendLine("fork begin");
            foreach (byte value in sent) steps.AppendLine($"send_byte(8'h{value:X2});");
            steps.AppendLine("end begin");
            foreach (byte value in expected) steps.AppendLine($"check_byte(8'h{value:X2});");
            steps.AppendLine("end join repeat (2*CPB) @(negedge clk);");
            steps.AppendLine($"if (pins !== {width}'h{word:X}) $fatal(1, \"%m {command} pins=%h\",pins);");
        }

        Transfer(RfgpCommand.ReadReg, [0, 0, 0, 0], [0, .. Pack(word)]);
        for (int lane = 0; lane < count; lane++)
        {
            ulong data = (~word) & valid;
            word ^= 0xFFUL << (8 * lane);
            Transfer(RfgpCommand.WriteReg, [0, 0, 0, 0, (byte)(1 << lane), .. Pack(data)], [0]);
            int physical = big == busBig ? lane : count - 1 - lane;
            steps.AppendLine($"if (strb !== {count}'h{1 << physical:X}) $fatal(1, \"%m lane {lane} strobe=%h\",strb);");
        }
        ulong mask = 0x8040F01008040F01UL & valid;
        ulong replacement = 0xF326451087BC2A49UL & valid;
        word = (word & ~mask) | (replacement & mask);
        Transfer(RfgpCommand.RmwReg, [0, 0, 0, 0, .. Pack(mask), .. Pack(replacement)], [0, .. Pack(word)]);
        // Two non-incrementing beats exercise the continuation path on the same register.
        word = 0x1256AF7C8034BDE1UL & valid;
        Transfer(RfgpCommand.BurstWrite, [0, 0, 0, 0, 2, 0, .. Pack(0), .. Pack(word)], [0]);
        Transfer(RfgpCommand.BurstRead, [0, 0, 0, 0, 2, 0], [0, .. Pack(word), .. Pack(word)]);
        return steps.ToString();
    }

    private static string Probe(int width, int mode, string transactions) => $$"""
        module link_{{mode}}(output reg done);
            localparam integer W={{width}}, CPB=8;
            reg clk=0, rst_n=0, rx=1;
            always #5 clk = ~clk;
            wire tx, valid, ready, wr, reply, err;
            wire [7:0] addr;
            wire [W-1:0] wd, rd, pins;
            wire [W/8-1:0] strb;
            lanes_uart_bridge_{{mode}} #(.CLKS_PER_BIT(CPB)) uart(
                .clk(clk),.rst_n(rst_n),.uart_rx(rx),.uart_tx(tx),.health_summary_i(64'd0),
                .req_valid(valid),.req_ready(ready),.req_write(wr),.req_addr(addr),.req_wdata(wd),.req_wstrb(strb),
                .resp_valid(reply),.resp_err(err),.resp_rdata(rd));
            lanes_regblock_{{mode}} core(
                .clk(clk),.rst_n(rst_n),.req_valid(valid),.req_ready(ready),.req_write(wr),
                .req_addr(addr),.req_wdata(wd),.req_wstrb(strb),.resp_valid(reply),.resp_err(err),.resp_rdata(rd),
                .data_low_o(pins[3:0]),.data_high_o(pins[W-1:4]));

            task automatic send_byte(input [7:0] value);
                integer k;
                begin
                    rx=0; repeat(CPB) @(negedge clk);
                    for (k=0;k<8;k=k+1) begin rx=value[k]; repeat(CPB) @(negedge clk); end
                    rx=1; repeat(CPB) @(negedge clk);
                end
            endtask
            task automatic check_byte(input [7:0] expected);
                integer k;
                reg [7:0] value;
                begin
                    @(negedge tx);
                    repeat(CPB+CPB/2) @(negedge clk);
                    for (k=0;k<8;k=k+1) begin value[k]=tx; repeat(CPB) @(negedge clk); end
                    if (tx !== 1 || value !== expected)
                        $fatal(1,"%m frame byte=%h expected=%h stop=%b",value,expected,tx);
                end
            endtask
            initial begin
                done=0; repeat(5) @(negedge clk); rst_n=1; repeat(4) @(negedge clk);
                {{transactions}}
                done=1;
            end
        endmodule
        """;
}
