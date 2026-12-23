using Logomocja.Language.Lexing;

namespace Logomocja.Tests.Language.Lexer;

public sealed class TokenDescriptionsTests
{
    private static string Describe(TokenType type, object? value = null) =>
        TokenDescriptions.Describe(new Token(type, value, new SourcePosition(1, 1)));

    [Fact]
    public void EveryTokenType_HasDescriptionWithoutNameFromCode()
    {
        foreach (TokenType type in Enum.GetValues<TokenType>())
        {
            Assert.False(string.IsNullOrWhiteSpace(Describe(type)));
        }

        Assert.Equal("')'", Describe(TokenType.RParen));
        Assert.Equal("'jeżeli'", Describe(TokenType.Jeżeli));
        Assert.Equal("koniec pliku", Describe(TokenType.Eof));
    }

    [Fact]
    public void TokensWithValue_ShowTheValue()
    {
        Assert.Equal("identyfikator 'x'", Describe(TokenType.Identifier, "x"));
        Assert.Equal("liczba 2.5", Describe(TokenType.Number, 2.5m));
        Assert.Equal("'prawda'", Describe(TokenType.Bool, true));
        Assert.Equal("'fałsz'", Describe(TokenType.Bool, false));
    }
}
