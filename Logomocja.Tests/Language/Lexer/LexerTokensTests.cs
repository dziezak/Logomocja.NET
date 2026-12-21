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


    [Fact]
    public void EmptyInterpolatedString_ProducesStartAndEndOnly()
    {
        List<Token> tokens = TokenizeAll("$\"\"");

        Assert.Equal(3, tokens.Count);
        Assert.Equal(new Token(TokenType.InterpolatedStringStart, new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.InterpolatedStringEnd, new SourcePosition(1, 3)), tokens[1]);
        Assert.Equal(TokenType.Eof, tokens[2].Type);
    }

    [Fact]
    public void PlainInterpolatedString_ProducesStartTextAndEnd()
    {
        List<Token> tokens = TokenizeAll("$\"witaj\"");

        Assert.Equal(4, tokens.Count);
        Assert.Equal(new Token(TokenType.InterpolatedStringStart, new SourcePosition(1, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.InterpolatedStringText, "witaj", new SourcePosition(1, 3)), tokens[1]);
        Assert.Equal(new Token(TokenType.InterpolatedStringEnd, new SourcePosition(1, 8)), tokens[2]);
        Assert.Equal(TokenType.Eof, tokens[3].Type);
    }

    [Fact]
    public void InterpolatedString_ResolvesEscapeSequencesInTextSegments()
    {
        List<Token> tokens = TokenizeAll("$\"linia1\\nlinia2\\t\\\"ok\\\"\\\\ \\{x\\}\"");

        Assert.Equal(4, tokens.Count);
        Assert.Equal(TokenType.InterpolatedStringStart, tokens[0].Type);
        Assert.Equal(
            new Token(TokenType.InterpolatedStringText, "linia1\nlinia2\t\"ok\"\\ {x}", new SourcePosition(1, 3)),
            tokens[1]
        );
        Assert.Equal(TokenType.InterpolatedStringEnd, tokens[2].Type);
        Assert.Equal(TokenType.Eof, tokens[3].Type);
    }

    [Fact]
    public void InterpolatedString_WithSingleExpression_SplitsIntoTokensWithAccuratePositions()
    {
        List<Token> tokens = TokenizeAll("x <- $\"wynik: {y + 1}\" + 2");

        Token[] expected =
        [
            new(TokenType.Identifier, "x", new SourcePosition(1, 1)),
            new(TokenType.Assign, new SourcePosition(1, 3)),
            new(TokenType.InterpolatedStringStart, new SourcePosition(1, 6)),
            new(TokenType.InterpolatedStringText, "wynik: ", new SourcePosition(1, 8)),
            new(TokenType.LBrace, new SourcePosition(1, 15)),
            new(TokenType.Identifier, "y", new SourcePosition(1, 16)),
            new(TokenType.Plus, new SourcePosition(1, 18)),
            new(TokenType.Number, 1m, new SourcePosition(1, 20)),
            new(TokenType.RBrace, new SourcePosition(1, 21)),
            new(TokenType.InterpolatedStringEnd, new SourcePosition(1, 22)),
            new(TokenType.Plus, new SourcePosition(1, 24)),
            new(TokenType.Number, 2m, new SourcePosition(1, 26)),
            new(TokenType.Eof, new SourcePosition(1, 27)),
        ];

        Assert.Equal(expected, tokens);
    }

    [Fact]
    public void InterpolatedString_WithMultipleAndAdjacentExpressions_TokenizesProperly()
    {
        List<Token> tokens = TokenizeAll("$\"{a}{b} koniec\"");

        Token[] expected =
        [
            new(TokenType.InterpolatedStringStart, new SourcePosition(1, 1)),
            new(TokenType.LBrace, new SourcePosition(1, 3)),
            new(TokenType.Identifier, "a", new SourcePosition(1, 4)),
            new(TokenType.RBrace, new SourcePosition(1, 5)),
            new(TokenType.LBrace, new SourcePosition(1, 6)),
            new(TokenType.Identifier, "b", new SourcePosition(1, 7)),
            new(TokenType.RBrace, new SourcePosition(1, 8)),
            new(TokenType.InterpolatedStringText, " koniec", new SourcePosition(1, 9)),
            new(TokenType.InterpolatedStringEnd, new SourcePosition(1, 16)),
            new(TokenType.Eof, new SourcePosition(1, 17)),
        ];

        Assert.Equal(expected, tokens);
    }

    [Fact]
    public void InterpolatedString_WithStringLiteralAndBlockBracesInsideExpression_MaintainsDepth()
    {
        List<Token> tokens = TokenizeAll("$\"res: {f(\"{}\")}\"");

        TokenType[] expectedTypes =
        [
            TokenType.InterpolatedStringStart,
            TokenType.InterpolatedStringText,
            TokenType.LBrace,
            TokenType.Identifier,
            TokenType.LParen,
            TokenType.String,
            TokenType.RParen,
            TokenType.RBrace,
            TokenType.InterpolatedStringEnd,
            TokenType.Eof,
        ];

        Assert.Equal(expectedTypes, tokens.Select(t => t.Type));
        Assert.Equal("{}", tokens[5].Value);
    }

    [Fact]
    public void NestedInterpolatedStrings_TokenizeEachLevelIndependently()
    {
        List<Token> tokens = TokenizeAll("$\"outer {f($\"inner {x}\")} end\"");

        TokenType[] expectedTypes =
        [
            TokenType.InterpolatedStringStart, // outer $"
            TokenType.InterpolatedStringText,  // "outer "
            TokenType.LBrace,                  // outer {
            TokenType.Identifier,              // f
            TokenType.LParen,                  // (
            TokenType.InterpolatedStringStart, // inner $"
            TokenType.InterpolatedStringText,  // "inner "
            TokenType.LBrace,                  // inner {
            TokenType.Identifier,              // x
            TokenType.RBrace,                  // inner }
            TokenType.InterpolatedStringEnd,   // inner "
            TokenType.RParen,                  // )
            TokenType.RBrace,                  // outer }
            TokenType.InterpolatedStringText,  // " end"
            TokenType.InterpolatedStringEnd,   // outer "
            TokenType.Eof,
        ];

        Assert.Equal(expectedTypes, tokens.Select(t => t.Type));
    }

    [Fact]
    public void MultilineInterpolatedString_TracksLineAndColumnAcrossSegments()
    {
        List<Token> tokens = TokenizeAll("$\"linia 1\nlinia 2 {x}\"");

        Assert.Equal(new SourcePosition(1, 1), tokens[0].Position); // $"
        Assert.Equal(new SourcePosition(1, 3), tokens[1].Position); // "linia 1\nlinia 2 "
        Assert.Equal(new SourcePosition(2, 9), tokens[2].Position); // {
        Assert.Equal(new SourcePosition(2, 10), tokens[3].Position); // x
        Assert.Equal(new SourcePosition(2, 11), tokens[4].Position); // }
        Assert.Equal(new SourcePosition(2, 12), tokens[5].Position); // "
    }

    [Theory]
    [InlineData("$\"niezamknięty")]
    [InlineData("$\"niezamknięty {x}")]
    [InlineData("$\"niezamknięty {x")]
    [InlineData("$\"niesparowana } klamra\"")]
    [InlineData("$\"zła ucieczka \\q\"")]
    public void InvalidInterpolatedString_ThrowsLexerException(string invalidSource)
    {
        Assert.Throws<LexerException>(() => TokenizeAll(invalidSource));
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
    
    [Fact]
    public void Tokenize_CallOrVar_And_PropertyAccess_ProducesExpectedTokens()
    {
        const string source = "a.pos <- pos(a, b)\na?.pos";
        var lexer = new Logomocja.Language.Lexing.Lexer(new StringReader(source));

        var tokens = new List<Token>();
        Token token;
        do
        {
            token = lexer.NextToken();
            tokens.Add(token);
        } while (token.Type != TokenType.Eof);

        Assert.Equal(
            [
                (TokenType.Identifier, (object?)"a"),
                (TokenType.Dot, null),
                (TokenType.Identifier, "pos"),
                (TokenType.Assign, null),
                (TokenType.Identifier, "pos"),
                (TokenType.LParen, null),
                (TokenType.Identifier, "a"),
                (TokenType.Comma, null),
                (TokenType.Identifier, "b"),
                (TokenType.RParen, null),
                (TokenType.Identifier, "a"),
                (TokenType.NullConditionalDot, null),
                (TokenType.Identifier, "pos"),
                (TokenType.Eof, null),
            ],
            tokens.Select(t => (t.Type, t.Value)).ToArray()
        );
    }
}
