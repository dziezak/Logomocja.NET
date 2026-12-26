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
    private readonly ParserOptions _options;
    private int _loopDepth;
    private int _nesting;

    public Parser(ITokenSource tokens, ParserOptions? options = null)
    {
        _tokens = tokens;
        _options = options ?? ParserOptions.Default;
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
            throw Expected(description);
        }
        return Advance();
    }

    private ParserException Expected(string what) =>
        new($"Oczekiwano {what}, a znaleziono {TokenDescriptions.Describe(_current)}.", _current.Position);

    private void EnterNesting()
    {
        if (_nesting >= _options.MaxNesting)
        {
            throw new ParserException(
                $"Przekroczono maksymalne zagnieżdżenie ({_options.MaxNesting}).",
                _current.Position
            );
        }

        _nesting++;
    }

    private void LeaveNesting() => _nesting--;

// FUNKCJE PROGRAMU:
    
    // program = { definicja_procedury } , główny_blok ;
    // główny_blok = "start" , blok ;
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
                     ?? throw Expected("'{' po 'start'");
        Expect(TokenType.Eof, "końca pliku");

        return new ProgramNode(procedures, main, start);
    }

    // podstawowy = liczba | tekst | tekst_interpolowany | "prawda" | "fałsz" | "brak"
    //            | CallOrVar | "(" , wyrażenie , ")" ;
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
                                   ?? throw Expected("wyrażenia po '('");
                Expect(TokenType.RParen, "')'");
                return inner;

            case TokenType.InterpolatedStringStart:
                return TryParseInterpolated();

            default:
                return null;
        }
    }

    // tekst_interpolowany = '$"' , { znak_interpolowany | ucieczka | "{" , wyrażenie , "}" } , '"' ;
    // Znaki i ucieczki między wyrażeniami lekser łączy w jeden token InterpolatedStringText.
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
                                  ?? throw Expected("wyrażenia wewnątrz '{ ... }'");
                Expect(TokenType.RBrace, "'}'");
                parts.Add(new ExpressionPart(expr));
            }
            else
            {
                throw Expected("tekstu, '{' lub zamykającego '\"'");
            }
        }

        Expect(TokenType.InterpolatedStringEnd, "'\"'");
        return new InterpolatedString(parts, start.Position);
    }

    // lista_argumentów = wyrażenie , { "," , wyrażenie } ;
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
                ?? throw Expected("wyrażenia po ','")
            );
        }

        return args;
    }
    
    // argumenty = "(" , [ lista_argumentów ] , ")" ;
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
                          ?? throw Expected("wyrażenia");
        Expect(TokenType.Eof, "końca wejścia");
        return expr;
    }

    // wyrażenie = alternatywa ;
    public Expression? TryParseExpression()
    {
        EnterNesting();
        Expression? expression = TryParseOr();
        LeaveNesting();
        return expression;
    }

    // alternatywa = koniunkcja , { "lub" , koniunkcja } ;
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
                ?? throw Expected("wyrażenia po 'lub'");
            left = new BinaryExpression(left, BinaryOperator.Or, right, op.Position);
        }

        return left;
    }

    // koniunkcja = negacja , { "oraz" , negacja } ;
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
                ?? throw Expected("wyrażenia po 'oraz'");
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
                ?? throw Expected("wyrażenia po 'nie'");
            return new UnaryExpression(UnaryOperator.Not, operand, op.Position);
        }

        return TryParseComparison();
    }

    // porównanie = suma , [ operator_porównania , suma ] ;
    // operator_porównania = "=" | "<>" | "<" | ">" | "<=" | ">=" ;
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
                ?? throw Expected("wyrażenia po operatorze porównania");
            return new BinaryExpression(left, op, right, token.Position);
        }

        return left;
    }

    // suma = iloczyn , { ( "+" | "-" ) , iloczyn } ;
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
                ?? throw Expected($"wyrażenia po operatorze {TokenDescriptions.Describe(token)}");
            left = new BinaryExpression(left, op, right, token.Position);
        }

        return left;
    }

    // iloczyn = jednoargumentowy , { ( "*" | "/" | "%" ) , jednoargumentowy } ;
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
                ?? throw Expected($"wyrażenia po operatorze {TokenDescriptions.Describe(token)}");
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
                ?? throw Expected("wyrażenia po '-'");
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
                ?? throw Expected("wyrażenia po '??'");
            left = new BinaryExpression(left, BinaryOperator.NullCoalescing, right, op.Position);
        }

        return left;
    }

    // Fragment produkcji domyślna: [ "-" ] , czynnik
    private Expression? TryParseOptionalNegatedFactor()
    {
        if (Check(TokenType.Minus))
        {
            Token minus = Advance();
            Expression operand = TryParseFactor()
                ?? throw Expected("wyrażenia po '-'");
        return new UnaryExpression(UnaryOperator.Negate, operand, minus.Position);
        }

        return TryParseFactor();
    }
        
    // CallOrVar = identyfikator , [ argumenty ] ;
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

    // czynnik = podstawowy , { część_metody } ;
    // część_metody = ( "." | "?." ) , CallOrVar ;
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
                     ?? throw Expected("nazwy metody lub właściwości");
        }

        return target;
    }

    // blok = "{" , { instrukcja } , "}" ;
    public Block? TryParseBlock() 
    {
        if (!Check(TokenType.LBrace))
        {
            return null;
        }

        EnterNesting();
        Token open = Advance();
        var statements = new List<Statement>();

        while (!Check(TokenType.RBrace) && !Check(TokenType.Eof))
        {
            Statement statement = TryParseStatement()
                                  ?? throw Expected("instrukcji");
            statements.Add(statement);
        }

        Expect(TokenType.RBrace, "'}'");
        LeaveNesting();
        return new Block(statements, open.Position);
    }
    
    // "(" , lista_parametrów , ")"
    // lista_parametrów = [ identyfikator , { "," , identyfikator } ] ;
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

    // definicja_procedury = "oto" , identyfikator , "(" , lista_parametrów , ")" , blok ;
    private ProcedureDefinition? TryParseProcedure()
    {
        if (!Check(TokenType.Oto))
        {
            return null;
        }

        Token oto = Advance();
        Token name = Expect(TokenType.Identifier, "nazwy procedury");
        IReadOnlyList<string> parameters = TryParseParameters()
            ?? throw Expected($"'(' po nazwie procedury '{name.Value}'");
        Block body = TryParseBlock()
                     ?? throw Expected("'{' w definicji procedury");
        
        return new ProcedureDefinition((string)name.Value!, parameters, body, oto.Position);
    }
    
    // instrukcja = instrukcja_id | instrukcja_warunkowa | pętla_powtórz | instrukcja_próby
    //            | instrukcja_rzutu | powrót | przerwanie | kontynuacja ;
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

    // instrukcja_warunkowa = "jeżeli" , "(" , wyrażenie , ")" , blok , [ "inaczej" , ( blok | instrukcja_warunkowa ) ] ;
    private IfStatement? TryParseIf()
    {
        if (!Check(TokenType.Jeżeli))
        {
            return null;
        }

        Token start = Advance();
        Expect(TokenType.LParen, "'('");
        Expression condition = TryParseExpression()
                               ?? throw Expected("warunku w 'jeżeli'");
        Expect(TokenType.RParen, "')'");
        Block then = TryParseBlock()
                     ?? throw Expected("'{' po warunku 'jeżeli'");

        Block? otherwise = null;
        if (Match(TokenType.Inaczej))
        {
            Token pos = _current;
            EnterNesting();
            IfStatement? nested = TryParseIf();
            LeaveNesting();
            otherwise = nested is not null
                ? new Block([nested], pos.Position)
                : TryParseBlock()
                  ?? throw Expected("'{' lub 'jeżeli' po 'inaczej'");
        }

        return new IfStatement(condition, then, otherwise, start.Position);
    }

    // pętla_powtórz = "powtórz" , "(" , wyrażenie , ")" , blok ;
    private RepeatStatement? TryParseRepeat()
    {
        if (!Check(TokenType.Powtórz))
        {
            return null;
        }

        Token start = Advance();
        Expect(TokenType.LParen, "'('");
        Expression count = TryParseExpression()
                           ?? throw Expected("wyrażenia w 'powtórz'");
        Expect(TokenType.RParen, "')'");

        _loopDepth++;
        Block body = TryParseBlock()
                     ?? throw Expected("'{' po 'powtórz'");
        _loopDepth--;

        return new RepeatStatement(count, body, start.Position);
    }

    // instrukcja_próby = "spróbuj" , blok , "złap" , "(" , identyfikator , ")" , blok ;
    private TryStatement? TryParseTry()
    {
        if (!Check(TokenType.Spróbuj))
        {
            return null;
        }

        Token start = Advance();
        Block body = TryParseBlock()
                     ?? throw Expected("'{' po 'spróbuj'");
        Expect(TokenType.Złap, "'złap'");
        Expect(TokenType.LParen, "'('");
        Token error = Expect(TokenType.Identifier, "nazwy zmiennej błędu");
        Expect(TokenType.RParen, "')'");
        Block handler = TryParseBlock()
                        ?? throw Expected("'{' po 'złap'");

        return new TryStatement(body, (string)error.Value!, handler, start.Position);
    }

    // instrukcja_rzutu = "rzuć" , wyrażenie ;
    private ThrowStatement? TryParseThrow()
    {
        if (!Check(TokenType.Rzuć))
        {
            return null;
        }

        Token start = Advance();
        Expression value = TryParseExpression()
                           ?? throw Expected("wyrażenia po 'rzuć'");
        return new ThrowStatement(value, start.Position);
    }

    // powrót = "wynik" , wyrażenie ;
    private ReturnStatement? TryParseReturn()
    {
        if (!Check(TokenType.Wynik))
        {
            return null;
        }

        Token start = Advance();
        Expression value = TryParseExpression()
                           ?? throw Expected("wyrażenia po 'wynik'");
        return new ReturnStatement(value, start.Position);
    }

    // przerwanie = "przerwij" ;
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

    // kontynuacja = "kontynuuj" ;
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

    // instrukcja_id = identyfikator , "<-" , wyrażenie
    //               | odwołanie , "." , identyfikator , "<-" , wyrażenie
    //               | odwołanie , ( "." | "?." ) , "Run" , "(" , ")" , blok
    //               | [ odwołanie , ( "." | "?." ) ] , identyfikator , argumenty ;
    // odwołanie = CallOrVar , { część_metody } ;
    // Alternatywy mają wspólny początek, więc czytamy całe odwołanie, a o rodzaju instrukcji decyduje jego koniec.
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
                               ?? throw Expected("wyrażenia po '<-'");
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
            throw Expected("'<-', '(', '.' lub '?.' po identyfikatorze");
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
                             ?? throw Expected("'{' po 'Run()'");
                _loopDepth = savedDepth;

                return new RunStatement(target, body, nullConditional, id.Position);
            }

            target = TryParseCallOrVar(target, nullConditional)
                ?? throw Expected("nazwy metody lub właściwości");
        }

        // Przypisanie do atrybutu: a.pos <- pos(a, b) (blokuje a?.pos <- ...)
        if (target is MemberAccessExpression { IsNullConditional: false } member && Match(TokenType.Assign))
        {
            Expression value = TryParseExpression()
                               ?? throw Expected("wyrażenia po '<-'");
            return new MemberAssignmentStatement(member, value, id.Position);
        }

        if (target is CallExpression or NullableCallExpression)
        {
            return new CallStatement(target, id.Position);
        }

        throw new ParserException(
            $"Odczyt właściwości nie jest instrukcją. Oczekiwano '<-' lub wywołania metody, a znaleziono {TokenDescriptions.Describe(_current)}.",
            _current.Position
        );
    }
}
