using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>Generate same-clock staging without changing the normal address decoder or physical register ports.</summary>
internal sealed class SequenceRtl(RegisterBlock block)
{
    private readonly WordSequence[] _sequences = WideRegisters.Groups(block).ToArray();
    private readonly int _dw = block.DataWidth;
    private static string Reg(RegisterDef word) => "reg_" + word.Name.ToLowerInvariant();
    private static string Step(WordSequence group) => group.Id + "_step";

    // All groups are independent. A transfer outside the group does not advance
    // its cursor. A transfer at the first address always starts a fresh sequence.
    internal void SvControls(StringBuilder s, string sensitivity, string reset)
    {
        foreach (var g in _sequences)
        {
            int bits = System.Numerics.BitOperations.Log2((uint)g.Words.Length - 1) + 1;
            s.AppendLine($"    reg [{bits - 1}:0] {Step(g)};");
            for (int i = 0; i < g.Words.Length; i++)
            {
                string rn = Reg(g.Words[i]);
                string valid = i == 0 ? "1'b1" : $"({Step(g)} == {bits}'d{i})";
                if (g.Commit) valid += " && (&wstrb_int)";
                string access = g.Commit ? "bus_wr" : "bus_rd";
                s.AppendLine($"    wire {rn}_beat = {access} && (req_addr == ADDR_{g.Words[i].Name.ToUpperInvariant()});");
                s.AppendLine($"    wire {rn}_accept = {rn}_beat && {valid};");
            }
            s.AppendLine($"    always @({sensitivity}) begin");
            s.AppendLine($"        if ({reset}) {Step(g)} <= {bits}'d0;");
            for (int i = 0; i < g.Words.Length; i++)
            {
                string rn = Reg(g.Words[i]);
                int next = (i + 1) % g.Words.Length;
                s.AppendLine($"        else if ({rn}_beat) {Step(g)} <= {rn}_accept ? {bits}'d{next} : {bits}'d0;");
            }
            s.AppendLine("    end");
        }
    }

    internal void SvStore(StringBuilder s, RegisterDef word, string sensitivity, string reset)
    {
        var g = _sequences.Single(x => x.Words.Contains(word));
        string rn = Reg(word), last = Reg(g.Words[^1]);
        bool final = word == g.Words[^1];
        if (!final)
        {
            s.AppendLine($"    reg [{_dw - 1}:0] {rn}_stage;");
            s.AppendLine($"    always @({sensitivity}) begin");
            s.AppendLine($"        if ({reset}) {rn}_stage <= {_dw}'d0;");
            s.AppendLine($"        else if ({rn}_accept) {rn}_stage <= {rn}_next;");
            s.AppendLine("    end");
        }
        // On the final edge all earlier words use staged inputs. The last
        // word uses this very beat, avoiding a one-cycle lag from an NBA.
        string data = rn + (final ? "_next" : "_stage");
        s.AppendLine($"    reg [{_dw - 1}:0] {rn}_active;");
        s.AppendLine($"    always @({sensitivity}) begin");
        s.AppendLine($"        if ({reset}) {rn}_active <= {_dw}'h{word.ResetValue:X};");
        s.AppendLine($"        else if ({last}_accept) {rn}_active <= {data};");
        s.AppendLine("    end");
        s.AppendLine($"    assign {rn}_q = {rn}_active;");
    }

    internal void SvCapture(StringBuilder s, RegisterDef word, string sensitivity, string reset)
    {
        var g = _sequences.Single(x => x.Words.Contains(word));
        if (g.Words[0] == word) return;
        string rn = Reg(word);
        s.AppendLine($"    reg [{_dw - 1}:0] {rn}_sample;");
        s.AppendLine($"    always @({sensitivity}) begin");
        s.AppendLine($"        if ({reset}) {rn}_sample <= {_dw}'d0;");
        s.AppendLine($"        else if ({Reg(g.Words[0])}_accept) {rn}_sample <= {rn}_rd;");
        s.AppendLine("    end");
    }

    internal void SvDecode(StringBuilder s, RegisterDef word)
    {
        string rn = Reg(word);
        if (word.CommitGroup != null)
            s.AppendLine($"                if ({rn}_beat && !{rn}_accept) wr_ro_err = 1'b1;");
        if (word.SnapshotGroup == null) return;
        var g = _sequences.Single(x => x.Words.Contains(word));
        if (g.Words[0] == word) return;
        s.AppendLine($"                rdata_int = {rn}_accept ? {rn}_sample : {_dw}'d0;");
        s.AppendLine($"                if ({rn}_beat && !{rn}_accept) rd_fault_err = 1'b1;");
    }

    internal void VhdlSignals(StringBuilder s)
    {
        foreach (var g in _sequences)
        {
            s.AppendLine($"    signal {Step(g)} : natural range 0 to {g.Words.Length - 1};");
            foreach (var r in g.Commit ? g.Words[..^1] : g.Words[1..])
                s.AppendLine($"    signal {Reg(r)}_buffered : std_logic_vector({_dw - 1} downto 0);");
        }
    }

