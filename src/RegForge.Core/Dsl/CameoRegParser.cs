using RegForge.Core.Model;

namespace RegForge.Core.Dsl;

/// <summary>
/// Parser for the Cameo-Reg DSL (.rfg / .cameo).
/// Supports @regblock, @uart_debug, @clock_domain, @lock, @reg, @bank, enum, const,
/// arithmetic expressions, enum default references (EnumName::Entry), and /// docstrings.
/// </summary>
public sealed partial class CameoRegParser
{
    private IReadOnlyDictionary<string,string>? _buffers;
    private readonly List<Token> _tokens;
    private readonly List<Diagnostic> _diagnostics;
    private readonly string _file;
    private readonly Dictionary<string, ulong> _paramOverrides;
    private readonly HashSet<string> _visitedImports;
    private int _idx;
    private Packing.PackingSession _packing = new();

    private CameoRegParser(
        List<Token> tokens,
        List<Diagnostic> diagnostics,
        string file,
        Dictionary<string, ulong>? paramOverrides,
        HashSet<string>? visitedImports)
    {
        _tokens = tokens;
        _diagnostics = diagnostics;
        _file = file;
        _paramOverrides = paramOverrides ?? new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        _visitedImports = visitedImports ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    public static (RegisterBlock Block, List<Diagnostic> Diagnostics) Parse(
        string source,
        string file = "<input>",
        Dictionary<string, ulong>? paramOverrides = null,
        HashSet<string>? visitedImports = null, Packing.PackingSession? packing = null, IReadOnlyDictionary<string,string>? buffers = null)
        => ParseCore(source, file, paramOverrides, visitedImports, packing, buffers, null);

    // Translation asks the parser which assignments were actually consumed. Ordinary
    // compilation retains its existing diagnostics and does not allocate a ledger.
    internal sealed class TranslationTrace
    {
        internal List<(string Property, string Value, SourceSpan Span)> Omissions { get; } = [];
        internal Dictionary<SourceSpan, Dictionary<string, SourceSpan>> Keys { get; } = [];
        internal void Record(SourceSpan declaration, string key, SourceSpan token)
        {
            if (!Keys.TryGetValue(declaration, out var keys)) Keys.Add(declaration, keys = []);
            keys[key.ToLowerInvariant()] = token;
        }
    }

    internal static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseForTranslation(
        string source, string file, TranslationTrace trace)
        => ParseCore(source, file, null, null, null, null, trace);

    private TranslationTrace? _trace;
    private readonly List<Arguments> _tracked = [];

    private static (RegisterBlock Block, List<Diagnostic> Diagnostics) ParseCore(
        string source, string file, Dictionary<string, ulong>? paramOverrides,
        HashSet<string>? visitedImports, Packing.PackingSession? packing,
        IReadOnlyDictionary<string,string>? buffers, TranslationTrace? trace)
    {
        var diagnostics = new List<Diagnostic>();
        var lexer = new CameoRegLexer(source, file);
        var tokens = lexer.Tokenize(diagnostics);
        var visited = visitedImports ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(file) && File.Exists(file))
            visited.Add(Path.GetFullPath(file));
        var parser = new CameoRegParser(tokens, diagnostics, file, paramOverrides, visited);
        parser._buffers = buffers;
        parser._packing = packing ?? new();
        parser._trace = trace;
        var block = parser.ParseDocument();
        if (trace != null)
            foreach (var args in parser._tracked)
                foreach (var (key, origin) in args.Pending!)
                    trace.Omissions.Add((args.Name + "." + key, origin.Value, origin.Span));
        return (block, diagnostics);
    }

    private sealed record Attr(string Name, Arguments Args, SourceSpan Span);

