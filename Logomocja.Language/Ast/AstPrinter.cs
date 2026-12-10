using System.Globalization;
using System.Text;

namespace Logomocja.Language.Ast;

//impelemntuje ASt visitor
public static class AstPrinter
{
    public static string Print(Node node)
    {
        var sb = new StringBuilder();
        Write(sb, node, 0);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, Node node, int indent)
    {
        sb.Append(' ', indent * 2);
        switch (node)
        {
            case ProgramNode p:
                sb.Append("(program");
                foreach (var proc in p.Procedures) { sb.Append('\n'); Write(sb, proc, indent + 1); }
                sb.Append('\n'); WriteLabeled(sb, "start", p.Main, indent + 1);
                sb.Append(')');
                break;

            case ProcedureDefinition d:
                sb.Append($"(proc {d.Name} ({string.Join(' ', d.Parameters)})\n");
                Write(sb, d.Body, indent + 1);
                sb.Append(')');
                break;

            case Block b:
                sb.Append("(block");
                foreach (var s in b.Statements) { sb.Append('\n'); Write(sb, s, indent + 1); }
                sb.Append(')');
                break;

            case AssignmentStatement a:
                sb.Append($"(assign {a.Name} {Inline(a.Value)})");
                break;

            case CallStatement c:
                sb.Append(Inline(c.Call));
                break;

            case ReturnStatement r: sb.Append($"(return {Inline(r.Value)})"); break;
            case ThrowStatement t:  sb.Append($"(throw {Inline(t.Value)})"); break;
            case BreakStatement:    sb.Append("(break)"); break;
            case ContinueStatement: sb.Append("(continue)"); break;

            case IfStatement i:
                sb.Append($"(if {Inline(i.Condition)}\n");
                Write(sb, i.Then, indent + 1);
                if (i.Else is not null) { sb.Append('\n'); Write(sb, i.Else, indent + 1); }
                sb.Append(')');
                break;

            case RepeatStatement r:
                sb.Append($"(repeat {Inline(r.Count)}\n");
                Write(sb, r.Body, indent + 1);
                sb.Append(')');
                break;

            case TryStatement t:
                sb.Append("(try\n");
                Write(sb, t.Body, indent + 1); sb.Append('\n');
                sb.Append(' ', (indent + 1) * 2).Append($"(catch {t.ErrorName}\n");
                Write(sb, t.Handler, indent + 2);
                sb.Append("))");
                break;

            case RunStatement r:
                sb.Append($"({(r.IsNullConditional ? "run?" : "run")} {Inline(r.Target)}\n");
                Write(sb, r.Body, indent + 1);
                sb.Append(')');
                break;

            case Expression e:
                sb.Append(Inline(e));
                break;

            default:
                throw new NotSupportedException(node.GetType().Name);
        }
    }

    private static void WriteLabeled(StringBuilder sb, string label, Block block, int indent)
    {
        sb.Append(' ', indent * 2).Append($"({label}\n");
        Write(sb, block, indent + 1);
        sb.Append(')');
    }

    public static string Inline(Expression e) => e switch
    {
        NumberLiteral n => n.Value.ToString(CultureInfo.InvariantCulture),
        StringLiteral s => $"\"{s.Value}\"",
        BooleanLiteral b => b.Value ? "prawda" : "fałsz",
        NullLiteral => "brak",
        IdentifierExpression i => i.Name,
        UnaryExpression u => $"({(u.Operator == UnaryOperator.Negate ? "neg" : "nie")} {Inline(u.Operand)})",
        BinaryExpression b => $"({Symbol(b.Operator)} {Inline(b.Left)} {Inline(b.Right)})",
        CallExpression c => InlineCall(c),
        InterpolatedString s => "($" + string.Concat(s.Parts.Select(InlinePart).Select(p => " " + p)) + ")",
        _ => throw new NotSupportedException(e.GetType().Name),
    };

    private static string InlineCall(CallExpression c)
    {
        string args = string.Concat(c.Arguments.Select(a => " " + Inline(a)));
        if (c.Target is null)
        {
            return $"(call {c.Name}{args})";
        }
        string kind = c.IsNullConditional ? "call?" : "call-on";
        return $"({kind} {Inline(c.Target)} {c.Name}{args})";
    }

    private static string InlinePart(InterpolationPart p) => p switch
    {
        TextPart t => $"\"{t.Text}\"",
        ExpressionPart e => Inline(e.Expression),
        _ => throw new NotSupportedException(p.GetType().Name),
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
