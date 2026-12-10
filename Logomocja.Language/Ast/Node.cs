using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

//dodaj interfejs do visitowania
public abstract record Node(SourcePosition Position);
