using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;

namespace Logomocja.Language.Parsing;

public sealed class Parser
{
    private readonly ITokenSource _tokens;
    private Token _current;
    private int _loopDepth;

    public Parser(ITokenSource tokens)
    {
        _tokens = tokens;
        _current = _tokens.NextToken();
    }

    private bool Check(TokenType type) => _current.Type == type;

    private Token Advance()
    {
        Token previous = _current;
        if (previous.Type != TokenType.Eof)
        {
            _current = _tokens.NextToken();
        }
        return previous;
    }

    private bool Match(TokenType type)
    {
        if (!Check(type))
        {
            return false;
        }
        Advance();
        return true;
    }

    private Token Expect(TokenType type, string description)
    {
        if (!Check(type))
        {
            throw new ParserException(
                $"Oczekiwano {description}, a znaleziono {_current.Type}.",
                _current.Position
            );
        }
        return Advance();
    }

    public ProgramNode ParseProgram()
    {
        SourcePosition start = _current.Position;
        var procedures = new List<ProcedureDefinition>();
        
        while (Check(TokenType.Oto))
        {
            procedures.Add(ParseProcedure());
        }

        Expect(TokenType.Start, "'start'");
        Block main = ParseBlock();
        Expect(TokenType.Eof, "końca pliku");

        return new ProgramNode(procedures, main, start);
    }

    private Expression ParsePrimary()
    {
        Token token = _current;
        switch (token.Type)
        {
            case TokenType.Number:
                Advance();
                return new NumberLiteral((decimal)token.Value!, token.Position);

            case TokenType.String:
                Advance();
                return new StringLiteral((string)token.Value!, token.Position);

            case TokenType.Prawda:
                Advance();
                return new BooleanLiteral(true, token.Position);

            case TokenType.Fałsz:
                Advance();
                return new BooleanLiteral(false, token.Position);

            case TokenType.Brak:
                Advance();
                return new NullLiteral(token.Position);

            case TokenType.Identifier:
                Advance();
                if (Check(TokenType.LParen))
                {
                    return new CallExpression(
                        null, (string)token.Value!, ParseArguments(), false, token.Position);
                }
                return new IdentifierExpression((string)token.Value!, token.Position);

            case TokenType.LParen:
                Advance();
                Expression inner = ParseExpression();
                Expect(TokenType.RParen, "')'");
                return inner;

            case TokenType.InterpolatedString:
                Advance();
                return ParseInterpolated((string)token.Value!, token.Position);

            default:
                throw new ParserException(
                    $"Oczekiwano wyrażenia, a znaleziono {token.Type}.", token.Position);
        }
    }

    private IReadOnlyList<Expression> ParseArguments()
    {
        Expect(TokenType.LParen, "'('");
        var args = new List<Expression>();
        if (!Check(TokenType.RParen))
        {
            do
            {
                args.Add(ParseExpression());
            } while (Match(TokenType.Comma));
        }
        Expect(TokenType.RParen, "')'");
        return args;
    }

    //do testow sie przyda
    public Expression ParseSingleExpression()
    {
        Expression expr = ParseExpression();
        Expect(TokenType.Eof, "końca wejścia");
        return expr;
    }

    public Expression ParseExpression() => ParseOr();

    private Expression ParseOr()
    {
        Expression left = ParseAnd();
        while (Check(TokenType.Lub))
        {
            Token op = Advance();
            left = new BinaryExpression(left, BinaryOperator.Or, ParseAnd(), op.Position);
        }
        return left;
    }

    private Expression ParseAnd()
    {
        Expression left = ParseNot();
        while (Check(TokenType.Oraz))
        {
            Token op = Advance();
            left = new BinaryExpression(left, BinaryOperator.And, ParseNot(), op.Position);
        }
        return left;
    }

    // negacja = ["nie"], porównanie
    private Expression ParseNot()
    {
        if (Check(TokenType.Nie))
        {
            Token op = Advance();
            return new UnaryExpression(UnaryOperator.Not, ParseComparison(), op.Position);
        }
        return ParseComparison();
    }

    // porównanie = suma, [operator, suma]  (bez łączenia: a < b < c to błąd)
    private Expression ParseComparison()
    {
        Expression left = ParseSum();
        if (IsComparison(_current.Type))
        {
            Token op = Advance();
            return new BinaryExpression(left, ToOperator(op.Type), ParseSum(), op.Position);
        }
        return left;
    }

    private Expression ParseSum()
    {
        Expression left = ParseProduct();
        while (Check(TokenType.Plus) || Check(TokenType.Minus))
        {
            Token op = Advance();
            left = new BinaryExpression(left, ToOperator(op.Type), ParseProduct(), op.Position);
        }
        return left;
    }

    private Expression ParseProduct()
    {
        Expression left = ParseUnary();
        while (Check(TokenType.Star) || Check(TokenType.Slash) || Check(TokenType.Percent))
        {
            Token op = Advance();
            left = new BinaryExpression(left, ToOperator(op.Type), ParseUnary(), op.Position);
        }
        return left;
    }

    // jednoargumentowy = ["-"], domyślna
    private Expression ParseUnary()
    {
        if (Check(TokenType.Minus))
        {
            Token op = Advance();
            return new UnaryExpression(UnaryOperator.Negate, ParseDefault(), op.Position);
        }
        return ParseDefault();
    }

    // domyślna = czynnik, { "??", ["-"], czynnik }
    private Expression ParseDefault()
    {
        Expression left = ParseFactor();
        while (Check(TokenType.NullCoalescing))
        {
            Token op = Advance();
            Expression right = ParseOptionalNegatedFactor();
            left = new BinaryExpression(left, BinaryOperator.NullCoalescing, right, op.Position);
        }
        return left;
    }

    private Expression ParseOptionalNegatedFactor()
    {
        if (Check(TokenType.Minus))
        {
            Token minus = Advance();
            return new UnaryExpression(UnaryOperator.Negate, ParseFactor(), minus.Position);
        }
        return ParseFactor();
    }

    // czynnik = podstawowy, { ("." | "?."), identyfikator, argumenty }
    private Expression ParseFactor()
    {
        Expression target = ParsePrimary();
        while (Check(TokenType.Dot) || Check(TokenType.NullConditionalDot))
        {
            bool nullConditional = Advance().Type == TokenType.NullConditionalDot;
            Token name = Expect(TokenType.Identifier, "nazwy metody");
            target = new CallExpression(
                target, (string)name.Value!, ParseArguments(), nullConditional, name.Position);
        }
        return target;
    }

    private static bool IsComparison(TokenType type) =>
        type is TokenType.Equal or TokenType.NotEqual or TokenType.Less
            or TokenType.Greater or TokenType.LessOrEqual or TokenType.GreaterOrEqual;

    private static BinaryOperator ToOperator(TokenType type) => type switch
    {
        TokenType.Plus => BinaryOperator.Add,
        TokenType.Minus => BinaryOperator.Subtract,
        TokenType.Star => BinaryOperator.Multiply,
        TokenType.Slash => BinaryOperator.Divide,
        TokenType.Percent => BinaryOperator.Modulo,
        TokenType.Equal => BinaryOperator.Equal,
        TokenType.NotEqual => BinaryOperator.NotEqual,
        TokenType.Less => BinaryOperator.Less,
        TokenType.Greater => BinaryOperator.Greater,
        TokenType.LessOrEqual => BinaryOperator.LessOrEqual,
        TokenType.GreaterOrEqual => BinaryOperator.GreaterOrEqual,
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
