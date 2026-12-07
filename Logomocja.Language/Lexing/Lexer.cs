using System.Text;

namespace Logomocja.Language.Lexing;

public sealed class Lexer : ITokenSource
{
    private static readonly (string Text, TokenType Type)[] Keywords =
    [
        ("start", TokenType.Start),
        ("oto", TokenType.Oto),
        ("jeżeli", TokenType.Jeżeli),
        ("inaczej", TokenType.Inaczej),
        ("powtórz", TokenType.Powtórz),
        ("wynik", TokenType.Wynik),
        ("lub", TokenType.Lub),
        ("oraz", TokenType.Oraz),
        ("nie", TokenType.Nie),
        ("prawda", TokenType.Prawda),
        ("fałsz", TokenType.Fałsz),
        ("Run", TokenType.Run),
        ("brak", TokenType.Brak),
        ("spróbuj", TokenType.Spróbuj),
        ("złap", TokenType.Złap),
        ("rzuć", TokenType.Rzuć),
    ];

    private readonly SourceReader _reader;
    private readonly LexerOptions _options;
    private readonly StringBuilder _buffer = new();

    public abstract record InterpolatedPart;

    public sealed record TextPart(string Text) : InterpolatedPart;

    public sealed record ExpressionPart(List<Token> Tokens) : InterpolatedPart;

    private int _currentChar;
    private SourcePosition _currentPosition;

    public Lexer(TextReader reader, LexerOptions? options = null)
    {
        _reader = new SourceReader(reader);
        _options = options ?? LexerOptions.Default;
        Advance();
    }

    private static bool IsPolishLetter(char c) =>
        c
            is (>= 'a' and <= 'z')
                or (>= 'A' and <= 'Z')
                or 'ą'
                or 'ć'
                or 'ę'
                or 'ł'
                or 'ń'
                or 'ó'
                or 'ś'
                or 'ź'
                or 'ż'
                or 'Ą'
                or 'Ć'
                or 'Ę'
                or 'Ł'
                or 'Ń'
                or 'Ó'
                or 'Ś'
                or 'Ź'
                or 'Ż';

    private bool IsAtEnd()
    {
        return _currentChar == -1;
    }

    private static bool IsWhitespace(char c)
    {
        return c is ' ' or '\t' or '\n' or '\r';
    }

    private void Advance()
    {
        _currentPosition = _reader.Position;
        _currentChar = _reader.Read(); // tutaj to moze zwracac pare
    }

    public Token NextToken()
    {
        SkipTrivia();
        SourcePosition startPos = _currentPosition;
        // return tryEOF() ? tryNumber() ? ReadStringOrInterpolationStart() ? tr
        if (IsAtEnd())
        {
            return new Token(TokenType.Eof, startPos);
        }
        char c = (char)_currentChar;
        if (c is '"' or '$')
        {
            return ReadStringOrInterpolationStart(startPos);
        }
        if (char.IsAsciiDigit(c))
        {
            return ReadNumber(startPos);
        }
        if (IsPolishLetter(c))
        {
            return ReadIdentifierOrKeyword(startPos);
        }
        return ReadOperatorOrDelimiter(startPos);
    }

    private void SkipTrivia()
    {
        while (!IsAtEnd() && (IsWhitespace((char)_currentChar) || _currentChar == '#'))
        // while ( SkipComment() || SkipWhite()) ;
        {
            if (IsWhitespace((char)_currentChar))
            {
                Advance();
            }
            else
            {
                SkipComment();
            }
        }
    }

    private void SkipComment() // na bool to
    {
        SourcePosition commentStart = _currentPosition;
        Advance();

        while (!IsAtEnd() && _currentChar != '#')
        {
            Advance();
        }

        if (IsAtEnd())
        {
            throw new LexerException("Niezamknięty komentarz rozpoczęty tutaj.", commentStart);
        }
        Advance();
    }

    private Token ReadStringOrInterpolationStart(SourcePosition startPos)
    {
        if (_currentChar == '"')
        {
            Advance(); // zjadamy "
            string value = ReadStringContent(startPos, false);
            Advance(); // zjadamy drugie "
            return new Token(TokenType.String, value, startPos);
        }

        Advance(); // zjadamy $
        if (_currentChar != '"')
        {
            throw new LexerException("Oczekiwano '\"' po znaku '$'.", startPos);
        }

        Advance();
        return ReadInterpolatedString(startPos);
    }

