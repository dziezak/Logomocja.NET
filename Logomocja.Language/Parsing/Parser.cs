using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;

namespace Logomocja.Language.Parsing;

public sealed class Parser
{
    private static readonly Dictionary<TokenType, BinaryOperator> ComparisonOperators = new()
    {
        [TokenType.Equal] = BinaryOperator.Equal,
        [TokenType.NotEqual] = BinaryOperator.NotEqual,
        [TokenType.Less] = BinaryOperator.Less,
        [TokenType.Greater] = BinaryOperator.Greater,
        [TokenType.LessOrEqual] = BinaryOperator.LessOrEqual,
        [TokenType.GreaterOrEqual] = BinaryOperator.GreaterOrEqual,
    };

    private static readonly Dictionary<TokenType, BinaryOperator> AdditiveOperators = new()
    {
        [TokenType.Plus] = BinaryOperator.Add,
        [TokenType.Minus] = BinaryOperator.Subtract,
    };

    private static readonly Dictionary<TokenType, BinaryOperator> MultiplicativeOperators = new()
    {
        [TokenType.Star] = BinaryOperator.Multiply,
        [TokenType.Slash] = BinaryOperator.Divide,
        [TokenType.Percent] = BinaryOperator.Modulo,
    };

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

            case TokenType.Bool:
                Advance();
                return new BooleanLiteral((bool)token.Value!, token.Position);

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

            case TokenType.InterpolatedStringStart:
                return ParseInterpolated();

