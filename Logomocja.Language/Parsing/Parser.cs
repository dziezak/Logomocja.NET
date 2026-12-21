using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;

namespace Logomocja.Language.Parsing;

public sealed class Parser
{
//RZECZY POMOCNICZE    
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

// FUNKCJE PROGRAMU:
    
    // program = {definicja_procedury}, główny_blok;
    public ProgramNode ParseProgram()
    {
        SourcePosition start = _current.Position;
        var procedures = new List<ProcedureDefinition>();
        
        while (TryParseProcedure() is { } procedure )
        {
            procedures.Add(procedure);
        }

        Expect(TokenType.Start, "'start'");
        Block main = TryParseBlock()
                     ?? throw new ParserException("Oczekiwano '{' po 'start'.", _current.Position);
        Expect(TokenType.Eof, "końca pliku");

        return new ProgramNode(procedures, main, start);
    }

    private Expression? TryParsePrimary()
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
                return TryParseCallOrVar();

            case TokenType.LParen:
                Advance();
                Expression inner = TryParseExpression()
                                   ?? throw new ParserException(
                                       $"Oczekiwano wyrażenia po '(', a znaleziono {_current.Type}.",
                                       _current.Position
                                   );
                Expect(TokenType.RParen, "')'");
                return inner;

            case TokenType.InterpolatedStringStart:
                return TryParseInterpolated();

