using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;

namespace Logomocja.Language.Semantics;

public sealed class SemanticAnalyzer : IAstVisitor<object?>
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<int>> _builtins;
    private readonly Dictionary<string, IReadOnlyList<int>> _arities;
    private bool _insideProcedure;

    private SemanticAnalyzer(IReadOnlyDictionary<string, IReadOnlyList<int>> builtins)
    {
        _builtins = builtins;
        _arities = new Dictionary<string, IReadOnlyList<int>>(builtins);
    }

    public static void Check(ProgramNode program, IReadOnlyDictionary<string, IReadOnlyList<int>> builtins) =>
        program.Accept(new SemanticAnalyzer(builtins));

    public object? VisitProgram(ProgramNode node)
    {
        foreach (ProcedureDefinition procedure in node.Procedures)
        {
            Declare(procedure);
        }

        _insideProcedure = true;
        foreach (ProcedureDefinition procedure in node.Procedures)
        {
            procedure.Accept(this);
        }

        _insideProcedure = false;
        return node.Main.Accept(this);
    }

    private void Declare(ProcedureDefinition procedure)
    {
        if (_builtins.ContainsKey(procedure.Name))
        {
            throw new ParserException(
                $"Nazwa '{procedure.Name}' jest zajęta przez funkcję wbudowaną.",
                procedure.Position);
        }

        if (!_arities.TryAdd(procedure.Name, [procedure.Parameters.Count]))
        {
            throw new ParserException($"Procedura '{procedure.Name}' jest już zdefiniowana.", procedure.Position);
        }

        var seen = new HashSet<string>();
        foreach (string parameter in procedure.Parameters)
        {
            if (!seen.Add(parameter))
            {
                throw new ParserException(
                    $"Parametr '{parameter}' procedury '{procedure.Name}' jest powtórzony.",
                    procedure.Position);
            }
        }
    }

    public object? VisitProcedureDefinition(ProcedureDefinition node) => node.Body.Accept(this);

    public object? VisitBlock(Block node)
    {
        StackGuard.Check(node.Position);
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }

        return null;
    }

    public object? VisitAssignmentStatement(AssignmentStatement node) => node.Value.Accept(this);

    public object? VisitMemberAssignmentStatement(MemberAssignmentStatement node)
    {
        node.Target.Accept(this);
        return node.Value.Accept(this);
    }

    public object? VisitCallStatement(CallStatement node) => node.Call.Accept(this);

    public object? VisitRunStatement(RunStatement node)
    {
        node.Target.Accept(this);
        return node.Body.Accept(this);
    }

    public object? VisitIfStatement(IfStatement node)
    {
        node.Condition.Accept(this);
        node.Then.Accept(this);
        return node.Else?.Accept(this);
    }

    public object? VisitRepeatStatement(RepeatStatement node)
    {
        node.Count.Accept(this);
        return node.Body.Accept(this);
    }

    public object? VisitTryStatement(TryStatement node)
    {
        node.Body.Accept(this);
        return node.Handler.Accept(this);
    }

    public object? VisitThrowStatement(ThrowStatement node) => node.Value.Accept(this);

    public object? VisitReturnStatement(ReturnStatement node)
    {
        if (!_insideProcedure)
        {
            throw new ParserException("'wynik' jest dozwolone tylko wewnątrz procedury.", node.Position);
        }

        return node.Value.Accept(this);
    }

    public object? VisitBreakStatement(BreakStatement node) => null;

    public object? VisitContinueStatement(ContinueStatement node) => null;

    public object? VisitNumberLiteral(NumberLiteral node) => null;

    public object? VisitStringLiteral(StringLiteral node) => null;

    public object? VisitBooleanLiteral(BooleanLiteral node) => null;

    public object? VisitNullLiteral(NullLiteral node) => null;

    public object? VisitIdentifierExpression(IdentifierExpression node) => null;

    public object? VisitInterpolatedString(InterpolatedString node)
    {
        foreach (InterpolationPart part in node.Parts)
        {
            if (part is ExpressionPart expression)
            {
                expression.Expression.Accept(this);
            }
        }

        return null;
    }

    public object? VisitUnaryExpression(UnaryExpression node) => node.Operand.Accept(this);

    public object? VisitBinaryExpression(BinaryExpression node)
    {
        StackGuard.Check(node.Position);
        node.Left.Accept(this);
        return node.Right.Accept(this);
    }

    public object? VisitCallExpression(CallExpression node)
    {
        StackGuard.Check(node.Position);
        if (node.Target is null)
        {
            CheckCall(node);
        }

        node.Target?.Accept(this);
        return VisitArguments(node.Arguments);
    }

    public object? VisitNullableCallExpression(NullableCallExpression node)
    {
        StackGuard.Check(node.Position);
        node.Target.Accept(this);
        return VisitArguments(node.Arguments);
    }

    public object? VisitMemberAccessExpression(MemberAccessExpression node)
    {
        StackGuard.Check(node.Position);
        return node.Target.Accept(this);
    }

    private object? VisitArguments(IReadOnlyList<Expression> arguments)
    {
        foreach (Expression argument in arguments)
        {
            argument.Accept(this);
        }

        return null;
    }

    private void CheckCall(CallExpression call)
    {
        if (!_arities.TryGetValue(call.Name, out IReadOnlyList<int>? allowed))
        {
            throw new ParserException($"Nieznana procedura '{call.Name}'.", call.Position);
        }

        if (!allowed.Contains(call.Arguments.Count))
        {
            throw new ParserException(
                ArityMessage.Mismatch($"Procedura '{call.Name}'", allowed, call.Arguments.Count),
                call.Position);
        }
    }
}
