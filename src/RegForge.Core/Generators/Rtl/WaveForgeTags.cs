using System.Text;

namespace RegForge.Core.Generators.Rtl;

/// <summary>Standalone WF-TAGS-01/02 encoding. One generated testbench is one source (ID 1).</summary>
internal static class WaveForgeTags
{
    // Define the channel in the bench so single-file --emit tb remains portable.
    // The wire contract is pinned in docs/engineering/pages/out-tb.md.
    internal static void Open(StringBuilder sb, string top)
    {
        sb.AppendLine("""
            `ifdef WAVEFORGE_TAGS
            `define RF_WF_CHANNEL \
                reg [63:0] wf_tag = 0, wf_fields = 0; \
                reg [63:0] wf_text3 = 0, wf_text2 = 0, wf_text1 = 0, wf_text0 = 0; \
                time rf_last_tick; \
                task automatic rf_publish(input [15:0] src, input integer ln, input [7:0] code, \
                                          input [31:0] payload, input [255:0] caption); \
                    reg [15:0] seqno; \
                    begin \
                        if (ln < 1 || ln > 65535) $fatal(1, "WaveForge source line overflow"); \
                        if (wf_tag != 0 && rf_last_tick == $time) $fatal(1, "WaveForge same-tick collision %m"); \
                        rf_last_tick = $time; \
                        seqno = wf_tag[15:0] + 16'd1; \
                        {wf_text3, wf_text2, wf_text1, wf_text0} = caption; \
                        wf_fields = {code, 8'h00, seqno, payload}; \
                        wf_tag = {code == 0 ? 16'h5746 : 16'h5747, src, ln[15:0], seqno}; \
                    end \
                endtask
            `define WF_NOTE(S,T) rf_publish(S,`__LINE__,0,0,T)
            `define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
            `define WF_BEGIN(S,K,T) rf_publish(S,`__LINE__,2,K,T)
            `define WF_END(S,K,T) rf_publish(S,`__LINE__,3,K,T)
            `define WF_COVER(S,K,T) rf_publish(S,`__LINE__,4,K,T)
            `define WF_STATE(S,A,B,T) rf_publish(S,`__LINE__,5,{16'(A),16'(B)},T)
            `define WF_CHECKPOINT(S,K,T) rf_publish(S,`__LINE__,6,K,T)
                `RF_WF_CHANNEL
                string rf_wave_path;
                initial begin
            """);
        sb.AppendLine($"        if (!$value$plusargs(\"rf_wave=%s\", rf_wave_path)) rf_wave_path = \"{top}.vcd\";");
        sb.AppendLine("        $dumpfile(rf_wave_path);");
        sb.AppendLine($"        $dumpvars(0, {top});");
        sb.AppendLine("    end");
        sb.AppendLine("`endif");
    }

    /// <summary>Give consecutive checks independent channels without changing their timing.</summary>
    internal static void AddChecks(StringBuilder sb)
    {
        // All comparisons use the static check_eq task, which retains the exact
        // width-adjusted operands. Observe them after the call, never re-evaluate
        // a generated test expression. Preserve the call-site line in the trace.
        string original = sb.ToString();
        sb.Clear();
        const string check = "check_eq(\"";
        using var lines = new StringReader(original);
        while (lines.ReadLine() is { } line)
        {
            sb.AppendLine(line);
            int at = line.IndexOf(check, StringComparison.Ordinal);
            if (at < 0) continue;
            int start = at + check.Length;
            string caption = line[start..line.IndexOf('"', start)];
            if (caption.Length > 32) caption = caption[..32];
            sb.AppendLine("`ifdef WAVEFORGE_TAGS");
            sb.AppendLine($"        `WF_ASSERT(1, check_eq.got == check_eq.exp, \"{caption}\");");
            sb.AppendLine("`endif");
        }
        sb.AppendLine("""
            `ifdef WAVEFORGE_TAGS
                // Simultaneous results must remain distinct in a value change dump.
                if (1) begin : rf_check0
                    `RF_WF_CHANNEL
                end
                if (1) begin : rf_check1
                    `RF_WF_CHANNEL
                end
                if (1) begin : rf_check2
                    `RF_WF_CHANNEL
                end
                if (1) begin : rf_check3
                    `RF_WF_CHANNEL
                end
                time rf_checked_at;
                integer rf_slot = 0;
                task automatic rf_check(input [15:0] src, input integer ln, input verdict, input [255:0] caption);
                    integer result;
                    begin
                        result = verdict === 1'b1 ? 1 : verdict === 1'b0 ? 0 : 2;
                        if (rf_checked_at != $time) rf_slot = 0;
                        rf_checked_at = $time;
                        case (rf_slot)
                            0: rf_check0.rf_publish(src, ln, 1, result, caption);
                            1: rf_check1.rf_publish(src, ln, 1, result, caption);
                            2: rf_check2.rf_publish(src, ln, 1, result, caption);
                            3: rf_check3.rf_publish(src, ln, 1, result, caption);
                            default: $fatal(1, "Too many simultaneous RegForge comparisons");
                        endcase
                        rf_slot = rf_slot + 1;
                    end
                endtask
            `undef WF_ASSERT
            `define WF_ASSERT(S,V,T) rf_publish(S,`__LINE__,1,((V) === 1'b1 ? 1 : (V) === 1'b0 ? 0 : 2),T)
            `endif
            """);
    }

    internal static void Close(StringBuilder sb)
    {
        sb.AppendLine("`ifdef WAVEFORGE_TAGS");
        foreach (string macro in new[] { "NOTE", "ASSERT", "BEGIN", "END", "COVER", "STATE", "CHECKPOINT" })
            sb.AppendLine("`undef WF_" + macro);
        sb.AppendLine("`undef RF_WF_CHANNEL");
        sb.AppendLine("`endif");
    }
}
