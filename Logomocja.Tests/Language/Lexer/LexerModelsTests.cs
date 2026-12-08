using Logomocja.Language.Lexing;
using Xunit;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerModelsTests
{
    [Fact]
    public void Token_ToString_IncludesTypePositionAndOptionalValue()
    {
        var pos = new SourcePosition(2, 5);
        var tokenWithoutValue = new Token(TokenType.Plus, pos);
        var tokenWithValue = new Token(TokenType.Number, 42m, pos);
        var stringToken = new Token(TokenType.String, "Ala", pos);

        Assert.Contains("Plus", tokenWithoutValue.ToString());
        Assert.Contains("42", tokenWithValue.ToString());
        Assert.Contains("Ala", stringToken.ToString());
        Assert.NotEqual(tokenWithoutValue, tokenWithValue);
    }

    [Fact]
    public void LexerOptions_DefaultAndCustomValues_WorkAsExpected()
    {
        var def = LexerOptions.Default;
        Assert.True(def.MaxNumberLength > 0);
        Assert.True(def.MaxIdentifierLength > 0);
        Assert.True(def.MaxStringLength > 0);

        var custom = new LexerOptions(MaxNumberLength: 10, MaxIdentifierLength: 12, MaxStringLength: 20);
        Assert.Equal(10, custom.MaxNumberLength);
        Assert.Equal(12, custom.MaxIdentifierLength);
        Assert.Equal(20, custom.MaxStringLength);
    }

    [Fact]
    public void LexerException_AllConstructors_SetMessagePositionAndInnerException()
    {
        var pos = new SourcePosition(4, 9);
        var inner = new InvalidOperationException("inner");

        var ex1 = new LexerException("Błąd składni leksykalnej", pos);
        Assert.Equal("Błąd leksykalny (linia 4, kol. 9): Błąd składni leksykalnej", ex1.Message);
        Assert.Equal(pos, ex1.Position);

        var ex2 = new LexerException("Błąd z przyczyną", pos, inner);
        Assert.Equal("Błąd leksykalny (linia 4, kol. 9): Błąd z przyczyną", ex2.Message);
        Assert.Equal(pos, ex2.Position);
        Assert.Same(inner, ex2.InnerException);
    }
}
