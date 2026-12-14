using System.Globalization;
using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Dsl;

public enum UnitKind
{
    None,
    FreqHz,
    TimeSec,
    Bytes
}

public enum TokenKind
{
    Eof,
    Ident,
    Number,
    Float,
    String,
    DocComment,
    At,          // @
    LBrace,      // {
    RBrace,      // }
    LParen,      // (
    RParen,      // )
    LBracket,    // [
    RBracket,    // ]
    Comma,       // ,
    Colon,       // :
    DoubleColon, // ::
    Semi,        // ;
    Equals,      // =
    EqEq,        // ==
    BangEq,      // !=
    Lt,          // <
    Le,          // <=
    Gt,          // >
    Ge,          // >=
    Bang,        // !
    AndAnd,      // &&
    OrOr,        // ||
    Dot,         // .
    DotDot,      // ..
    PlusEq,      // +=
    Plus,        // +
    Minus,       // -
    Star,        // *
    Slash,       // /
    ShiftLeft,   // <<
    ShiftRight,  // >>
    Pipe,        // |
    Amp          // &
}

public readonly record struct Token(
    TokenKind Kind,
    string Text,
    ulong IntValue,
    double FloatValue,
    SourceSpan Span,
    UnitKind Unit = UnitKind.None);

public sealed class CameoRegLexer
{
    private readonly string _src;
    private readonly string _file;
    private int _pos;
    private int _line = 1;
    private int _col = 1;

    public CameoRegLexer(string source, string file = "<input>")
    {
        _src = source;
        _file = file;
    }

