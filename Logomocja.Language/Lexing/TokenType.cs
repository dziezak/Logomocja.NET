namespace Logomocja.Language.Lexing;

public enum TokenType
{
    // Słowa zastrzeżone
    Start,
    Oto,
    Jeżeli,
    Inaczej,
    Powtórz,
    Wynik,
    Lub,
    Oraz,
    Nie,
    Run,
    Brak,
    Spróbuj,
    Złap,
    Rzuć,
    Przerwij,
    Kontynuuj,

    // Identyfikatory i literały
    Identifier,
    Number,
    String,
    Bool,

    // Interpolacja tekstu
    InterpolatedStringStart,
    InterpolatedStringText,
    InterpolatedStringEnd,

    // Operatory wieloznakowe
    Assign,             // <-
    NotEqual,           // <>
    LessOrEqual,        // <=
    GreaterOrEqual,     // >=
    NullConditionalDot, // ?.
    NullCoalescing,     // ??

    // Operatory jednoznakowe
    Plus,           // +
    Minus,          // -
    Star,           // *
    Slash,          // /
    Percent,        // %
    Equal,          // =
    Less,           // <
    Greater,        // >
    Dot,            // .

    // Nawiasy i separatory
    LParen,         // (
    RParen,         // )
    LBrace,         // {
    RBrace,         // }
    Comma,          // ,

    // Koniec pliku
    Eof
}