            default:
                return null;
        }
    }

    private Expression? TryParseInterpolated()
    {
        if (!Check(TokenType.InterpolatedStringStart))
        {
            return null;
        }

        Token start = Advance();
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
                Expression expr = TryParseExpression()
                                  ?? throw new ParserException(
                                      $"Oczekiwano wyrażenia wewnątrz '{{ ... }}', a znaleziono {_current.Type}.",
                                      _current.Position
                                  );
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

    // argumenty = wyrażenie , { "," , wyrażenie } ;
    private IReadOnlyList<Expression>? TryParseArguments()
    {
        Expression? first = TryParseExpression();
        if (first is null)
        {
            return null;
        }

        var args = new List<Expression> { first };
        while (Match(TokenType.Comma))
        {
            args.Add(
                TryParseExpression()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po ',', a znaleziono {_current.Type}.",
                    _current.Position
                )
            );
        }

        return args;
    }
    
    // "(" , [ argumenty ] , ")"
    private IReadOnlyList<Expression>? TryParseCallArguments()
    {
        if (!Match(TokenType.LParen))
        {
            return null;
        }

        IReadOnlyList<Expression> args = TryParseArguments() ?? [];
        Expect(TokenType.RParen, "')'");
        return args;
    }

    //do testow sie przyda
    public Expression ParseSingleExpression()
    {
        Expression expr = TryParseExpression()
                          ?? throw new ParserException(
                              $"Oczekiwano wyrażenia, a znaleziono {_current.Type}.",
                              _current.Position
                          );
        Expect(TokenType.Eof, "końca wejścia");
        return expr;
    }

    public Expression? TryParseExpression() => TryParseOr();

    private Expression? TryParseOr()
    {
        Expression? left = TryParseAnd();
        if (left is null)
        {
            return null;
        }

        while (Check(TokenType.Lub))
        {
            Token op = Advance();
            Expression right = TryParseAnd()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po 'lub', a znaleziono {_current.Type}.",
                    _current.Position
                );
            left = new BinaryExpression(left, BinaryOperator.Or, right, op.Position);
        }

        return left;
    }

    private Expression? TryParseAnd()
    {
        Expression? left = TryParseNot();
        if (left is null)
        {
            return null;
        }

        while (Check(TokenType.Oraz))
        {
            Token op = Advance();
            Expression right = TryParseNot()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po 'oraz', a znaleziono {_current.Type}.",
                    _current.Position
                );
            left = new BinaryExpression(left, BinaryOperator.And, right, op.Position);
        }

        return left;
    }

    // negacja = [ "nie" ] , porównanie ;
    private Expression? TryParseNot()
    {
        if (Check(TokenType.Nie))
        {
            Token op = Advance();
            Expression operand = TryParseComparison()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po 'nie', a znaleziono {_current.Type}.",
                    _current.Position
                );
            return new UnaryExpression(UnaryOperator.Not, operand, op.Position);
        }

        return TryParseComparison();
    }

    private Expression? TryParseComparison()
    {
        Expression? left = TryParseSum();
        if (left is null)
        {
            return null;
        }

        if (ComparisonOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            Expression right = TryParseSum()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po operatorze porównania, a znaleziono {_current.Type}.",
                    _current.Position
                );
            return new BinaryExpression(left, op, right, token.Position);
        }

        return left;
    }

    private Expression? TryParseSum()
    {
        Expression? left = TryParseProduct();
        if (left is null)
        {
            return null;
        }

        while (AdditiveOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            Expression right = TryParseProduct()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po operatorze '{token.Type}', a znaleziono {_current.Type}.",
                    _current.Position
                );
            left = new BinaryExpression(left, op, right, token.Position);
        }

        return left;
    }

    private Expression? TryParseProduct()
    {
        Expression? left = TryParseUnary();
        if (left is null)
        {
            return null;
        }

        while (MultiplicativeOperators.TryGetValue(_current.Type, out BinaryOperator op))
        {
            Token token = Advance();
            Expression right = TryParseUnary()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po operatorze '{token.Type}', a znaleziono {_current.Type}.",
                    _current.Position
                );
            left = new BinaryExpression(left, op, right, token.Position);
        }

        return left;
    }

    // jednoargumentowy = [ "-" ] , domyślna ;
    private Expression? TryParseUnary()
    {
        if (Check(TokenType.Minus))
        {
            Token op = Advance();
            Expression operand = TryParseDefault()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po '-', a znaleziono {_current.Type}.",
                    _current.Position
                );
            return new UnaryExpression(UnaryOperator.Negate, operand, op.Position);
        }

        return TryParseDefault();
    }

    // domyślna = czynnik , { "??" , [ "-" ] , czynnik } ;
    private Expression? TryParseDefault()
    {
        Expression? left = TryParseFactor();
        if (left is null)
        {
            return null;
        }

        while (Check(TokenType.NullCoalescing))
        {
            Token op = Advance();
            Expression right = TryParseOptionalNegatedFactor()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po '??', a znaleziono {_current.Type}.",
                    _current.Position
                );
            left = new BinaryExpression(left, BinaryOperator.NullCoalescing, right, op.Position);
        }

        return left;
    }

    private Expression? TryParseOptionalNegatedFactor()
    {
        if (Check(TokenType.Minus))
        {
            Token minus = Advance();
            Expression operand = TryParseFactor()
                ?? throw new ParserException(
                    $"Oczekiwano wyrażenia po '-', a znaleziono {_current.Type}.",
                _current.Position
            );
        return new UnaryExpression(UnaryOperator.Negate, operand, minus.Position);
        }

        return TryParseFactor();
    }
        
    // CallOrVar = identyfikator , [ "(" , argumenty , ")" ] ;
    private Expression? TryParseCallOrVar(Expression? target = null, bool nullConditional = false)
    {
        if (!Check(TokenType.Identifier))
        {
            return null;
        }

        Token name = Advance();
        IReadOnlyList<Expression>? args = TryParseCallArguments();

        if (args is not null)
        {
            return nullConditional
                ? new NullableCallExpression(target!, (string)name.Value!, args, name.Position)
                : new CallExpression(target, (string)name.Value!, args, name.Position);
        }

        return target is null
            ? new IdentifierExpression((string)name.Value!, name.Position)
            : new MemberAccessExpression(target, (string)name.Value!, nullConditional, name.Position);
    }

    // czynnik = podstawowy, { ("." | "?."), {czesc_metody} ; 
    // czesc_metody = ( ".", | "?." ) , CallOrVar ;
    private Expression? TryParseFactor()
    {

        Expression? target = TryParsePrimary();
        if (target is null)
        {
            return null;
        }

        while (Check(TokenType.Dot) || Check(TokenType.NullConditionalDot))
        {
            bool nullConditional = Advance().Type == TokenType.NullConditionalDot;
            target = TryParseCallOrVar(target, nullConditional)
                     ?? throw new ParserException(
                         $"Oczekiwano nazwy metody lub właściwości, a znaleziono {_current.Type}.",
                         _current.Position
                     );
        }

        return target;
    }

    public Block? TryParseBlock() 
    {
        if (!Check(TokenType.LBrace))
        {
            return null;
        }

        Token open = Advance();
        var statements = new List<Statement>();

        while (!Check(TokenType.RBrace) && !Check(TokenType.Eof))
        {
            Statement statement = TryParseStatement()
                                  ?? throw new ParserException(
                                      $"Oczekiwano instrukcji, a znaleziono {_current.Type}.",
                                      _current.Position
                                  );
            statements.Add(statement);
        }

        Expect(TokenType.RBrace, "'}'");
        return new Block(statements, open.Position);
    }
    
    private IReadOnlyList<string>? TryParseParameters()
    {
        if (!Match(TokenType.LParen))
        {
            return null;
        }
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
        return parameters;
    }

    private ProcedureDefinition? TryParseProcedure()
    {
        if (!Check(TokenType.Oto))
        {
            return null;
        }

        Token oto = Advance();
        Token name = Expect(TokenType.Identifier, "nazwy procedury");
        IReadOnlyList<string> parameters = TryParseParameters()
            ?? throw new ParserException(
                $"Oczekiwano '(' po nazwie procedury '{name.Value}', a znaleziono {_current.Type}.",
                _current.Position
            );
        Block body = TryParseBlock()
                     ?? throw new ParserException("Oczekiwano '{' w definicji procedury.", _current.Position);
        
        return new ProcedureDefinition((string)name.Value!, parameters, body, oto.Position);
    }
    
    private Statement? TryParseStatement()
    {
        return TryParseIdentifierStatement()
            ?? TryParseIf()
            ?? TryParseRepeat()
            ?? TryParseTry()
            ?? TryParseThrow()
            ?? TryParseReturn()
            ?? TryParseBreak()
            ?? TryParseContinue();
    }

    private IfStatement? TryParseIf()
    {
        if (!Check(TokenType.Jeżeli))
        {
            return null;
        }

        Token start = Advance();
        Expect(TokenType.LParen, "'('");
        Expression condition = TryParseExpression()
                               ?? throw new ParserException("Oczekiwano warunku w 'jeżeli'.", _current.Position);
        Expect(TokenType.RParen, "')'");
        Block then = TryParseBlock()
                     ?? throw new ParserException("Oczekiwano '{' po warunku 'jeżeli'.", _current.Position);

        Block? otherwise = null;
        if (Match(TokenType.Inaczej))
        {
            Token pos = _current;
            IfStatement? nested = TryParseIf();
            otherwise = nested is not null
                ? new Block([nested], pos.Position)
                : TryParseBlock()
                  ?? throw new ParserException("Oczekiwano '{' lub 'jeżeli' po 'inaczej'.", _current.Position);
        }

        return new IfStatement(condition, then, otherwise, start.Position);
    }

    private RepeatStatement? TryParseRepeat()
    {
        if (!Check(TokenType.Powtórz))
        {
            return null;
        }

        Token start = Advance();
        Expect(TokenType.LParen, "'('");
        Expression count = TryParseExpression()
                           ?? throw new ParserException("Oczekiwano wyrażenia w 'powtórz'.", _current.Position);
        Expect(TokenType.RParen, "')'");

        _loopDepth++;
        Block body = TryParseBlock()
                     ?? throw new ParserException("Oczekiwano '{' po 'powtórz'.", _current.Position);
        _loopDepth--;

        return new RepeatStatement(count, body, start.Position);
    }

    private TryStatement? TryParseTry()
    {
        if (!Check(TokenType.Spróbuj))
        {
            return null;
        }

        Token start = Advance();
        Block body = TryParseBlock()
                     ?? throw new ParserException("Oczekiwano '{' po 'spróbuj'.", _current.Position);
        Expect(TokenType.Złap, "'złap'");
        Expect(TokenType.LParen, "'('");
        Token error = Expect(TokenType.Identifier, "nazwy zmiennej błędu");
        Expect(TokenType.RParen, "')'");
        Block handler = TryParseBlock()
                        ?? throw new ParserException("Oczekiwano '{' po 'złap'.", _current.Position);

        return new TryStatement(body, (string)error.Value!, handler, start.Position);
    }

    private ThrowStatement? TryParseThrow()
    {
        if (!Check(TokenType.Rzuć))
        {
            return null;
        }

        Token start = Advance();
        Expression value = TryParseExpression()
                           ?? throw new ParserException("Oczekiwano wyrażenia po 'rzuć'.", _current.Position);
        return new ThrowStatement(value, start.Position);
    }

    private ReturnStatement? TryParseReturn()
    {
        if (!Check(TokenType.Wynik))
        {
            return null;
        }

        Token start = Advance();
        Expression value = TryParseExpression()
                           ?? throw new ParserException("Oczekiwano wyrażenia po 'wynik'.", _current.Position);
        return new ReturnStatement(value, start.Position);
    }

    private Statement? TryParseBreak()
    {
        if (!Check(TokenType.Przerwij))
        {
            return null;
        }

        Token start = Advance();
        if (_loopDepth == 0)
        {
            throw new ParserException("'przerwij' jest dozwolone tylko wewnątrz pętli.", start.Position);
        }

        return new BreakStatement(start.Position);
    }

    private Statement? TryParseContinue()
    {
        if (!Check(TokenType.Kontynuuj))
        {
            return null;
        }

        Token start = Advance();
        if (_loopDepth == 0)
        {
            throw new ParserException("'kontynuuj' jest dozwolone tylko wewnątrz pętli.", start.Position);
        }

        return new ContinueStatement(start.Position);
    }

    private Statement? TryParseIdentifierStatement()
    {
        if (!Check(TokenType.Identifier))
        {
            return null;
        }

        Token id = Advance();
        string name = (string)id.Value!;

        // Proste przypisanie: x <- wyrażenie
        if (Match(TokenType.Assign))
        {
            Expression value = TryParseExpression()
                               ?? throw new ParserException("Oczekiwano wyrażenia po '<-'.", _current.Position);
            return new AssignmentStatement(name, value, id.Position);
        }

        Expression target;
        IReadOnlyList<Expression>? args = TryParseCallArguments();
        if (args is not null)
        {
            target = new CallExpression(null, name, args, id.Position);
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
                Block body = TryParseBlock()
                             ?? throw new ParserException("Oczekiwano '{' po 'Run()'.", _current.Position);
                _loopDepth = savedDepth;

                return new RunStatement(target, body, nullConditional, id.Position);
            }

            target = TryParseCallOrVar(target, nullConditional)
                ?? throw new ParserException(
                    $"Oczekiwano nazwy metody lub właściwości, a znaleziono {_current.Type}.",
                    _current.Position
                );
        }

        // Przypisanie do atrybutu: a.pos <- pos(a, b) (blokuje a?.pos <- ...)
        if (target is MemberAccessExpression { IsNullConditional: false } member && Match(TokenType.Assign))
        {
            Expression value = TryParseExpression()
                               ?? throw new ParserException("Oczekiwano wyrażenia po '<-'.", _current.Position);
            return new MemberAssignmentStatement(member, value, id.Position);
        }

        if (target is CallExpression or NullableCallExpression)
        {
            return new CallStatement(target, id.Position);
        }

        throw new ParserException(
            $"Odczyt właściwości nie jest instrukcją. Oczekiwano '<-' lub wywołania metody, a znaleziono {_current.Type}.",
            _current.Position
        );
    }
}
