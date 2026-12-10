using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public sealed record ProcedureDefinition(
    string Name,
    IReadOnlyList<string> Parameters,
    Block Body,
    SourcePosition Position
) : Node(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitProcedureDefinition(this);
    }
}

public sealed record ProgramNode(
    IReadOnlyList<ProcedureDefinition> Procedures,
    Block Main,
    SourcePosition Position
) : Node(Position)
{
    public override T Accept<T>(IAstVisitor<T> visitor)
    {
        return visitor.VisitProgram(this);
    }
}