    public List<Token> Tokenize(List<Diagnostic> diagnostics)
    {
        var tokens = new List<Token>();
        while (_pos < _src.Length)
        {
            SkipWhitespace();
            if (_pos >= _src.Length) break;

            var span = new SourceSpan(_file, _line, _col);
            char c = _src[_pos];

            // Doc comment /// or line comment //
            if (c == '/' && Peek(1) == '/')
            {
                if (Peek(2) == '/')
                {
                    Advance(3);
                    var sb = new StringBuilder();
                    while (_pos < _src.Length && _src[_pos] != '\n')
                    {
                        if (_src[_pos] != '\r') sb.Append(_src[_pos]);
                        Advance();
                    }
                    tokens.Add(new Token(TokenKind.DocComment, sb.ToString().Trim(), 0, 0, span));
                }
                else
                {
                    while (_pos < _src.Length && _src[_pos] != '\n') Advance();
                }
                continue;
            }

            // Block comment /* ... */
            if (c == '/' && Peek(1) == '*')
            {
                Advance(2);
                while (_pos < _src.Length && !(_src[_pos] == '*' && Peek(1) == '/'))
                    Advance();
                if (_pos < _src.Length) Advance(2);
                continue;
            }

            // String literal
            if (c == '"')
            {
                Advance();
                var sb = new StringBuilder();
                while (_pos < _src.Length && _src[_pos] != '"')
                {
                    if (_src[_pos] == '\\' && _pos + 1 < _src.Length)
                    {
                        Advance();
                        sb.Append(_src[_pos] switch
                        {
                            'n' => '\n',
                            't' => '\t',
                            'r' => '\r',
                            '"' => '"',
                            '\\' => '\\',
                            var other => other
                        });
                        Advance();
                    }
                    else
                    {
                        sb.Append(_src[_pos]);
                        Advance();
                    }
                }
                if (_pos >= _src.Length)
                    diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF001", "Unterminated string literal", span));
                else
                    Advance();
                tokens.Add(new Token(TokenKind.String, sb.ToString(), 0, 0, span));
                continue;
            }

            // Number (0x..., 0b..., decimal, float)
            if (char.IsDigit(c))
            {
                tokens.Add(ReadNumber(span, diagnostics));
                continue;
            }

            // Identifier
            if (char.IsLetter(c) || c == '_')
            {
                int start = _pos;
                while (_pos < _src.Length && (char.IsLetterOrDigit(_src[_pos]) || _src[_pos] == '_'))
                    Advance();
                string ident = _src[start.._pos];
                tokens.Add(new Token(TokenKind.Ident, ident, 0, 0, span));
                continue;
            }

            // Two-char punctuation
            if (c == ':' && Peek(1) == ':') { Advance(2); tokens.Add(new Token(TokenKind.DoubleColon, "::", 0, 0, span)); continue; }
            if (c == '<' && Peek(1) == '<') { Advance(2); tokens.Add(new Token(TokenKind.ShiftLeft, "<<", 0, 0, span)); continue; }
            if (c == '>' && Peek(1) == '>') { Advance(2); tokens.Add(new Token(TokenKind.ShiftRight, ">>", 0, 0, span)); continue; }
            if (c == '=' && Peek(1) == '=') { Advance(2); tokens.Add(new Token(TokenKind.EqEq, "==", 0, 0, span)); continue; }
            if (c == '!' && Peek(1) == '=') { Advance(2); tokens.Add(new Token(TokenKind.BangEq, "!=", 0, 0, span)); continue; }
            if (c == '<' && Peek(1) == '=') { Advance(2); tokens.Add(new Token(TokenKind.Le, "<=", 0, 0, span)); continue; }
            if (c == '>' && Peek(1) == '=') { Advance(2); tokens.Add(new Token(TokenKind.Ge, ">=", 0, 0, span)); continue; }
            if (c == '&' && Peek(1) == '&') { Advance(2); tokens.Add(new Token(TokenKind.AndAnd, "&&", 0, 0, span)); continue; }
            if (c == '|' && Peek(1) == '|') { Advance(2); tokens.Add(new Token(TokenKind.OrOr, "||", 0, 0, span)); continue; }
            if (c == '.' && Peek(1) == '.') { Advance(2); tokens.Add(new Token(TokenKind.DotDot, "..", 0, 0, span)); continue; }
            if (c == '+' && Peek(1) == '=') { Advance(2); tokens.Add(new Token(TokenKind.PlusEq, "+=", 0, 0, span)); continue; }

            // Single-char punctuation
            TokenKind? single = c switch
            {
                '@' => TokenKind.At,
                '{' => TokenKind.LBrace,
                '}' => TokenKind.RBrace,
                '(' => TokenKind.LParen,
                ')' => TokenKind.RParen,
                '[' => TokenKind.LBracket,
                ']' => TokenKind.RBracket,
                ',' => TokenKind.Comma,
                ':' => TokenKind.Colon,
                ';' => TokenKind.Semi,
                '=' => TokenKind.Equals,
                '<' => TokenKind.Lt,
                '>' => TokenKind.Gt,
                '!' => TokenKind.Bang,
                '.' => TokenKind.Dot,
                '+' => TokenKind.Plus,
                '-' => TokenKind.Minus,
                '*' => TokenKind.Star,
                '/' => TokenKind.Slash,
                '|' => TokenKind.Pipe,
                '&' => TokenKind.Amp,
                _ => null
            };

            if (single is { } kind)
            {
                Advance();
                tokens.Add(new Token(kind, c.ToString(), 0, 0, span));
                continue;
            }

            diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF002", $"Unexpected character '{c}'", span));
            Advance();
        }

        tokens.Add(new Token(TokenKind.Eof, "", 0, 0, new SourceSpan(_file, _line, _col)));
        return tokens;
    }

    private Token ReadNumber(SourceSpan span, List<Diagnostic> diagnostics)
    {
        int start = _pos;
        if (_src[_pos] == '0' && (Peek(1) is 'x' or 'X'))
        {
            Advance(2);
            int digitsStart = _pos;
            while (_pos < _src.Length && (IsHexDigit(_src[_pos]) || _src[_pos] == '_')) Advance();
            string clean = _src[digitsStart.._pos].Replace("_", "");
            if (!ulong.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong v))
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF003", $"Invalid hex literal '{_src[start.._pos]}'", span));
            return new Token(TokenKind.Number, _src[start.._pos], v, v, span);
        }

