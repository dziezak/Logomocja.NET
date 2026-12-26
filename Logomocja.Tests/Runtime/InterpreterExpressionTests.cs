using System.Globalization;
using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class InterpreterExpressionTests
{
    [Theory]
    [InlineData("1 + 2 * 3", "7")]
    [InlineData("(1 + 2) * 3", "9")]
    [InlineData("10 - 3 - 2", "5")]
    [InlineData("10 - (3 - 2)", "9")]
    [InlineData("100 / 10 / 2", "5")]
    [InlineData("100 / (10 / 2)", "20")]
    [InlineData("2 * 7 % 4", "2")]
    [InlineData("-7 % 3", "-1")]
    [InlineData("-2 + 3", "1")]
    [InlineData("2 * -3", "-6")]
    [InlineData("0.1 + 0.2", "0.3")]
    [InlineData("1 / 4", "0.25")]
    public void Arithmetic_RespectsPriorityAndAssociativity(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("1 + 2 = 3 oraz 2 < 3", "prawda")]
    [InlineData("nie fałsz oraz fałsz", "fałsz")]
    [InlineData("nie (fałsz oraz fałsz)", "prawda")]
    [InlineData("prawda lub fałsz oraz fałsz", "prawda")]
    [InlineData("(prawda lub fałsz) oraz fałsz", "fałsz")]
    [InlineData("fałsz lub fałsz", "fałsz")]
    public void Logic_RespectsPriority(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("1 < 2", "prawda")]
    [InlineData("2 <= 2", "prawda")]
    [InlineData("1 > 2", "fałsz")]
    [InlineData("1 >= 2", "fałsz")]
    [InlineData("1 <> 2", "prawda")]
    [InlineData("\"a\" < \"b\"", "prawda")]
    [InlineData("\"a\" > \"b\"", "fałsz")]
    [InlineData("\"a\" <= \"a\"", "prawda")]
    [InlineData("\"a\" >= \"b\"", "fałsz")]
    [InlineData("\"a\" = \"a\"", "prawda")]
    [InlineData("\"a\" <> \"a\"", "fałsz")]
    [InlineData("prawda = prawda", "prawda")]
    [InlineData("prawda <> fałsz", "prawda")]
    [InlineData("brak = brak", "prawda")]
    [InlineData("brak <> brak", "fałsz")]
    [InlineData("brak = 1", "fałsz")]
    [InlineData("\"a\" <> brak", "prawda")]
    [InlineData("pos(1, 2) = pos(1, 2)", "prawda")]
    [InlineData("pos(1, 2) <> pos(1, 3)", "prawda")]
    [InlineData("Kolor(1, 2, 3) = Kolor(1, 2, 3)", "prawda")]
    [InlineData("Kolor(1, 2, 3) <> Kolor(1, 2, 3)", "fałsz")]
    public void Comparison_ComparesByValue(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Fact]
    public void PositionReachedByMoving_EqualsPositionWithTheSameText()
    {
        string output = OutputOf("""
            start {
                a <- żółw("Ala", pos(1, 2.5), 90, Kolor(0, 0, 0))
                a.np(10)
                pisz(a.pozycja())
                pisz(a.pozycja() = pos(11, 2.5))
            }
            """);

        Assert.Equal("(11, 2.5)\nprawda", output);
    }

    [Theory]
    [InlineData("fałsz oraz 1 / 0 = 1", "fałsz")]
    [InlineData("prawda lub 1 / 0 = 1", "prawda")]
    [InlineData("1 ?? (1 / 0)", "1")]
    public void RightSide_IsNotEvaluatedWhenNotNeeded(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("brak ?? 5", "5")]
    [InlineData("brak ?? brak ?? 3", "3")]
    [InlineData("brak ?? 1 + 2", "3")]
    [InlineData("brak ?? -1", "-1")]
    public void NullCoalescing_GivesDefaultValue(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("\"a\" + \"b\"", "ab")]
    [InlineData("$\"{1 + 1} {\"x\"} {prawda} {fałsz} {brak}\"", "2 x prawda fałsz brak")]
    [InlineData("$\"{pos(50, -2.5)} {Kolor(255, 0, 7)}\"", "(50, -2.5) (255, 0, 7)")]
    [InlineData("$\"zewnątrz {$\"wewnątrz {1}\"}\"", "zewnątrz wewnątrz 1")]
    [InlineData("$\"{GetŻółw(\"logi\")}\"", "żółw 'logi'")]
    [InlineData("liczba(\"-2.50\") + 1", "-1.5")]
    public void Text_IsBuiltFromValues(string expression, string expected) =>
        Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("100 * 0.5", "50")]
    [InlineData("2.50 + 2.50", "5")]
    [InlineData("1.0", "1")]
    [InlineData("1200.10", "1200.1")]
    [InlineData("100", "100")]
    [InlineData("0.00", "0")]
    [InlineData("-0.0", "0")]
    [InlineData("-1.50", "-1.5")]
    [InlineData("0.1 + 0.2", "0.3")]
    [InlineData("1 / 3", "0.3333333333333333333333333333")]
    [InlineData("0.0000000000000000000000000001", "0.0000000000000000000000000001")]
    [InlineData("79228162514264337593543950335", "79228162514264337593543950335")]
    [InlineData("-7.9228162514264337593543950335", "-7.9228162514264337593543950335")]
    [InlineData("pos(2.50, -0.0)", "(2.5, 0)")]
    public void Numbers_AreWrittenWithoutNeedlessZeros(string expression, string expected)
    {
        Assert.Equal(expected, Eval(expression));
        Assert.Equal(expected, Eval($"$\"{{{expression}}}\""));
    }

    [Fact]
    public void Formatting_DoesNotDependOnCulture()
    {
        CultureInfo previous = CultureInfo.DefaultThreadCurrentCulture!;
        CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("pl-PL");
        try
        {
            Assert.Equal("2.5 (0.5, -1.5)", Eval("$\"{2.5} {pos(0.5, -1.5)}\""));
        }
        finally
        {
            CultureInfo.DefaultThreadCurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("1 + \"a\"", 8, "Niepoprawne typy operandów dla operatora '+': liczba i tekst.")]
    [InlineData("1 = \"a\"", 8, "Niepoprawne typy operandów dla operatora '=': liczba i tekst.")]
    [InlineData("1 <= brak", 8, "Niepoprawne typy operandów dla operatora '<=': liczba i brak.")]
    [InlineData("pos(1, 2) < pos(1, 2)", 16, "Niepoprawne typy operandów dla operatora '<': pozycja i pozycja.")]
    [InlineData("pos(1, 2) = Kolor(1, 2, 3)", 16, "Niepoprawne typy operandów dla operatora '=': pozycja i kolor.")]
    [InlineData("-prawda", 6, "Operator '-' wymaga liczby, otrzymano logiczna.")]
    [InlineData("nie 1", 6, "Operator 'nie' wymaga wartości logicznej, otrzymano liczba.")]
    [InlineData("1 oraz prawda", 6, "Operator 'oraz' wymaga wartości logicznej, otrzymano liczba.")]
    [InlineData("prawda oraz 1", 18, "Operator 'oraz' wymaga wartości logicznej, otrzymano liczba.")]
    [InlineData("\"a\" lub prawda", 6, "Operator 'lub' wymaga wartości logicznej, otrzymano tekst.")]
    [InlineData("fałsz lub \"a\"", 16, "Operator 'lub' wymaga wartości logicznej, otrzymano tekst.")]
    public void WrongOperandType_IsTypeErrorWithPosition(string expression, int column, string description) =>
        RunFailing(
            $"start {{\nx <- {expression}\n}}",
            $"Błąd typu (linia 2, kol. {column}): {description}");

    [Theory]
    [InlineData("1 / 0", 8, "Dzielenie przez zero.")]
    [InlineData("1 % 0", 8, "Dzielenie modulo przez zero.")]
    [InlineData("nieznana", 6, "Nieznana zmienna 'nieznana'.")]
    [InlineData("liczba(\"1,5\")", 6, "Nie można zamienić tekstu '1,5' na liczbę.")]
    [InlineData("liczba(\"\")", 6, "Nie można zamienić tekstu '' na liczbę.")]
    [InlineData("liczba(\"1.\")", 6, "Nie można zamienić tekstu '1.' na liczbę.")]
    [InlineData("liczba(\"-\")", 6, "Nie można zamienić tekstu '-' na liczbę.")]
    public void WrongValue_IsRuntimeErrorWithPosition(string expression, int column, string description) =>
        RunFailing(
            $"start {{\nx <- {expression}\n}}",
            $"Błąd wykonania (linia 2, kol. {column}): {description}");
}
