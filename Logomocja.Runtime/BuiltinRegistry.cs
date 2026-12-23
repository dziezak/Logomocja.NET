using System.Globalization;
using Logomocja.Core;
using Logomocja.Language.Lexing;

namespace Logomocja.Runtime;

public static class BuiltinRegistry
{
    public static IReadOnlyList<ICallable> Create() =>
    [
        new BuiltinFunction("naprzód", 1, Forward),
        new BuiltinFunction("np", 1, Forward),

        new BuiltinFunction("prawo", 1, Right),
        new BuiltinFunction("pw", 1, Right),

        new BuiltinFunction("lewo", 1, Left),
        new BuiltinFunction("lw", 1, Left),

        new BuiltinFunction("idź_do", 2, (interpreter, args, pos) =>
        {
            float x = (float)Interpreter.ExpectNumber(args[0], "idź_do", pos);
            float y = (float)Interpreter.ExpectNumber(args[1], "idź_do", pos);
            Drawable? drawn = interpreter.ActiveTurtle.SetPosition(new Position(x, y));
            if (drawn is not null) interpreter.World.Canvas.Add(drawn);
            return null;
        }),

        new BuiltinFunction("ustaw_kierunek", 1, (interpreter, args, pos) =>
        {
            float deg = (float)Interpreter.ExpectNumber(args[0], "ustaw_kierunek", pos);
            interpreter.ActiveTurtle.SetHeading(deg);
            return null;
        }),

        new BuiltinFunction("środek", 0, (interpreter, _, _) =>
        {
            Drawable? drawn = interpreter.ActiveTurtle.Home();
            if (drawn is not null) interpreter.World.Canvas.Add(drawn);
            return null;
        }),

        // Pisak i wygląd
        new BuiltinFunction("podnieś_pisak", 0, (interpreter, _, _) =>
        {
            interpreter.ActiveTurtle.IsPenDown = false;
            return null;
        }),

        new BuiltinFunction("opuść_pisak", 0, (interpreter, _, _) =>
        {
            interpreter.ActiveTurtle.IsPenDown = true;
            return null;
        }),

        new BuiltinFunction("kolor_pisaka", 3, (interpreter, args, pos) =>
        {
            interpreter.ActiveTurtle.PenColor = ReadColor(args, "kolor_pisaka", pos);
            return null;
        }),

        new BuiltinFunction("kolor_wypełnienia", 3, (interpreter, args, pos) =>
        {
            interpreter.ActiveTurtle.FillColor = ReadColor(args, "kolor_wypełnienia", pos);
            return null;
        }),

        new BuiltinFunction("grubość", 1, (interpreter, args, pos) =>
        {
            decimal size = Interpreter.ExpectNumber(args[0], "grubość", pos);
            if (size <= 0)
            {
                throw new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Grubość pisaka musi być większa od 0, otrzymano {Interpreter.FormatValue(size)}.",
                    pos);
            }

            interpreter.ActiveTurtle.PenSize = (float)size;
            return null;
        }),

        new BuiltinFunction("ukryj_żółwia", 0, (interpreter, _, _) =>
        {
            interpreter.ActiveTurtle.IsVisible = false;
            return null;
        }),

        new BuiltinFunction("pokaż_żółwia", 0, (interpreter, _, _) =>
        {
            interpreter.ActiveTurtle.IsVisible = true;
            return null;
        }),

        //Okrąg i wypełnienie
        new BuiltinFunction("okrąg", 1, (interpreter, args, pos) =>
        {
            float radius = ReadRadius(args[0], "okrąg", "okręgu", pos);
            Drawable? drawn = interpreter.ActiveTurtle.Circle(radius);
            if (drawn is not null) interpreter.World.Canvas.Add(drawn);
            return null;
        }),

        new BuiltinFunction("koło", 1, (interpreter, args, pos) =>
        {
            float radius = ReadRadius(args[0], "koło", "koła", pos);
            Drawable? drawn = interpreter.ActiveTurtle.FillCircle(radius);
            if (drawn is not null) interpreter.World.Canvas.Add(drawn);
            return null;
        }),

        new BuiltinFunction("początek_wypełnienia", 0, (interpreter, _, _) =>
        {
            interpreter.ActiveTurtle.BeginFill();
            return null;
        }),

        new BuiltinFunction("koniec_wypełnienia", 0, (interpreter, _, _) =>
        {
            Drawable? drawn = interpreter.ActiveTurtle.EndFill();
            if (drawn is not null) interpreter.World.Canvas.Add(drawn);
            return null;
        }),

        //Odczyt stanu żółwia
        new BuiltinFunction("poz_x", 0, (interpreter, _, pos) =>
            Interpreter.ToNumber(interpreter.ActiveTurtle.Pos.X, pos)),

        new BuiltinFunction("poz_y", 0, (interpreter, _, pos) =>
            Interpreter.ToNumber(interpreter.ActiveTurtle.Pos.Y, pos)),

        new BuiltinFunction("kierunek", 0, (interpreter, _, pos) =>
            Interpreter.ToNumber(interpreter.ActiveTurtle.Heading, pos)),

        new BuiltinFunction("nazwa", 0, (interpreter, _, _) => interpreter.ActiveTurtle.Name),

        new BuiltinFunction("pozycja", 0, (interpreter, _, _) => interpreter.ActiveTurtle.Pos),