    internal void VhdlReset(StringBuilder s)
    {
        foreach (var g in _sequences)
        {
            s.AppendLine($"            {Step(g)} <= 0;");
            foreach (var r in g.Commit ? g.Words[..^1] : g.Words[1..])
                s.AppendLine($"            {Reg(r)}_buffered <= (others => '0');");
        }
    }

    internal void VhdlCommit(StringBuilder s, RegisterDef word)
    {
        var g = _sequences.Single(x => x.Words.Contains(word));
        int i = Array.IndexOf(g.Words, word);
        string order = i == 0 ? "" : $"{Step(g)} /= {i} or ";
        s.AppendLine($"                            if {order}(and wstrb_int) = '0' then");
        s.AppendLine($"                                v_err := '1'; {Step(g)} <= 0;");
        s.AppendLine("                            else");
        if (i < g.Words.Length - 1)
            s.AppendLine($"                                {Reg(word)}_buffered <= v_next;");
        else
        {
            foreach (var earlier in g.Words[..^1])
                s.AppendLine($"                                {Reg(earlier)}_q <= {Reg(earlier)}_buffered;");
            s.AppendLine($"                                {Reg(word)}_q <= v_next;");
        }
        s.AppendLine($"                                {Step(g)} <= {(i + 1) % g.Words.Length};");
        s.AppendLine("                            end if;");
    }

    internal void VhdlCapture(StringBuilder s, RegisterDef word)
    {
        var g = _sequences.Single(x => x.Words.Contains(word));
        int i = Array.IndexOf(g.Words, word);
        s.AppendLine("                    if bus_rd = '1' then");
        if (i == 0)
        {
            s.AppendLine($"                        {Step(g)} <= 1;");
            foreach (var r in g.Words[1..])
            {
                s.AppendLine($"                        {Reg(r)}_buffered <= (others => '0');");
                foreach (var f in r.Fields)
                {
                    string range = f.Width == 1 ? $"{f.Lsb}" : $"{f.Msb} downto {f.Lsb}";
                    s.AppendLine($"                        {Reg(r)}_buffered({range}) <= {r.Name.ToLowerInvariant()}_{f.Name.ToLowerInvariant()}_i;");
                }
            }
        }
        else
        {
            s.AppendLine($"                        if {Step(g)} = {i} then");
            s.AppendLine($"                            v_rdata := {Reg(word)}_buffered; {Step(g)} <= {(i + 1) % g.Words.Length};");
            s.AppendLine("                        else");
            s.AppendLine($"                            v_rdata := (others => '0'); v_err := '1'; {Step(g)} <= 0;");
            s.AppendLine("                        end if;");
        }
        s.AppendLine("                    end if;");
    }

    // Exercise transactions at the physical interface. Deliberately skip the first
    // address, then perform an ordered transfer and verify every visible word.
    internal void SvTest(StringBuilder s)
    {
        int aw = block.AddrWidth, bw = block.ByteWidth;
        string Addr(RegisterDef r) => $"{aw}'h{r.Offset:X}";
        ulong Pattern(RegisterDef r) => r.Fields.Aggregate(0UL, (mask, f) => mask | f.Mask) ^ r.ResetValue;
        void Read(RegisterDef r) => s.AppendLine($"        bus_read({Addr(r)}, rd_val, err_flag);");
        void Write(RegisterDef r) => s.AppendLine($"        bus_write({Addr(r)}, {_dw}'h{Pattern(r):X}, {{{bw}{{1'b1}}}}, err_flag);");
        void Check(string tag, ulong value) => s.AppendLine($"        check_eq(\"{tag}\", rd_val, {_dw}'h{value:X});");
        void Status(string tag, int value) =>
            s.AppendLine($"        check_eq(\"{tag}\", {{{_dw - 1}'d0, err_flag}}, {_dw}'d{value});");
        foreach (var g in _sequences)
        {
            var last = g.Words[^1];
            if (g.Commit) Write(last); else Read(last);
            Status($"ORDER_{g.Name}", 1);
            if (g.Commit)
            {
                foreach (var r in g.Words)
                {
                    Write(r);
                    Status($"ACCEPT_{r.Name}", 0);
                    if (r == last) continue;
                    Read(r);
                    Check($"STAGED_{r.Name}", r.ResetValue);
                }
                foreach (var r in g.Words)
                {
                    Read(r);
                    Check($"COMMIT_{r.Name}", Pattern(r));
                }
            }
            else
            {
                void Drive(bool sample)
                {
                    foreach (var r in g.Words)
                    foreach (var f in r.Fields)
                        s.AppendLine($"        tb_{r.Name.ToLowerInvariant()}_{f.Name.ToLowerInvariant()}_i = {f.Width}'h{(sample ? f.RawMask : 0):X};");
                }
                Drive(true);
                foreach (var r in g.Words)
                {
                    Read(r);
                    Status($"ACCEPT_{r.Name}", 0);
                    Check($"SNAPSHOT_{r.Name}", r.Fields.Aggregate(0UL, (mask, f) => mask | f.Mask));
                    if (r == g.Words[0]) Drive(false);
                }
            }
        }
    }
}
