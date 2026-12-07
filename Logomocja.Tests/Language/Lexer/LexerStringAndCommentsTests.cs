using Logomocja.Language.Lexing;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerStringsAndCommentsTests
{
    private static List<Token> TokenizeAll(string source)
    {
        using var reader = new StringReader(source);
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);
        var tokens = new List<Token>();

        Token token;
        do
        {
            token = lexer.NextToken();
            tokens.Add(token);
        } while (token.Type != TokenType.Eof);

        return tokens;
    }

    [Fact]
    public void DecodesEscapeSequencesInStrings()
    {
        string input = """
            "linia1\nlinia2\t\"cytat\"\\ukosnik\{klamra\}"
            """;
        List<Token> tokens = TokenizeAll(input);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.String, tokens[0].Type);
        Assert.Equal("linia1\nlinia2\t\"cytat\"\\ukosnik{klamra}", tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    [Fact]
    public void SkipsCommentsAndTracksMixedNewlinesAccurately()
    {
        string input = "# komentarz 1 #\r\nstart # wielolinijkowy\nkomentarz #\n{\r\n  np(10)\r}";
        List<Token> tokens = TokenizeAll(input);

        Assert.Equal(8, tokens.Count);
        Assert.Equal(new Token(TokenType.Start, new SourcePosition(2, 1)), tokens[0]);
        Assert.Equal(new Token(TokenType.LBrace, new SourcePosition(4, 1)), tokens[1]);
        Assert.Equal(new Token(TokenType.Identifier, "np", new SourcePosition(5, 3)), tokens[2]);
        Assert.Equal(new Token(TokenType.LParen, new SourcePosition(5, 5)), tokens[3]);
        Assert.Equal(new Token(TokenType.Number, 10m, new SourcePosition(5, 6)), tokens[4]);
        Assert.Equal(new Token(TokenType.RParen, new SourcePosition(5, 8)), tokens[5]);
        Assert.Equal(new Token(TokenType.RBrace, new SourcePosition(6, 1)), tokens[6]);
    }

    [Theory]
    [InlineData("", 1, 1)]
    [InlineData("start", 1, 6)]
    [InlineData("start\n", 2, 1)]
    [InlineData("a\nbc", 2, 3)]
    [InlineData("   ", 1, 4)]
    [InlineData("# komentarz #", 1, 14)]
    [InlineData("x # c #\n", 2, 1)]
    public void EofToken_HasPositionJustAfterLastCharacter(string source, int line, int column)
    {
        List<Token> tokens = TokenizeAll(source);

        Token eof = tokens[^1];
        Assert.Equal(TokenType.Eof, eof.Type);
        Assert.Equal(new SourcePosition(line, column), eof.Position);
    }

    [Fact]
    public void EofToken_IsStableWhenRequestedRepeatedly()
    {
        using var reader = new StringReader("x");
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);

        lexer.NextToken();
        Token first = lexer.NextToken();
        Token second = lexer.NextToken();

        Assert.Equal(new SourcePosition(1, 2), first.Position);
        Assert.Equal(first, second);
    }
}