        new BuiltinFunction("kolor", 0, (interpreter, _, _) => interpreter.ActiveTurtle.PenColor),

        new BuiltinFunction("pos", 2, (_, args, pos) => new Position(
            (float)Interpreter.ExpectNumber(args[0], "pos", pos),
            (float)Interpreter.ExpectNumber(args[1], "pos", pos))),

        new BuiltinFunction("Kolor", 3, (_, args, pos) => ReadColor(args, "Kolor", pos)),

        new BuiltinFunction("żółw", [1, 4], (interpreter, args, pos) =>
        {
            string name = Interpreter.ExpectString(args[0], "żółw", pos);
            try
            {
                return args.Count == 1
                    ? interpreter.World.CreateTurtle(name)
                    : interpreter.World.CreateTurtle(
                        name,
                        Interpreter.ExpectPosition(args[1], "żółw", pos),
                        (float)Interpreter.ExpectNumber(args[2], "żółw", pos),
                        Interpreter.ExpectColor(args[3], "żółw", pos));
            }
            catch (DuplicateTurtleException ex)
            {
                throw new RuntimeError(RuntimeErrorKind.Runtime, ex.Message, pos);
            }
        }),

        new BuiltinFunction("GetŻółw", 1, (interpreter, args, pos) =>
            interpreter.World.FindTurtle(Interpreter.ExpectString(args[0], "GetŻółw", pos))),

        new BuiltinFunction("usuń_żółwia", 1, (interpreter, args, pos) =>
        {
            string name = Interpreter.ExpectString(args[0], "usuń_żółwia", pos);
            if (!interpreter.World.RemoveTurtle(name, keepDrawings: true))
            {
                throw new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Nie ma żółwia '{name}'.",
                    pos);
            }

            return null;
        }),

        new BuiltinFunction("wyczyść", 0, (interpreter, _, _) =>
        {
            interpreter.World.Canvas.Clear();
            return null;
        }),

        new BuiltinFunction("kolor_tła", 3, (interpreter, args, pos) =>
        {
            interpreter.World.Canvas.Background = ReadColor(args, "kolor_tła", pos);
            return null;
        }),

        new BuiltinFunction("pisz", 1, (interpreter, args, _) =>
        {
            interpreter.Output.WriteLine(Interpreter.FormatValue(args[0]));
            return null;
        }),

        new BuiltinFunction("liczba", 1, (_, args, pos) =>
        {
            string text = Interpreter.ExpectString(args[0], "liczba", pos);
            if (!IsStrictNumberText(text) ||
                !decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value))
            {
                throw new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Nie można zamienić tekstu '{text}' na liczbę.",
                    pos);
            }

            return value;
        }),
    ];

    private static object? Forward(Interpreter interpreter, IReadOnlyList<object?> args, SourcePosition pos)
    {
        float distance = (float)Interpreter.ExpectNumber(args[0], "naprzód", pos);
        Drawable? drawn = interpreter.ActiveTurtle.Forward(distance);
        if (drawn is not null) interpreter.World.Canvas.Add(drawn);
        return null;
    }

    private static object? Right(Interpreter interpreter, IReadOnlyList<object?> args, SourcePosition pos)
    {
        float deg = (float)Interpreter.ExpectNumber(args[0], "prawo", pos);
        interpreter.ActiveTurtle.Right(deg);
        return null;
    }

    private static object? Left(Interpreter interpreter, IReadOnlyList<object?> args, SourcePosition pos)
    {
        float deg = (float)Interpreter.ExpectNumber(args[0], "lewo", pos);
        interpreter.ActiveTurtle.Left(deg);
        return null;
    }

    private static float ReadRadius(object? value, string context, string genitive, SourcePosition pos)
    {
        decimal radius = Interpreter.ExpectNumber(value, context, pos);
        if (radius <= 0)
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Promień {genitive} musi być większy od 0, otrzymano {Interpreter.FormatValue(radius)}.",
                pos);
        }

        return (float)radius;
    }

    private static Color ReadColor(IReadOnlyList<object?> args, string context, SourcePosition pos)
    {
        byte r = ExpectColorByte(args[0], context, pos);
        byte g = ExpectColorByte(args[1], context, pos);
        byte b = ExpectColorByte(args[2], context, pos);
        return new Color(r, g, b);
    }

    private static byte ExpectColorByte(object? value, string context, SourcePosition pos)
    {
        decimal number = Interpreter.ExpectNumber(value, context, pos);
        if (number < 0 || number > 255 || number != decimal.Truncate(number))
        {
            throw new RuntimeError(
                RuntimeErrorKind.Runtime,
                $"Składowa koloru w '{context}' musi być liczbą całkowitą z zakresu 0..255, otrzymano {Interpreter.FormatValue(number)}.",
                pos);
        }

        return (byte)number;
    }

    private static bool IsStrictNumberText(string text)
    {
        if (text.Length == 0) return false;

        int i = text[0] == '-' ? 1 : 0;
        if (i >= text.Length || !char.IsAsciiDigit(text[i])) return false;

        while (i < text.Length && char.IsAsciiDigit(text[i])) i++;

        if (i == text.Length) return true;
        if (text[i] != '.') return false;

        i++;
        if (i >= text.Length || !char.IsAsciiDigit(text[i])) return false;

        while (i < text.Length && char.IsAsciiDigit(text[i])) i++;
        return i == text.Length;
    }
}