    // Named lookups consume a specific argument. Banner and packing handlers
    // enumerate the full set and perform their own key dispatch.
    private sealed class Arguments(string name, TranslationTrace? trace)
    {
        private readonly Dictionary<string, AttrVal> _values = new(StringComparer.OrdinalIgnoreCase);
        public string Name => name;
        public Dictionary<string, (string Value, SourceSpan Span)>? Pending { get; } =
            trace == null ? null : new(StringComparer.OrdinalIgnoreCase);
        public void Bind(SourceSpan declaration, string prefix = "")
        {
            if (Pending != null)
                foreach (var (key, origin) in Pending)
                    trace!.Record(declaration, prefix + key, origin.Span);
        }
        public bool TryAdd(string key, AttrVal value) => _values.TryAdd(key, value);
        public bool ContainsKey(string key) => _values.ContainsKey(key);
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AttrVal? value)
        {
            if (!_values.TryGetValue(key, out value)) return false;
            if (Pending != null && Pending.Remove(key, out var source))
            {
                // A successful key lookup with the wrong value type would make
                // the handler silently retain its fallback (e.g. external="true").
                bool valid = key switch
                {
                    "auto_health" or "cdc_bridge" or "enable" or "scrub" or "external" or "irq" or
                        "strobe" or "saturate" or "mailbox_commit" => value.BoolVal.HasValue,
                    "name" or "desc" or "version" or "bus" or "endian" or "bus_endian" or "bit_order" or
                        "vendor" or "reset" or "bit_packing" or "domain" or "mode" or "key_ascii" or
                        "commit_group" or "snapshot_group" or "hardening" or "scrub_mode" or "lock" or
                        "protected_by" or "read_when" or "write_when" or "index_by" or "indexed_bank" or
                        "cdc" or "mailbox_group" or "alias_of" or "kind" or "units" or "enum" => value.StrVal != null,
                    "write_mask" => value.BoolVal.HasValue || value.StrVal != null,
                    "keys" or "key_bytes" => value.IntList != null,
                    "freq_mhz" or "freq" or "unlock_timeout" or "unlock_timeout_ms" or "unlock_timeout_s" or
                        "seq_timeout" or "seq_timeout_ms" or "seq_timeout_us" => value.FloatVal.HasValue,
                    _ => value.IntVal.HasValue && !value.BoolVal.HasValue
                };
                if (!valid) throw new InvalidDataException($"Invalid value for {Name}.{key} at {source.Span}.");
            }
            return true;
        }
        public Dictionary<string, AttrVal>.Enumerator GetEnumerator()
        {
            Pending?.Clear();
            return _values.GetEnumerator();
        }
    }

    private sealed record AttrVal(
        string? StrVal = null,
        ulong? IntVal = null,
        double? FloatVal = null,
        bool? BoolVal = null,
        List<ulong>? IntList = null,
        List<string>? StrList = null,
        UnitKind Unit = UnitKind.None);

    private Token Cur => _idx < _tokens.Count ? _tokens[_idx] : _tokens[^1];
    private Token Next() => _idx < _tokens.Count ? _tokens[_idx++] : _tokens[^1];
    private bool Check(TokenKind kind) => Cur.Kind == kind;
    private bool CheckIdent(string text) => Cur.Kind == TokenKind.Ident && Cur.Text.Equals(text, StringComparison.OrdinalIgnoreCase);

    private bool Match(TokenKind kind)
    {
        if (Cur.Kind == kind) { _idx++; return true; }
        return false;
    }

    private Token Expect(TokenKind kind, string expectedDesc)
    {
        if (Cur.Kind == kind) return Next();
        _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF100",
            $"Expected {expectedDesc}, found '{Cur.Text}' ({Cur.Kind})", Cur.Span));
        // Advance past stray punctuation/tokens only when not at a structural recovery boundary
        if (Cur.Kind is not (TokenKind.Eof or TokenKind.RBrace or TokenKind.At or TokenKind.LBrace))
            _idx++;
        return Cur;
    }

    /// <summary>
    /// Panic-mode error recovery: skips tokens until the next safe declaration boundary
    /// so every remaining syntax error in the input file is reported in a single pass.
    /// </summary>
    private void SynchronizeToFieldOrRegBoundary()
    {
        while (!Check(TokenKind.Eof) && !Check(TokenKind.RBrace) && !Check(TokenKind.At)
               && !CheckIdent("field") && !CheckIdent("reg") && !CheckIdent("enum")
               && !CheckIdent("const") && !CheckIdent("mailbox") && !CheckIdent("mem_window"))
        {
            Next();
        }
    }

    private string ConsumeDocComments()
    {
        var lines = new List<string>();
        while (Check(TokenKind.DocComment))
            lines.Add(Next().Text);
        return string.Join(" ", lines).Trim();
    }

    private List<Attr> ParseAttributes(RegisterBlock block)
    {
        var list = new List<Attr>();
        while (Check(TokenKind.At))
        {
            var span = Next().Span;
            var nameTok = Expect(TokenKind.Ident, "attribute name");
            var args = new Arguments(nameTok.Text, _trace);
            if (_trace != null) _tracked.Add(args);
            if (Match(TokenKind.LParen))
            {
                while (!Check(TokenKind.RParen) && !Check(TokenKind.Eof))
                {
                    var keyTok = Expect(TokenKind.Ident, "attribute argument name");
                    Expect(TokenKind.Equals, "'='");
                    int start = _idx;
                    var argument = ParseAttrValue(block);
                    if (_trace != null)
                        args.Pending![keyTok.Text] = (string.Concat(_tokens.GetRange(start, _idx - start).Select(t => t.Text)), keyTok.Span);
                    if (!args.TryAdd(keyTok.Text, argument))
                        _diagnostics.Add(new(DiagnosticSeverity.Error, "AUD001", $"Duplicate attribute argument '{keyTok.Text}'.", keyTok.Span));
                    if (!Match(TokenKind.Comma)) break;
                }
                Expect(TokenKind.RParen, "')'");
            }
            list.Add(new Attr(nameTok.Text, args, span));
        }
        return list;
    }

    private AttrVal ParseAttrValue(RegisterBlock block)
    {
        if (Check(TokenKind.String))
            return new AttrVal(StrVal: Next().Text);

        if (Check(TokenKind.Float))
        {
            var t = Next();
            return new AttrVal(FloatVal: t.FloatValue, IntVal: t.IntValue, Unit: t.Unit);
        }

        if (CheckIdent("true")) { Next(); return new AttrVal(BoolVal: true, IntVal: 1); }
        if (CheckIdent("false")) { Next(); return new AttrVal(BoolVal: false, IntVal: 0); }

        if (Match(TokenKind.LBracket))
        {
            // Support both numeric arrays [0x53, 0x54, 0x41] AND typed identifier/string arrays [direct, axi4_lite, tlul]
            if (Check(TokenKind.Ident) && !block.Constants.ContainsKey(Cur.Text) && !block.Params.ContainsKey(Cur.Text)
                && PeekKind(1) is TokenKind.Comma or TokenKind.RBracket
                || Check(TokenKind.String))
            {
                var strItems = new List<string>();
                while (!Check(TokenKind.RBracket) && !Check(TokenKind.Eof))
                {
                    strItems.Add(Check(TokenKind.String) ? Next().Text : Expect(TokenKind.Ident, "identifier").Text);
                    if (!Match(TokenKind.Comma)) break;
                }
                Expect(TokenKind.RBracket, "']'");
                return new AttrVal(StrList: strItems, StrVal: string.Join(", ", strItems));
            }
            var items = new List<ulong>();
            while (!Check(TokenKind.RBracket) && !Check(TokenKind.Eof))
            {
                items.Add(ParseExpr(block));
                if (!Match(TokenKind.Comma)) break;
            }
            Expect(TokenKind.RBracket, "']'");
            return new AttrVal(IntList: items);
        }

        if (Check(TokenKind.Number) || Check(TokenKind.LParen) || Check(TokenKind.Ident))
        {
            if (Check(TokenKind.Number) && Cur.Unit != UnitKind.None && PeekKind(1) is TokenKind.Comma or TokenKind.RParen)
            {
                var t = Next();
                return new AttrVal(IntVal: t.IntValue, FloatVal: t.FloatValue, Unit: t.Unit);
            }
            // Could be constant expression or bare identifier string
            if (Check(TokenKind.Ident) && !block.Constants.ContainsKey(Cur.Text) && !block.Params.ContainsKey(Cur.Text)
                && PeekKind(1) is TokenKind.Comma or TokenKind.RParen)
            {
                return new AttrVal(StrVal: Next().Text);
            }
            ulong v = ParseExpr(block);
            return new AttrVal(IntVal: v, FloatVal: v);
        }

        _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF101",
            $"Unexpected attribute value token '{Cur.Text}'", Cur.Span));
        Next();
        return new AttrVal();
    }

    private TokenKind PeekKind(int offset) =>
        _idx + offset < _tokens.Count ? _tokens[_idx + offset].Kind : TokenKind.Eof;

    private RegisterBlock ParseDocument()
    {
        var block = new RegisterBlock { Packing = _packing };
        foreach (var (k, v) in _paramOverrides)
            block.Params[k] = v;

        // Parse top-level preamble items: import "...", const, param, enum, group, and leading @banner/@regblock attributes
        string pendingDoc = "";
        var pendingAttrs = new List<Attr>();
        while (!Check(TokenKind.Eof))
        {
            string doc = ConsumeDocComments();
            if (!string.IsNullOrEmpty(doc)) pendingDoc = doc;

            if (CheckIdent("import"))
            {
                ParseImport(block);
                continue;
            }
            if (CheckIdent("const"))
            {
                ParseConstDecl(block);
                continue;
            }
            if (CheckIdent("param"))
            {
                ParseParamDecl(block);
                continue;
            }
            if (CheckIdent("enum"))
            {
                block.Enums.Add(ParseEnum(block, pendingDoc));
                pendingDoc = "";
                continue;
            }
            if (CheckIdent("group"))
            {
                var grp = ParseGroupDecl(block, pendingDoc);
                block.Groups[grp.Name] = grp;
                pendingDoc = "";
                continue;
            }
            if (Check(TokenKind.At))
            {
                pendingAttrs.AddRange(ParseAttributes(block));
                continue;
            }
            break;
        }

        if (string.IsNullOrEmpty(pendingDoc))
            pendingDoc = ConsumeDocComments();

        block.Description = pendingDoc;
        // Bind before the handlers consume keys. The block name follows the attributes.
        var blockName = _idx + 1 < _tokens.Count ? _tokens[_idx + 1].Span : Cur.Span;
        foreach (var attr in pendingAttrs)
            attr.Args.Bind(blockName, attr.Name == "uart_debug" ? "uart_" : "");
        ApplyBlockAttributes(block, pendingAttrs);

        if (CheckIdent("block") || CheckIdent("regblock"))
        {
            Next();
            var nameTok = Expect(TokenKind.Ident, "block name");
            if (string.IsNullOrEmpty(block.Name) || block.Name == "regblock")
                block.Name = nameTok.Text;
            block.Span = nameTok.Span;
            Expect(TokenKind.LBrace, "'{'");
            ulong autoOffset = 0;
            ParseBlockStatements(block, ref autoOffset);
            Expect(TokenKind.RBrace, "'}'");
        }
        else if (!Check(TokenKind.Eof))
        {
            _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF102",
                $"Expected 'block <name> {{ ... }}', found '{Cur.Text}'", Cur.Span));
        }

        return block;
    }

    private void ParseImport(RegisterBlock block)
    {
        var kw = Next(); // 'import'
        var pathTok = Expect(TokenKind.String, "import file path string");
        Match(TokenKind.Semi);

        string rawPath = pathTok.Text;
        string? baseDir = (!string.IsNullOrEmpty(_file) && _file != "<input>")
            ? Path.GetDirectoryName(Path.GetFullPath(_file))
            : Directory.GetCurrentDirectory();
        string fullPath = Path.IsPathRooted(rawPath) ? rawPath : Path.GetFullPath(Path.Combine(baseDir ?? ".", rawPath));

        if (_buffers?.ContainsKey(fullPath) != true && !File.Exists(fullPath))
        {
            _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF110",
                $"Imported file '{rawPath}' not found (resolved to '{fullPath}').", pathTok.Span));
            return;
        }
        block.ImportEdges.Add((_file, fullPath));
        if (!_visitedImports.Add(fullPath))
            return; // Already imported (cycle-safe)

        block.Imports.Add(rawPath);
        string src = _buffers != null && _buffers.TryGetValue(fullPath, out var edited) ? edited : File.ReadAllText(fullPath);
        var (imported, impDiags) = ParseCore(src, fullPath, _paramOverrides, _visitedImports, null, _buffers, _trace);
        block.ImportEdges.AddRange(imported.ImportEdges);
        _diagnostics.AddRange(impDiags);

        // Merge imported constants, params, enums, groups, and banner defaults
        foreach (var (k, v) in imported.Constants) block.Constants.TryAdd(k, v);
        foreach (var (k, v) in imported.Params) block.Params.TryAdd(k, v);
        foreach (var ed in imported.Enums)
            if (block.FindEnum(ed.Name) is null) block.Enums.Add(ed);
        foreach (var (k, g) in imported.Groups) block.Groups.TryAdd(k, g);
        if (imported.Banner.HasAnyContent)
        {
            block.Banner.Copyright ??= imported.Banner.Copyright;
            block.Banner.License ??= imported.Banner.License;
            block.Banner.Author ??= imported.Banner.Author;
            block.Banner.Classification ??= imported.Banner.Classification;
            block.Banner.Header ??= imported.Banner.Header;
            block.Banner.Footer ??= imported.Banner.Footer;
            foreach (var (k, v) in imported.Banner.TargetHeaders) block.Banner.TargetHeaders.TryAdd(k, v);
            foreach (var (k, v) in imported.Banner.TargetFooters) block.Banner.TargetFooters.TryAdd(k, v);
        }
    }

    private void ParseConstDecl(RegisterBlock block)
    {
        Next(); // 'const'
        var cname = Expect(TokenKind.Ident, "constant name");
        Expect(TokenKind.Equals, "'='");
        ulong val = ParseExpr(block);
        Match(TokenKind.Semi);
        block.Constants[cname.Text] = val;
    }

    private void ParseParamDecl(RegisterBlock block)
    {
        Next(); // 'param'
        var pname = Expect(TokenKind.Ident, "parameter name");
        Expect(TokenKind.Equals, "'='");
        ulong defaultVal = CheckIdent("true") ? (Next(), 1UL).Item2
            : CheckIdent("false") ? (Next(), 0UL).Item2
            : ParseExpr(block);
        Match(TokenKind.Semi);
        // Preserve CLI override if already provided in _paramOverrides!
        if (_paramOverrides.TryGetValue(pname.Text, out ulong ov))
            block.Params[pname.Text] = ov;
        else
            block.Params[pname.Text] = defaultVal;
    }

    private RegisterGroupDef ParseGroupDecl(RegisterBlock block, string doc)
    {
        Next(); // 'group'
        var gName = Expect(TokenKind.Ident, "group name");
        var grp = new RegisterGroupDef { Name = gName.Text, Description = doc, Span = gName.Span };
        Expect(TokenKind.LBrace, "'{'");
        ulong localOff = 0;
        while (!Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
        {
            string rDoc = ConsumeDocComments();
            var rAttrs = ParseAttributes(block);
            if (string.IsNullOrEmpty(rDoc)) rDoc = ConsumeDocComments();
            if (Check(TokenKind.RBrace)) break;
            if (CheckIdent("reg"))
            {
                var rAttr = rAttrs.FirstOrDefault(a => a.Name.Equals("reg", StringComparison.OrdinalIgnoreCase));
                var r = ParseRegister(block, rDoc, rAttr, localOff);
                grp.Registers.Add(r);
                localOff = Math.Max(localOff, r.Offset + block.AddrStride);
            }
            else if (CheckIdent("align"))
            {
                Next();
                ulong a = ParseExpr(block);
                Match(TokenKind.Semi);
                if (a > 0 && localOff % a != 0) localOff = ((localOff + a - 1) / a) * a;
            }
            else if (CheckIdent("reserve"))
            {
                Next();
                localOff += ParseExpr(block);
                Match(TokenKind.Semi);
            }
            else
            {
                _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF111",
                    $"Unexpected token '{Cur.Text}' inside group '{grp.Name}'", Cur.Span));
                Next();
            }
        }
        Expect(TokenKind.RBrace, "'}'");
        return grp;
    }

    private void ApplyBlockAttributes(RegisterBlock block, List<Attr> attrs)
    {
        foreach (var attr in attrs)
        {
            if (attr.Name.Equals("regblock", StringComparison.OrdinalIgnoreCase))
            {
                if (attr.Args.TryGetValue("name", out var n) && n.StrVal is not null) block.Name = n.StrVal;
                if (attr.Args.TryGetValue("version", out var v) && v.StrVal is not null) block.Version = v.StrVal;
                if (attr.Args.TryGetValue("desc", out var d) && d.StrVal is not null) block.Description = d.StrVal;
                if (attr.Args.TryGetValue("addr_width", out var aw) && aw.IntVal is { } awv) block.AddrWidth = (int)awv;
                if (attr.Args.TryGetValue("data_width", out var dw) && dw.IntVal is { } dwv) block.DataWidth = (int)dwv;
                if (attr.Args.TryGetValue("addr_stride", out var astr) && astr.IntVal is { } astrv) block.ExplicitAddrStride = astrv;
                if (attr.Args.TryGetValue("auto_health", out var ah) && ah.BoolVal is { } ahv) block.AutoHealth = ahv;
                if (attr.Args.TryGetValue("health_base", out var hb) && hb.IntVal is { } hbv) block.HealthBaseOffset = hbv;

                if (attr.Args.TryGetValue("bus", out var bus))
                {
                    if (bus.StrList is { Count: > 0 })
                    {
                        block.Buses.Clear();
                        foreach (var part in bus.StrList)
                            block.Buses.Add(ParseBusProtocol(part, attr.Span));
                    }
                    else if (bus.StrVal is not null)
                    {
                        block.Buses.Clear();
                        foreach (var part in bus.StrVal.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            block.Buses.Add(ParseBusProtocol(part, attr.Span));
                    }
                }

                if (attr.Args.TryGetValue("endian", out var end) && end.StrVal is not null)
                {
                    block.Endian = ParseEndian(end.StrVal, attr.Span);
                    block.BusEndian = block.Endian;
                }
                if (attr.Args.TryGetValue("bus_endian", out var bend) && bend.StrVal is not null)
                    block.BusEndian = ParseEndian(bend.StrVal, attr.Span);
                if (attr.Args.TryGetValue("bit_order", out var bo) && bo.StrVal is not null)
                    block.BitOrder = ParseBitOrder(bo.StrVal, attr.Span);
                if (attr.Args.TryGetValue("vendor", out var vend) && vend.StrVal is not null)
                    block.Vendor = ParseVendor(vend.StrVal, attr.Span);
                if (attr.Args.TryGetValue("reset", out var rst) && rst.StrVal is not null)
                    block.Reset = ParseReset(rst.StrVal, attr.Span);
                if (attr.Args.TryGetValue("bit_packing", out var bp) && bp.StrVal is not null)
                    block.BitPacking = ParseBitPacking(bp.StrVal, attr.Span);
                if (attr.Args.TryGetValue("scrub_period", out var sp) && sp.IntVal is { } spv)
                    block.DefaultScrubPeriod = (int)spv;
                if (attr.Args.TryGetValue("clk_hz", out var bclk) && bclk.IntVal is { } bclkv)
                    block.BusClockHz = bclkv;
                else if (attr.Args.TryGetValue("clk", out var bclku) && bclku.IntVal is { } bclkuv)
                    block.BusClockHz = bclkuv;
                if (attr.Args.TryGetValue("cdc_bridge", out var cb) && cb.BoolVal is { } cbv)
                    block.CdcBridge = cbv;
                if (attr.Args.TryGetValue("cdc_bridge_stages", out var cbs) && cbs.IntVal is { } cbsv)
                    block.CdcBridgeStages = (int)cbsv;
                if (attr.Args.TryGetValue("cdc_bridge_timeout_w", out var cbt) && cbt.IntVal is { } cbtv)
                    block.CdcBridgeTimeoutW = (int)cbtv;
            }
            else if (attr.Name.Equals("uart_debug", StringComparison.OrdinalIgnoreCase))
            {
                block.UartDebug.Enabled = true;
                if (attr.Args.TryGetValue("enable", out var en) && en.BoolVal is { } env) block.UartDebug.Enabled = env;
                if (attr.Args.TryGetValue("clk_hz", out var chz) && chz.IntVal is { } chzv)
                {
                    block.UartDebug.ClockHz = chzv;
                    block.BusClockHz = chzv;
                }
                if (attr.Args.TryGetValue("baud", out var bd) && bd.IntVal is { } bdv) block.UartDebug.BaudRate = (int)bdv;
                if (attr.Args.TryGetValue("timeout_ms", out var tm) && tm.IntVal is { } tmv) block.UartDebug.TimeoutMs = (int)tmv;
            }
            else if (attr.Name.Equals("spi_slave", StringComparison.OrdinalIgnoreCase))
            {
                block.SpiSlaveEnabled = !attr.Args.TryGetValue("enable", out var en) || en.BoolVal != false;
            }
            else if (attr.Name.Equals("ext_chip", StringComparison.OrdinalIgnoreCase))
            {
                block.ExtChipAdapterEnabled = !attr.Args.TryGetValue("enable", out var en) || en.BoolVal != false;
                if (attr.Args.TryGetValue("clk_div", out var cd) && cd.IntVal is { } cdv)
                    block.ExtChipClkDiv = (int)cdv;
            }
            else if (attr.Name.Equals("banner", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var (k, v) in attr.Args)
                {
                    if (v.StrVal is null) continue;
                    string kl = k.ToLowerInvariant();
                    switch (kl)
                    {
                        case "copyright": block.Banner.Copyright = v.StrVal; break;
                        case "license": block.Banner.License = v.StrVal; break;
                        case "author": block.Banner.Author = v.StrVal; break;
                        case "classification": block.Banner.Classification = v.StrVal; break;
                        case "header": block.Banner.Header = v.StrVal; break;
                        case "footer": block.Banner.Footer = v.StrVal; break;
                        default:
                            if (kl.EndsWith("_header", StringComparison.Ordinal))
                                block.Banner.TargetHeaders[kl[..^7]] = v.StrVal;
                            else if (kl.EndsWith("_footer", StringComparison.Ordinal))
                                block.Banner.TargetFooters[kl[..^7]] = v.StrVal;
                            break;
                    }
                }
            }
        }
    }

    private void ParseBlockStatements(RegisterBlock block, ref ulong autoOffset)
    {
        while (!Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
        {
            string doc = ConsumeDocComments();
            var attrs = ParseAttributes(block);
            if (string.IsNullOrEmpty(doc))
                doc = ConsumeDocComments();

            // Standalone @clock_domain(...) or @lock(...) attributes without body
            bool consumedStandalone = false;
            var remainingAttrs = new List<Attr>();
            foreach (var attr in attrs)
            {
                if (attr.Name.Equals("clock_domain", StringComparison.OrdinalIgnoreCase))
                {
                    var dom = new ClockDomainDef
                    {
                        Name = attr.Args.TryGetValue("name", out var n) ? n.StrVal ?? "" : "",
                        ResetName = attr.Args.TryGetValue("reset", out var r) ? r.StrVal ?? "" : "",
                        FreqMhz = attr.Args.TryGetValue("freq_mhz", out var f) ? f.FloatVal ?? 100.0
                            : attr.Args.TryGetValue("freq", out var fu) && fu.FloatVal is { } fuv ? (fu.Unit == UnitKind.FreqHz ? fuv / 1_000_000.0 : fuv)
                            : 100.0,
                        Description = doc,
                        Span = attr.Span
                    };
                    if (string.IsNullOrEmpty(dom.ResetName))
                        dom.ResetName = dom.Name + "_rst_n";
                    block.ClockDomains.Add(dom);
                    consumedStandalone = true;
                }
                else if (attr.Name.Equals("lock", StringComparison.OrdinalIgnoreCase))
                {
                    var lockDef = ParseLockAttr(block, attr, doc, autoOffset);
                    block.Locks.Add(lockDef);
                    autoOffset = Math.Max(autoOffset, lockDef.Offset + block.AddrStride);
                    consumedStandalone = true;
                }
                else
                {
                    remainingAttrs.Add(attr);
                }
            }

            if (consumedStandalone && remainingAttrs.Count == 0 && !CheckIdent("reg") && !CheckIdent("enum") && !CheckIdent("const"))
                continue;

            if (Check(TokenKind.RBrace) || Check(TokenKind.Eof))
                break;

            if (CheckIdent("import"))
            {
                ParseImport(block);
            }
            else if (CheckIdent("const"))
            {
                ParseConstDecl(block);
            }
            else if (CheckIdent("param"))
            {
                ParseParamDecl(block);
            }
            else if (CheckIdent("align"))
            {
                Next();
                ulong a = ParseExpr(block);
                Match(TokenKind.Semi);
                if (a > 0 && autoOffset % a != 0)
                    autoOffset = ((autoOffset + a - 1) / a) * a;
            }
            else if (CheckIdent("reserve"))
            {
                Next();
                ulong bytes = ParseExpr(block);
                Match(TokenKind.Semi);
                autoOffset += bytes;
            }
            else if (CheckIdent("pack")) ParsePack(block, remainingAttrs, ref autoOffset);
            else if (CheckIdent("group"))
            {
                var grp = ParseGroupDecl(block, doc);
                block.Groups[grp.Name] = grp;
            }
            else if (CheckIdent("instantiate"))
            {
                ParseInstantiate(block, ref autoOffset);
            }
            else if (CheckIdent("invariant"))
            {
                ParseInvariant(block, doc);
            }
            else if (CheckIdent("if"))
            {
                ParseConditional(block, ref autoOffset);
            }
            else if (CheckIdent("enum"))
            {
                block.Enums.Add(ParseEnum(block, doc));
            }
            else if (CheckIdent("mailbox"))
            {
                var mboxAttr = remainingAttrs.FirstOrDefault(a => a.Name.Equals("mailbox", StringComparison.OrdinalIgnoreCase));
                Next(); // 'mailbox'
                var mNameTok = Expect(TokenKind.Ident, "mailbox group name");
                string mName = mboxAttr is not null && mboxAttr.Args.TryGetValue("name", out var mn) && mn.StrVal is not null
                    ? mn.StrVal : mNameTok.Text;
                string mDom = mboxAttr is not null && mboxAttr.Args.TryGetValue("domain", out var md) && md.StrVal is not null
                    ? md.StrVal : "";
                int mStages = mboxAttr is not null && mboxAttr.Args.TryGetValue("cdc_stages", out var ms) && ms.IntVal is { } msv
                    ? (int)msv : 2;
                Expect(TokenKind.LBrace, "'{'");
                var members = new List<RegisterDef>();
                while (!Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
                {
                    string mDoc = ConsumeDocComments();
                    var mAttrs = ParseAttributes(block);
                    if (string.IsNullOrEmpty(mDoc)) mDoc = ConsumeDocComments();
                    if (Check(TokenKind.RBrace)) break;
                    var rAttr = mAttrs.FirstOrDefault(a => a.Name.Equals("reg", StringComparison.OrdinalIgnoreCase));
                    var mr = ParseRegister(block, mDoc, rAttr, autoOffset);
                    mr.MailboxGroup = mName;
                    mr.CdcKind = CdcKind.Mailbox;
                    if (string.IsNullOrEmpty(mr.ClockDomain)) mr.ClockDomain = mDom;
                    if (rAttr is null || !rAttr.Args.ContainsKey("cdc_stages")) mr.CdcStages = mStages;
                    members.Add(mr);
                    block.Registers.Add(mr);
                    autoOffset = Math.Max(autoOffset, mr.Offset + block.AddrStride);
                }
                Expect(TokenKind.RBrace, "'}'");
                if (members.Count > 0 && !members.Any(x => x.MailboxCommit))
                    members[^1].MailboxCommit = true;
            }
            else if (CheckIdent("mem_window"))
            {
                var mwAttr = remainingAttrs.FirstOrDefault(a => a.Name.Equals("mem_window", StringComparison.OrdinalIgnoreCase) || a.Name.Equals("reg", StringComparison.OrdinalIgnoreCase));
                Next(); // 'mem_window'
                var mTok = Expect(TokenKind.Ident, "memory window name");
                int depth = mwAttr is not null && mwAttr.Args.TryGetValue("depth", out var dp) && dp.IntVal is { } dpv ? (int)dpv : 16;
                ulong mOff = mwAttr is not null && mwAttr.Args.TryGetValue("offset", out var mo) && mo.IntVal is { } mov ? mov
                    : mwAttr is not null && mwAttr.Args.TryGetValue("reg_num", out var mrn) && mrn.IntVal is { } mrnv ? mrnv * block.AddrStride
                    : autoOffset;
                Match(TokenKind.Semi);
                var mw = new RegisterDef
                {
                    Name = mTok.Text,
                    Offset = mOff,
                    Width = block.DataWidth,
                    Kind = RegisterKind.MemWindow,
                    MemDepth = Math.Max(1, depth),
                    Description = string.IsNullOrEmpty(doc) ? $"Burst-accessible {depth}-word memory window ({depth * (int)block.AddrStride} bytes)" : doc,
                    Span = mTok.Span
                };
                mw.Fields.Add(new FieldDef
                {
                    Name = "DATA",
                    Lsb = 0,
                    Msb = block.DataWidth - 1,
                    DeclaredLow = 0,
                    DeclaredHigh = block.DataWidth - 1,
                    Access = FieldAccess.Rw,
                    HwAccess = HwAccess.ReadWrite,
                    Description = $"Word element [0..{depth - 1}] inside {mTok.Text} burst memory window."
                });
                block.Registers.Add(mw);
                autoOffset = Math.Max(autoOffset, mOff + (ulong)mw.MemDepth * block.AddrStride);
            }
            else if (CheckIdent("reg"))
            {
                var bankAttr = remainingAttrs.FirstOrDefault(a => a.Name.Equals("bank", StringComparison.OrdinalIgnoreCase));
                var regAttr = remainingAttrs.FirstOrDefault(a => a.Name.Equals("reg", StringComparison.OrdinalIgnoreCase));
                var regTemplate = ParseRegister(block, doc, regAttr, autoOffset);

                if (bankAttr is not null)
                {
                    string bankName = bankAttr.Args.TryGetValue("name", out var bn) && bn.StrVal is not null
                        ? bn.StrVal : regTemplate.Name;
                    int count = bankAttr.Args.TryGetValue("count", out var bc) && bc.IntVal is { } bcv ? (int)bcv : 1;
                    ulong baseOff = bankAttr.Args.TryGetValue("offset", out var bo) && bo.IntVal is { } bov ? bov
                        : bankAttr.Args.TryGetValue("reg_num", out var brn) && brn.IntVal is { } brnv ? brnv * block.AddrStride
                        : bankAttr.Args.TryGetValue("index", out var bix) && bix.IntVal is { } bixv ? bixv * block.AddrStride
                        : regTemplate.Offset;
                    ulong stride = bankAttr.Args.TryGetValue("stride", out var bs) && bs.IntVal is { } bsv ? bsv : block.AddrStride;

                    for (int i = 0; i < count; i++)
                    {
                        var clone = CloneRegister(regTemplate, $"{bankName}_{i}_{regTemplate.Name}", baseOff + (ulong)i * stride, bankName, i);
                        block.Registers.Add(clone);
                        autoOffset = Math.Max(autoOffset, clone.Offset + block.AddrStride);
                    }
                }
                else if (regTemplate.Width > block.DataWidth)
                {
                    foreach (var part in WideRegisters.Split(block, regTemplate, _diagnostics))
                    {
                        block.Registers.Add(part);
                        autoOffset = Math.Max(autoOffset, part.Offset + block.AddrStride);
                    }
                }
                else
                {
                    block.Registers.Add(regTemplate);
                    ulong span = regTemplate.Kind == RegisterKind.MemWindow ? (ulong)regTemplate.MemDepth * block.AddrStride : block.AddrStride;
                    autoOffset = Math.Max(autoOffset, regTemplate.Offset + span);
                }
            }
            else
            {
                _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF103",
                    $"Unexpected token '{Cur.Text}' in block body", Cur.Span));
                Next();
            }
        }
    }

    private void ParseInstantiate(RegisterBlock block, ref ulong autoOffset)
    {
        var kw = Next(); // 'instantiate'
        var grpTok = Expect(TokenKind.Ident, "group name");
        var pfxTok = Expect(TokenKind.Ident, "instance prefix");

        int count = 1;
        bool isArray = false;
        if (Match(TokenKind.LBracket))
        {
            count = Math.Max(1, (int)ParseExpr(block));
            Expect(TokenKind.RBracket, "']'");
            isArray = true;
        }

        ulong baseOff = autoOffset;
        if (Match(TokenKind.At))
            baseOff = ParseExpr(block);

        ulong stride = 0;
        if (Match(TokenKind.PlusEq))
            stride = ParseExpr(block);
        Match(TokenKind.Semi);

        if (!block.Groups.TryGetValue(grpTok.Text, out var grp))
        {
            _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF112",
                $"Unknown register group '{grpTok.Text}' in instantiate statement.", grpTok.Span));
            return;
        }

        ulong naturalSize = grp.Registers.Count == 0
            ? block.AddrStride
            : grp.Registers.Max(r => r.Offset + block.AddrStride);
        if (stride == 0) stride = naturalSize;

        for (int i = 0; i < count; i++)
        {
            ulong instBase = baseOff + (ulong)i * stride;
            foreach (var tmpl in grp.Registers)
            {
                string instName = isArray ? $"{pfxTok.Text}{i}_{tmpl.Name}" : $"{pfxTok.Text}_{tmpl.Name}";
                var clone = CloneRegister(tmpl, instName, instBase + tmpl.Offset, pfxTok.Text, isArray ? i : null);
                block.Registers.Add(clone);
                autoOffset = Math.Max(autoOffset, clone.Offset + block.AddrStride);
            }
        }
    }

    private void ParseInvariant(RegisterBlock block, string doc)
    {
        var kw = Next(); // 'invariant'
        string name = Check(TokenKind.String) ? Next().Text : Expect(TokenKind.Ident, "invariant name").Text;
        Expect(TokenKind.Colon, "':'");

        var exprTokens = new List<string>();
        while (!Check(TokenKind.Semi) && !Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
            exprTokens.Add(Next().Text);
        Match(TokenKind.Semi);

        string expr = string.Join(" ", exprTokens)
            .Replace(" . ", ".").Replace(" :: ", "::")
            .Replace("( ", "(").Replace(" )", ")").Replace("! ", "!");
        block.Invariants.Add(new InvariantDef
        {
            Name = name,
            Expression = expr.Trim(),
            Description = string.IsNullOrEmpty(doc) ? name : doc,
            Span = kw.Span
        });
    }

    private void ParseConditional(RegisterBlock block, ref ulong autoOffset)
    {
        Next(); // 'if'
        bool hasParen = Match(TokenKind.LParen);
        bool cond = ParseBoolOr(block);
        if (hasParen) Expect(TokenKind.RParen, "')'");

        Expect(TokenKind.LBrace, "'{'");
        if (cond)
        {
            ParseBlockStatements(block, ref autoOffset);
            Expect(TokenKind.RBrace, "'}'");
            if (CheckIdent("else"))
            {
                Next();
                if (CheckIdent("if")) SkipConditional();
                else SkipBraceBlock();
            }
        }
        else
        {
            SkipUntilMatchingRBrace();
            if (CheckIdent("else"))
            {
                Next();
                if (CheckIdent("if"))
                {
                    ParseConditional(block, ref autoOffset);
                }
                else
                {
                    Expect(TokenKind.LBrace, "'{'");
                    ParseBlockStatements(block, ref autoOffset);
                    Expect(TokenKind.RBrace, "'}'");
                }
            }
        }
    }

    private void SkipConditional()
    {
        Next(); // 'if'
        while (!Check(TokenKind.LBrace) && !Check(TokenKind.Eof)) Next();
        SkipBraceBlock();
        if (CheckIdent("else"))
        {
            Next();
            if (CheckIdent("if")) SkipConditional();
            else SkipBraceBlock();
        }
    }

    private void SkipBraceBlock()
    {
        if (!Match(TokenKind.LBrace)) return;
        SkipUntilMatchingRBrace();
    }

    private void SkipUntilMatchingRBrace()
    {
        int depth = 1;
        while (!Check(TokenKind.Eof) && depth > 0)
        {
            if (Check(TokenKind.LBrace)) depth++;
            else if (Check(TokenKind.RBrace)) depth--;
            Next();
        }
    }

    private bool ParseBoolOr(RegisterBlock block)
    {
        bool left = ParseBoolAnd(block);
        while (Match(TokenKind.OrOr))
        {
            bool right = ParseBoolAnd(block);
            left = left || right;
        }
        return left;
    }

    private bool ParseBoolAnd(RegisterBlock block)
    {
        bool left = ParseBoolNot(block);
        while (Match(TokenKind.AndAnd))
        {
            bool right = ParseBoolNot(block);
            left = left && right;
        }
        return left;
    }

    private bool ParseBoolNot(RegisterBlock block)
    {
        if (Match(TokenKind.Bang)) return !ParseBoolNot(block);
        ulong lhs = ParseExpr(block);
        if (Match(TokenKind.EqEq))   return lhs == ParseExpr(block);
        if (Match(TokenKind.BangEq)) return lhs != ParseExpr(block);
        if (Match(TokenKind.Lt))     return lhs < ParseExpr(block);
        if (Match(TokenKind.Le))     return lhs <= ParseExpr(block);
        if (Match(TokenKind.Gt))     return lhs > ParseExpr(block);
        if (Match(TokenKind.Ge))     return lhs >= ParseExpr(block);
        return lhs != 0;
    }

    private LockDef ParseLockAttr(RegisterBlock block, Attr attr, string doc, ulong defaultOffset)
    {
        ulong unlockCycles = 0;
        if (attr.Args.TryGetValue("unlock_timeout_cycles", out var ut) && ut.IntVal is { } utv) unlockCycles = utv;
        else if (attr.Args.TryGetValue("timeout_cycles", out var t) && t.IntVal is { } tv) unlockCycles = tv;
        else if (attr.Args.TryGetValue("unlock_timeout", out var utu) && utu.FloatVal is { } utuv)
            unlockCycles = utu.Unit == UnitKind.TimeSec ? (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * utuv)) : (ulong)Math.Max(0.0, utuv);
        else if (attr.Args.TryGetValue("unlock_timeout_ms", out var utms) && utms.FloatVal is { } utmsv)
            unlockCycles = (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * utmsv / 1000.0));
        else if (attr.Args.TryGetValue("unlock_timeout_s", out var uts) && uts.FloatVal is { } utsv)
            unlockCycles = (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * utsv));

        ulong seqCycles = 0;
        if (attr.Args.TryGetValue("seq_timeout_cycles", out var st) && st.IntVal is { } stv) seqCycles = stv;
        else if (attr.Args.TryGetValue("seq_timeout", out var stu) && stu.FloatVal is { } stuv)
            seqCycles = stu.Unit == UnitKind.TimeSec ? (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * stuv)) : (ulong)Math.Max(0.0, stuv);
        else if (attr.Args.TryGetValue("seq_timeout_ms", out var stms) && stms.FloatVal is { } stmsv)
            seqCycles = (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * stmsv / 1000.0));
        else if (attr.Args.TryGetValue("seq_timeout_us", out var stus) && stus.FloatVal is { } stusv)
            seqCycles = (ulong)Math.Max(1.0, Math.Round(block.BusClockHz * stusv / 1_000_000.0));

        int keyWidth = attr.Args.TryGetValue("key_width", out var kw) && kw.IntVal is { } kwv ? (int)kwv : 0;

        ulong resolvedOff = defaultOffset;
        ulong? regNum = null;
        if (attr.Args.TryGetValue("offset", out var o) && o.IntVal is { } ov) resolvedOff = ov;
        else if (attr.Args.TryGetValue("reg_num", out var rn) && rn.IntVal is { } rnv) { regNum = rnv; resolvedOff = rnv * block.AddrStride; }
        else if (attr.Args.TryGetValue("index", out var ix) && ix.IntVal is { } ixv) { regNum = ixv; resolvedOff = ixv * block.AddrStride; }

        var l = new LockDef
        {
            Name = attr.Args.TryGetValue("name", out var n) ? n.StrVal ?? "LOCK" : "LOCK",
            Offset = resolvedOff,
            RegNum = regNum,
            KeyWidth = keyWidth,
            SeqTimeoutCycles = seqCycles,
            TimeoutCycles = unlockCycles,
            Description = string.IsNullOrEmpty(doc) ? $"Lock sequence controller for {n?.StrVal ?? "LOCK"}" : doc,
            Span = attr.Span
        };

        if (attr.Args.TryGetValue("mode", out var m) && m.StrVal is not null)
        {
            l.Mode = m.StrVal.ToLowerInvariant() switch
            {
                "sticky" or "key_sequence" => LockMode.Sticky,
                "auto_relock" or "auto_relock_after_write" or "oneshot" => LockMode.AutoRelockAfterWrite,
                "lock_until_reset" or "regwen" or "write_once" => LockMode.LockUntilReset,
                _ => ReportDefault(LockMode.Sticky, $"Unknown lock mode '{m.StrVal}' (valid: sticky, auto_relock_after_write, lock_until_reset).", attr.Span)
            };
        }

        if (attr.Args.TryGetValue("key_ascii", out var ka) && !string.IsNullOrEmpty(ka.StrVal))
        {
            foreach (char ch in ka.StrVal) l.Keys.Add((byte)ch);
            if (l.KeyWidth == 0) l.KeyWidth = 8;
        }
        else if (attr.Args.TryGetValue("key_bytes", out var kb) && kb.IntList is not null)
        {
            l.Keys.AddRange(kb.IntList);
            if (l.KeyWidth == 0) l.KeyWidth = 8;
        }
        else if (attr.Args.TryGetValue("keys", out var ks) && ks.IntList is not null)
            l.Keys.AddRange(ks.IntList);
        else if (attr.Args.TryGetValue("key", out var k) && k.IntVal is { } kv)
            l.Keys.Add(kv);

        return l;
    }

    private EnumDef ParseEnum(RegisterBlock block, string doc)
    {
        Next(); // 'enum'
        var nameTok = Expect(TokenKind.Ident, "enum name");
        int width = 32;
        if (Match(TokenKind.Colon))
        {
            var typeTok = Expect(TokenKind.Ident, "enum bit type (e.g. u3)");
            if (typeTok.Text.StartsWith('u') && int.TryParse(typeTok.Text[1..], out int w))
                width = w;
            else
                _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF104",
                    $"Invalid enum width type '{typeTok.Text}', expected e.g. u3", typeTok.Span));
        }

        var ed = new EnumDef { Name = nameTok.Text, Width = width, Description = doc, Span = nameTok.Span };
        Expect(TokenKind.LBrace, "'{'");
        while (!Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
        {
            string entryDoc = ConsumeDocComments();
            if (Check(TokenKind.RBrace)) break;
            var eName = Expect(TokenKind.Ident, "enum member name");
            Expect(TokenKind.Equals, "'='");
            ulong val = ParseExpr(block);
            Match(TokenKind.Comma);
            string trailingDoc = ConsumeDocComments();
            ed.Entries.Add(new EnumEntry
            {
                Name = eName.Text,
                Value = val,
                Description = !string.IsNullOrEmpty(trailingDoc) ? trailingDoc : entryDoc
            });
        }
        Expect(TokenKind.RBrace, "'}'");
        return ed;
    }

    private RegisterDef ParseRegister(RegisterBlock block, string doc, Attr? regAttr, ulong defaultOffset)
    {
        Next(); // 'reg'
        var nameTok = Expect(TokenKind.Ident, "register name");
        regAttr?.Args.Bind(nameTok.Span);
        var reg = new RegisterDef
        {
            Name = nameTok.Text,
            Offset = defaultOffset,
            Width = block.DataWidth,
            Description = doc,
            Span = nameTok.Span
        };

        if (regAttr is not null)
        {
            if (regAttr.Args.TryGetValue("offset", out var off) && off.IntVal is { } offv) reg.Offset = offv;
            else if (regAttr.Args.TryGetValue("reg_num", out var rn) && rn.IntVal is { } rnv) { reg.RegNum = rnv; reg.Offset = rnv * block.AddrStride; }
            else if (regAttr.Args.TryGetValue("index", out var ix) && ix.IntVal is { } ixv) { reg.RegNum = ixv; reg.Offset = ixv * block.AddrStride; }
            if (regAttr.Args.TryGetValue("width", out var w) && w.IntVal is { } wv)
            {
                if (wv == 0 || wv > WideRegisters.MaximumBits)
                    _diagnostics.Add(new(DiagnosticSeverity.Error, "RF_WIDE", "Register width out of range.", regAttr.Span));
                else reg.Width = (int)wv;
            }
            if (regAttr.Args.TryGetValue("commit_group", out var commit))
                reg.CommitGroup = commit.StrVal ?? "";
            if (regAttr.Args.TryGetValue("snapshot_group", out var capture))
                reg.SnapshotGroup = capture.StrVal ?? "";
            if (regAttr.Args.TryGetValue("desc", out var d) && d.StrVal is not null) reg.Description = d.StrVal;
            if (regAttr.Args.TryGetValue("hardening", out var h) && h.StrVal is not null)
                reg.Hardening = ParseHardening(h.StrVal, regAttr.Span);
            if (regAttr.Args.TryGetValue("scrub", out var sc) && sc.BoolVal is { } scv)
            {
                reg.Scrub = scv;
                if (scv && reg.ScrubMode == ScrubMode.None) reg.ScrubMode = ScrubMode.Auto;
            }
            if (regAttr.Args.TryGetValue("scrub_mode", out var scm) && scm.StrVal is not null)
            {
                reg.ScrubMode = ParseScrubMode(scm.StrVal, regAttr.Span);
                reg.Scrub = reg.ScrubMode != ScrubMode.None;
            }
            if (regAttr.Args.TryGetValue("scrub_period", out var scp) && scp.IntVal is { } scpv)
            {
                reg.ScrubPeriod = (int)scpv;
                if (reg.ScrubPeriod > 0) { reg.ScrubMode = ScrubMode.Periodic; reg.Scrub = true; }
            }
            if (regAttr.Args.TryGetValue("write_mask", out var wm))
            {
                if (wm.BoolVal is true) reg.WriteMask = WriteMaskMode.UpperHalf;
                else if (wm.StrVal is not null) reg.WriteMask = ParseWriteMask(wm.StrVal, regAttr.Span);
            }
            if (regAttr.Args.TryGetValue("lock", out var lk) && lk.StrVal is not null) reg.LockName = lk.StrVal;
            if (regAttr.Args.TryGetValue("protected_by", out var pb) && pb.StrVal is not null) reg.LockName = pb.StrVal;
            if (regAttr.Args.TryGetValue("read_when", out var readWhen)) reg.ReadWhen = readWhen.StrVal ?? "";
            if (regAttr.Args.TryGetValue("index_by", out var by)) reg.IndexBy = by.StrVal ?? "";
            if (regAttr.Args.TryGetValue("indexed_bank", out var bank)) reg.IndexedBank = bank.StrVal ?? "";
            if (regAttr.Args.TryGetValue("write_when", out var writeWhen)) reg.WriteWhen = writeWhen.StrVal ?? "";
            if (regAttr.Args.TryGetValue("domain", out var dm) && dm.StrVal is not null) reg.ClockDomain = dm.StrVal;
            if (regAttr.Args.TryGetValue("cdc", out var cdc) && cdc.StrVal is not null)
                reg.CdcKind = ParseCdcKind(cdc.StrVal, regAttr.Span);
            if (regAttr.Args.TryGetValue("cdc_stages", out var cs) && cs.IntVal is { } csv) reg.CdcStages = (int)csv;
            if (regAttr.Args.TryGetValue("mailbox_group", out var mg) && mg.StrVal is not null)
            {
                reg.MailboxGroup = mg.StrVal;
                if (reg.CdcKind == CdcKind.None) reg.CdcKind = CdcKind.Mailbox;
            }
            if (regAttr.Args.TryGetValue("mailbox_commit", out var mc) && mc.BoolVal is { } mcv) reg.MailboxCommit = mcv;
            if (regAttr.Args.TryGetValue("external", out var ext) && ext.BoolVal is { } extv) reg.IsExternal = extv;
            if (regAttr.Args.TryGetValue("irq", out var irq) && irq.BoolVal is { } irqv) reg.IsIrqRegister = irqv;
            if (regAttr.Args.TryGetValue("depth", out var dep) && dep.IntVal is { } depv) reg.MemDepth = Math.Max(1, (int)depv);
            if (regAttr.Args.TryGetValue("saturate", out var sat) && sat.BoolVal is { } satv) reg.Saturate = satv;
            if (regAttr.Args.TryGetValue("alias_of", out var al) && al.StrVal is not null) reg.AliasOf = al.StrVal;
            if (regAttr.Args.TryGetValue("kind", out var knd) && knd.StrVal is not null)
            {
                reg.Kind = knd.StrVal.ToLowerInvariant() switch
                {
                    "fifo_tx" or "tx_fifo" => RegisterKind.FifoTx,
                    "fifo_rx" or "rx_fifo" => RegisterKind.FifoRx,
                    "fifo" or "fifo_bi" or "bi_fifo" => RegisterKind.FifoBi,
                    "mem" or "mem_window" or "ram" or "burst" => RegisterKind.MemWindow,
                    "counter" or "cnt" => RegisterKind.Counter,
                    _ => RegisterKind.Standard
                };
            }
        }

        // Default CDC kind if clock domain is specified
        if (!string.IsNullOrEmpty(reg.ClockDomain) && reg.CdcKind == CdcKind.None)
            reg.CdcKind = CdcKind.McpHandshake;

        Expect(TokenKind.LBrace, "'{'");
        int nextAutoBit = 0;
        while (!Check(TokenKind.RBrace) && !Check(TokenKind.Eof))
        {
            string fieldDoc = ConsumeDocComments();
            var fieldAttrs = ParseAttributes(block);
            if (string.IsNullOrEmpty(fieldDoc))
                fieldDoc = ConsumeDocComments();
            if (Check(TokenKind.RBrace)) break;

            if (CheckIdent("field"))
            {
                int before = _idx;
                var fld = ParseField(block, reg, fieldDoc, fieldAttrs, nextAutoBit);
                reg.Fields.Add(fld);
                nextAutoBit = Math.Max(nextAutoBit, fld.Msb + 1);
                if (_idx == before) SynchronizeToFieldOrRegBoundary();
            }
            else
            {
                _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF105",
                    $"Expected 'field' inside register '{reg.Name}', found '{Cur.Text}'", Cur.Span));
                Next();
                SynchronizeToFieldOrRegBoundary();
            }
        }
        Expect(TokenKind.RBrace, "'}'");
        return reg;
    }

    private FieldDef ParseField(RegisterBlock block, RegisterDef reg, string doc, List<Attr> attrs, int nextAutoBit, PackedModifiers? packing = null)
    {
        Next(); // 'field'
        var nameTok = Expect(TokenKind.Ident, "field name");
        int FieldPosition()
        {
            ulong position = ParseExpr(block);
            if (position <= WideRegisters.MaximumBits) return (int)position;
            _diagnostics.Add(new(DiagnosticSeverity.Error, "RF_WIDE", "Invalid field index or width.", nameTok.Span));
            return 0;
        }
        int bitA, bitB;
        if (Match(TokenKind.LBracket))
        {
            bitA = packing == null ? FieldPosition() : PackNumber(block);
            if (packing != null) packing.Seen.Add("bit");
            bitB = bitA;
            if (Match(TokenKind.Colon))
                bitB = packing == null ? FieldPosition() : PackNumber(block);
            Expect(TokenKind.RBracket, "']'");
        }
        else if (Match(TokenKind.LParen))
        {
            // Auto-bit-pack with explicit width: field MODE (3) : rw = 0
            int w = packing == null ? Math.Max(1, FieldPosition()) : PackNumber(block);
            if (packing != null && (w < 1 || w > block.DataWidth)) { PackError("Invalid field width."); w = 1; }
            Expect(TokenKind.RParen, "')'");
            bitB = nextAutoBit;
            bitA = nextAutoBit + w - 1;
        }
        else
        {
            // Auto-bit-pack 1-bit flag: field ENABLE : rw = 0
            bitA = bitB = nextAutoBit;
        }

        if (packing != null && (bitA >= block.DataWidth || bitB >= block.DataWidth))
            PackError("Bit pin outside word.");
        int physMsb, physLsb, declHi, declLo;
        if (block.BitOrder == BitOrder.Msb0)
        {
            // MSB0: bit 0 is physical MSB (Width-1), bit Width-1 is physical LSB (0)
            int first = Math.Min(bitA, bitB);
            int last = Math.Max(bitA, bitB);
            declHi = first;
            declLo = last;
            physMsb = reg.Width - 1 - first;
            physLsb = reg.Width - 1 - last;
        }
        else
        {
            physMsb = Math.Max(bitA, bitB);
            physLsb = Math.Min(bitA, bitB);
            declHi = physMsb;
            declLo = physLsb;
        }

        if (packing != null && packing.Seen.Contains("bit")) packing.Bit = physLsb;
        var field = new FieldDef
        {
            Name = nameTok.Text,
            Msb = physMsb,
            Lsb = physLsb,
            DeclaredHigh = declHi,
            DeclaredLow = declLo,
            Description = doc,
            Span = nameTok.Span
        };

        Expect(TokenKind.Colon, "':'");
        var accTok = Expect(TokenKind.Ident, "field access mode");
        _trace?.Record(nameTok.Span, "sw", accTok.Span);
        field.Access = ParseFieldAccess(accTok.Text, accTok.Span);

        // Sensible default HW access based on SW access
        field.HwAccess = field.Access switch
        {
            FieldAccess.Ro => HwAccess.Write,
            FieldAccess.RoConst => HwAccess.None,
            FieldAccess.W1c or FieldAccess.W0c => HwAccess.Set,
            _ => HwAccess.Read
        };

        // Optional '= reset_value' or '= EnumName::Member'
        if (Match(TokenKind.Equals))
        {
            if (Check(TokenKind.Ident) && PeekKind(1) == TokenKind.DoubleColon)
            {
                string enumName = Next().Text;
                Next(); // ::
                string memberName = Expect(TokenKind.Ident, "enum entry name").Text;
                field.EnumType = enumName;
                var ed = block.FindEnum(enumName);
                var entry = ed?.Entries.FirstOrDefault(e => e.Name.Equals(memberName, StringComparison.OrdinalIgnoreCase));
                if (ed is null || entry is null)
                    _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF106",
                        $"Unknown enum constant '{enumName}::{memberName}'", nameTok.Span));
                else
                    field.ResetValue = entry.Value;
            }
            else if (reg.Width > block.DataWidth && Check(TokenKind.String))
            {
                field.WideResetHex = Next().Text;
            }
            else
            {
                field.ResetValue = ParseExpr(block);
            }
        }

        // Optional trailing key=value modifiers: , hw = w, enum = Foo, strobe = true, units = "mV", scale = 0.1
        var modifiers = packing?.Seen ?? new HashSet<string>();
        while (Match(TokenKind.Comma))
        {
            var keyTok = Expect(TokenKind.Ident, "field modifier key");
            Expect(TokenKind.Equals, "'='");
            string key = keyTok.Text.ToLowerInvariant();
            _trace?.Record(nameTok.Span, key == "sw_strobe" ? "strobe" : key, keyTok.Span);
            if (!modifiers.Add(key == "sw_strobe" ? "strobe" : key))
                _diagnostics.Add(new(DiagnosticSeverity.Error, "AUD001", $"Duplicate field modifier '{key}'.", keyTok.Span));
            switch (key)
            {
                case "bit" when packing != null: packing.Bit = PackNumber(block); break;
                case "word" when packing != null: packing.Word = PackNumber(block); break;
                case "alignment" when packing != null: packing.Alignment = PackNumber(block); break;
                case "clock" when packing != null: packing.Clock = Expect(TokenKind.String, "clock name").Text; break;
                case "shadow" when packing != null:
                    if (!CheckIdent("true") && !CheckIdent("false")) PackError("Expected true or false.");
                    packing.Shadow = ParseBool();
                    break;
                case "hw":
                    var hwTok = Expect(TokenKind.Ident, "hw access (r, w, rw, set, clear, none)");
                    field.HwAccess = ParseHwAccess(hwTok.Text, hwTok.Span);
                    break;
                case "enum":
                    field.EnumType = Expect(TokenKind.Ident, "enum name").Text;
                    break;
                case "strobe":
                case "sw_strobe":
                    field.SwStrobe = ParseBool();
                    break;
                case "precedence":
                    var pTok = Expect(TokenKind.Ident, "precedence (sw | hw)");
                    field.SwPrecedence = !pTok.Text.Equals("hw", StringComparison.OrdinalIgnoreCase);
                    break;
                case "units":
                    field.Units = Expect(TokenKind.String, "units string").Text;
                    break;
                case "scale":
                    field.Scale = ParseSignedDouble(block);
                    break;
                case "phys_offset":
                    field.PhysOffset = ParseSignedDouble(block);
                    break;
                case "phys_range":
                    double pMin = ParseSignedDouble(block);
                    Expect(TokenKind.DotDot, "'..'");
                    double pMax = ParseSignedDouble(block);
                    field.PhysMin = pMin;
                    field.PhysMax = pMax;
                    break;
                case "signed":
                    field.IsSigned = ParseBool();
                    break;
                case "lut":
                    Expect(TokenKind.LBracket, "'['");
                    while (!Check(TokenKind.RBracket) && !Check(TokenKind.Eof))
                    {
                        Expect(TokenKind.LParen, "'('");
                        ulong rawPt = ParseExpr(block);
                        Expect(TokenKind.Comma, "','");
                        double physPt = ParseSignedDouble(block);
                        Expect(TokenKind.RParen, "')'");
                        field.CalibrationLut.Add((rawPt, physPt));
                        if (!Match(TokenKind.Comma)) break;
                    }
                    Expect(TokenKind.RBracket, "']'");
                    break;
                case "range":
                    ulong rMin = ParseExpr(block);
                    Expect(TokenKind.DotDot, "'..'");
                    ulong rMax = ParseExpr(block);
                    field.MinValue = rMin;
                    field.MaxValue = rMax;
                    break;
                case "format":
                    field.Format = Expect(TokenKind.String, "format string (e.g. \"q16.16\")").Text;
                    break;
                case "desc":
                    field.Description = Expect(TokenKind.String, "description string").Text;
                    break;
                default:
                    _diagnostics.Add(new Diagnostic(packing == null ? DiagnosticSeverity.Warning : DiagnosticSeverity.Error, "RF107",
                        $"Unknown field modifier '{keyTok.Text}'", keyTok.Span));
                    Next();
                    break;
            }
        }

        foreach (var a in attrs)
        {
            if (a.Name.Equals("field", StringComparison.OrdinalIgnoreCase))
            {
                a.Args.Bind(nameTok.Span);
                if (a.Args.TryGetValue("units", out var u) && u.StrVal is not null) field.Units = u.StrVal;
                if (a.Args.TryGetValue("enum", out var en) && en.StrVal is not null) field.EnumType = en.StrVal;
                if (a.Args.TryGetValue("strobe", out var st) && st.BoolVal is { } stv) field.SwStrobe = stv;
            }
        }

        Match(TokenKind.Semi);
        return field;
    }

    private double ParseSignedDouble(RegisterBlock block)
    {
        double sign = Match(TokenKind.Minus) ? -1.0 : 1.0;
        if (Check(TokenKind.Float)) return sign * Next().FloatValue;
        return sign * ParseExpr(block);
    }

    private bool ParseBool()
    {
        if (CheckIdent("true")) { Next(); return true; }
        if (CheckIdent("false")) { Next(); return false; }
        var t = Expect(TokenKind.Ident, "'true' or 'false'");
        return t.Text.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private ulong ParseExpr(RegisterBlock block) => ParseBitOr(block);

    private ulong ParseBitOr(RegisterBlock block)
    {
        ulong left = ParseBitAnd(block);
        while (Match(TokenKind.Pipe)) left |= ParseBitAnd(block);
        return left;
    }

    private ulong ParseBitAnd(RegisterBlock block)
    {
        ulong left = ParseShift(block);
        while (Match(TokenKind.Amp)) left &= ParseShift(block);
        return left;
    }

    private ulong ParseShift(RegisterBlock block)
    {
        ulong left = ParseAddSub(block);
        while (true)
        {
            if (Match(TokenKind.ShiftLeft)) left <<= (int)ParseAddSub(block);
            else if (Match(TokenKind.ShiftRight)) left >>= (int)ParseAddSub(block);
            else break;
        }
        return left;
    }

    private ulong ParseAddSub(RegisterBlock block)
    {
        ulong left = ParseMulDiv(block);
        while (true)
        {
            if (Match(TokenKind.Plus)) left += ParseMulDiv(block);
            else if (Match(TokenKind.Minus)) left -= ParseMulDiv(block);
            else break;
        }
        return left;
    }

    private ulong ParseMulDiv(RegisterBlock block)
    {
        ulong left = ParsePrimary(block);
        while (true)
        {
            if (Match(TokenKind.Star)) left *= ParsePrimary(block);
            else if (Match(TokenKind.Slash))
            {
                ulong r = ParsePrimary(block);
                left = r == 0 ? 0 : left / r;
            }
            else break;
        }
        return left;
    }

    private ulong ParsePrimary(RegisterBlock block)
    {
        if (Check(TokenKind.Number)) return Next().IntValue;
        if (Match(TokenKind.LParen))
        {
            ulong inner = ParseExpr(block);
            Expect(TokenKind.RParen, "')'");
            return inner;
        }
        if (Check(TokenKind.Ident))
        {
            var t = Next();
            if (block.Params.TryGetValue(t.Text, out ulong pval)) return pval;
            if (block.Constants.TryGetValue(t.Text, out ulong val)) return val;
            if (t.Text.Equals("true", StringComparison.OrdinalIgnoreCase)) return 1;
            if (t.Text.Equals("false", StringComparison.OrdinalIgnoreCase)) return 0;
            _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF108",
                $"Undefined constant '{t.Text}'", t.Span));
            return 0;
        }
        _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF109",
            $"Expected numeric expression, found '{Cur.Text}'", Cur.Span));
        Next();
        return 0;
    }

    private static RegisterDef CloneRegister(RegisterDef src, string newName, ulong newOffset, string bankName, int? bankIdx)
    {
        var r = new RegisterDef
        {
            Name = newName,
            Offset = newOffset,
            Width = src.Width,
            Description = bankIdx is { } bi ? $"{src.Description} ({bankName}[{bi}])".Trim() : $"{src.Description} ({bankName})".Trim(),
            Hardening = src.Hardening,
            Scrub = src.Scrub,
            ScrubMode = src.ScrubMode,
            ScrubPeriod = src.ScrubPeriod,
            WriteMask = src.WriteMask,
            LockName = src.LockName,
            ReadWhen = src.ReadWhen,
            IndexedBank = src.IndexedBank,
            IndexBy = src.IndexBy,
            WriteWhen = src.WriteWhen,
            ClockDomain = src.ClockDomain,
            CdcKind = src.CdcKind,
            CdcStages = src.CdcStages,
            IsExternal = src.IsExternal,
            IsIrqRegister = src.IsIrqRegister,
            Kind = src.Kind,
            MemDepth = src.MemDepth,
            Saturate = src.Saturate,
            AliasOf = src.AliasOf,
            CommitGroup = src.CommitGroup,
            SnapshotGroup = src.SnapshotGroup,
            BankName = bankName,
            BankIndex = bankIdx,
            Span = src.Span
        };
        foreach (var f in src.Fields)
        {
            r.Fields.Add(new FieldDef
            {
                Name = f.Name,
                Lsb = f.Lsb,
                Msb = f.Msb,
                DeclaredHigh = f.DeclaredHigh,
                DeclaredLow = f.DeclaredLow,
                Access = f.Access,
                HwAccess = f.HwAccess,
                ResetValue = f.ResetValue,
                EnumType = f.EnumType,
                Description = f.Description,
                Units = f.Units,
                Scale = f.Scale,
                PhysOffset = f.PhysOffset,
                PhysMin = f.PhysMin,
                PhysMax = f.PhysMax,
                IsSigned = f.IsSigned,
                MinValue = f.MinValue,
                MaxValue = f.MaxValue,
                Format = f.Format,
                SwStrobe = f.SwStrobe,
                SwPrecedence = f.SwPrecedence,
                Span = f.Span
            });
            r.Fields[^1].CalibrationLut.AddRange(f.CalibrationLut);
        }
        return r;
    }

    private BusProtocol ParseBusProtocol(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "direct" or "native" or "simple" => BusProtocol.Direct,
        "axi" or "axil" or "axi4_lite" or "axi4-lite" or "axi_lite" => BusProtocol.Axi4Lite,
        "axi4" or "axi4_full" or "axi4-full" or "axi_burst" => BusProtocol.Axi4Full,
        "apb" or "apb3" or "apb4" => BusProtocol.Apb4,
        "risc" or "obi" or "axi_to_risc" => BusProtocol.Risc,
        "wishbone" or "wb" or "wb4" => BusProtocol.Wishbone,
        "tlul" or "tl-ul" or "tilelink" => BusProtocol.TileLinkUl,
        _ => ReportDefault(BusProtocol.Direct, $"Unknown bus protocol '{s}'", span)
    };

    private Endianness ParseEndian(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "little" or "le" or "little_endian" => Endianness.Little,
        "big" or "be" or "big_endian" => Endianness.Big,
        _ => ReportDefault(Endianness.Little, $"Unknown endianness '{s}'", span)
    };

    private BitOrder ParseBitOrder(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "lsb0" or "lsb" => BitOrder.Lsb0,
        "msb0" or "msb" => BitOrder.Msb0,
        _ => ReportDefault(BitOrder.Lsb0, $"Unknown bit_order '{s}'", span)
    };

    private VendorTarget ParseVendor(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "generic" or "asic" => VendorTarget.Generic,
        "xilinx" or "amd" or "vivado" => VendorTarget.Xilinx,
        "actel" or "microchip" or "polarfire" or "libero" => VendorTarget.Actel,
        "rtg4" => VendorTarget.Rtg4,
        "rtax" => VendorTarget.Rtax,
        "lattice" or "radiant" => VendorTarget.Lattice,
        "gowin" => VendorTarget.Gowin,
        _ => ReportDefault(VendorTarget.Generic, $"Unknown vendor '{s}'", span)
    };

    private ResetStyle ParseReset(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "async_low" or "async_neg" => ResetStyle.AsyncLow,
        "sync_low" or "sync_neg" => ResetStyle.SyncLow,
        "async_high" or "async_pos" => ResetStyle.AsyncHigh,
        "sync_high" or "sync_pos" => ResetStyle.SyncHigh,
        _ => ReportDefault(ResetStyle.AsyncLow, $"Unknown reset style '{s}'", span)
    };

    private BitPackingMode ParseBitPacking(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "none" or "off" => BitPackingMode.None,
        "packed" or "packed_views" or "packed_structs" => BitPackingMode.PackedViews,
        "bitfields" or "c_bitfields" => BitPackingMode.Bitfields,
        _ => ReportDefault(BitPackingMode.PackedViews, $"Unknown bit_packing '{s}'", span)
    };

    private ScrubMode ParseScrubMode(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "none" or "off" => ScrubMode.None,
        "auto" or "immediate" => ScrubMode.Auto,
        "periodic" or "timer" => ScrubMode.Periodic,
        _ => ReportDefault(ScrubMode.Auto, $"Unknown scrub_mode '{s}'", span)
    };

    private WriteMaskMode ParseWriteMask(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "byte_strobe" or "wstrb" or "none" => WriteMaskMode.ByteStrobe,
        "upper_half" or "hi16" or "half_word" => WriteMaskMode.UpperHalf,
        _ => ReportDefault(WriteMaskMode.ByteStrobe, $"Unknown write_mask '{s}'", span)
    };

    private HardeningKind ParseHardening(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "none" => HardeningKind.None,
        "parity" or "parity_even" or "even_parity" => HardeningKind.ParityEven,
        "parity_odd" or "odd_parity" => HardeningKind.ParityOdd,
        "secded" or "secded_hsiao" or "hsiao" or "ecc" => HardeningKind.SecdedHsiao,
        "secded_hamming" or "hamming" => HardeningKind.SecdedHamming,
        "tmr" or "triple" => HardeningKind.Tmr,
        "shadow" or "shadowed" => HardeningKind.Shadow,
        _ => ReportDefault(HardeningKind.None, $"Unknown hardening mode '{s}'", span)
    };

    private CdcKind ParseCdcKind(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "none" => CdcKind.None,
        "sync_ff" or "2ff" or "ff" => CdcKind.SyncFf,
        "toggle" or "toggle_pulse" or "pulse" => CdcKind.TogglePulse,
        "gray" or "gray_sync" => CdcKind.Gray,
        "mcp" or "mcp_handshake" or "handshake" => CdcKind.McpHandshake,
        "mailbox" or "bus_mailbox" or "rv_mailbox" => CdcKind.Mailbox,
        _ => ReportDefault(CdcKind.McpHandshake, $"Unknown CDC mode '{s}'", span)
    };

    private FieldAccess ParseFieldAccess(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "rw" => FieldAccess.Rw,
        "ro" or "r" => FieldAccess.Ro,
        "wo" or "w" => FieldAccess.Wo,
        "w1c" or "rw1c" => FieldAccess.W1c,
        "w1s" or "rw1s" => FieldAccess.W1s,
        "w0c" or "rw0c" => FieldAccess.W0c,
        "w0s" or "rw0s" => FieldAccess.W0s,
        "w1t" or "rw1t" => FieldAccess.W1t,
        "rc" or "rclr" => FieldAccess.Rc,
        "rs" or "rset" => FieldAccess.Rs,
        "wrc" => FieldAccess.Wrc,
        "wrs" => FieldAccess.Wrs,
        "w1p" or "pulse" => FieldAccess.W1p,
        "wo1" or "w1" => FieldAccess.Wo1,
        "ro_const" or "const" or "rov" => FieldAccess.RoConst,
        _ => ReportDefault(FieldAccess.Rw, $"Unknown field access '{s}'", span)
    };

    private HwAccess ParseHwAccess(string s, SourceSpan span) => s.ToLowerInvariant() switch
    {
        "r" or "ro" or "read" => HwAccess.Read,
        "w" or "wo" or "write" => HwAccess.Write,
        "rw" or "readwrite" => HwAccess.ReadWrite,
        "set" or "hwset" => HwAccess.Set,
        "clear" or "clr" or "hwclr" => HwAccess.Clear,
        "none" or "na" => HwAccess.None,
        _ => ReportDefault(HwAccess.Read, $"Unknown hw access '{s}'", span)
    };

    private T ReportDefault<T>(T fallback, string msg, SourceSpan span)
    {
        _diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF110", msg, span));
        return fallback;
    }
}
