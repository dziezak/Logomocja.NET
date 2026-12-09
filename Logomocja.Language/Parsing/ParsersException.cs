using Logomocja.Language.Lexing;

namespace Logomocja.Language.Parsing;

public sealed class ParserException : Exception 
{
    public SourcePosition Position { get; }

    public ParserException(string message, SourcePosition position) : base($"Błąd składni ({position}): {message}")
    {
        Position = position;
    }
}
