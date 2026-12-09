using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public abstract record Statement(SourcePosition Position) : Node(Position);

public sealed record Block(IReadOnlyList<Statement> Statements, SourcePosition Position): Node(Position);

public sealed record AssignmentStatement(string Name, Expression Value, SourcePosition Position): Statement(Position);

// x.np(100), f(1), x?.a().b()
public sealed record CallStatement(CallExpression Call, SourcePosition Position): Statement(Position);

// x.Run() { ... }
public sealed record RunStatement(
        Expression Target, 
        Block Body, 
        bool IsNullConditional, 
        SourcePosition Position
) : Statement(Position);

// Else: Block albo IfStatement (inaczej jeżeli), albo null
public sealed record IfStatement(
        Expression Condition,
        Block Then,
        Block? Else,
        SourcePosition Position
) : Statement(Position);

public sealed record RepeatStatement(Expression Count, Block Body, SourcePosition Position): Statement(Position);

public sealed record TryStatement(
        Block Body,
        string ErrorName,
        Block Handler,
        SourcePosition Position
) : Statement(Position);

public sealed record ThrowStatement(Expression Value, SourcePosition Position): Statement(Position);

public sealed record ReturnStatement(Expression Value, SourcePosition Position): Statement(Position);

public sealed record BreakStatement(SourcePosition Position) : Statement(Position);

public sealed record ContinueStatement(SourcePosition Position) : Statement(Position);
