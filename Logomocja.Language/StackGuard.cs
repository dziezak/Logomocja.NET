using System.Runtime.CompilerServices;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;

namespace Logomocja.Language;

internal static class StackGuard
{
    public static void Check(SourcePosition position)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw new ParserException("Program jest zbyt złożony (brak miejsca na stosie).", position);
        }
    }
}
