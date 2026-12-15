using System.Diagnostics;
using System.Text;
using RegForge.Core;
using Xunit;

namespace RegForge.Tests;

/// <summary>Drive the native request bus and observe both the physical pins and software response.</summary>
public sealed class EndianRtlTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(32)]
    [InlineData(64)]
    public async Task EveryByteEnableSubset(int width)
    {
        var dir = Directory.CreateTempSubdirectory("rf-lanes-");
        try
        {
            // All eight cores run in lockstep. Rename only the generated design unit
            // to keep the same source and port names as the other matrix tests.
            var sv = new StringBuilder();
            var vhd = new StringBuilder();
            for (int i = 0; i < 8; i++)
            {
                var result = RegForgePipeline.RunFromSource(
                    EndianMatrix.Source(width, (i & 4) != 0, (i & 2) != 0, (i & 1) != 0),
                    targets: EmitTargets.Verilog | EmitTargets.Vhdl);
                Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
                string Unit(string category) => result.Files.Single(f => f.Category == category)
                    .Content.Replace("lanes_regblock", $"lanes_{i}", StringComparison.Ordinal);
                sv.AppendLine(Unit("rtl"));
                vhd.AppendLine(Unit("vhdl"));
            }
            var vectors = Transactions(width).ToArray();
            File.WriteAllText(Path.Combine(dir.FullName, "lanes.sv"), sv.AppendLine(SystemVerilog(width, vectors)).ToString());
            File.WriteAllText(Path.Combine(dir.FullName, "lanes.vhd"), vhd.AppendLine(Vhdl(width, vectors)).ToString());
            await Run("iverilog", "-g2012", "-s", "probe", "-o", "lanes.vvp", "lanes.sv");
            Assert.Contains("RF_LANES_PASS", await Run("vvp", "lanes.vvp"));
            await Run("ghdl", "-a", "--std=08", "lanes.vhd");
            Assert.Contains("RF_LANES_PASS", await Run("ghdl", "--elab-run", "--std=08", "probe", "--assert-level=error"));
        }
        finally { await EndianMatrix.CleanAsync(dir); }

        async Task<string> Run(string tool, params string[] arguments)
        {
            bool wsl = OperatingSystem.IsWindows() && tool == "ghdl" &&
                !(Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
                    .Any(p => File.Exists(Path.Combine(p, "ghdl.exe")));
            var start = new ProcessStartInfo(wsl ? "wsl.exe" : tool)
            {
                WorkingDirectory = dir.FullName, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            if (wsl)
                foreach (string arg in new[] { "-d", "Ubuntu-24.04", "--exec", tool }) start.ArgumentList.Add(arg);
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

    private sealed record Vector(bool Write, string Data, string Strobes, string Pins, string Readback);

    // The oracle stores bytes at increasing addresses. Endian controls how physical
    // bits map to addresses; bus_endian separately maps addresses to data/strobe
    // lanes. Bit numbering changes only the source spelling, never the pin values.
    private static IEnumerable<Vector> Transactions(int width)
    {
        int bytes = width / 8;
        byte[] reset = [0x1A, 0x27, 0x36, 0x45, 0x54, 0x63, 0x72, 0x81];
        var memory = new byte[8][];
        for (int i = 0; i < 8; i++)
        {
            memory[i] = reset[..bytes];
            if ((i & 4) != 0) Array.Reverse(memory[i]);
        }
        string Hex(bool bus)
        {
            var result = new StringBuilder();
            // Pack mode zero in the least significant bits for HDL slicing.
            for (int i = 7; i >= 0; i--)
            {
                var value = memory[i].ToArray();
                if ((i & (bus ? 2 : 4)) == 0) Array.Reverse(value);
                result.Append(Convert.ToHexString(value));
            }
            return result.ToString();
        }

        var data = new byte[bytes];
        Vector Read() => new(false, new string('0', width / 4), new string('0', bytes), Hex(false), Hex(true));
        yield return Read();
        for (int mask = 0; mask < 1 << bytes; mask++)
        {
            for (int lane = 0; lane < bytes; lane++)
            {
                data[lane] = unchecked((byte)(0xD3 + 37 * lane + 13 * mask));
                if ((mask & (1 << lane)) == 0) continue;
                for (int i = 0; i < 8; i++)
                    memory[i][(i & 2) == 0 ? lane : bytes - 1 - lane] = data[lane];
            }
            yield return new(true, Convert.ToHexString(data.Reverse().ToArray()),
                Convert.ToString(mask, 2).PadLeft(bytes, '0'), Hex(false), Hex(true));
            yield return Read();
        }
    }

    private static string SystemVerilog(int w, Vector[] vectors)
    {
        var instances = new StringBuilder();
        for (int i = 0; i < 8; i++)
            instances.AppendLine($$"""
                lanes_{{i}} u{{i}}(.clk(clk),.rst_n(rst_n),.req_valid(valid),.req_ready(ready[{{i}}]),
                    .req_write(wr),.req_addr(8'h00),.req_wdata(data),.req_wstrb(strb),
                    .resp_valid(reply[{{i}}]),.resp_err(err[{{i}}]),.resp_rdata(rd[{{i*w}} +: W]),
                    .data_low_o(pins[{{i*w}} +: 4]),.data_high_o(pins[{{i*w+4}} +: W-4]));
                """);
        string calls = string.Join("\n", vectors.Select(v =>
            $"tx({(v.Write ? 1 : 0)}, {w}'h{v.Data}, {w/8}'b{v.Strobes}, {8*w}'h{v.Pins}, {8*w}'h{v.Readback});"));
        return $$"""
            module probe;
                localparam W={{w}};
                reg clk=0, rst_n=0, valid=0, wr=0;
                reg [W-1:0] data=0;
                reg [W/8-1:0] strb=0;
                wire [7:0] ready, reply, err;
                wire [8*W-1:0] rd, pins;
                {{instances}}
                task automatic tx(input bit write_op, input [W-1:0] d, input [W/8-1:0] s,
                                  input [8*W-1:0] expected_pins, expected_read);
                    integer i;
                    begin
                        valid=1; wr=write_op; data=d; strb=s;
                        #2;
                        if (ready !== 8'hff) $fatal(1,"request stalled");
                        clk=1;
                        #2;
                        for (i=0; i<8; i=i+1)
                            if (reply[i] !== 1 || err[i] !== 0 ||
                                pins[i*W +: W] !== expected_pins[i*W +: W] ||
                                (!wr && rd[i*W +: W] !== expected_read[i*W +: W]))
                                $fatal(1,"mode=%03b write=%b strb=%b pins=%h expected=%h rd=%h expected=%h",
                                    i[2:0],wr,s,pins[i*W +: W],expected_pins[i*W +: W],
                                    rd[i*W +: W],expected_read[i*W +: W]);
                        clk=0;
                    end
                endtask
                initial begin
                    #2; clk=1; #2; clk=0; rst_n=1;
                    {{calls}}
                    $display("RF_LANES_PASS");
                    $finish;
                end
            endmodule
            """;
    }

    private static string Vhdl(int w, Vector[] vectors)
    {
        var instances = new StringBuilder();
        for (int i = 0; i < 8; i++)
            instances.AppendLine($$"""
                u{{i}}: entity work.lanes_{{i}} port map (
                    clk=>clk, rst_n=>rst_n, req_valid=>valid, req_ready=>ready({{i}}),
                    req_write=>wr, req_addr=>x"00", req_wdata=>data, req_wstrb=>strb,
                    resp_valid=>reply({{i}}), resp_err=>err({{i}}), resp_rdata=>rd({{(i+1)*w-1}} downto {{i*w}}),
                    irq_o=>open, irq_fault_o=>open, data_low_o=>pins({{i*w+3}} downto {{i*w}}),
                    data_high_o=>pins({{(i+1)*w-1}} downto {{i*w+4}}));
                """);
        string calls = string.Join("\n", vectors.Select(v =>
            $"tx('{(v.Write ? 1 : 0)}', x\"{v.Data}\", \"{v.Strobes}\", x\"{v.Pins}\", x\"{v.Readback}\");"));
        return $$"""
            library ieee;
            use ieee.std_logic_1164.all;
            entity probe is end entity;
            architecture test of probe is
                constant W : positive := {{w}};
                subtype aggregate_word is std_logic_vector(8*W-1 downto 0);
                signal clk, rst_n, valid, wr : std_logic := '0';
                signal data : std_logic_vector(W-1 downto 0) := (others=>'0');
                signal strb : std_logic_vector(W/8-1 downto 0) := (others=>'0');
                signal ready, reply, err : std_logic_vector(7 downto 0);
                signal rd, pins : aggregate_word;
            begin
                {{instances}}
                process
                    procedure tx(write_op : std_logic; d, s : std_logic_vector; expected_pins, expected_read : aggregate_word) is
                    begin
                        valid<='1'; wr<=write_op; data<=d; strb<=s;
                        wait for 2 ns;
                        assert ready=x"FF" report "request stalled" severity failure;
                        clk<='1';
                        wait for 2 ns;
                        for i in 0 to 7 loop
                            assert reply(i)='1' and err(i)='0' and
                                   pins((i+1)*W-1 downto i*W)=expected_pins((i+1)*W-1 downto i*W) and
                                   (wr='1' or rd((i+1)*W-1 downto i*W)=expected_read((i+1)*W-1 downto i*W))
                                report "mode=" & integer'image(i) & " write=" & std_logic'image(wr) & " strobe=" &
                                    to_string(strb) & " pins=" & to_hstring(pins((i+1)*W-1 downto i*W)) &
                                    " rd=" & to_hstring(rd((i+1)*W-1 downto i*W)) severity failure;
                        end loop;
                        clk<='0';
                    end procedure;
                begin
                    wait for 2 ns; clk<='1'; wait for 2 ns; clk<='0'; rst_n<='1';
                    {{calls}}
                    report "RF_LANES_PASS";
                    wait;
                end process;
            end architecture;
            """;
    }
}
