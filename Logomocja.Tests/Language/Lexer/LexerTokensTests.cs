using Logomocja.Language.Lexing;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerTokensTests
{
    private static List<Token> TokenizeAll(string source)
    {
        using var reader = new StringReader(source);
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);
        var tokens = new List<Token>();

        while (true)
        {
            Token token = lexer.NextToken();
            tokens.Add(token);
            if (token.Type == TokenType.Eof)
            {
                break;
            }
        }

        return tokens;
    }

    [Theory]
    [InlineData("start", TokenType.Start)]
    [InlineData("oto", TokenType.Oto)]
    [InlineData("jeżeli", TokenType.Jeżeli)]
    [InlineData("inaczej", TokenType.Inaczej)]
    [InlineData("powtórz", TokenType.Powtórz)]
    [InlineData("wynik", TokenType.Wynik)]
    [InlineData("lub", TokenType.Lub)]
    [InlineData("oraz", TokenType.Oraz)]
    [InlineData("nie", TokenType.Nie)]
    [InlineData("Run", TokenType.Run)]
    [InlineData("brak", TokenType.Brak)]
    [InlineData("spróbuj", TokenType.Spróbuj)]
    [InlineData("złap", TokenType.Złap)]
    [InlineData("rzuć", TokenType.Rzuć)]
    [InlineData("przerwij", TokenType.Przerwij)]
    [InlineData("kontynuuj", TokenType.Kontynuuj)]
    public void RecognizesAllReservedKeywords(string keyword, TokenType expectedType)
    {
        List<Token> tokens = TokenizeAll(keyword);
        Assert.Equal(2, tokens.Count);
        Assert.Equal(new Token(expectedType, null, new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    [Theory]
    [InlineData("prawda", true)]
    [InlineData("fałsz", false)]
    public void RecognizesBooleanLiterals(string source, bool expectedValue)
    {
        List<Token> tokens = TokenizeAll(source);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(
            new Token(TokenType.Bool, expectedValue, new SourcePosition(1, 1)),
            tokens[0]
        );
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    [Theory]
    [InlineData("kwadrat")]
    [InlineData("żółw")]
    [InlineData("GetŻółw")]
    [InlineData("zmienna_123")]
    [InlineData("x_")]
    [InlineData("ąęćłńóśźżĄĘĆŁŃÓŚŹŻ")]
    [InlineData("run")]
    [InlineData("Start")]
    public void RecognizesIdentifiersWithUt8AndUnderscores(string identifier)
    {
        List<Token> tokens = TokenizeAll(identifier);
        Assert.Equal(2, tokens.Count);
        Assert.Equal(
            new Token(TokenType.Identifier, identifier, new SourcePosition(1, 1)),
            tokens[0]
        );
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("42", "42")]
    [InlineData("3.14", "3.14")]
    [InlineData("0.005", "0.005")]
    public void ParsesNumbersImmediatelyToDecimal(string literal, string expectedDecimal)
    {
        List<Token> tokens = TokenizeAll(literal);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Number, tokens[0].Type);
        Assert.IsType<decimal>(tokens[0].Value);
        Assert.Equal(
            decimal.Parse(expectedDecimal, System.Globalization.CultureInfo.InvariantCulture),
            (decimal)tokens[0].Value!
        );
    }

    [Fact]
    public void UnaryMinusIsSeparateTokenFromNumber()
    {
        List<Token> tokens = TokenizeAll("-15.5");

        Assert.Equal(3, tokens.Count);
        Assert.Equal(new Token(TokenType.Minus, new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.Number, 15.5m, new SourcePosition(1, 2)), tokens[1]);
    }

    [Theory]
    [InlineData("x<-10")]
    [InlineData("x <- 10")]
    [InlineData("x<- 10")]
    [InlineData("x <-10")]
    public void AssignmentWithoutSpacesProducesIdenticalTokens(string code)
    {
        List<Token> tokens = TokenizeAll(code);

        Assert.Equal(4, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("x", tokens[0].Value);
        Assert.Equal(TokenType.Assign, tokens[1].Type);
        Assert.Equal(TokenType.Number, tokens[2].Type);
        Assert.Equal(10m, tokens[2].Value);
    }

    [Fact]
    public void RecognizesAllOperatorsAndDelimiters()
    {
        string input = "<- <> <= >= ?. ?? + - * / % = < > . ( ) { } ,";
        List<Token> tokens = TokenizeAll(input);

        TokenType[] expectedTypes =
        [
            TokenType.Assign,
            TokenType.NotEqual,
            TokenType.LessOrEqual,
            TokenType.GreaterOrEqual,
            TokenType.NullConditionalDot,
            TokenType.NullCoalescing,
            TokenType.Plus,
            TokenType.Minus,
            TokenType.Star,
            TokenType.Slash,
            TokenType.Percent,
            TokenType.Equal,
            TokenType.Less,
            TokenType.Greater,
            TokenType.Dot,
            TokenType.LParen,
            TokenType.RParen,
            TokenType.LBrace,
            TokenType.RBrace,
            TokenType.Comma,
            TokenType.Eof,
        ];

        Assert.Equal(expectedTypes, tokens.Select(t => t.Type));
    }

    [Theory]
    [InlineData("79228162514264337593543950335")]
    [InlineData("0.0000000000000000000000000001")] // 28 miejsc po przecinku
    public void NumberAtDecimalLimit_IsParsed(string literal)
    {
        var options = new LexerOptions(MaxNumberLength: 40);
        using var reader = new StringReader(literal);
        var lexer = new Logomocja.Language.Lexing.Lexer(reader, options);

        Token token = lexer.NextToken();

        Assert.Equal(TokenType.Number, token.Type);
        Assert.IsType<decimal>(token.Value);
        Assert.Equal(
            decimal.Parse(literal, System.Globalization.CultureInfo.InvariantCulture),
            (decimal)token.Value!
        );
        Assert.Equal(TokenType.Eof, lexer.NextToken().Type);
    }

    [Theory]
    [InlineData("123 abc")]
    [InlineData("123+abc")]
    [InlineData("np(10)")]
    [InlineData("12,5")]
    public void NumberFollowedBySeparator_IsNotAnError(string source)
    {
        //to nie rzuca bledem
        TokenizeAll(source);
    }

    [Theory]
    [InlineData("0.007")]
    [InlineData("0.05")]
    [InlineData("0.0")]
    public void ZerosAfterDecimalPoint_AreAllowed(string source)
    {
        TokenizeAll(source);
    }

    [Theory]
    [InlineData("x < -10", 1, 3, 1, 5, 1, 6)]
    [InlineData("x < - 10", 1, 3, 1, 5, 1, 7)]
    [InlineData("x< -10", 1, 2, 1, 4, 1, 5)]
    [InlineData("x< - 10", 1, 2, 1, 4, 1, 6)]
    public void LessThanFollowedByMinus_TokenizesAsSeparateTokens_NotAssign(
        string source,
        int lessLine, int lessCol,
        int minusLine, int minusCol,
        int numLine, int numCol
    )
    {
        List<Token> tokens = TokenizeAll(source);

        Assert.Equal(5, tokens.Count);
        Assert.Equal(new Token(TokenType.Identifier, "x", new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.Less, new SourcePosition(lessLine, lessCol)), tokens[1]);
        Assert.Equal(new Token(TokenType.Minus, new SourcePosition(minusLine, minusCol)), tokens[2]);
        Assert.Equal(new Token(TokenType.Number, 10m, new SourcePosition(numLine, numCol)), tokens[3]);
        Assert.Equal(TokenType.Eof, tokens[4].Type);
    }

    [Fact]
    public void EmojiInString_CountsAsTwoUtf16CodeUnits()
    {
        List<Token> tokens = TokenizeAll("\"😀\" x");

        Assert.Equal(3, tokens.Count);
        Assert.Equal(new Token(TokenType.String, "😀", new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.Identifier, "x", new SourcePosition(1, 6)), tokens[1]);
        Assert.Equal(TokenType.Eof, tokens[2].Type);
    }

    [Theory]
    [InlineData("$\"\"", "")]
    [InlineData("$\"witaj\"", "witaj")]
    [InlineData("$\"x = {x}\"", "x = {x}")]
    [InlineData("$\"a + b = {a + b * 2}\"", "a + b = {a + b * 2}")]
    [InlineData("$\"linia1\\nlinia2\\t\\\"ok\\\"\\\\\"", "linia1\\nlinia2\\t\\\"ok\\\"\\\\")]
    [InlineData("$\"klamry \\{ i \\} oraz {x}\"", "klamry \\{ i \\} oraz {x}")]
    [InlineData("$\"wielolinijkowy\ntekst {x}\"", "wielolinijkowy\ntekst {x}")]
    public void RecognizesInterpolatedStrings_PreservingRawContentAndEscapes(string source, string expectedRaw)
    {
        List<Token> tokens = TokenizeAll(source);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(new Token(TokenType.InterpolatedString, expectedRaw, new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    [Fact]
    public void InterpolatedStringFollowedByOtherTokens_TracksPositionsAccurately()
    {
        List<Token> tokens = TokenizeAll("x <- $\"wynik: {y}\" + 1");

        Assert.Equal(6, tokens.Count);
        Assert.Equal(new Token(TokenType.Identifier, "x", new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.Assign, new SourcePosition(1, 3)), tokens[1]);
        Assert.Equal(new Token(TokenType.InterpolatedString, "wynik: {y}", new SourcePosition(1, 6)), tokens[2]);
        Assert.Equal(new Token(TokenType.Plus, new SourcePosition(1, 20)), tokens[3]);
        Assert.Equal(new Token(TokenType.Number, 1m, new SourcePosition(1, 22)), tokens[4]);
        Assert.Equal(TokenType.Eof, tokens[5].Type);
    }

    [Fact]
    public void InterpolatedString_KeepsRawContentWithEscapes()
    {
        List<Token> tokens = TokenizeAll("$\"k = {k}, \\{x\\}\"");

        Assert.Equal(2, tokens.Count);
        Assert.Equal(new Token(TokenType.InterpolatedString, "k = {k}, \\{x\\}", new SourcePosition(1, 1)), tokens[0]);
    }

    [Fact]
    public void InterpolatedString_EscapedQuoteDoesNotEndString()
    {
        List<Token> tokens = TokenizeAll("$\"a\\\"b\"");

        Assert.Equal("a\\\"b", tokens[0].Value);
    }

    [Theory]
    [InlineData("Prawda")]
    [InlineData("prawdax")]
    [InlineData("fałsz1")]
    public void BooleanLookalikes_AreIdentifiers(string source)
    {
        List<Token> tokens = TokenizeAll(source);

        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }
}
