using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public abstract record Node(SourcePosition Position)
{
    public abstract T Accept<T>(IAstVisitor<T> visitor);
}

