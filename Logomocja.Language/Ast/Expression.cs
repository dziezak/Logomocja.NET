using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public abstract record Expression(SourcePosition Position) : Node(Position);

public sealed record NumberLiteral(decimal Value, SourcePosition Position): Expression(Position);

public sealed record StringLiteral(string Value, SourcePosition Position): Expression(Position);

public sealed record BooleanLiteral(bool Value, SourcePosition Position): Expression(Position);

public sealed record NullLiteral(SourcePosition Position) : Expression(Position);

public sealed record IdentifierExpression(string Name, SourcePosition Position): Expression(Position);

public sealed record InterpolatedString(
    IReadOnlyList<InterpolationPart> Parts,
    SourcePosition Position
) : Expression(Position);

public abstract record InterpolationPart;

public sealed record TextPart(string Text) : InterpolationPart;

public sealed record ExpressionPart(Expression Expression) : InterpolationPart;

public enum UnaryOperator
{
    Negate,
    Not,
}

public sealed record UnaryExpression(
    UnaryOperator Operator,
    Expression Operand,
    SourcePosition Position
) : Expression(Position);

public enum BinaryOperator
{
    Add,
    Subtract,
    Multiply,
    Divide,
    Modulo,
    Equal,
    NotEqual,
    Less,
    Greater,
    LessOrEqual,
    GreaterOrEqual,
    And,
    Or,
    NullCoalescing,
}

public sealed record BinaryExpression(
    Expression Left,
    BinaryOperator Operator,
    Expression Right,
    SourcePosition Position
) : Expression(Position);

// mapka:
//f(a, b) -> Target == null
//x.f(a) -> Target == x, IsNullConditional == false
//x?.f(a) -> Target == x, IsNullConditional == true
public sealed record CallExpression(
    Expression? Target,
    string Name,
    IReadOnlyList<Expression> Arguments,
    bool IsNullConditional,
    SourcePosition Position
) : Expression(Position);