        if (_src[_pos] == '0' && (Peek(1) is 'b' or 'B'))
        {
            Advance(2);
            int digitsStart = _pos;
            while (_pos < _src.Length && (_src[_pos] is '0' or '1' or '_')) Advance();
            string clean = _src[digitsStart.._pos].Replace("_", "");
            if (clean.Length == 0 || clean.TrimStart('0').Length > 64)
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF003", "Invalid or oversized binary literal.", span));
            ulong v = 0;
            foreach (char ch in clean)
                v = (v << 1) | (uint)(ch - '0');
            return new Token(TokenKind.Number, _src[start.._pos], v, v, span);
        }

        bool isFloat = false;
        while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '_')) Advance();
        if (_pos < _src.Length && _src[_pos] == '.' && char.IsDigit(Peek(1)))
        {
            isFloat = true;
            Advance();
            while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '_')) Advance();
        }

        string raw = _src[start.._pos];
        string cleanDec = raw.Replace("_", "");
        double baseVal;
        ulong baseInt = 0;
        if (isFloat)
        {
            if (!double.TryParse(cleanDec, NumberStyles.Float, CultureInfo.InvariantCulture, out baseVal))
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF004", $"Invalid float literal '{raw}'", span));
            baseInt = (ulong)Math.Max(0, baseVal);
        }
        else
        {
            if (!ulong.TryParse(cleanDec, NumberStyles.Integer, CultureInfo.InvariantCulture, out baseInt))
                diagnostics.Add(new Diagnostic(DiagnosticSeverity.Error, "RF005", $"Invalid integer literal '{raw}'", span));
            baseVal = baseInt;
        }

        // Optional physical unit suffix directly attached to literal (e.g. 50MHz, 10ms, 250us, 60s, 4KiB, 64B)
        if (_pos < _src.Length && char.IsLetter(_src[_pos]))
        {
            int uStart = _pos;
            while (_pos < _src.Length && char.IsLetter(_src[_pos])) Advance();
            string suf = _src[uStart.._pos];
            (UnitKind unit, double mult) = suf switch
            {
                "GHz" or "ghz" => (UnitKind.FreqHz, 1_000_000_000.0),
                "MHz" or "mhz" => (UnitKind.FreqHz, 1_000_000.0),
                "kHz" or "khz" => (UnitKind.FreqHz, 1_000.0),
                "Hz" or "hz"   => (UnitKind.FreqHz, 1.0),
                "ns"           => (UnitKind.TimeSec, 1e-9),
                "us"           => (UnitKind.TimeSec, 1e-6),
                "ms"           => (UnitKind.TimeSec, 1e-3),
                "s"            => (UnitKind.TimeSec, 1.0),
                "MiB" or "MB"  => (UnitKind.Bytes, 1024.0 * 1024.0),
                "KiB" or "KB"  => (UnitKind.Bytes, 1024.0),
                "B"            => (UnitKind.Bytes, 1.0),
                _              => (UnitKind.None, 1.0)
            };
            if (unit != UnitKind.None)
            {
                double scaled = baseVal * mult;
                ulong scaledInt = (ulong)Math.Max(0, Math.Round(scaled));
                TokenKind tk = unit == UnitKind.TimeSec ? TokenKind.Float : TokenKind.Number;
                return new Token(tk, _src[start.._pos], scaledInt, scaled, span, unit);
            }
            // Unknown suffix: rewind so parser sees the identifier normally
            _pos = uStart;
            _col -= suf.Length;
        }

        return isFloat
            ? new Token(TokenKind.Float, raw, baseInt, baseVal, span)
            : new Token(TokenKind.Number, raw, baseInt, baseVal, span);
    }

    private void SkipWhitespace()
    {
        while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos]))
            Advance();
    }

    private char Peek(int offset) => _pos + offset < _src.Length ? _src[_pos + offset] : '\0';

    private void Advance(int count = 1)
    {
        for (int i = 0; i < count && _pos < _src.Length; i++)
        {
            if (_src[_pos] == '\n') { _line++; _col = 1; }
            else { _col++; }
            _pos++;
        }
    }

    private static bool IsHexDigit(char c) =>
        (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
}
