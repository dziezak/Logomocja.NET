using System.Text;
using System.Collections;

namespace Logomocja.Language.Lexing;

public sealed class Lexer : ITokenSource
{
    private static readonly Dictionary<string, TokenType> Keywords = new (StringComparer.Ordinal)
    {
        ["start"] = TokenType.Start,
        ["oto"] = TokenType.Oto,
        ["jeżeli"] = TokenType.Jeżeli,
        ["inaczej"] = TokenType.Inaczej,
        ["powtórz"] = TokenType.Powtórz,
        ["wynik"] = TokenType.Wynik,
        ["lub"] = TokenType.Lub,
        ["oraz"] = TokenType.Oraz,
        ["nie"] = TokenType.Nie,
        ["prawda"] = TokenType.Prawda, // typ tokenu bool i wartosc prawda/falsz
        ["fałsz"] = TokenType.Fałsz,
        ["Run"] = TokenType.Run,
        ["brak"] = TokenType.Brak,
        ["spróbuj"] = TokenType.Spróbuj,
        ["złap"] = TokenType.Złap,
        ["rzuć"] = TokenType.Rzuć,
        ["przerwij"] = TokenType.Przerwij,
        ["kontynuuj"] = TokenType.Kontynuuj,
        
    };

    // jako pola
    private readonly SourceReader _reader;
    private readonly LexerOptions _options;
    private readonly StringBuilder _buffer = new();
    private LexerException? _failure;

    public Lexer(TextReader reader, LexerOptions? options = null, SourcePosition? start = null)
    {
        _failure = null;
        _reader = new SourceReader(reader, start);
        _options = options ?? LexerOptions.Default;
        _reader.NextMove();
    }

    public Token NextToken()
    {
        if (_failure is not null)
        {
            throw _failure;
        }

        try
        {
            return ReadToken();
        }
        catch (LexerException ex)
        {
            _failure = ex;
            throw;
        }
    }

    public Token ReadToken()
    {
        SkipTrivia();
        SourcePosition startPos = _reader.Position;
        return TryReadEof(startPos)
            ?? TryReadInterpolatedString(startPos)
            ?? TryReadString(startPos)
            ?? TryReadNumber(startPos)
            ?? TryReadIdentifierOrKeyword(startPos)
            ?? ReadOperatorOrDelimiter(startPos)
            ?? throw new LexerException($"Nierozpoznany znak '{_reader.Current}'.", startPos);
    }

    private Token? TryReadEof(SourcePosition startPos)
    {
        if (!_reader.IsAtEnd)
        {
            return null;
        }

        return new Token(TokenType.Eof, startPos);
    }

    private void SkipTrivia()
    {
        while (TrySkipComment() || TrySkipWhite()) { }
    }

