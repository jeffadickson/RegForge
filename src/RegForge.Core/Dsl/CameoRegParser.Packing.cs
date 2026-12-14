using RegForge.Core.Model;
using RegForge.Core.Packing;

namespace RegForge.Core.Dsl;

public sealed partial class CameoRegParser
{
    private sealed class PackedModifiers
    {
        public int Alignment = 1;
        public int? Bit, Word;
        public string? Clock;
        public bool Shadow;
        public HashSet<string> Seen { get; } = [];
    }

    private void PackError(string message) =>
        _diagnostics.Add(new(DiagnosticSeverity.Error, "RF_PACK", message, Cur.Span));

    private int PackNumber(RegisterBlock block)
    {
        ulong value = ParseExpr(block);
        if (value <= int.MaxValue) return (int)value;
        PackError("Packing value outside integer range.");
        return 0;
    }

    private void ParsePack(RegisterBlock block, List<Attr> attrs, ref ulong cursor)
    {
        Next();
        string name = Expect(TokenKind.Ident, "pack name").Text;
        ulong start = cursor;
        if (attrs.Count > 1) PackError("Expected at most one @pack.");
        foreach (var attr in attrs)
        {
            if (attr.Name != "pack") PackError("Expected @pack.");
            foreach (var (key, value) in attr.Args)
            {
                switch (key)
                {
                    case "offset" when value.IntVal.HasValue: start = value.IntVal.Value; break;
                    case "name" when value.StrVal == name: break;
                    case "optimize" when value.StrVal == "register_count": break;
                    default: PackError($"Invalid @pack setting '{key}'."); break;
                }
            }
        }
        var pack = new NativePack(name, start);
        ParsePackBody(block, pack, null);
        pack.Complete(block, _diagnostics, ref cursor);
    }

    private void ParsePackBody(RegisterBlock block, NativePack pack, string? group)
    {
        Expect(TokenKind.LBrace, "'{'");
        while (!Check(TokenKind.Eof) && !Check(TokenKind.RBrace))
        {
            string doc = ConsumeDocComments();
            var attrs = ParseAttributes(block);
            if (CheckIdent("field"))
            {
                if (attrs.Any(a => a.Name != "field")) PackError("Expected @field.");
                var mods = new PackedModifiers();
                var field = ParseField(block, new RegisterDef { Width = block.DataWidth }, doc, attrs, 0, mods);
                pack.Add(field, mods.Alignment, mods.Bit, mods.Word, group, mods.Clock, mods.Shadow);
            }
            else if (group == null && CheckIdent("group"))
            {
                Next();
                string id = Expect(TokenKind.Ident, "atomic group name").Text;
                bool? together = null;
                bool contiguous = false, exclusive = false, prefer = false, ordered = false;
                var options = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var attr in attrs)
                {
                    if (attr.Name != "group" && (attr.Name != "atomic_group" || attrs.Count > 1))
                        PackError("Expected @group settings or a single @atomic_group.");
                    foreach (var (key, value) in attr.Args)
                    {
                        if (!options.Add(key)) PackError($"Duplicate grouping option '{key}'.");
                        if (key == "name" && id.Equals(value.StrVal, StringComparison.OrdinalIgnoreCase)) continue;
                        if (attr.Name == "atomic_group" || value.BoolVal is not bool enabled)
                        {
                            PackError($"Invalid {attr.Name} option '{key}' for {id}.");
                            continue;
                        }
                        switch (key)
                        {
                            case "together": together = enabled; break;
                            case "contiguous": contiguous = enabled; break;
                            case "exclusive": exclusive = enabled; break;
                            case "prefer_together": prefer = enabled; break;
                            case "ordered": ordered = enabled; break;
                            default: PackError($"Unknown grouping option '{key}'."); break;
                        }
                    }
                }
                if (!pack.DefineGroup(id, new(together ?? !prefer, contiguous, exclusive, prefer, ordered)))
                    PackError($"Duplicate packing group {id}.");
                ParsePackBody(block, pack, id);
            }
            else if (group == null && CheckIdent("reserved"))
            {
                if (attrs.Count > 0) PackError("Unexpected reserved attribute.");
                Next();
                Expect(TokenKind.LBracket, "'['");
                int high = PackNumber(block);
                int low = Match(TokenKind.Colon) ? PackNumber(block) : high;
                Expect(TokenKind.RBracket, "']'");
                if (high >= block.DataWidth || high < low) PackError("Invalid physical reserved range.");
                else if (CheckIdent("word"))
                {
                    Next();
                    Expect(TokenKind.Equals, "'='");
                    pack.ReserveWord(PackNumber(block), high, low);
                }
                else pack.Reserve(high, low);
                Match(TokenKind.Semi);
            }
            else
            {
                PackError("Expected field, reserved range or atomic group.");
                if (Check(TokenKind.Eof) || Check(TokenKind.RBrace)) break;
                Next();
            }
        }
        Expect(TokenKind.RBrace, "'}'");
        Match(TokenKind.Semi);
    }
}
