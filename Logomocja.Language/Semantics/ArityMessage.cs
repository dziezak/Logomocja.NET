namespace Logomocja.Language.Semantics;

public static class ArityMessage
{
    public static string Mismatch(string subject, IReadOnlyList<int> allowed, int actual)
    {
        string noun = allowed[^1] == 1 ? "argumentu" : "argumentów";
        return $"{subject} oczekuje {string.Join(" lub ", allowed)} {noun}, podano {actual}.";
    }
}
