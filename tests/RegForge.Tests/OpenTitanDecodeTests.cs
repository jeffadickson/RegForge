using System.Text;
using System.Text.RegularExpressions;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G62 compares register-side transactions against the pinned reggen decoder.</summary>
public sealed class OpenTitanDecodeTests
{
    // Slice complete upstream equations at the adapter and storage boundaries.
    // Leave the generated decode, write error, enables and read mux intact.
    // A template change must fail loudly rather than silently reducing coverage.
    private static string Decoder(string top, string package)
    {
        static string Section(string text, string start, string stop)
        {
            int first = text.IndexOf(start, StringComparison.Ordinal);
            Assert.True(first >= 0, start);
            int end = text.IndexOf(stop, first, StringComparison.Ordinal);
            Assert.True(end > first, stop);
            return text[first..end];
        }

        var sv = new StringBuilder("""
            module probe;
              localparam BlockAw = 7;
              logic [6:0] reg_addr;
              logic [3:0] reg_be;
              logic reg_we, reg_re, intg_err, addrmiss, wr_err, reg_error;
              logic [10:0] reg_we_check;
              logic [31:0] reg_rdata_next;
              wire [31:0] reg_wdata = 32'ha5c35a96;
              wire [3:0] RFPROBE_PERMIT[0:10];

            """);
        var offsets = Regex.Matches(package, @"parameter logic \[BlockAw-1:0\] RFPROBE_\w+_OFFSET = [^;]+;");
        Assert.Equal(12, offsets.Count);
        foreach (Match offset in offsets) sv.AppendLine(offset.Value);
        // Icarus does not support unpacked parameter array literals. Keep each
        // literal at its original index and change only the declaration form.
        var masks = Regex.Matches(package, @"(4'b\s*[01]{4}),?\s*// index\[\s*(\d+)\]");
        Assert.Equal(11, masks.Count);
        foreach (Match mask in masks)
            sv.AppendLine($"assign RFPROBE_PERMIT[{mask.Groups[2].Value}] = {mask.Groups[1].Value};");
        sv.AppendLine(Section(top, "logic intr_state_we;", "// Register instances"));
        var gates = Regex.Matches(top, @"assign (?:reg_error|[\w]+_gated_we) = [^;]+;");
        Assert.Equal(5, gates.Count);
        foreach (Match gate in gates) sv.AppendLine(gate.Value);
        sv.AppendLine(Section(top, "logic [10:0] addr_hit;", "// shadow busy"));
        sv.AppendLine("""
              integer vector;
              initial begin
                // Fill readable state with ones to expose field boundaries and
                // write-only zeroes. Drive both write gates independently.
                intr_state_qs = 1; intr_enable_qs = 1; ctrl_shadowed_qs = '1;
                port_0_qs = '1; port_1_qs = '1; tail_qs = 1;
                slot_0_data_0_qs = '1; slot_0_data_1_qs = '1;
                slot_0_data_2_qs = '1; slot_0_data_3_qs = '1; slot_1_qs = '1;
                for (vector = 0; vector < 8192; vector = vector + 1) begin
                  {intg_err, alert_test_regwen_qs, ctrl_regwen_qs, reg_we,
                   reg_be, reg_addr[6:2]} = vector[12:0];
                  reg_addr[1:0] = 0;
                  reg_re = !reg_we;
                  #1;
                  $display("RF %0d %b %03h %b %b %08h", vector, reg_error, reg_we_check,
                    alert_test_gated_we, ctrl_shadowed_re, reg_rdata_next);
                end
                $finish;
              end
            endmodule
            """);
        return sv.ToString();
    }

    [InteropTool("REGFORGE_REGTOOL")]
    public async Task ReggenDecodeMatchesImportedFieldsAndWriteGates()
    {
        string source = Path.Combine(WaveForgeTests.Root, "examples", "interchange", "rfprobe.hjson");
        string tool = Environment.GetEnvironmentVariable("REGFORGE_REGTOOL")!;
        using var input = File.OpenRead(source);
        var map = TranslationRegistry.Standard().Read("opentitan-full", input, new(source, Tool: tool));
        var words = map.Block.Registers.OrderBy(r => r.Offset).ToArray();
        Assert.Equal(11, words.Length);
        var work = Directory.CreateTempSubdirectory("regforge-ot-decode-");
        try
        {
            await WaveForgeTests.Run(work, tool, "-r", "-t", work.FullName, source);
            string top = File.ReadAllText(Path.Combine(work.FullName, "rfprobe_reg_top.sv"));
            string package = File.ReadAllText(Path.Combine(work.FullName, "rfprobe_reg_pkg.sv"));
            File.WriteAllText(Path.Combine(work.FullName, "probe.sv"), Decoder(top, package));
            await WaveForgeTests.Run(work, "iverilog", "-g2012", "-s", "probe", "-o", "probe.vvp", "probe.sv");
            string output = await WaveForgeTests.Run(work, "vvp", "probe.vvp");
            int seen = 0;
            foreach (string line in output.Split('\n', StringSplitOptions.TrimEntries))
            {
                if (!line.StartsWith("RF ", StringComparison.Ordinal)) continue;
                int vector = seen++;
                ulong address = (ulong)(vector & 31) * 4;
                int lanes = (vector >> 5) & 15;
                bool write = (vector & 512) != 0, ctrl = (vector & 1024) != 0;
                bool alert = (vector & 2048) != 0, fault = (vector & 4096) != 0;
                int index = Array.FindIndex(words, word => word.Offset == address);
                var word = index < 0 ? null : words[index];
                // Reggen requires a contiguous low-byte mask through the highest
                // implemented bit, including gaps in the alert command word.
                int required = word == null ? 0 : (1 << (word.Fields.Max(f => f.Msb) / 8 + 1)) - 1;
                bool error = fault || word == null || (write && (lanes & required) != required);
                bool gated = word != null && map.Properties.TryGetValue(word.Name, out var attrs)
                    && attrs.ContainsKey("regwen");
                int enabled = write && !error && (!gated || ctrl) ? 1 << index : 0;
                bool alertWrite = word?.Name == "ALERT_TEST" && write && !error && alert;
                bool shadowRead = word?.Hardening == HardeningKind.Shadow && !write && !error;
                ulong read = word?.Name switch
                {
                    null => uint.MaxValue,
                    "ALERT_TEST" => alert ? 0x80000000UL : 0UL,
                    "CTRL_REGWEN" => ctrl ? 1UL : 0UL,
                    _ => word.Fields.Where(f => f.Access != FieldAccess.Wo).Aggregate(0UL, (v, f) => v | f.Mask)
                };
                Assert.Equal($"RF {vector} {(error ? 1 : 0)} {enabled:x3} {(alertWrite ? 1 : 0)} {(shadowRead ? 1 : 0)} {read:x8}", line);
            }
            Assert.Equal(8192, seen);
        }
        finally { await EndianMatrix.CleanAsync(work); }
    }
}
