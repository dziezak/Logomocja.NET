using System.Globalization;

namespace Logomocja.Language.Lexing;

public static class TokenDescriptions
{
    public static string Describe(Token token) => token.Type switch
    {
        TokenType.Identifier => $"identyfikator '{token.Value}'",
        TokenType.Number => string.Create(CultureInfo.InvariantCulture, $"liczba {token.Value}"),
        TokenType.String => "tekst",
        TokenType.Bool => token.Value is true ? "'prawda'" : "'fałsz'",
        TokenType.InterpolatedStringStart => "tekst interpolowany",
        TokenType.InterpolatedStringText => "fragment tekstu interpolowanego",
        TokenType.InterpolatedStringEnd => "koniec tekstu interpolowanego",
        TokenType.Eof => "koniec pliku",
        _ => $"'{Text(token.Type)}'",
    };

    private static string Text(TokenType type) => type switch
    {
        TokenType.Start => "start",
        TokenType.Oto => "oto",
        TokenType.Jeżeli => "jeżeli",
        TokenType.Inaczej => "inaczej",
        TokenType.Powtórz => "powtórz",
        TokenType.Wynik => "wynik",
        TokenType.Lub => "lub",
        TokenType.Oraz => "oraz",
        TokenType.Nie => "nie",
        TokenType.Run => "Run",
        TokenType.Brak => "brak",
        TokenType.Spróbuj => "spróbuj",
        TokenType.Złap => "złap",
        TokenType.Rzuć => "rzuć",
        TokenType.Przerwij => "przerwij",
        TokenType.Kontynuuj => "kontynuuj",
        TokenType.Assign => "<-",
        TokenType.NotEqual => "<>",
        TokenType.LessOrEqual => "<=",
        TokenType.GreaterOrEqual => ">=",
        TokenType.NullConditionalDot => "?.",
        TokenType.NullCoalescing => "??",
        TokenType.Plus => "+",
        TokenType.Minus => "-",
        TokenType.Star => "*",
        TokenType.Slash => "/",
        TokenType.Percent => "%",
        TokenType.Equal => "=",
        TokenType.Less => "<",
        TokenType.Greater => ">",
        TokenType.Dot => ".",
        TokenType.LParen => "(",
        TokenType.RParen => ")",
        TokenType.LBrace => "{",
        TokenType.RBrace => "}",
        TokenType.Comma => ",",
        _ => throw new NotSupportedException(type.ToString()),
    };
}
