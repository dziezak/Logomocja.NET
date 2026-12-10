using Logomocja.Language.Lexing;
using Logomocja.Tests.TestMocks;
using Xunit;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerErrorsTests
{
    private static void TokenizeAll(string source, LexerOptions? options = null)
    {
        using var reader = new StringReader(source);
        var lexer = new Logomocja.Language.Lexing.Lexer(reader, options);

        while (lexer.NextToken().Type != TokenType.Eof) { }
    }

    [Fact]
    public void L1_UnterminatedString_ThrowsWithStartPosition()
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("start {\n  x <- \"niezamknięty"));
        Assert.Equal(new SourcePosition(2, 8), ex.Position);
    }

    [Fact]
    public void L2_UnterminatedComment_ThrowsWithStartPosition()
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("start\n# komentarz bez końca\n{}"));
        Assert.Equal(new SourcePosition(2, 1), ex.Position);
    }

    [Theory]
    [InlineData("@")]
    [InlineData("$x")]
    [InlineData("$")]
    [InlineData("?x")]
    [InlineData("12.")]
    [InlineData("1.")]
    [InlineData("12.np(101000)")]
    [InlineData("007")]
    [InlineData("_x")]
    public void L3_UnrecognizedCharacterOrMalformedNumber_ThrowsLexerException(string invalidCode)
    {
        Assert.Throws<LexerException>(() => TokenizeAll(invalidCode));
    }

    [Fact]
    public void L4_InvalidEscapeSequence_ThrowsWithEscapePosition()
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("\"zła ucieczka \\q\""));
        Assert.Equal(new SourcePosition(1, 15), ex.Position);
    }

    [Fact]
    public void L5_ExceedingLengthLimits_ThrowsImmediately()
    {
        var strictOptions = new LexerOptions(
            MaxNumberLength: 5,
            MaxIdentifierLength: 5,
            MaxStringLength: 5
        );

        Assert.Throws<LexerException>(() => TokenizeAll("123456", strictOptions));
        Assert.Throws<LexerException>(() => TokenizeAll("abcdef", strictOptions));
        Assert.Throws<LexerException>(() => TokenizeAll("\"123456\"", strictOptions));
    }

    [Theory]
    [InlineData("79228162514264337593543950336")] // decimal.MaxValue + 1
    [InlineData("99999999999999999999999999999")] // 29 dziewiątek (> MaxValue)
    [InlineData("0.00000000000000000000000000001")] // 29 miejsc ułamka (underflow do 0m)
    public void NumberBeyondDecimalLimit_Throws(string literal)
    {
        var options = new LexerOptions(MaxNumberLength: 40);
        var ex = Assert.Throws<LexerException>(() => TokenizeAll(literal, options));
        Assert.Equal(new SourcePosition(1, 1), ex.Position);
    }

    [Theory]
    [InlineData("123abc", 1, 4)]
    [InlineData("1e5", 1, 2)]
    [InlineData("12_000", 1, 3)]
    [InlineData("3.14x", 1, 5)]
    [InlineData("0a", 1, 2)]
    [InlineData("5żółw", 1, 2)]
    public void NumberGluedToIdentifier_ThrowsAtOffendingCharacter(
        string source,
        int line,
        int column
    )
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll(source));
        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Theory]
    [InlineData("007", 1, 1)]
    [InlineData("00", 1, 1)]
    [InlineData("00.5", 1, 1)]
    [InlineData("x <- 01", 1, 6)]
    public void LeadingZero_ThrowsAtLiteralStart(string source, int line, int column)
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll(source));
        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void AfterLexerException_NextTokenRethrowsSameException()
    {
        using var reader = new StringReader("x @ y");
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);

        lexer.NextToken();
        var first = Assert.Throws<LexerException>(() => lexer.NextToken());
        var second = Assert.Throws<LexerException>(() => lexer.NextToken());

        Assert.Same(first, second);
        Assert.Equal(new SourcePosition(1, 3), second.Position);
    }

    [Fact]
    public void AfterLexerException_DoesNotReadMoreFromSource()
    {
        var exploding = new ExplodingTextReader("@abc", maxAllowedReads: 2);
        var lexer = new Logomocja.Language.Lexing.Lexer(exploding);

        Assert.Throws<LexerException>(() => lexer.NextToken());
        int readsAfterFirstFailure = exploding.ReadsCount;

        Assert.Throws<LexerException>(() => lexer.NextToken());
        Assert.Equal(readsAfterFirstFailure, exploding.ReadsCount);
    }

    [Fact]
    public void IdentifierExceedingMaxLength_ThrowsLexerException()
    {
        var options = new LexerOptions(MaxIdentifierLength: 5);
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("abcdef", options));
        Assert.Equal(new SourcePosition(1, 1), ex.Position);
    }

    [Fact]
    public void StringExceedingMaxLength_ThrowsLexerException()
    {
        var options = new LexerOptions(MaxStringLength: 4);
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("\"12345\"", options));
        Assert.Equal(new SourcePosition(1, 1), ex.Position);
    }

    [Fact]
    public void NumberWithDotAtExactMaxNumberLength_ThrowsLexerException()
    {
        var options = new LexerOptions(MaxNumberLength: 3);
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("123.4", options));
        Assert.Equal(new SourcePosition(1, 1), ex.Position);
    }

    [Theory]
    [InlineData("$", 1, 1)]
    [InlineData("$ ", 1, 1)]
    [InlineData("$x", 1, 1)]
    [InlineData("$\"niezamknięty", 1, 1)]
    [InlineData("$\"niezamknięty {x}", 1, 1)]
    [InlineData("$\"kończy się ucieczką \\", 1, 1)]
    [InlineData("$\"zła ucieczka \\q\"", 1, 16)]
    [InlineData("$\"witaj {GetŻółw(\"Ala\")}", 1, 22)]
    public void InvalidInterpolatedString_ThrowsLexerExceptionAtExpectedPosition(
        string source,
        int expectedLine,
        int expectedColumn)
    {
        var ex = Assert.Throws<LexerException>(() => TokenizeAll(source));
        Assert.Equal(new SourcePosition(expectedLine, expectedColumn), ex.Position);
    }

    [Fact]
    public void InterpolatedStringExceedingMaxLength_ThrowsLexerException()
    {
        var options = new LexerOptions(MaxStringLength: 5);
        var ex = Assert.Throws<LexerException>(() => TokenizeAll("$\"123456\"", options));
        Assert.Equal(new SourcePosition(1, 1), ex.Position);
    }

}
