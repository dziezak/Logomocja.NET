using System.Globalization;
using System.Text;

namespace Logomocja.Language.Ast;

public sealed class AstPrinter : IAstVisitor<string>
{
    private int _indent;

    public static string Print(Node node) => node.Accept(new AstPrinter());

    public static string Inline(Expression expression) => expression.Accept(new AstPrinter());

    private string Indent => new(' ', _indent * 2);
    private string VisitIndented(Node node)
    {
        _indent++;
        string result = node.Accept(this);
        _indent--;
        return result;
    }

    public string VisitProgram(ProgramNode node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append("(program");

        foreach (var proc in node.Procedures)
        {
            sb.Append('\n').Append(VisitIndented(proc));
        }

        sb.Append('\n');
        _indent++;
        sb.Append(Indent).Append("(start\n");
        sb.Append(VisitIndented(node.Main));
        sb.Append(')');
        _indent--;

        sb.Append(')');
        return sb.ToString();
    }

    public string VisitProcedureDefinition(ProcedureDefinition node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append($"(proc {node.Name} ({string.Join(' ', node.Parameters)})\n");
        sb.Append(VisitIndented(node.Body));
        sb.Append(')');
        return sb.ToString();
    }

    public string VisitBlock(Block node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append("(block");

        foreach (var stmt in node.Statements)
        {
            sb.Append('\n').Append(VisitIndented(stmt));
        }

        sb.Append(')');
        return sb.ToString();
    }

    public string VisitAssignmentStatement(AssignmentStatement node) =>
        $"{Indent}(assign {node.Name} {node.Value.Accept(this)})";

    public string VisitCallStatement(CallStatement node) =>
        $"{Indent}{node.Call.Accept(this)}";

    public string VisitMemberAssignmentStatement(MemberAssignmentStatement node) =>
        $"{Indent}(assign-member {node.Target.Accept(this)} {node.Value.Accept(this)})";

    public string VisitRunStatement(RunStatement node)
    {
        string kind = node.IsNullConditional ? "run?" : "run";
        var sb = new StringBuilder();
        sb.Append(Indent).Append($"({kind} {node.Target.Accept(this)}\n");
        sb.Append(VisitIndented(node.Body));
        sb.Append(')');
        return sb.ToString();
    }

    public string VisitIfStatement(IfStatement node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append($"(if {node.Condition.Accept(this)}\n");
        sb.Append(VisitIndented(node.Then));

        if (node.Else is not null)
        {
            sb.Append('\n').Append(VisitIndented(node.Else));
        }

        sb.Append(')');
        return sb.ToString();
    }

    public string VisitRepeatStatement(RepeatStatement node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append($"(repeat {node.Count.Accept(this)}\n");
        sb.Append(VisitIndented(node.Body));
        sb.Append(')');
        return sb.ToString();
    }

    public string VisitTryStatement(TryStatement node)
    {
        var sb = new StringBuilder();
        sb.Append(Indent).Append("(try\n");
        sb.Append(VisitIndented(node.Body)).Append('\n');

        _indent++;
        sb.Append(Indent).Append($"(catch {node.ErrorName}\n");
        sb.Append(VisitIndented(node.Handler));
        sb.Append("))");
        _indent--;

        return sb.ToString();
    }

    public string VisitThrowStatement(ThrowStatement node) =>
        $"{Indent}(throw {node.Value.Accept(this)})";

    public string VisitReturnStatement(ReturnStatement node) =>
        $"{Indent}(return {node.Value.Accept(this)})";

    public string VisitBreakStatement(BreakStatement node) =>
        $"{Indent}(break)";

    public string VisitContinueStatement(ContinueStatement node) =>
        $"{Indent}(continue)";


    public string VisitNumberLiteral(NumberLiteral node) =>
        node.Value.ToString(CultureInfo.InvariantCulture);

    public string VisitStringLiteral(StringLiteral node) =>
        $"\"{node.Value}\"";

    public string VisitBooleanLiteral(BooleanLiteral node) =>
        node.Value ? "prawda" : "fałsz";

    public string VisitNullLiteral(NullLiteral node) =>
        "brak";

    public string VisitIdentifierExpression(IdentifierExpression node) =>
        node.Name;

    public string VisitInterpolatedString(InterpolatedString node)
    {
        string parts = string.Concat(node.Parts.Select(FormatPart).Select(p => " " + p));
        return $"(${parts})";
    }

    public string VisitUnaryExpression(UnaryExpression node)
    {
        string op = node.Operator == UnaryOperator.Negate ? "neg" : "nie";
        return $"({op} {node.Operand.Accept(this)})";
    }

    public string VisitBinaryExpression(BinaryExpression node) =>
        $"({Symbol(node.Operator)} {node.Left.Accept(this)} {node.Right.Accept(this)})";

    public string VisitCallExpression(CallExpression node)
    {
        string args = string.Concat(node.Arguments.Select(a => " " + a.Accept(this)));
        return node.Target is null
            ? $"(call {node.Name}{args})"
            : $"(call-on {node.Target.Accept(this)} {node.Name}{args})";
    }

    public string VisitNullableCallExpression(NullableCallExpression node)
    {
        string args = string.Concat(node.Arguments.Select(a => " " + a.Accept(this)));
        return $"(call? {node.Target.Accept(this)} {node.Name}{args})";
    }

    public string VisitMemberAccessExpression(MemberAccessExpression node)
    {
        string kind = node.IsNullConditional ? "member?" : "member";
        return $"({kind} {node.Target.Accept(this)} {node.Name})";
    }

    private string FormatPart(InterpolationPart part) => part switch
    {
        TextPart t => $"\"{t.Text}\"",
        ExpressionPart e => e.Expression.Accept(this),
        _ => throw new NotSupportedException(part.GetType().Name),
    };

    private static string Symbol(BinaryOperator op) => op switch
    {
        BinaryOperator.Add => "+",
        BinaryOperator.Subtract => "-",
        BinaryOperator.Multiply => "*",
        BinaryOperator.Divide => "/",
        BinaryOperator.Modulo => "%",
        BinaryOperator.Equal => "=",
        BinaryOperator.NotEqual => "<>",
        BinaryOperator.Less => "<",
        BinaryOperator.Greater => ">",
        BinaryOperator.LessOrEqual => "<=",
        BinaryOperator.GreaterOrEqual => ">=",
        BinaryOperator.And => "oraz",
        BinaryOperator.Or => "lub",
        BinaryOperator.NullCoalescing => "??",
        _ => throw new NotSupportedException(op.ToString()),
    };
}