            default:
                throw new ParserException(
                    $"Oczekiwano wyrażenia, a znaleziono {token.Type}.", token.Position);
        }
    }

    private Expression ParseInterpolated()
    {
        Token start = Expect(TokenType.InterpolatedStringStart, "'$\"'");
        var parts = new List<InterpolationPart>();

        while (!Check(TokenType.InterpolatedStringEnd) && !Check(TokenType.Eof))
        {
            if (Check(TokenType.InterpolatedStringText))
            {
                Token textToken = Advance();
                parts.Add(new TextPart((string)textToken.Value!));
            }
            else if (Check(TokenType.LBrace))
            {
                Advance();
                Expression expr = ParseExpression();
                Expect(TokenType.RBrace, "'}'");
                parts.Add(new ExpressionPart(expr));
            }
            else
            {
                throw new ParserException(
                    $"Nieoczekiwany token {_current.Type} wewnątrz tekstu interpolowanego.",
                    _current.Position
                );
            }
        }

        Expect(TokenType.InterpolatedStringEnd, "'\"'");
        return new InterpolatedString(parts, start.Position);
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

    private Expression ParseComparison()
    {
        Expression left = ParseSum();
        if (ComparisonOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            return new BinaryExpression(left, op, ParseSum(), token.Position);
        }
        return left;
    }

    private Expression ParseSum()
    {
        Expression left = ParseProduct();
        while (AdditiveOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            left = new BinaryExpression(left, op, ParseProduct(), token.Position);
        }
        return left;
    }

    private Expression ParseProduct()
    {
        Expression left = ParseUnary();
        while (MultiplicativeOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            left = new BinaryExpression(left, op, ParseUnary(), token.Position);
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

    public Block ParseBlock()
    {
        Token open = Expect(TokenType.LBrace, "'{'");
        var statements = new List<Statement>();

        while (!Check(TokenType.RBrace) && !Check(TokenType.Eof))
        {
            statements.Add(ParseStatement());
        }

        Expect(TokenType.RBrace, "'}'");
        return new Block(statements, open.Position);
    }

    private ProcedureDefinition ParseProcedure()
    {
        Token oto = Expect(TokenType.Oto, "'oto'");
        Token name = Expect(TokenType.Identifier, "nazwy procedury");

        Expect(TokenType.LParen, "'('");
        var parameters = new List<string>();
        if (!Check(TokenType.RParen))
        {
            do
            {
                Token parameter = Expect(TokenType.Identifier, "nazwy parametru");
                parameters.Add((string)parameter.Value!);
            } while (Match(TokenType.Comma));
        }
        Expect(TokenType.RParen, "')'");

        Block body = ParseBlock();
        return new ProcedureDefinition((string)name.Value!, parameters, body, oto.Position);
    }

    private Statement ParseStatement()
    {
        switch (_current.Type)
        {
            case TokenType.Identifier:
                return ParseIdentifierStatement();
            case TokenType.Jeżeli:
                return ParseIf();
            case TokenType.Powtórz:
                return ParseRepeat();
            case TokenType.Spróbuj:
                return ParseTry();
            case TokenType.Rzuć:
                return ParseThrow();
            case TokenType.Wynik:
                return ParseReturn();
            case TokenType.Przerwij:
                return ParseLoopControl(isBreak: true);
            case TokenType.Kontynuuj:
                return ParseLoopControl(isBreak: false);
            default:
                throw new ParserException(
                    $"Oczekiwano instrukcji, a znaleziono {_current.Type}.",
                    _current.Position
                );
        }
    }

    private IfStatement ParseIf()
    {
        Token start = Expect(TokenType.Jeżeli, "'jeżeli'");
        Expect(TokenType.LParen, "'('");
        Expression condition = ParseExpression();
        Expect(TokenType.RParen, "')'");
        Block then = ParseBlock();

        Block? otherwise = null;
        if (Match(TokenType.Inaczej))
        {
            if (Check(TokenType.Jeżeli))
            {
                Token pos = _current;
                IfStatement nested = ParseIf();
                otherwise = new Block([nested], pos.Position);
            }
            else
            {
                otherwise = ParseBlock();
            }
        }

        return new IfStatement(condition, then, otherwise, start.Position);
    }

    private RepeatStatement ParseRepeat()
    {
        Token start = Expect(TokenType.Powtórz, "'powtórz'");
        Expect(TokenType.LParen, "'('");
        Expression count = ParseExpression();
        Expect(TokenType.RParen, "')'");

        _loopDepth++;
        Block body = ParseBlock();
        _loopDepth--;

        return new RepeatStatement(count, body, start.Position);
    }

    private TryStatement ParseTry()
    {
        Token start = Expect(TokenType.Spróbuj, "'spróbuj'");
        Block body = ParseBlock();
        Expect(TokenType.Złap, "'złap'");
        Expect(TokenType.LParen, "'('");
        Token error = Expect(TokenType.Identifier, "nazwy zmiennej błędu");
        Expect(TokenType.RParen, "')'");
        Block handler = ParseBlock();

        return new TryStatement(body, (string)error.Value!, handler, start.Position);
    }

    private ThrowStatement ParseThrow()
    {
        Token start = Expect(TokenType.Rzuć, "'rzuć'");
        return new ThrowStatement(ParseExpression(), start.Position);
    }

    private ReturnStatement ParseReturn()
    {
        Token start = Expect(TokenType.Wynik, "'wynik'");
        return new ReturnStatement(ParseExpression(), start.Position);
    }

    private Statement ParseLoopControl(bool isBreak)
    {
        Token start = Advance();
        if (_loopDepth == 0)
        {
            string keyword = isBreak ? "przerwij" : "kontynuuj";
            throw new ParserException($"'{keyword}' jest dozwolone tylko wewnątrz pętli.", start.Position);
        }

        return isBreak
            ? new BreakStatement(start.Position)
            : new ContinueStatement(start.Position);
    }

    private Statement ParseIdentifierStatement()
    {
        Token id = Expect(TokenType.Identifier, "identyfikatora");
        string name = (string)id.Value!;

        if (Match(TokenType.Assign))
        {
            return new AssignmentStatement(name, ParseExpression(), id.Position);
        }

        Expression target;
        if (Check(TokenType.LParen))
        {
            target = new CallExpression(null, name, ParseArguments(), false, id.Position);
        }
        else if (Check(TokenType.Dot) || Check(TokenType.NullConditionalDot))
        {
            target = new IdentifierExpression(name, id.Position);
        }
        else
        {
            throw new ParserException(
                $"Oczekiwano '<-', '(' lub '.' po identyfikatorze, a znaleziono {_current.Type}.",
                _current.Position
            );
        }

        while (Check(TokenType.Dot) || Check(TokenType.NullConditionalDot))
        {
            bool nullConditional = Advance().Type == TokenType.NullConditionalDot;

            if (Check(TokenType.Run))
            {
                Advance();
                Expect(TokenType.LParen, "'('");
                Expect(TokenType.RParen, "')'");

                int savedDepth = _loopDepth;
                _loopDepth = 0;
                Block body = ParseBlock();
                _loopDepth = savedDepth;

                return new RunStatement(target, body, nullConditional, id.Position);
            }

            Token method = Expect(TokenType.Identifier, "nazwy metody");
            target = new CallExpression(
                target, (string)method.Value!, ParseArguments(), nullConditional, method.Position);
        }

        return new CallStatement((CallExpression)target, id.Position);
    }
}
