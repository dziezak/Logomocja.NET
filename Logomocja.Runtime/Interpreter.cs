using System.Globalization;
using System.Runtime.CompilerServices;
using Logomocja.Core;
using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Semantics;

namespace Logomocja.Runtime;

public sealed class Interpreter : IAstVisitor<object?>
{
    public World World { get; }
    public TextWriter Output { get; }
    public InterpreterOptions Options { get; }
    public SourcePosition CurrentPosition { get; private set; } = new(1, 1);

    private static readonly object SkippedChain = new();

    private readonly Dictionary<string, ICallable> _procedures = new();
    private readonly Stack<Turtle> _activeTurtles = new();
    private Environment _env = new();
    private int _callDepth;
    private long _outputLength;

    public Interpreter(
        World world,
        TextWriter output,
        IEnumerable<ICallable>? builtins = null,
        InterpreterOptions? options = null)
    {
        World = world;
        Output = output;
        Options = options ?? InterpreterOptions.Default;

        if (World.Turtles.FirstOrDefault(t => t.Name == World.DefaultTurtleName) is { } defaultTurtle)
        {
            _activeTurtles.Push(defaultTurtle);
        }

        if (builtins is not null)
        {
            foreach (var fn in builtins)
            {
                _procedures[fn.Name] = fn;
            }
        }
    }

    public Turtle ActiveTurtle => 
        _activeTurtles.Count > 0 
            ? _activeTurtles.Peek()
            : World.GetTurtle(World.DefaultTurtleName);

    public void Execute(ProgramNode program) => program.Accept(this);

    public object? VisitProgram(ProgramNode node)
    {
        foreach (var proc in node.Procedures)
        {
            _procedures[proc.Name] = new UserProcedure(proc);
        }

        return node.Main.Accept(this);
    }

    public object? VisitProcedureDefinition(ProcedureDefinition node) => null;

    public object? VisitBlock(Block node)
    {
        EnsureStack(node.Position);
        foreach (var stmt in node.Statements)
        {
            CurrentPosition = stmt.Position;
            stmt.Accept(this);
        }

        return null;
    }

