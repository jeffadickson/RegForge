using System.Buffers.Binary;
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
    [InlineData(8, 8)]
    [InlineData(16, 8)]
    [InlineData(24, 8)]
    [InlineData(32, 8)]
    [InlineData(64, 8)]
    [InlineData(24, 32)]
    public async Task WireFramesAndStrobesReachLogicalPins(int width, int addressWidth)
    {
        var dir = Directory.CreateTempSubdirectory("rf-uart-lanes-");
        // For the 24-bit block the next register is four bytes away. A
        // payload-byte-based preflight would incorrectly allow a wrapped beat.
        uint stride = width == 24 ? 4U : (uint)width / 8;
        uint last = (uint)((1UL << addressWidth) - stride);
        try
        {
            // Eight independent serial links run concurrently in a single simulator.
            var sv = new StringBuilder();
            for (int mode = 0; mode < 8; mode++)
            {
                bool big = (mode & 4) != 0, busBig = (mode & 2) != 0, msb0 = (mode & 1) != 0;
                string source = EndianMatrix.Source(width, big, busBig, msb0).Replace("block lanes {",
                    "@uart_debug(enable = true, clk_hz = 8_000_000, baud = 1_000_000)\nblock lanes {")
                    .Replace("addr_width = 8", $"addr_width = {addressWidth}", StringComparison.Ordinal);
                source = source.Insert(source.LastIndexOf('}'), $$"""
                        @reg(offset = 0x{{last - stride:X}})
                        reg PREVIOUS {
                            field VALUE [0:0] : rw = 0, hw = r
                        }
                        @reg(offset = 0x{{last:X}})
                        reg TAIL {
                            field VALUE [0:0] : rw = 0, hw = r
                        }

                    """);
                var generated = RegForgePipeline.RunFromSource(source, targets: EmitTargets.Verilog | EmitTargets.Uart);
                Assert.False(generated.HasErrors, string.Join(" ", generated.Diagnostics));
                foreach (string unit in new[] { "regblock", "uart_bridge" })
                {
                    string name = "lanes_" + unit;
                    string rtl = generated.Files.Single(f => f.RelativePath == $"rtl/{name}.sv").Content;
                    sv.AppendLine(rtl.Replace(name, $"{name}_{mode}", StringComparison.Ordinal));
                }
                sv.AppendLine(Probe(width, addressWidth, mode, Transactions(width, big, busBig, msb0, last, stride)));
            }
            sv.AppendLine("module probe; wire [7:0] done;");
            for (int mode = 0; mode < 8; mode++)
                sv.AppendLine($"link_{mode} u{mode}(.done(done[{mode}]));");
            sv.AppendLine("""
                initial begin wait (&done); $display("RF_UART_PASS"); $finish; end
                initial begin #2000000; $fatal(1,"UART timeout, completed links=%b",done); end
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
    private static string Transactions(int width, bool big, bool busBig, bool msb0, uint last, uint stride)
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

        void Transfer(RfgpCommand command, byte[] request, byte[] response, byte flags = RfgpProtocol.ProtoVer)
        {
            byte[] sent = RfgpProtocol.EncodeFrame(++sequence, command, request);
            // Keep the CRC valid so a rejection proves the command checks ran.
            sent[2] = flags;
            ushort crc = RfgpProtocol.ComputeCrc16(sent.AsSpan(2, sent.Length - 4));
            sent[^2] = (byte)(crc >> 8);
            sent[^1] = (byte)crc;
            byte[] expected = RfgpProtocol.EncodeFrame(sequence, command, response, isResponse: true);
            steps.AppendLine("fork begin");
            foreach (byte value in sent) steps.AppendLine($"send_byte(8'h{value:X2});");
            steps.AppendLine("end begin");
            foreach (byte value in expected) steps.AppendLine($"check_byte(8'h{value:X2});");
            steps.AppendLine("end join repeat (2*CPB) @(negedge clk);");
            steps.AppendLine($"if (pins !== {width}'h{word:X}) $fatal(1, \"%m {command} pins=%h\",pins);");
        }

        // The UART must reject these without even issuing a read: a read
        // could itself have side effects despite leaving DATA unchanged.
        steps.AppendLine("rejecting=1;");
        byte[] write = [0, 0, 0, 0, 0xFF, .. Pack(~word & valid)];
        const byte badCmd = (byte)RfgpStatus.ErrBadCmd, badLen = (byte)RfgpStatus.ErrBadLen;
        Transfer(RfgpCommand.WriteReg, write, [badCmd], 0x81);
        Transfer(RfgpCommand.WriteReg, write, [badCmd], 0x02);
        Transfer(RfgpCommand.WriteReg, write[..^1], [badLen]);
        Transfer(RfgpCommand.WriteReg, [.. write, 0], [badLen]);
        Transfer(RfgpCommand.Ping, [0], [badLen]);
        Transfer(RfgpCommand.Health, [0], [badLen]);
        Transfer(RfgpCommand.RmwReg, [0, 0, 0, 0, .. Pack(valid)], [badLen]);
        Transfer(RfgpCommand.BurstRead, [0, 0, 0, 0, 0, 0], [badLen]);
        Transfer(RfgpCommand.BurstWrite, [0, 0, 0, 0, 2, 0, .. Pack(0)], [badLen]);
        // A complete nested packet after an oversized header is payload, even
        // when there would be enough time to return an early error and resync.
        byte[] nested = RfgpProtocol.EncodeFrame(99, RfgpCommand.WriteReg, write);
        Transfer(RfgpCommand.WriteReg, [.. new byte[73], .. nested], [badLen]);

        static byte[] Address(uint value)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            return bytes;
        }

        const byte busFault = (byte)RfgpStatus.ErrBusFault;
        if ((ulong)last + stride <= uint.MaxValue)
        {
            // The first out-of-range address aliases DATA if it is truncated.
            byte[] outside = Address(last + stride);
            Transfer(RfgpCommand.ReadReg, outside, [busFault]);
            Transfer(RfgpCommand.WriteReg, [.. outside, .. write[4..]], [busFault]);
            Transfer(RfgpCommand.RmwReg, [.. outside, .. Pack(valid), .. Pack(0)], [busFault]);
            Transfer(RfgpCommand.BurstRead, [.. outside, 2, 0], [busFault]);
            Transfer(RfgpCommand.BurstWrite, [.. outside, 2, 0, .. Pack(0), .. Pack(0)], [busFault]);
        }
        // The first beat itself is valid. Reject the complete burst before
        // accessing it, even when the carry is above the 32-bit wire address.
        Transfer(RfgpCommand.BurstRead, [.. Address(last), 2, 1], [busFault]);
        Transfer(RfgpCommand.BurstWrite, [.. Address(last), 2, 1, .. Pack(valid), .. Pack(0)], [busFault]);
        steps.AppendLine("rejecting=0;");
        // Positive controls on the boundary catch over-conservative rejection.
        Transfer(RfgpCommand.BurstRead, [.. Address(last), 2, 0], [0, .. Pack(0), .. Pack(0)]);
        ulong tailValue = msb0 ? 1UL << (width - 1) : 1UL;
        Transfer(RfgpCommand.BurstWrite, [.. Address(last - stride), 2, 1, .. Pack(0), .. Pack(valid)], [0]);
        Transfer(RfgpCommand.BurstRead, [.. Address(last - stride), 2, 1], [0, .. Pack(0), .. Pack(tailValue)]);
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

    private static string Probe(int width, int addressWidth, int mode, string transactions) => $$"""
        module link_{{mode}}(output reg done);
            localparam integer W={{width}}, CPB=8;
            reg clk=0, rst_n=0, rx=1, rejecting=0;
            always #5 clk = ~clk;
            wire tx, valid, ready, wr, reply, err;
            always @(posedge clk) if (rejecting && valid !== 1'b0)
                $fatal(1,"%m rejected command issued a bus operation");
            wire [{{addressWidth - 1}}:0] addr;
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
