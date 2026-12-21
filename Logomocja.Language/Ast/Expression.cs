using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public abstract record Expression(SourcePosition Position) : Node(Position);

public sealed record NumberLiteral(decimal Value, SourcePosition Position): Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitNumberLiteral(this);
    }
}

public sealed record StringLiteral(string Value, SourcePosition Position): Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitStringLiteral(this);
    }
}

public sealed record BooleanLiteral(bool Value, SourcePosition Position): Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitBooleanLiteral(this);
    }
}

public sealed record NullLiteral(SourcePosition Position) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitNullLiteral(this);
    }
}

public sealed record IdentifierExpression(string Name, SourcePosition Position): Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitIdentifierExpression(this);
    }
}

public sealed record InterpolatedString(
    IReadOnlyList<InterpolationPart> Parts,
    SourcePosition Position
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitInterpolatedString(this);
    }
}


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
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitUnaryExpression(this);
    }
}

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
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitBinaryExpression(this);
    }
}

// mapka:
//f(a, b) -> Target == null
//x.f(a) -> Target == x, IsNullConditional == false
//x?.f(a) -> Target == x, IsNullConditional == true
public sealed record CallExpression(
    Expression? Target,
    string Name,
    IReadOnlyList<Expression> Arguments,
    SourcePosition Position
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitCallExpression(this);
    }
}

// x?.f(a) -> Target jest wymagany (nie ma sensu ?. bez obiektu)
public sealed record NullableCallExpression(
    Expression Target,
    string Name,
    IReadOnlyList<Expression> Arguments,
    SourcePosition Position
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitNullableCallExpression(this);
    }
}

// x.pos -> Target == x, Name == "pos", IsNullConditional == false
// x?.pos -> Target == x, Name == "pos", IsNullConditional == true
public sealed record MemberAccessExpression(
    Expression Target,
    string Name,
    bool IsNullConditional,
    SourcePosition Position
) : Expression(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitMemberAccessExpression(this);
    }
}
