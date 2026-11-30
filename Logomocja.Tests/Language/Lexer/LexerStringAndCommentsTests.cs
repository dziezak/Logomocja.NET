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
    public void TokenizesInterpolatedStringWithExpression()
    {
        string input = """$"wynik: {a + b}, ok" """;
        List<Token> tokens = TokenizeAll(input);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.InterpolatedString, tokens[0].Type);
        Assert.Equal(new SourcePosition(1, 1), tokens[0].Position);
        Assert.Equal(TokenType.Eof, tokens[1].Type);

        var parts = Assert.IsType<List<Logomocja.Language.Lexing.Lexer.InterpolatedPart>>(tokens[0].Value);
        Assert.Equal(3, parts.Count);

        var firstText = Assert.IsType<Logomocja.Language.Lexing.Lexer.TextPart>(parts[0]);
        Assert.Equal("wynik: ", firstText.Text);

        var expr = Assert.IsType<Logomocja.Language.Lexing.Lexer.ExpressionPart>(parts[1]);
        Assert.Equal([TokenType.Identifier, TokenType.Plus, TokenType.Identifier, TokenType.Eof], expr.Tokens.Select(t => t.Type));

        var secondText = Assert.IsType<Logomocja.Language.Lexing.Lexer.TextPart>(parts[2]);
        Assert.Equal(", ok", secondText.Text);
    }

    [Fact]
    public void TokenizesInterpolatedStringWithOnlyExpression()
    {
        string input = """$"{x * 2}" """;
        List<Token> tokens = TokenizeAll(input);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.InterpolatedString, tokens[0].Type);

        var parts = Assert.IsType<List<Logomocja.Language.Lexing.Lexer.InterpolatedPart>>(tokens[0].Value);
        Assert.Single(parts);

        var expr = Assert.IsType<Logomocja.Language.Lexing.Lexer.ExpressionPart>(parts[0]);
        Assert.Equal([TokenType.Identifier, TokenType.Star, TokenType.Number, TokenType.Eof], expr.Tokens.Select(t => t.Type));
    }
    
    [Fact]
    public void TokenizesNestedInterpolatedStrings()
    {
        string input = """$"zewn: {$"wewn={x}"}" """;
        List<Token> tokens = TokenizeAll(input);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.InterpolatedString, tokens[0].Type);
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
        Assert.Equal(new Token(TokenType.Number, 10.0, new SourcePosition(5, 6)), tokens[4]);
        Assert.Equal(new Token(TokenType.RParen, new SourcePosition(5, 8)), tokens[5]);
        Assert.Equal(new Token(TokenType.RBrace, new SourcePosition(6, 1)), tokens[6]);
    }
}