    private object? InvokeUserProcedure(
        ProcedureDefinition proc,
        IReadOnlyList<object?> arguments,
        SourcePosition callPosition)
    {
        if (_callDepth >= Options.MaxCallDepth)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Przekroczono maksymalną głębokość wywołań ({Options.MaxCallDepth}).",
                callPosition);
        }

        Environment previousEnv = _env;
        _env = new Environment();
        for (int i = 0; i < proc.Parameters.Count; i++)
        {
            _env.Set(proc.Parameters[i], arguments[i]);
        }

        _callDepth++;
        try
        {
            proc.Body.Accept(this);
            return null;
        }
        catch (ReturnSignal ret)
        {
            return ret.Value;
        }
        finally
        {
            _callDepth--;
            _env = previousEnv;
        }
    }
    
    // rzeczy zmieniajace stan

    internal void Print(string text, SourcePosition position)
    {
        long length = _outputLength + text.Length + 1;
        if (length > Options.MaxOutputLength)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Program wypisał zbyt dużo tekstu (najwyżej {Options.MaxOutputLength} znaków).",
                position);
        }

        Output.WriteLine(text);
        _outputLength = length;
    }

    internal void Move(Turtle turtle, Func<Turtle, Drawable?> action, SourcePosition position)
    {
        if (turtle.FillPointCount >= Options.MaxFillPoints)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Wypełniana figura ma zbyt wiele punktów (najwyżej {Options.MaxFillPoints}).",
                position);
        }

        Draw(turtle, action, position);
    }

    internal void Draw(Turtle turtle, Func<Turtle, Drawable?> action, SourcePosition position)
    {
        Drawable? drawn = action(turtle);
        if (drawn is null)
        {
            return;
        }

        if (World.Canvas.Count >= Options.MaxDrawables)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Rysunek ma zbyt wiele elementów (najwyżej {Options.MaxDrawables}).",
                position);
        }

        World.Canvas.Add(drawn);
    }

    public object? VisitAssignmentStatement(AssignmentStatement node)
    {
        object? value = node.Value.Accept(this);
        _env.Set(node.Name, value);
        return null;
    }

    public object? VisitMemberAssignmentStatement(MemberAssignmentStatement node)
    {
        object? targetObj = EvaluateLink(node.Target.Target);
        if (IsSkipped(targetObj, node.Target.IsNullConditional))
        {
            return null;
        }

        object? value = node.Value.Accept(this);

        if (targetObj is not Turtle turtle)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Type,
                $"Nie można przypisać właściwości na obiekcie typu {TypeName(targetObj)}.",
                node.Position);
        }

        switch (node.Target.Name)
        {
            case "pos":
                if (value is not Position pos)
                    throw TypeError("Właściwość 'pos' wymaga wartości typu pozycja.", node.Position);
                Move(turtle, t => t.SetPosition(pos), node.Position);
                break;

            case "heading":
                turtle.SetHeading((float)ExpectNumber(value, "heading", node.Position));
                break;

            case "color":
                turtle.PenColor = ExpectColor(value, "color", node.Position);
                break;

            default:
                throw new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Żółw nie ma właściwości do zapisu '{node.Target.Name}'.",
                    node.Position);
        }

        return null;
    }

    public object? VisitCallStatement(CallStatement node)
    {
        node.Call.Accept(this);
        return null;
    }

    public object? VisitRunStatement(RunStatement node)
    {
        object? targetObj = EvaluateLink(node.Target);
        if (IsSkipped(targetObj, node.IsNullConditional))
        {
            return null;
        }

        if (targetObj is null)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                "Blok 'Run()' wywołany na wartości 'brak'.",
                node.Position);
        }

        if (targetObj is not Turtle turtle)
        {
            throw TypeError(
                $"Blok 'Run()' wymaga żółwia, otrzymano {TypeName(targetObj)}.",
                node.Position);
        }

        _activeTurtles.Push(turtle);
        try
        {
            node.Body.Accept(this);
        }
        finally
        {
            _activeTurtles.Pop();
        }

        return null;
    }

    public object? VisitIfStatement(IfStatement node)
    {
        object? cond = node.Condition.Accept(this);
        if (cond is not bool b)
        {
            throw TypeError(
                $"Warunek w 'jeżeli' musi być typu logiczna, otrzymano {TypeName(cond)}.",
                node.Condition.Position);
        }

        if (b)
        {
            node.Then.Accept(this);
        }
        else if (node.Else is not null)
        {
            node.Else.Accept(this);
        }

        return null;
    }

    public object? VisitRepeatStatement(RepeatStatement node)
    {
        decimal countDecimal = ExpectNumber(node.Count.Accept(this), "powtórz", node.Count.Position);
        if (countDecimal < 0 || countDecimal != decimal.Truncate(countDecimal))
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Liczba powtórzeń musi być nieujemną liczbą całkowitą, otrzymano {FormatValue(countDecimal)}.",
                node.Count.Position);
        }

        if (countDecimal > long.MaxValue)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Liczba powtórzeń jest zbyt duża: {FormatValue(countDecimal)}.",
                node.Count.Position);
        }

        long count = (long)countDecimal;
        for (long i = 0; i < count; i++)
        {
            try
            {
                node.Body.Accept(this);
            }
            catch (ContinueSignal)
            {
                // przejdź do następnej iteracji
            }
            catch (BreakSignal)
            {
                break;
            }
        }

        return null;
    }

    public object? VisitTryStatement(TryStatement node)
    {
        object? error;
        try
        {
            node.Body.Accept(this);
            return null;
        }
        catch (UserThrowException ex)
        {
            error = ex.Value;
        }
        catch (RuntimeError ex)
        {
            error = ex.Message;
        }

        _env.Set(node.ErrorName, error);
        return node.Handler.Accept(this);
    }

    public object? VisitThrowStatement(ThrowStatement node)
    {
        object? value = node.Value.Accept(this);
        throw new UserThrowException(value, node.Position);
    }

    public object? VisitReturnStatement(ReturnStatement node)
    {
        object? value = node.Value.Accept(this);
        throw new ReturnSignal(value);
    }

    public object? VisitBreakStatement(BreakStatement node) => throw new BreakSignal();

    public object? VisitContinueStatement(ContinueStatement node) => throw new ContinueSignal();


    public object? VisitNumberLiteral(NumberLiteral node) => node.Value;

    public object? VisitStringLiteral(StringLiteral node) => node.Value;

    public object? VisitBooleanLiteral(BooleanLiteral node) => node.Value;

    public object? VisitNullLiteral(NullLiteral node) => null;

    public object? VisitIdentifierExpression(IdentifierExpression node)
    {
        if (_env.TryGet(node.Name, out object? value))
        {
            return value;
        }

        throw new RuntimeError(
            RuntimeErrorKind.Runtime,
            $"Nieznana zmienna '{node.Name}'.",
            node.Position);
    }

    public object? VisitInterpolatedString(InterpolatedString node)
    {
        EnsureStack(node.Position);
        var sb = new System.Text.StringBuilder();
        foreach (var part in node.Parts)
        {
            switch (part)
            {
                case TextPart text:
                    sb.Append(text.Text);
                    break;
                case ExpressionPart exprPart:
                    object? value = exprPart.Expression.Accept(this);
                    string formatted = FormatValue(value);
                    EnsureTextLength((long)sb.Length + formatted.Length, exprPart.Expression.Position);
                    sb.Append(formatted);
                    break;
            }
        }

        return sb.ToString();
    }

    public object? VisitUnaryExpression(UnaryExpression node)
    {
        EnsureStack(node.Position);
        object? operand = node.Operand.Accept(this);

        return node.Operator switch
        {
            UnaryOperator.Negate => operand is decimal d
                ? -d
                : throw TypeError($"Operator '-' wymaga liczby, otrzymano {TypeName(operand)}.", node.Position),

            UnaryOperator.Not => operand is bool b
                ? !b
                : throw TypeError($"Operator 'nie' wymaga wartości logicznej, otrzymano {TypeName(operand)}.", node.Position),

            _ => throw new RuntimeError(RuntimeErrorKind.Runtime, $"Nieznany operator: {node.Operator}.", node.Position),
        };
    }

    public object? VisitBinaryExpression(BinaryExpression node)
    {
        EnsureStack(node.Position);
        if (node.Operator == BinaryOperator.And)
        {
            object? leftBool = node.Left.Accept(this);
            if (leftBool is not bool lb)
                throw TypeError($"Operator 'oraz' wymaga wartości logicznej, otrzymano {TypeName(leftBool)}.", node.Left.Position);
            if (!lb) return false;

            object? rightBool = node.Right.Accept(this);
            if (rightBool is not bool rb)
                throw TypeError($"Operator 'oraz' wymaga wartości logicznej, otrzymano {TypeName(rightBool)}.", node.Right.Position);
            return rb;
        }

        if (node.Operator == BinaryOperator.Or)
        {
            object? leftBool = node.Left.Accept(this);
            if (leftBool is not bool lb)
                throw TypeError($"Operator 'lub' wymaga wartości logicznej, otrzymano {TypeName(leftBool)}.", node.Left.Position);
            if (lb) return true;

            object? rightBool = node.Right.Accept(this);
            if (rightBool is not bool rb)
                throw TypeError($"Operator 'lub' wymaga wartości logicznej, otrzymano {TypeName(rightBool)}.", node.Right.Position);
            return rb;
        }

        if (node.Operator == BinaryOperator.NullCoalescing)
        {
            object? leftVal = node.Left.Accept(this);
            return leftVal ?? node.Right.Accept(this);
        }

        object? left = node.Left.Accept(this);
        object? right = node.Right.Accept(this);

        try
        {
            return Compute(node, left, right);
        }
        catch (OverflowException)
        {
            throw Overflow(node.Position);
        }
    }

    private object Compute(BinaryExpression node, object? left, object? right) =>
        (node.Operator, left, right) switch
        {
            // Arytmetyka + konkatenacja tekstów
            (BinaryOperator.Add, decimal l, decimal r) => l + r,
            (BinaryOperator.Add, string l, string r) => Concat(l, r, node.Position),
            (BinaryOperator.Subtract, decimal l, decimal r) => l - r,
            (BinaryOperator.Multiply, decimal l, decimal r) => l * r,
            (BinaryOperator.Divide, decimal l, decimal r) => r == 0
                ? throw new RuntimeError(RuntimeErrorKind.Runtime, "Dzielenie przez zero.", node.Position)
                : l / r,
            (BinaryOperator.Modulo, decimal l, decimal r) => r == 0
                ? throw new RuntimeError(RuntimeErrorKind.Runtime, "Dzielenie modulo przez zero.", node.Position)
                : l % r,

            // Porównania liczbowe i tekstowe (Ordinal – bez wpływu locale)
            (BinaryOperator.Less, decimal l, decimal r) => l < r,
            (BinaryOperator.Less, string l, string r) => string.CompareOrdinal(l, r) < 0,
            (BinaryOperator.Greater, decimal l, decimal r) => l > r,
            (BinaryOperator.Greater, string l, string r) => string.CompareOrdinal(l, r) > 0,
            (BinaryOperator.LessOrEqual, decimal l, decimal r) => l <= r,
            (BinaryOperator.LessOrEqual, string l, string r) => string.CompareOrdinal(l, r) <= 0,
            (BinaryOperator.GreaterOrEqual, decimal l, decimal r) => l >= r,
            (BinaryOperator.GreaterOrEqual, string l, string r) => string.CompareOrdinal(l, r) >= 0,

            // Równość i nierówność (tylko te same typy albo brak)
            (BinaryOperator.Equal, null, null) => true,
            (BinaryOperator.NotEqual, null, null) => false,
            (BinaryOperator.Equal, null, _) or (BinaryOperator.Equal, _, null) => false,
            (BinaryOperator.NotEqual, null, _) or (BinaryOperator.NotEqual, _, null) => true,
            (BinaryOperator.Equal, decimal l, decimal r) => l == r,
            (BinaryOperator.Equal, string l, string r) => l == r,
            (BinaryOperator.Equal, bool l, bool r) => l == r,
            (BinaryOperator.Equal, Position l, Position r) => SamePosition(l, r),
            (BinaryOperator.Equal, Color l, Color r) => l == r,
            (BinaryOperator.NotEqual, decimal l, decimal r) => l != r,
            (BinaryOperator.NotEqual, string l, string r) => l != r,
            (BinaryOperator.NotEqual, bool l, bool r) => l != r,
            (BinaryOperator.NotEqual, Position l, Position r) => !SamePosition(l, r),
            (BinaryOperator.NotEqual, Color l, Color r) => l != r,

            _ => throw TypeError(
                $"Niepoprawne typy operandów dla operatora '{node.Operator.Symbol()}': {TypeName(left)} i {TypeName(right)}.",
                node.Position),
        };

    public object? VisitCallExpression(CallExpression node) => EndOfChain(EvaluateLink(node));

    public object? VisitNullableCallExpression(NullableCallExpression node) => EndOfChain(EvaluateLink(node));

    public object? VisitMemberAccessExpression(MemberAccessExpression node) => EndOfChain(EvaluateLink(node));

    private static object? EndOfChain(object? value) => ReferenceEquals(value, SkippedChain) ? null : value;

    private static bool IsSkipped(object? target, bool isNullConditional) =>
        ReferenceEquals(target, SkippedChain) || (target is null && isNullConditional);

    private object? EvaluateLink(Expression node) => node switch
    {
        CallExpression { Target: null } call => CallProcedure(call),
        CallExpression call => CallMethod(call.Target, false, call.Name, call.Arguments, call.Position),
        NullableCallExpression call => CallMethod(call.Target, true, call.Name, call.Arguments, call.Position),
        MemberAccessExpression member => ReadMember(member),
        _ => node.Accept(this),
    };

    private object? CallProcedure(CallExpression node)
    {
        EnsureStack(node.Position);
        var args = EvaluateArguments(node.Arguments);
        if (!_procedures.TryGetValue(node.Name, out ICallable? callable))
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Nieznana procedura '{node.Name}'.",
                node.Position);
        }

        CheckArity($"Procedura '{node.Name}'", callable, args.Count, node.Position);
        return callable.Call(this, args, node.Position);
    }

    private object? CallMethod(
        Expression target,
        bool isNullConditional,
        string name,
        IReadOnlyList<Expression> arguments,
        SourcePosition position)
    {
        EnsureStack(position);
        object? targetObj = EvaluateLink(target);
        return IsSkipped(targetObj, isNullConditional)
            ? SkippedChain
            : InvokeMethodOnTarget(targetObj, name, EvaluateArguments(arguments), position);
    }

    private object? ReadMember(MemberAccessExpression node)
    {
        EnsureStack(node.Position);
        object? targetObj = EvaluateLink(node.Target);
        if (IsSkipped(targetObj, node.IsNullConditional))
        {
            return SkippedChain;
        }

        if (targetObj is null)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Właściwość '{node.Name}' odczytana z wartości 'brak'. Czy chodziło o '?.'?",
                node.Position);
        }

        if (targetObj is Turtle turtle)
        {
            return node.Name switch
            {
                "pos" => turtle.Pos,
                "heading" => ToNumber(turtle.Heading, node.Position),
                "name" => turtle.Name,
                "color" => turtle.PenColor,
                _ => throw new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Żółw nie ma właściwości '{node.Name}'.",
                    node.Position),
            };
        }

        throw TypeError($"Nie można odczytać właściwości '{node.Name}' na typie {TypeName(targetObj)}.", node.Position);
    }

    private List<object?> EvaluateArguments(IReadOnlyList<Expression> expressions)
    {
        var args = new List<object?>(expressions.Count);
        foreach (var expr in expressions)
        {
            args.Add(expr.Accept(this));
        }

        return args;
    }

    private object? InvokeMethodOnTarget(
        object? targetObj,
        string name,
        IReadOnlyList<object?> args,
        SourcePosition position)
    {
        if (targetObj is null)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Metoda '{name}' wywołana na wartości 'brak'. Czy chodziło o '?.'?",
                position);
        }

        if (targetObj is not Turtle turtle)
        {
            throw TypeError(
                $"Nie można wywołać metody '{name}' na obiekcie typu {TypeName(targetObj)}.",
                position);
        }

        if (!_procedures.TryGetValue(name, out ICallable? callable))
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Nieznana metoda '{name}'.",
                position);
        }

        CheckArity($"Metoda '{name}'", callable, args.Count, position);

        _activeTurtles.Push(turtle);
        try
        {
            return callable.Call(this, args, position);
        }
        finally
        {
            _activeTurtles.Pop();
        }
    }

    private static void CheckArity(string subject, ICallable callable, int actual, SourcePosition position)
    {
        if (!callable.Arities.Contains(actual))
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                ArityMessage.Mismatch(subject, callable.Arities, actual),
                position);
        }
    }

    private static void EnsureStack(SourcePosition position)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                "Program jest zbyt złożony (brak miejsca na stosie).",
                position);
        }
    }

    private string Concat(string left, string right, SourcePosition position)
    {
        EnsureTextLength((long)left.Length + right.Length, position);
        return left + right;
    }

    private void EnsureTextLength(long length, SourcePosition position)
    {
        if (length > Options.MaxTextLength)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Przekroczono maksymalną długość tekstu ({Options.MaxTextLength} znaków).",
                position);
        }
    }

    private static RuntimeError Overflow(SourcePosition position) =>
        new(RuntimeErrorKind.Runtime, "Przepełnienie arytmetyczne (wynik poza zakresem liczby).", position);

    public static decimal ToNumber(float value, SourcePosition position)
    {
        try
        {
            return (decimal)value;
        }
        catch (OverflowException)
        {
            throw Overflow(position);
        }
    }

    public static decimal ExpectNumber(object? value, string context, SourcePosition pos) =>
        value is decimal d
            ? d
            : throw TypeError($"'{context}' oczekuje liczby, otrzymano {TypeName(value)}.", pos);

    public static string ExpectString(object? value, string context, SourcePosition pos) =>
        value is string s
            ? s
            : throw TypeError($"'{context}' oczekuje tekstu, otrzymano {TypeName(value)}.", pos);

    public static Position ExpectPosition(object? value, string context, SourcePosition pos) =>
        value is Position p
            ? p
            : throw TypeError($"'{context}' oczekuje pozycji, otrzymano {TypeName(value)}.", pos);

    public static Color ExpectColor(object? value, string context, SourcePosition pos) =>
        value is Color c
            ? c
            : throw TypeError($"'{context}' oczekuje koloru, otrzymano {TypeName(value)}.", pos);

    public static string FormatValue(object? value) => value switch
    {
        null => "brak",
        bool b => b ? "prawda" : "fałsz",
        decimal d => FormatNumber(d),
        string s => s,
        Position p => $"({FormatCoordinate(p.X)}, {FormatCoordinate(p.Y)})",
        Color c => $"({c.R}, {c.G}, {c.B})",
        Turtle t => $"żółw '{t.Name}'",
        _ => value.ToString() ?? "brak",
    };

    private static string FormatNumber(decimal value) =>
        value == 0 ? "0" : value.ToString("0.############################", CultureInfo.InvariantCulture);

    private static bool SamePosition(Position left, Position right) =>
        SameCoordinate(left.X, right.X) && SameCoordinate(left.Y, right.Y);

    private static bool SameCoordinate(float left, float right) =>
        left == right || (FitsNumber(left) && FitsNumber(right) && (decimal)left == (decimal)right);

    private static string FormatCoordinate(float value) =>
        FitsNumber(value)
            ? FormatNumber((decimal)value)
            : value.ToString(CultureInfo.InvariantCulture);

    private static bool FitsNumber(float value) => MathF.Abs(value) < (float)decimal.MaxValue;

    public static string TypeName(object? value) => value switch
    {
        null => "brak",
        decimal => "liczba",
        string => "tekst",
        bool => "logiczna",
        Turtle => "żółw",
        Position => "pozycja",
        Color => "kolor",
        _ => value.GetType().Name,
    };

    private static RuntimeError TypeError(string message, SourcePosition pos) =>
        new(RuntimeErrorKind.Type, message, pos);

    private sealed class UserProcedure(ProcedureDefinition definition) : ICallable
    {
        public string Name => definition.Name;
        public IReadOnlyList<int> Arities { get; } = [definition.Parameters.Count];

        public object? Call(Interpreter interpreter, IReadOnlyList<object?> arguments, SourcePosition callPosition)
            => interpreter.InvokeUserProcedure(definition, arguments, callPosition);
    }
}