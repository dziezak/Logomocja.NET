using Logomocja.Language.Lexing;

namespace Logomocja.Tests.TestMocks;

// Gotowa lista tokenów zamiast leksera. Token numer n (od 1) ma pozycję (1, n), a po liście jest Eof.
public sealed class ListTokenSource(params (TokenType Type, object? Value)[] tokens) : ITokenSource
{
    private int _next;

    public Token NextToken()
    {
        var position = new SourcePosition(1, _next + 1);
        if (_next == tokens.Length)
        {
            return new Token(TokenType.Eof, position);
        }

        (TokenType type, object? value) = tokens[_next++];
        return new Token(type, value, position);
    }
}