    private Token ReadInterpolatedString(SourcePosition startPos)
    {
        var parts = new List<InterpolatedPart>();

        while (!IsAtEnd() && _currentChar != '"')
        {
            string text = ReadStringContent(startPos, true);
            if (text.Length > 0)
            {
                parts.Add(new TextPart(text));
            }
            if (_currentChar == '{')
            {
                Advance();
                parts.Add(new ExpressionPart(ReadExpressionTokens(startPos)));
            }
        }
        if (IsAtEnd())
        {
            throw new LexerException(
                "Niezamknięty tekst interpolownany rozpoczęty tutaj.",
                startPos
            );
        }
        Advance();
        return new Token(TokenType.InterpolatedString, parts, startPos);
    }

    private List<Token> ReadExpressionTokens(SourcePosition literalStart)
    {
        var tokens = new List<Token>();

        Token t = NextToken();
        while (t.Type != TokenType.Eof && t.Type != TokenType.RBrace && t.Type != TokenType.LBrace)
        {
            tokens.Add(t);
            t = NextToken();
        }
        if (t.Type == TokenType.Eof)
        {
            throw new LexerException("Niezamknięty tekst interpolowany.", literalStart);
        }
        if (t.Type == TokenType.LBrace)
        {
            throw new LexerException(
                "Nieoczekiwany znak '{' w wyrażeniu interpolowanym.",
                t.Position
            );
        }
        if (tokens.Count == 0)
        {
            throw new LexerException("Puste wyrażenie w tekście interpolowanym.", literalStart);
        }
        tokens.Add(new Token(TokenType.Eof, t.Position));
        return tokens;
    }

    // To czyta do '"' (lub do '{', gdy interpolated)
    private string ReadStringContent(SourcePosition startPos, bool interpolated)
    {
        _buffer.Clear();
        while (!IsAtEnd() && _currentChar != '"' && !(interpolated && _currentChar == '{'))
        {
            char c = (char)_currentChar;
            if (interpolated && c == '}')
            {
                throw new LexerException(
                    "Nieoczekiwany znak '}' w tekście interpolowanym (użyj '\\}' aby zapisać klamrę).",
                    _currentPosition
                );
            }
            if (c == '\\')
            {
                char resolved = ReadEscapeSequence(startPos);
                AppendToStringBuffer(resolved, startPos);
            }
            else
            {
                AppendToStringBuffer(c, startPos);
                Advance();
            }
        }
        if (IsAtEnd())
        {
            throw new LexerException("Niezamknięty tekst rozpoczęty tutaj.", startPos);
        }
        return _buffer.ToString();
    }

    private char ReadEscapeSequence(SourcePosition stringStartPos)
    {
        SourcePosition escapePos = _currentPosition;
        Advance();

        if (IsAtEnd())
        {
            throw new LexerException("Niezamknięty tekst po znaku ucieczki '\\'.", stringStartPos);
        }

        char resolved = (char)_currentChar switch
        {
            '"' => '"',
            '\\' => '\\',
            'r' => '\r',
            'n' => '\n',
            't' => '\t',
            '{' => '{',
            '}' => '}',
            var bad => throw new LexerException(
                $"Nieznana sekwencja ucieczki '\\{bad}'.",
                escapePos
            ),
        };

        Advance();
        return resolved;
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

    // co jezeli 008 na starcie?
    // zaminiec na decimal
    // dwa funkcje maja byc od czytania przed i po kropce
    private Token ReadNumber(SourcePosition startPos)
    {
        int length = 0;
        double mantissa = 0;

        ReadDigits(startPos, ref mantissa, ref length);

        int fractionDigits = 0;
        if (!IsAtEnd() && _currentChar == '.')
        {
            if (length >= _options.MaxNumberLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                    startPos
                );
            }

            Advance();
            length++;

            if (IsAtEnd() || !char.IsAsciiDigit((char)_currentChar))
            {
                throw new LexerException(
                    "Oczekiwano cyfry po kropce dziesiętnej.",
                    _currentPosition
                );
            }

            fractionDigits = ReadDigits(startPos, ref mantissa, ref length);
        }

        double value = fractionDigits == 0 ? mantissa : mantissa / Pow10(fractionDigits);

        if (double.IsInfinity(value) || double.IsNaN(value))
        {
            throw new LexerException("Przekroczono zakres literału liczbowego.", startPos);
        }

        return new Token(TokenType.Number, value, startPos);
    }

