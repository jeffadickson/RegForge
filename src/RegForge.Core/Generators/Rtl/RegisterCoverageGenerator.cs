using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>Word transactions and physical write lanes at the primary generated register core.</summary>
/// <remarks>
/// Each WaveForge channel has one writer and emits at most once per tick. Bins
/// describe bus observations only. Neither a write nor an asserted strobe
/// implies that any particular field or underlying storage changed.
/// </remarks>
public static class RegisterCoverageGenerator
{
    private sealed record Bin(int Id, string Label, RegisterDef? Word = null, bool Write = false, int? Lane = null)
    {
        // WaveForge messages have 32 bytes. Keep the complete name in the
        // manifest, with the numeric bin as the unambiguous join key.
        internal string Hit => $"`WF_COVER(1, {Id}, \"{Label[..Math.Min(32, Label.Length)]}\");";
    }

    private static bool Readable(RegisterDef word) => word.Kind switch
    {
        RegisterKind.FifoTx => false,
        RegisterKind.FifoRx or RegisterKind.FifoBi or RegisterKind.MemWindow => true,
        _ => word.IsExternal || word.IsLockRegister || word.HasSwReadableFields
    };

    private static bool Writable(RegisterDef word) => word.Kind switch
    {
        RegisterKind.FifoRx => false,
        RegisterKind.FifoTx or RegisterKind.FifoBi or RegisterKind.MemWindow => true,
        _ => word.IsExternal || word.IsLockRegister || word.HasSwWritableFields
    };

    private static IEnumerable<Bin> Plan(RegisterBlock block)
    {
        yield return new(1, "READ_ERR");
        yield return new(2, "WRITE_ERR");
        if (block.Registers.Any(Writable))
            for (int i = 0; i < block.ByteWidth; i++)
                yield return new(3 + i, $"WSTRB {i}", Lane: i);

        // A word owns an adjacent pair even if only one direction is legal.
        // This keeps later IDs stable when the access of an earlier word changes.
        int id = 100;
        foreach (var word in block.Registers.OrderBy(r => r.Offset))
        {
            string name = new(word.Name.Select(c => char.IsAsciiLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
            if (Readable(word)) yield return new(id, $"READ_OK {name}", word);
            if (Writable(word)) yield return new(id + 1, $"WRITE_OK {name}", word, Write: true);
            id += 2;
        }
    }

    /// <summary>Return expected bins and optional basename plus one-based source line per word bin.</summary>
    public static string GenerateManifest(RegisterBlock block) => Manifest(Plan(block));

    private static string Manifest(IEnumerable<Bin> bins)
    {
        var sb = new StringBuilder();
        foreach (var bin in bins)
        {
            sb.AppendLine($"// RF_WF_BIN {bin.Id} {bin.Label}");
            if (bin.Word?.Span is not { Line: > 0 } source || string.IsNullOrWhiteSpace(source.File)) continue;
            // Never publish a checkout path. Normalize both separator styles
            // even when the compiler is replaying a map from another OS.
            string file = Path.GetFileName(source.File.Replace('\\', '/'));
            if (file.Length == 0 || file.StartsWith('<')) continue;
            sb.AppendLine($"// RF_WF_SOURCE {bin.Id} {Uri.EscapeDataString(file)}:{source.Line}");
        }
        return sb.ToString();
    }

    /// <summary>Insert inside the generated testbench, before endmodule. Includes the unguarded manifest.</summary>
    public static string Generate(RegisterBlock block)
    {
        var bins = Plan(block).ToArray();
        // The primary register core observes both owners of the UART arbiter.
        // The separate AXI/APB/CDC test instances have independent storage.
        string core = block.UartDebug.Enabled ? "u_top.u_regblock" : "u_dut";
        string reset = HardeningPrimitives.ResetPortName(block.Reset);
        string inactive = block.Reset is ResetStyle.AsyncHigh or ResetStyle.SyncHigh ? "1'b0" : "1'b1";
        int aw = block.AddrWidth;
        var sb = new StringBuilder();
        sb.AppendLine($$"""
            `ifdef WAVEFORGE_TAGS
                // Capture the accepted request before the requester can change it.
                // The core registers its response on that edge. Sample it after NBA
                // updates at the falling edge, including on consecutive transfers.
                generate if (1) begin : rf_word_cov
                    `RF_WF_CHANNEL
                    reg pending = 1'b0;
                    reg writing;
                    reg [{{aw - 1}}:0] address;
                    reg [{{block.ByteWidth - 1}}:0] strobes;
                    wire active = ({{reset}} === {{inactive}});
                    wire completed = active && pending && ({{core}}.resp_valid === 1'b1);
                    always @(posedge clk) begin
                        pending <= active && ({{core}}.req_valid === 1'b1) && ({{core}}.req_ready === 1'b1);
                        writing <= {{core}}.req_write;
                        address <= {{core}}.req_addr;
                        strobes <= {{core}}.req_wstrb;
                    end
                    always @(negedge clk) begin
                        if (completed) begin
                            case ({writing, {{core}}.resp_err})
                                2'b01: {{bins[0].Hit}}
                                2'b11: {{bins[1].Hit}}
            """);
        foreach (bool write in new[] { false, true })
        {
            sb.AppendLine($"                    2'b{(write ? "10" : "00")}: case (1'b1)");
            foreach (var bin in bins.Where(b => b.Word != null && b.Write == write))
            {
                var word = bin.Word!;
                string start = $"{aw}'h{word.Offset:X}";
                string hit = $"address == {start}";
                if (word.Kind == RegisterKind.MemWindow && word.MemDepth > 1)
                {
                    ulong last = checked(word.Offset + (ulong)(word.MemDepth - 1) * block.AddrStride);
                    hit = $"address >= {start} && address <= {aw}'h{last:X} && ((address - {start}) % 64'd{block.AddrStride} == 0)";
                }
                sb.AppendLine($"                        ({hit}): {bin.Hit}");
            }
            sb.AppendLine("                        default: begin end");
            sb.AppendLine("                    endcase");
        }
        sb.AppendLine("""
                                default: begin end
                            endcase
                        end
                    end
            """);

        // Multiple strobes can be high at the same time as a successful word
        // hit. Independent child scopes avoid overwriting any tag in that tick.
        foreach (var bin in bins.Where(b => b.Lane.HasValue))
            sb.AppendLine($$"""
                    if (1) begin : lane_{{bin.Lane}}
                        `RF_WF_CHANNEL
                        always @(negedge clk) begin
                            if (completed && (writing === 1'b1) && ({{core}}.resp_err === 1'b0) && (strobes[{{bin.Lane}}] === 1'b1))
                                {{bin.Hit}}
                        end
                    end
                """);
        sb.AppendLine("    end endgenerate");
        sb.AppendLine("`endif");
        sb.Append(Manifest(bins));
        return sb.ToString();
    }
}