    private bool TrySkipComment()
    {
        if (_reader.Current != '#')
        {
            return false;
        }

        SourcePosition commentStart = _reader.Position;
        _reader.NextMove();

        while (!_reader.IsAtEnd && _reader.Current != '#')
        {
            _reader.NextMove();
        }

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty komentarz rozpoczęty tutaj.", commentStart);
        }
        _reader.NextMove();
        return true;
    }

    private bool TrySkipWhite()
    {
        if (!char.IsWhiteSpace(_reader.Current))
        {
            return false;
        }

        _reader.NextMove();
        return true;
    }

    private Token? TryReadString(SourcePosition startPos)
    {
        if (_reader.Current != '"')
        {
            return null;
        }

        _reader.NextMove();
        string value = ReadStringContent(startPos);
        _reader.NextMove();
        return new Token(TokenType.String, value, startPos);
    }

    private string ReadStringContent(SourcePosition startPos)
    {
        _buffer.Clear();
        while (!_reader.IsAtEnd && _reader.Current != '"')
        {
            char c = _reader.Current;
            if (c == '\\')
            {
                char resolved = ReadEscapeSequence(startPos);
                AppendToStringBuffer(resolved, startPos);
            }
            else
            {
                AppendToStringBuffer(c, startPos);
                _reader.NextMove();
            }
        }

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamkniety tekst rozpoczęty tutaj.", startPos);
        }
        return _buffer.ToString();
    }

    private char ReadEscapeSequence(SourcePosition stringStartPos)
    {
        SourcePosition escapePos = _reader.Position;
        _reader.NextMove();

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst po znaku ucieczki '\\'.", stringStartPos);
        }

        char resolved = 
            StringEscapes.TryResolve(_reader.Current)
            ?? throw new LexerException(
                $"Nieznana sekwencja ucieczki '\\{_reader.Current}'.",
                escapePos
            );

        _reader.NextMove();
        return resolved;
    }

    private Token? TryReadInterpolatedString(SourcePosition startPos)
    {
        if (_reader.Current != '$')
        {
            return null;
        }

        _reader.NextMove();
        if (_reader.Current != '"')
        {
            throw new LexerException("Oczekiwano '\"' po znaku '$'.", startPos);
        }
        
        _reader.NextMove();
        string raw = ReadRawInterpolatedContent(startPos);
        _reader.NextMove();
        return new Token(TokenType.InterpolatedString, raw, startPos);
    }

    private string ReadRawInterpolatedContent(SourcePosition startPos)
    {
        _buffer.Clear();
        while (!_reader.IsAtEnd && _reader.Current != '"')
        {
            if (_reader.Current == '\\')
            {
                AppendRawEscape(startPos);
            }
            else
            {
                AppendToStringBuffer(_reader.Current, startPos);
                _reader.NextMove();
            }
        }

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst interpolowany rozpoczęty tutaj.", startPos);
        }

        return _buffer.ToString();
    }

    private void AppendRawEscape(SourcePosition stringStartPos)
    {
        SourcePosition escapePos = _reader.Position;
        AppendToStringBuffer('\\', stringStartPos);
        _reader.NextMove();

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst po znaku ucieczki '\\'.", stringStartPos);
        }

        if (StringEscapes.TryResolve(_reader.Current) is null)
        {
            throw new LexerException($"Nieznana sekwencja ucieczki '\\{_reader.Current}'.", escapePos);
        }

        AppendToStringBuffer(_reader.Current, stringStartPos);
        _reader.NextMove();
    }

    private void AppendToStringBuffer(char c, SourcePosition startPos)
    {
        if (_buffer.Length >= _options.MaxStringLength)
        {
            throw new LexerException(
                $"Przekroczono maksymalną długość tekstu ({_options.MaxStringLength} znaków).",
                startPos
            );
        }

        _buffer.Append(c);
    }

    private Token? TryReadNumber(SourcePosition startPos)
    {
        if (!char.IsAsciiDigit(_reader.Current))
        {
            return null;
        }

        int length = 0;
        decimal mantissa = ReadIntegerPart(startPos, ref length);
        int fractionDigits = ReadFractionPart(startPos, ref mantissa, ref length);

        if (IsIdentifierPart(_reader.Current))
        {
            throw new LexerException(
                "Literał liczbowy nie może być bezpośrednio połączony z identyfikatorem.",
                _reader.Position
            );
        }

        int[] bits = decimal.GetBits(mantissa);
        decimal value = new(bits[0], bits[1], bits[2], isNegative: false, (byte)fractionDigits);

        return new Token(TokenType.Number, value, startPos);
    }

    private decimal ReadIntegerPart(SourcePosition startPos, ref int length)
    {
        if (_reader.Current == '0')
        {
            _reader.NextMove();
            length++;

            if (char.IsAsciiDigit(_reader.Current))
            {
                throw new LexerException(
                    "Literał liczbowy nie może zaczynać się od wiodącego zera.",
                    startPos
                );
            }

            return 0m;
        }

        decimal value = 0m;
        ReadDigits(startPos, ref value, ref length);
        return value;
    }

    private int ReadFractionPart(SourcePosition startPos, ref decimal mantissa, ref int length)
    {
        if (_reader.Current != '.')
        {
            return 0;
        }

        if (length >= _options.MaxNumberLength)
        {
            throw new LexerException(
                $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                startPos
            );
        }

        _reader.NextMove();
        length++;

        if (!char.IsAsciiDigit(_reader.Current))
        {
            throw new LexerException("Oczekiwano cyfry po kropce dziesiętnej.", _reader.Position);
        }

        int fractionDigits = ReadDigits(startPos, ref mantissa, ref length);
        if (fractionDigits > 28)
        {
            throw new LexerException(
                "Przekroczono zakres precyzji literału liczbowego (maksymalnie 28 cyfr po przecinku).",
                startPos
            );
        }

        return fractionDigits;
    }

    private int ReadDigits(SourcePosition startPos, ref decimal mantissa, ref int length)
    {
        int count = 0;

        while (char.IsAsciiDigit(_reader.Current))
        {
            if (length >= _options.MaxNumberLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                    startPos
                );
            }

            int digit = _reader.Current - '0';
            if (mantissa > (decimal.MaxValue - digit) / 10m)
            {
                throw new LexerException("Przekroczono zakres literału liczbowego.", startPos);
            }

            mantissa = mantissa * 10m + digit;

            length++;
            count++;
            _reader.NextMove();
        }

        return count;
    }

    private static bool IsIdentifierPart(char c) => char.IsLetter(c) || char.IsAsciiDigit(c) || c == '_';

    private Token? TryReadIdentifierOrKeyword(SourcePosition startPos)
    {
        if (!char.IsLetter(_reader.Current))
        {
            return null;
        }
        _buffer.Clear();

        while (IsIdentifierPart(_reader.Current))
        {
            if (_buffer.Length >= _options.MaxIdentifierLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość identyfikatora ({_options.MaxIdentifierLength} znaków).",
                    startPos
                );
            }
            _buffer.Append(_reader.Current);
            _reader.NextMove();
        }

        string word = _buffer.ToString();
        return Keywords.TryGetValue(word, out TokenType keywordType)
            ? new Token(keywordType, startPos)
            : new Token(TokenType.Identifier, word, startPos);
    }

    private static readonly Dictionary<char, TokenType> SingleCharTokens = new()
    {
        ['+'] = TokenType.Plus,
        ['-'] = TokenType.Minus,
        ['*'] = TokenType.Star,
        ['/'] = TokenType.Slash,
        ['%'] = TokenType.Percent,
        ['='] = TokenType.Equal,
        ['.'] = TokenType.Dot,
        ['('] = TokenType.LParen,
        [')'] = TokenType.RParen,
        [','] = TokenType.Comma,
        ['{'] = TokenType.LBrace,
        ['}'] = TokenType.RBrace,
    };

    private Token? ReadOperatorOrDelimiter(SourcePosition startPos)
    {
        char current = _reader.Current;

        if (SingleCharTokens.TryGetValue(current, out TokenType singleType))
        {
            _reader.NextMove();
            return new Token(singleType, startPos);
        }

        switch (current)
        {
            case '<':
                _reader.NextMove();
                if (_reader.Current == '-')
                {
                    _reader.NextMove();
                    return new Token(TokenType.Assign, startPos);
                }
                if (_reader.Current == '>')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NotEqual, startPos);
                }
                if (_reader.Current == '=')
                {
                    _reader.NextMove();
                    return new Token(TokenType.LessOrEqual, startPos);
                }
                return new Token(TokenType.Less, startPos);

            case '>':
                _reader.NextMove();
                if (_reader.Current == '=')
                {
                    _reader.NextMove();
                    return new Token(TokenType.GreaterOrEqual, startPos);
                }
                return new Token(TokenType.Greater, startPos);

            case '?':
                _reader.NextMove();
                if (_reader.Current == '.')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NullConditionalDot, startPos);
                }
                if (_reader.Current == '?')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NullCoalescing, startPos);
                }
                throw new LexerException("Oczekiwano '.' lub '?' po znaku '?'.", startPos);

            default:
                return null;
        }
    }
}
