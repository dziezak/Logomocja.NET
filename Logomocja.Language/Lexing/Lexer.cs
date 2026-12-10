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
        ["prawda"] = TokenType.Bool,
        ["fałsz"] = TokenType.Bool,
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
    private SourcePosition _tokenStart;
    private LexerException? _failure;

    public Lexer(TextReader reader, LexerOptions? options = null, SourcePosition? start = null)
    {
        ArgumentNullException.ThrowIfNull(reader);

        _failure = null;
        _reader = new SourceReader(reader, start);
        _options = options ?? LexerOptions.Default;
        _reader.NextMove();
        _tokenStart = _reader.Position;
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
        _tokenStart = _reader.Position;
        return TryReadEof()
            ?? TryReadInterpolatedString()
            ?? TryReadString()
            ?? TryReadNumber()
            ?? TryReadIdentifierOrKeyword()
            ?? ReadOperatorOrDelimiter()
            ?? throw new LexerException($"Nierozpoznany znak '{_reader.Current}'.", _tokenStart);
    }

    private Token? TryReadEof()
    {
        if (!_reader.IsAtEnd)
        {
            return null;
        }

        return new Token(TokenType.Eof, _tokenStart);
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
            throw new LexerException("Niezamkniety komentarz rozpoczęty tutaj.", commentStart);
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

    private Token? TryReadString()
    {
        if (_reader.Current != '"')
        {
            return null;
        }

        _reader.NextMove();
        string value = ReadStringContent();
        _reader.NextMove();
        return new Token(TokenType.String, value, _tokenStart);
    }

    private string ReadStringContent()
    {
        _buffer.Clear();
        while (!_reader.IsAtEnd && _reader.Current != '"')
        {
            char c = _reader.Current;
            if (c == '\\')
            {
                char resolved = ReadEscapeSequence();
                AppendToStringBuffer(resolved);
            }
            else
            {
                AppendToStringBuffer(c);
                _reader.NextMove();
            }
        }

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamkniety tekst rozpoczęty tutaj.", _tokenStart);
        }
        return _buffer.ToString();
    }

    private char ReadEscapeSequence()
    {
        SourcePosition escapePos = _reader.Position;
        _reader.NextMove();

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst po znaku ucieczki '\\'.", _tokenStart);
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

    private Token? TryReadInterpolatedString()
    {
        if (_reader.Current != '$')
        {
            return null;
        }

        _reader.NextMove();
        if (_reader.Current != '"')
        {
            throw new LexerException("Oczekiwano '\"' po znaku '$'.", _tokenStart);
        }
        
        _reader.NextMove();
        string raw = ReadRawInterpolatedContent();
        _reader.NextMove();
        return new Token(TokenType.InterpolatedString, raw, _tokenStart);
    }

    private string ReadRawInterpolatedContent()
    {
        _buffer.Clear();
        while (!_reader.IsAtEnd && _reader.Current != '"')
        {
            if (_reader.Current == '\\')
            {
                AppendRawEscape();
            }
            else
            {
                AppendToStringBuffer(_reader.Current);
                _reader.NextMove();
            }
        }

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst interpolowany rozpoczęty tutaj.", _tokenStart);
        }

        return _buffer.ToString();
    }

    private void AppendRawEscape()
    {
        SourcePosition escapePos = _reader.Position;
        AppendToStringBuffer('\\');
        _reader.NextMove();

        if (_reader.IsAtEnd)
        {
            throw new LexerException("Niezamknięty tekst po znaku ucieczki '\\'.", _tokenStart);
        }

        if (!StringEscapes.IsValid(_reader.Current))
        {
            throw new LexerException($"Nieznana sekwencja ucieczki '\\{_reader.Current}'.", escapePos);
        }

        AppendToStringBuffer(_reader.Current);
        _reader.NextMove();
    }

    private void AppendToStringBuffer(char c)
    {
        if (_buffer.Length >= _options.MaxStringLength)
        {
            throw new LexerException(
                $"Przekroczono maksymalną długość tekstu ({_options.MaxStringLength} znaków).",
                _tokenStart
            );
        }

        _buffer.Append(c);
    }

    private Token? TryReadNumber()
    {
        if (!char.IsAsciiDigit(_reader.Current))
        {
            return null;
        }

        int length = 0;
        decimal mantissa = ReadIntegerPart(ref length);
        int fractionDigits = ReadFractionPart(ref mantissa, ref length);

        if (IsIdentifierPart(_reader.Current))
        {
            throw new LexerException(
                "Literał liczbowy nie może być bezpośrednio połączony z identyfikatorem.",
                _reader.Position
            );
        }

        int[] bits = decimal.GetBits(mantissa);
        decimal value = new(bits[0], bits[1], bits[2], isNegative: false, (byte)fractionDigits);

        return new Token(TokenType.Number, value, _tokenStart);
    }

    private decimal ReadIntegerPart(ref int length)
    {
        if (_reader.Current == '0')
        {
            _reader.NextMove();
            length++;

            if (char.IsAsciiDigit(_reader.Current))
            {
                throw new LexerException(
                    "Literał liczbowy nie może zaczynać się od wiodącego zera.",
                    _tokenStart
                );
            }

            return 0m;
        }

        decimal value = 0m;
        ReadDigits(ref value, ref length);
        return value;
    }

    private int ReadFractionPart(ref decimal mantissa, ref int length)
    {
        if (_reader.Current != '.')
        {
            return 0;
        }

        if (length >= _options.MaxNumberLength)
        {
            throw new LexerException(
                $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                _tokenStart
            );
        }

        _reader.NextMove();
        length++;

        if (!char.IsAsciiDigit(_reader.Current))
        {
            throw new LexerException("Oczekiwano cyfry po kropce dziesiętnej.", _reader.Position);
        }

        int fractionDigits = ReadDigits(ref mantissa, ref length);
        if (fractionDigits > 28)
        {
            throw new LexerException(
                "Przekroczono zakres precyzji literału liczbowego (maksymalnie 28 cyfr po przecinku).",
                _tokenStart
            );
        }

        return fractionDigits;
    }

    private int ReadDigits(ref decimal mantissa, ref int length)
    {
        int count = 0;

        while (char.IsAsciiDigit(_reader.Current))
        {
            if (length >= _options.MaxNumberLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                    _tokenStart
                );
            }

            int digit = _reader.Current - '0';
            if (mantissa > (decimal.MaxValue - digit) / 10m)
            {
                throw new LexerException("Przekroczono zakres literału liczbowego.", _tokenStart);
            }

            mantissa = mantissa * 10m + digit;

            length++;
            count++;
            _reader.NextMove();
        }

        return count;
    }

    private static bool IsIdentifierPart(char c) => char.IsLetter(c) || char.IsAsciiDigit(c) || c == '_';

    private Token? TryReadIdentifierOrKeyword()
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
                    _tokenStart
                );
            }
            _buffer.Append(_reader.Current);
            _reader.NextMove();
        }

        string word = _buffer.ToString();

        return Keywords.TryGetValue(word, out TokenType keywordType)
            ? keywordType == TokenType.Bool
                ? new Token(TokenType.Bool, word == "prawda", _tokenStart)
                : new Token(keywordType, _tokenStart)
            : new Token(TokenType.Identifier, word, _tokenStart);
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

    private Token? ReadOperatorOrDelimiter()
    {
        char current = _reader.Current;

        if (SingleCharTokens.TryGetValue(current, out TokenType singleType))
        {
            _reader.NextMove();
            return new Token(singleType, _tokenStart);
        }

        switch (current)
        {
            case '<':
                _reader.NextMove();
                if (_reader.Current == '-')
                {
                    _reader.NextMove();
                    return new Token(TokenType.Assign, _tokenStart);
                }
                if (_reader.Current == '>')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NotEqual, _tokenStart);
                }
                if (_reader.Current == '=')
                {
                    _reader.NextMove();
                    return new Token(TokenType.LessOrEqual, _tokenStart);
                }
                return new Token(TokenType.Less, _tokenStart);

            case '>':
                _reader.NextMove();
                if (_reader.Current == '=')
                {
                    _reader.NextMove();
                    return new Token(TokenType.GreaterOrEqual, _tokenStart);
                }
                return new Token(TokenType.Greater, _tokenStart);

            case '?':
                _reader.NextMove();
                if (_reader.Current == '.')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NullConditionalDot, _tokenStart);
                }
                if (_reader.Current == '?')
                {
                    _reader.NextMove();
                    return new Token(TokenType.NullCoalescing, _tokenStart);
                }
                throw new LexerException("Oczekiwano '.' lub '?' po znaku '?'.", _tokenStart);

            default:
                return null;
        }
    }
}