    private int ReadDigits(SourcePosition startPos, ref double mantissa, ref int length)
    {
        int count = 0;

        while (!IsAtEnd() && char.IsAsciiDigit((char)_currentChar))
        {
            if (length >= _options.MaxNumberLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość literału liczbowego ({_options.MaxNumberLength} znaków).",
                    startPos
                );
            }

            mantissa = mantissa * 10 + (_currentChar - '0');
            length++;
            count++;
            Advance();
        }

        return count;
    }

    private static double Pow10(int exponent)
    {
        double result = 1;
        for (int i = 0; i < exponent; i++)
        {
            result *= 10;
        }
        return result;
    }

    private static bool IsIdentifierPart(char c)
    {
        return IsPolishLetter(c) || char.IsAsciiDigit(c) || c == '_';
    }

    private static bool TryMatchKeyword(string word, out TokenType type) // tutaj zwraca Tokentype?
    {
        for (int i = 0; i < Keywords.Length; i++)
        {
            if (string.Equals(Keywords[i].Text, word, StringComparison.Ordinal))
            {
                type = Keywords[i].Type;
                return true;
            }
        }

        type = default;
        return false;
    }

    private Token ReadIdentifierOrKeyword(SourcePosition startPos)
    {
        _buffer.Clear();

        while (!IsAtEnd() && IsIdentifierPart((char)_currentChar))
        {
            if (_buffer.Length >= _options.MaxIdentifierLength)
            {
                throw new LexerException(
                    $"Przekroczono maksymalną długość identyfikatora ({_options.MaxIdentifierLength} znaków).",
                    startPos
                );
            }
            _buffer.Append((char)_currentChar);
            Advance();
        }

        string word = _buffer.ToString();
        if (TryMatchKeyword(word, out TokenType keywordType))
        {
            return new Token(keywordType, startPos);
        }

        return new Token(TokenType.Identifier, word, startPos);
    }

    private Token ReadOperatorOrDelimiter(SourcePosition startPos)
    {
        char current = (char)_currentChar;
        Advance();
        switch (current)
        {
            case '+':
                return new Token(TokenType.Plus, startPos);
            case '-':
                return new Token(TokenType.Minus, startPos);
            case '*':
                return new Token(TokenType.Star, startPos);
            case '/':
                return new Token(TokenType.Slash, startPos);
            case '%':
                return new Token(TokenType.Percent, startPos);
            case '=':
                return new Token(TokenType.Equal, startPos);
            case '.':
                return new Token(TokenType.Dot, startPos);
            case '(':
                return new Token(TokenType.LParen, startPos);
            case ')':
                return new Token(TokenType.RParen, startPos);
            case ',':
                return new Token(TokenType.Comma, startPos);
            case '{':
                return new Token(TokenType.LBrace, startPos);
            case '}':
                return new Token(TokenType.RBrace, startPos);

            case '<':
                if (_currentChar == '-')
                {
                    Advance();
                    return new Token(TokenType.Assign, startPos);
                }
                if (_currentChar == '>')
                {
                    Advance();
                    return new Token(TokenType.NotEqual, startPos);
                }
                if (_currentChar == '=')
                {
                    Advance();
                    return new Token(TokenType.LessOrEqual, startPos);
                }
                return new Token(TokenType.Less, startPos);

            case '>':
                if (_currentChar == '=')
                {
                    Advance();
                    return new Token(TokenType.GreaterOrEqual, startPos);
                }
                return new Token(TokenType.Greater, startPos);

            case '?':
                if (_currentChar == '.')
                {
                    Advance();
                    return new Token(TokenType.NullConditionalDot, startPos);
                }
                if (_currentChar == '?')
                {
                    Advance();
                    return new Token(TokenType.NullCoalescing, startPos);
                }
                throw new LexerException("Oczekiwano '.' lub '?' po znaku '?'.", startPos);

            default:
                throw new LexerException($"Nierozpoznany znak '{current}'.", startPos); // na koniec nie w tej funkcji
        }
    }
}
