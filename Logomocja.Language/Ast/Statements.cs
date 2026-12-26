using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public abstract record Statement(SourcePosition Position) : Node(Position);

public sealed record Block(IReadOnlyList<Statement> Statements, SourcePosition Position): Node(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitBlock(this);
    }
}

public sealed record AssignmentStatement(string Name, Expression Value, SourcePosition Position): Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitAssignmentStatement(this);
    }
}

// x.np(100), f(1), x?.a().b()
public sealed record CallStatement(Expression Call, SourcePosition Position): Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitCallStatement(this);
    }
}



// x.Run() { ... }
public sealed record RunStatement(
        Expression Target, 
        Block Body, 
        bool IsNullConditional, 
        SourcePosition Position
) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitRunStatement(this);
    }
}

public sealed record IfStatement(
        Expression Condition,
        Block Then,
        Block? Else,
        SourcePosition Position
) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitIfStatement(this);
    }
}

public sealed record RepeatStatement(Expression Count, Block Body, SourcePosition Position): Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitRepeatStatement(this);
    }
}

public sealed record TryStatement(
        Block Body,
        string ErrorName,
        Block Handler,
        SourcePosition Position
) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitTryStatement(this);
    }
}

public sealed record ThrowStatement(Expression Value, SourcePosition Position): Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitThrowStatement(this);
    }
}

public sealed record ReturnStatement(Expression Value, SourcePosition Position): Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitReturnStatement(this);
    }
}

public sealed record BreakStatement(SourcePosition Position) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitBreakStatement(this);
    }
}


public sealed record ContinueStatement(SourcePosition Position) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitContinueStatement(this);
    }
}

// a.pos <- pos(a, b), a?.pos <- pos(a, b)
public sealed record MemberAssignmentStatement(
    MemberAccessExpression Target,
    Expression Value,
    SourcePosition Position
) : Statement(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitMemberAssignmentStatement(this);
    }
}